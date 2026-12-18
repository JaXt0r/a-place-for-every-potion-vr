using PotionVR.XR;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PotionVR.Rig
{
    /// <summary>
    /// What the game window on the monitor shows while the headset plays (setting DesktopView, live):
    ///  - mirror: the left eye, blitted by Unity's XR display (the mirror mode is requested explicitly; leaving it at
    ///    "default" lets the runtime's provider decide, which can mean a black window);
    ///  - spectator: a separate camera that renders the level for people watching, from a smoothed head pose with a
    ///    wider field of view and no roll, so it does not shake with every head movement (one more scene render);
    ///  - off: nothing (saves the blit).
    /// </summary>
    internal static class DesktopView
    {
        static string _applied;
        static int _appliedMode = int.MinValue;
        static Camera _spectator, _uiCamera;
        static bool _rendererCopied;
        static bool _hooked;
        static Vector3 _pos;
        static Quaternion _rot = Quaternion.identity;
        static bool _hasPose;
        static float _nextReport;
        static int _frames, _blitFrames;
        static bool _reported, _copying;
        static string _lastSource = "-";
        static RenderTexture _spectatorTarget;
        static readonly WaitForEndOfFrame EndOfFrameWait = new();

        /// <summary>
        /// At the very end of every frame, after all cameras and the headset submission, copy a picture into the
        /// window's back buffer: the left eye (mirror) or the spectator camera's texture. Whatever frame the window
        /// is presented on then shows the latest picture.
        /// </summary>
        static System.Collections.IEnumerator EndOfFrame()
        {
            while (true)
            {
                yield return EndOfFrameWait;
                try { CopyToWindow(); }
                catch (System.Exception e)
                {
                    if (_lastSource != "error")
                        Log.Warn($"desktop view: copy to the window failed: {e.Message}");
                    _lastSource = "error";
                }
            }
        }

        static void CopyToWindow()
        {
            var mode = Mode;
            RenderTexture src = null;
            if (mode == "mirror")
            {
                var display = XRSession.Display;
                if (display != null && display.running && display.GetRenderPassCount() > 0)
                    src = display.GetRenderTextureForRenderPass(0);
            }
            else if (mode == "spectator" && _spectator != null && _spectator.enabled)
                src = _spectatorTarget;
            if (src == null)
            {
                if (mode == "off" && _lastSource != "off")
                {
                    // leave a black window, not the last picture
                    var previous = RenderTexture.active;
                    RenderTexture.active = null;
                    GL.Clear(true, true, Color.black);
                    RenderTexture.active = previous;
                }
                _lastSource = mode == "off" ? "off" : "none";
                return;
            }
            // Fill the window's width, crop the eye picture's top and bottom (the eye is nearly square).
            var screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            var srcAspect = (float)src.width / Mathf.Max(1, src.height);
            var scale = Vector2.one;
            var offset = Vector2.zero;
            if (srcAspect < screenAspect)
            {
                scale.y = srcAspect / screenAspect;
                offset.y = (1f - scale.y) * 0.5f;
            }
            else
            {
                scale.x = screenAspect / srcAspect;
                offset.x = (1f - scale.x) * 0.5f;
            }
            if (mode == "mirror")
            {
                // eye textures are stored upside down (D3D render-target convention of the XR swapchain)
                offset.y += scale.y;
                scale.y = -scale.y;
            }
            Graphics.Blit(src, (RenderTexture)null, scale, offset);
            _blitFrames++;
            _lastSource = $"{(mode == "mirror" ? "left eye" : "spectator")} {src.width}x{src.height}";
        }
        static int _screenRenders, _xrRenders;
        static string _screenCams = "";

        /// <summary>Every camera render: which ones draw to the screen (no target texture, not into the headset)?</summary>
        static void OnCameraRendered(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam)
        {
            if (cam == null)
                return;
            if (cam.targetTexture == null && cam.stereoTargetEye == StereoTargetEyeMask.None)
            {
                _screenRenders++;
                if (!_screenCams.Contains(cam.name))
                    _screenCams = _screenCams.Length == 0 ? cam.name : _screenCams + "," + cam.name;
            }
            else if (cam.targetTexture == null)
                _xrRenders++;
        }

        public static string Mode => Settings.DesktopView is "spectator" or "off" ? Settings.DesktopView : "mirror";

        /// <summary>Per frame while VR runs.</summary>
        public static void Tick()
        {
            if (!_hooked)
            {
                _hooked = true;
                Settings.Changed += () => _applied = null;
                try
                {
                    UnityEngine.Rendering.RenderPipelineManager.add_endCameraRendering(
                        Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera>>(
                            new System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera>(OnCameraRendered)));
                }
                catch (System.Exception e) { Log.Warn($"desktop view: no camera render callback: {e.Message}"); }
            }
            var display = XRSession.Display;
            if (display == null || !display.running)
                return;
            var mode = Mode;
            // Unity's own mirror blit never reaches the presented window here (Proton/DXVK: the window is presented at
            // ~20 Hz on frames without it, so it stayed black or frozen). It is switched off; the window gets our own
            // copy at the end of every frame instead (EndOfFrame).
            var blit = XRMirrorViewBlitModeNone;
            if (mode != _applied || blit != _appliedMode)
            {
                _nextReport = Time.unscaledTime + 3f; // report the result of a change soon after
                _reported = false;
                try
                {
                    var before = display.GetPreferredMirrorBlitMode();
                    display.SetPreferredMirrorBlitMode(blit);
                    Log.Msg($"desktop view: {mode} (mirror blit mode {before} -> {display.GetPreferredMirrorBlitMode()})");
                }
                catch (System.Exception e) { Log.Warn($"desktop view: mirror mode not settable: {e.Message}"); }
                _applied = mode;
                _appliedMode = blit;
                SetSpectator(mode == "spectator");
                if (!_copying)
                {
                    _copying = true;
                    MelonLoader.MelonCoroutines.Start(EndOfFrame());
                }
            }
            _frames++;
            if (Time.unscaledTime >= _nextReport && (Settings.DebugInput || !_reported))
            {
                _reported = true;
                _nextReport = Time.unscaledTime + 5f;
                Log.Msg($"desktop view: {mode}, preferred blit {display.GetPreferredMirrorBlitMode()}, copied to the window in {_blitFrames}/{_frames} frames " +
                        $"(source {_lastSource}), window {Screen.width}x{Screen.height} {(Application.isFocused ? "focused" : "unfocused")}, " +
                        $"spectator {(_spectator != null && _spectator.enabled ? "on" : "off")}, screen camera renders {_screenRenders} ({(_screenCams.Length > 0 ? _screenCams : "none")}), headset camera renders {_xrRenders}");
                _frames = _blitFrames = _screenRenders = _xrRenders = 0;
                _screenCams = "";
            }
        }

        /// <summary>Tests: the spectator camera's picture (null when off).</summary>
        public static RenderTexture SpectatorTexture => _spectator != null && _spectator.enabled ? _spectatorTarget : null;
        public static string SpectatorInfo => _spectator == null ? "-" :
            $"pos {_spectator.transform.position} fwd {_spectator.transform.forward} mask {_spectator.cullingMask:X} fov {_spectator.fieldOfView:F0} ui {(_uiCamera != null ? _uiCamera.name : "-")}";

        static int XRMirrorViewBlitModeLeftEye => UnityEngine.XR.XRMirrorViewBlitMode.LeftEye;
        static int XRMirrorViewBlitModeNone => UnityEngine.XR.XRMirrorViewBlitMode.None;

        static void SetSpectator(bool on)
        {
            if (on && _spectator == null)
            {
                var go = new GameObject("PotionVR Spectator");
                Object.DontDestroyOnLoad(go);
                _spectator = go.AddComponent<Camera>();
                _spectator.stereoTargetEye = StereoTargetEyeMask.None;
                _spectator.targetDisplay = 0;
                _spectator.depth = 100f;
                _spectator.nearClipPlane = 0.05f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderType = CameraRenderType.Base;
                data.allowXRRendering = false;
                data.renderPostProcessing = false;
                _hasPose = false;
                _rendererCopied = false;
            }
            if (_spectator != null)
            {
                if (on)
                {
                    var w = Mathf.Min(Screen.width, 1920);
                    var h = Mathf.Max(1, w * Screen.height / Mathf.Max(1, Screen.width));
                    if (_spectatorTarget == null || _spectatorTarget.width != w || _spectatorTarget.height != h)
                    {
                        if (_spectatorTarget != null)
                            _spectatorTarget.Release();
                        _spectatorTarget = new RenderTexture(w, h, 24) { name = "PotionVR Spectator" };
                        _spectatorTarget.Create();
                    }
                    _spectator.targetTexture = _spectatorTarget;
                }
                _spectator.enabled = on;
            }
        }

        /// <summary>Right before rendering: follow the head, calmly.</summary>
        public static void BeforeRender()
        {
            if (_spectator == null || !_spectator.enabled)
                return;
            var main = VRRig.Camera;
            if (main == null)
                return;
            // the main camera's layers plus those of the game's UI camera (world-locked menus, HUD)
            var mask = main.cullingMask;
            if (_uiCamera == null || !_uiCamera.isActiveAndEnabled)
            {
                _uiCamera = null;
                foreach (var c in Camera.allCameras)
                    if (c != main && c != _spectator && c.name == "UICamera")
                        _uiCamera = c;
            }
            if (_uiCamera != null)
                mask |= _uiCamera.cullingMask;
            _spectator.cullingMask = mask;
            _spectator.clearFlags = main.clearFlags;
            _spectator.backgroundColor = main.backgroundColor;
            _spectator.farClipPlane = main.farClipPlane;
            _spectator.fieldOfView = Settings.SpectatorFov;

            if (!_rendererCopied)
            {
                _rendererCopied = true;
                // Use the main camera's URP renderer: the default one draws nothing but the background in this game.
                _spectator.CopyFrom(main);
                _spectator.stereoTargetEye = StereoTargetEyeMask.None;
                _spectator.targetTexture = _spectatorTarget;
                _spectator.depth = 100f;
                _spectator.useOcclusionCulling = false;
                Log.Msg($"desktop view: spectator copied the main camera (near {main.nearClipPlane:F2}, far {main.farClipPlane:F0}, occlusion {main.useOcclusionCulling}, layer distances {main.layerCullDistances?.Length ?? 0})");
                var mainData = main.GetComponent<UniversalAdditionalCameraData>();
                var data = _spectator.GetComponent<UniversalAdditionalCameraData>();
                if (mainData != null && data != null)
                {
                    data.SetRenderer(mainData.m_RendererIndex);
                    Log.Msg($"desktop view: spectator uses URP renderer {mainData.m_RendererIndex}");
                }
            }
            var t = main.transform;
            var fwd = t.forward;
            var level = Quaternion.LookRotation(fwd, Vector3.up); // no roll
            // Exponential smoothing, independent of the frame rate (setting = remaining fraction after 1/60 s).
            var keep = Mathf.Pow(Settings.SpectatorSmoothing, Time.unscaledDeltaTime * 60f);
            if (!_hasPose || (t.position - _pos).sqrMagnitude > 4f) // first frame or a teleport/scene change
            {
                _pos = t.position;
                _rot = level;
                _hasPose = true;
            }
            else
            {
                _pos = Vector3.Lerp(t.position, _pos, keep);
                _rot = Quaternion.Slerp(level, _rot, keep);
            }
            _spectator.transform.SetPositionAndRotation(_pos, _rot);
        }
    }
}
