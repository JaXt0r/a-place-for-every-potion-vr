using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Il2Cpp;
using PotionVR.Input;
using PotionVR.Rig;
using PotionVR.XR;
using UnityEngine;

namespace PotionVR.Test
{
    /// <summary>
    /// Runs a test script that replaces the headset and controllers with scripted values, so the mod can be exercised
    /// end to end without anyone wearing a headset. Start the game with: --vr-test path/to/script.txt
    /// (usually with --vr-runtime mock). Results go to the MelonLoader log, lines prefixed "[test]", and screenshots to
    /// the folder next to the script.
    ///
    /// Commands (one per line, # comments):
    ///   wait SECONDS                      waitstate STATE [TIMEOUT]      log TEXT
    ///   head X Y Z PITCH YAW ROLL         hand left|right X Y Z PITCH YAW ROLL
    ///   stick left|right X Y              trigger|grip left|right VALUE
    ///   button left|right primary|secondary|stick|menu 0|1
    ///   tap left|right primary|secondary|stick|menu|trigger|grip [SECONDS]
    ///   screenshot NAME                   state                          expect EXPRESSION   quit
    /// expect: state=Playing | xr=Running | inlevel=true | gamepad=true
    /// </summary>
    internal static class TestHarness
    {
        static readonly Queue<string> Lines = new();
        static string _dir;
        static float _waitUntil;
        static eGameState? _waitState;
        static float _waitStateUntil;
        static Action _afterWait;
        static int _failures;

        public static bool Running { get; private set; }

        public static void Load(string path)
        {
            if (!File.Exists(path))
            {
                Log.Error($"[test] script not found: {path}");
                return;
            }
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length > 0 && !line.StartsWith("#"))
                    Lines.Enqueue(line);
            }
            _dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".", "out");
            Directory.CreateDirectory(_dir);
            Running = true;
            VRInput.Simulated = true;
            Log.Msg($"[test] running {path} ({Lines.Count} commands), output in {_dir}");
        }

        public static void Tick()
        {
            if (!Running)
                return;

            if (_waitState.HasValue)
            {
                if (GameState.Current == _waitState.Value)
                {
                    Log.Msg($"[test] reached state {_waitState.Value}");
                    _waitState = null;
                }
                else if (Time.unscaledTime > _waitStateUntil)
                {
                    Fail($"timeout waiting for state {_waitState.Value} (now {GameState.Current})");
                    _waitState = null;
                }
                else
                    return;
            }

            if (Time.unscaledTime < _waitUntil)
                return;
            if (_afterWait != null)
            {
                var a = _afterWait;
                _afterWait = null;
                a();
            }

            while (Lines.Count > 0 && Time.unscaledTime >= _waitUntil && !_waitState.HasValue)
            {
                var line = Lines.Dequeue();
                try { Run(line); }
                catch (Exception e) { Fail($"'{line}': {e.Message}"); }
            }

            if (Lines.Count == 0 && Time.unscaledTime >= _waitUntil && !_waitState.HasValue && _afterWait == null)
            {
                Log.Msg($"[test] finished, {_failures} failure(s)");
                Running = false;
            }
        }

        static void Run(string line)
        {
            var a = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            switch (a[0].ToLowerInvariant())
            {
                case "wait":
                    _waitUntil = Time.unscaledTime + F(a[1]);
                    break;
                case "waitstate":
                    _waitState = Enum.Parse<eGameState>(a[1], true);
                    _waitStateUntil = Time.unscaledTime + (a.Length > 2 ? F(a[2]) : 60f);
                    break;
                case "log":
                    Log.Msg("[test] " + line.Substring(4));
                    break;
                case "head":
                    VRInput.SimHeadPosition = V(a, 1);
                    VRInput.SimHeadRotation = Quaternion.Euler(V(a, 4));
                    break;
                case "hand":
                    Hand(a[1], (ref HandState h) =>
                    {
                        h.Tracked = true;
                        h.Position = h.AimPosition = V(a, 2);
                        h.Rotation = h.AimRotation = Quaternion.Euler(V(a, 5));
                    });
                    break;
                case "stick":
                    Hand(a[1], (ref HandState h) => h.Stick = new Vector2(F(a[2]), F(a[3])));
                    break;
                case "trigger":
                    Hand(a[1], (ref HandState h) => h.Trigger = F(a[2]));
                    break;
                case "grip":
                    Hand(a[1], (ref HandState h) => h.Grip = F(a[2]));
                    break;
                case "button":
                    SetButton(a[1], a[2], a[3] == "1");
                    break;
                case "tap":
                    SetButton(a[1], a[2], true);
                    _waitUntil = Time.unscaledTime + (a.Length > 3 ? F(a[3]) : 0.2f);
                    _afterWait = () => SetButton(a[1], a[2], false);
                    break;
                case "screenshot":
                    Screenshot(a[1]);
                    break;
                case "cam":
                    CamSet(a[1], a[2], a.Length > 3 ? a[3] : "");
                    break;
                case "uidump":
                    UiDump();
                    break;
                case "cameras":
                    Diagnostics.DumpCameras();
                    break;
                case "state":
                    State();
                    break;
                case "expect":
                    Expect(a[1]);
                    break;
                case "quit":
                    Log.Msg($"[test] quit, {_failures} failure(s)");
                    Running = false;
                    Application.Quit();
                    break;
                default:
                    Fail($"unknown command: {line}");
                    break;
            }
        }

        delegate void HandEdit(ref HandState h);

        static void Hand(string which, HandEdit edit)
        {
            if (which == "left") edit(ref VRInput.SimLeft);
            else edit(ref VRInput.SimRight);
        }

        static void SetButton(string hand, string button, bool down)
        {
            Hand(hand, (ref HandState h) =>
            {
                switch (button)
                {
                    case "primary": h.Primary = down; break;
                    case "secondary": h.Secondary = down; break;
                    case "stick": h.StickClick = down; break;
                    case "menu": h.Menu = down; break;
                    case "trigger": h.Trigger = down ? 1f : 0f; break;
                    case "grip": h.Grip = down ? 1f : 0f; break;
                    default: throw new ArgumentException("unknown button " + button);
                }
            });
        }

        /// <summary>Experiment on a camera: cam &lt;name&gt; post|xr|enabled|mask|clear|unstack|stereo &lt;value&gt;</summary>
        static void CamSet(string name, string prop, string value)
        {
            foreach (var c in Camera.allCameras)
            {
                if (c.name != name)
                    continue;
                var urp = c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                switch (prop)
                {
                    case "post": urp.renderPostProcessing = value == "1"; break;
                    case "xr": urp.allowXRRendering = value == "1"; break;
                    case "enabled": c.enabled = value == "1"; break;
                    case "mask": c.cullingMask = System.Convert.ToInt32(value, 16); break;
                    case "clear": c.clearFlags = value == "color" ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox; c.backgroundColor = Color.magenta; break;
                    case "unstack": urp.cameraStack.Clear(); break;
                    case "stereo": c.stereoTargetEye = value == "none" ? StereoTargetEyeMask.None : StereoTargetEyeMask.Both; break;
                }
                Log.Msg($"[test] cam {name} {prop} {value}");
            }
        }

        static void UiDump()
        {
            var sb = new System.Text.StringBuilder("[test] uidump");
            foreach (var c in Camera.allCameras)
                sb.Append($"\n  cam {Diagnostics.Path(c.transform)} pos={c.transform.position} rot={c.transform.eulerAngles} fov={c.fieldOfView} px={c.pixelWidth}x{c.pixelHeight} stereo={c.stereoEnabled}");
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas)
                    continue;
                var rt = c.GetComponent<RectTransform>();
                sb.Append($"\n  canvas {Diagnostics.Path(c.transform)} on={c.isActiveAndEnabled} mode={c.renderMode} cam={(c.worldCamera != null ? c.worldCamera.name : "-")} layer={c.gameObject.layer} order={c.sortingOrder} pos={c.transform.position} rot={c.transform.eulerAngles} scale={c.transform.lossyScale.x:F5} size={rt.sizeDelta} sf={c.scaleFactor} plane={c.planeDistance}");
                var gr = c.GetComponent<UnityEngine.UI.GraphicRaycaster>();
                sb.Append(gr != null ? $" raycaster(block={gr.blockingObjects} rev={gr.ignoreReversedGraphics})" : " no-raycaster");
            }
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null)
            {
                sb.Append($"\n  eventsystem {Diagnostics.Path(es.transform)} selected={(es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "-")}");
                var m = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                if (m != null)
                    sb.Append($" module point={(m.point != null ? m.point.action?.bindings.Count.ToString() : "-")} click={(m.leftClick != null && m.leftClick.action != null ? m.leftClick.action.name : "-")} behavior={m.pointerBehavior} actions={(m.actionsAsset != null ? m.actionsAsset.name : "-")}");
                if (m != null && m.point != null && m.point.action != null)
                    foreach (var b in m.point.action.bindings)
                        sb.Append($"\n    point binding {b.effectivePath}");
                if (m != null && m.leftClick != null && m.leftClick.action != null)
                    foreach (var b in m.leftClick.action.bindings)
                        sb.Append($"\n    click binding {b.effectivePath}");
            }
            sb.Append($"\n  cursor lock={Cursor.lockState} visible={Cursor.visible} mouse={(UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.name : "-")}");
            Log.Msg(sb.ToString());
        }

        static void Screenshot(string name)
        {
            var desktop = Path.Combine(_dir, name + "_desktop.png");
            ScreenCapture.CaptureScreenshot(desktop);
            Log.Msg($"[test] screenshot {desktop}");
            var display = XRSession.Display;
            if (display == null || !display.running)
                return;
            for (var pass = 0; pass < display.GetRenderPassCount() && pass < 2; pass++)
            {
                try
                {
                    var rt = display.GetRenderTextureForRenderPass(pass);
                    if (rt == null)
                        continue;
                    var previous = RenderTexture.active;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = previous;
                    var file = Path.Combine(_dir, $"{name}_eye{pass}.png");
                    File.WriteAllBytes(file, ImageConversion.EncodeToPNG(tex));
                    UnityEngine.Object.Destroy(tex);
                    Log.Msg($"[test] screenshot {file} ({rt.width}x{rt.height})");
                }
                catch (Exception e) { Log.Warn($"[test] eye screenshot {pass}: {e.Message}"); }
            }
        }

        static void State()
        {
            var cam = VRRig.Camera;
            var hero = VRRig.Hero;
            var look = VRRig.Look;
            Log.Msg($"[test] state game={GameState.Current} xr={XRSession.Current} inLevel={VRRig.InLevel} gamepad={VirtualGamepad.Exists}" +
                    $" cam={(cam != null ? $"{cam.transform.position} {cam.transform.eulerAngles}" : "-")}" +
                    $" hero={(hero != null ? hero.transform.position.ToString() : "-")}" +
                    $" look={(look != null ? $"yaw {look._yaw:F1} pitch {look._pitch:F1}" : "-")} rigYaw={VRRig.Yaw:F1}" +
                    (hero != null ? $" heroRot={hero.transform.eulerAngles} camFwd={hero.GetCameraForward()} eye={(look._eye != null ? look._eye.eulerAngles.ToString() : "-")} moveDir={hero._mover.CalculateMoveDirection()}" : ""));
        }

        static void Expect(string expression)
        {
            var kv = expression.Split('=');
            var actual = kv[0] switch
            {
                "state" => GameState.Current.ToString(),
                "xr" => XRSession.Current.ToString(),
                "inlevel" => VRRig.InLevel.ToString().ToLowerInvariant(),
                "gamepad" => VirtualGamepad.Exists.ToString().ToLowerInvariant(),
                _ => "?",
            };
            if (string.Equals(actual, kv[1], StringComparison.OrdinalIgnoreCase))
                Log.Msg($"[test] ok {expression}");
            else
                Fail($"expected {expression}, got {actual}");
        }

        static void Fail(string message)
        {
            _failures++;
            Log.Error("[test] FAIL " + message);
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector3 V(string[] a, int i) => new(F(a[i]), F(a[i + 1]), F(a[i + 2]));
    }
}
