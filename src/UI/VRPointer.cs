using PotionVR.Input;
using UnityEngine;

namespace PotionVR.UI
{
    /// <summary>
    /// Laser pointer for menus. A hidden, non-rendering camera sits on the main controller's aim pose and is the event
    /// camera of every menu panel (<see cref="VRMenus"/>); a virtual mouse parked in the middle of that camera's
    /// screen makes the game's own UI input module raycast straight along the controller. Hover, click (trigger),
    /// scroll views and sliders then behave exactly as with a desktop mouse. A line and a dot show where it points.
    /// </summary>
    internal static class VRPointer
    {
        const float MaxLength = 4f;
        const int UiLayer = 5; // drawn by the UI camera, over the scene
        static readonly Color LaserColor = new(1f, 0.85f, 0.45f, 0.9f);

        static Camera _eventCamera;
        static LineRenderer _line;
        static Transform _dot;
        static bool _down, _visible;
        static Quaternion _lastSentRotation = Quaternion.identity;
        static bool _nudge;

        /// <summary>Event camera of the menu panels (created on first use).</summary>
        public static Camera EventCamera
        {
            get
            {
                if (_eventCamera == null)
                    Create();
                return _eventCamera;
            }
        }

        static HandState Hand => Settings.Mapper.LeftHanded ? VRInput.Left : VRInput.Right;

        /// <summary>Whether the pointer is in use (a menu is open and the pointing hand is tracked).</summary>
        public static bool Active => VRMenus.IsOpen && VRMenus.UiCamera != null && Hand.Tracked;

        static void Create()
        {
            var go = new GameObject("PotionVR Pointer");
            Object.DontDestroyOnLoad(go);
            _eventCamera = go.AddComponent<Camera>();
            _eventCamera.enabled = false; // never renders: only turns the mouse position into a ray
            _eventCamera.stereoTargetEye = StereoTargetEyeMask.None;
            _eventCamera.cullingMask = 0;
            _eventCamera.fieldOfView = 20f;
            _eventCamera.nearClipPlane = 0.01f;
            _eventCamera.farClipPlane = 100f;

            var material = new Material(Shader.Find("UI/Default")) { renderQueue = 4000 };

            var lineGo = new GameObject("PotionVR Laser") { layer = UiLayer };
            Object.DontDestroyOnLoad(lineGo);
            _line = lineGo.AddComponent<LineRenderer>();
            _line.sharedMaterial = material;
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.startWidth = 0.004f;
            _line.endWidth = 0.002f;
            _line.startColor = LaserColor;
            _line.endColor = new Color(LaserColor.r, LaserColor.g, LaserColor.b, 0.3f);
            _line.sortingOrder = short.MaxValue;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;

            var dot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            dot.name = "PotionVR Laser Dot";
            dot.layer = UiLayer;
            Object.Destroy(dot.GetComponent<Collider>());
            Object.DontDestroyOnLoad(dot);
            var dotRenderer = dot.GetComponent<MeshRenderer>();
            dotRenderer.sharedMaterial = new Material(material) { color = Color.white };
            dotRenderer.sortingOrder = short.MaxValue;
            dotRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _dot = dot.transform;
            _dot.localScale = Vector3.one * 0.012f;

            Show(false);
            Log.Msg($"laser pointer created (shader {(material.shader != null ? material.shader.name : "none")})");
        }

        static void Show(bool on)
        {
            if (_visible == on && _line != null)
                return;
            _visible = on;
            if (_line != null) _line.enabled = on;
            if (_dot != null) _dot.gameObject.SetActive(on);
        }

        /// <summary>Per frame (Update): aim the event camera and feed the virtual mouse.</summary>
        public static void Tick()
        {
            if (!Active)
            {
                if (_eventCamera != null)
                    Show(false);
                if (_down)
                {
                    _down = false;
                    VirtualMouse.Send(new Vector2(-1f, -1f), false);
                }
                return;
            }
            if (!VirtualMouse.Exists)
                VirtualMouse.Create();
            var cam = EventCamera;
            var ui = VRMenus.UiCamera;
            var hand = Hand;
            var rotation = ui.ToWorld(hand.AimRotation);
            cam.transform.SetPositionAndRotation(ui.ToWorld(hand.AimPosition), rotation);

            var wasDown = _down;
            _down = _down ? hand.Trigger > 0.35f : hand.Trigger > 0.6f;
            if (_down && !wasDown)
                VRInput.Haptic(!Settings.Mapper.LeftHanded, 0.3f, 0.03f); // click
            if (_down != wasDown && Settings.DebugInput)
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                var sel = es != null && es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "-";
                Log.Msg($"input: pointer {(_down ? "press" : "release")} (trigger {hand.Trigger:F2}, selected {sel}, scheme {Diagnostics.ControlScheme()})");
            }

            // The game switches between gamepad and mouse controls on the last device used; moving the mouse a
            // fraction of a pixel whenever the controller turns counts as using it, so pointing takes over from
            // the sticks (and the A button hands control back).
            if (Quaternion.Angle(rotation, _lastSentRotation) > 0.5f)
            {
                _lastSentRotation = rotation;
                _nudge = !_nudge;
            }
            var center = new Vector2(cam.pixelWidth * 0.5f + (_nudge ? 0.25f : 0f), cam.pixelHeight * 0.5f);
            VirtualMouse.Send(center, _down);
            Draw();
        }

        /// <summary>Place the laser along the current aim (also right before rendering, with the freshest pose).</summary>
        public static void Draw()
        {
            if (!Active || _line == null)
                return;
            var ui = VRMenus.UiCamera;
            var hand = Hand;
            var origin = ui.ToWorld(hand.AimPosition);
            var dir = ui.ToWorld(hand.AimRotation) * Vector3.forward;

            var length = MaxLength;
            Canvas hitCanvas = null;
            foreach (var canvas in VRMenus.Panels)
            {
                var t = canvas.transform;
                var normal = t.forward;
                var denom = Vector3.Dot(dir, normal);
                if (Mathf.Abs(denom) < 1e-4f)
                    continue;
                var d = Vector3.Dot(t.position - origin, normal) / denom;
                if (d <= 0f || d >= length)
                    continue;
                var local = t.InverseTransformPoint(origin + dir * d);
                if (!canvas.GetComponent<RectTransform>().rect.Contains(new Vector2(local.x, local.y)))
                    continue;
                length = d;
                hitCanvas = canvas;
            }

            var end = origin + dir * length;
            _line.SetPosition(0, origin);
            _line.SetPosition(1, end);
            if (hitCanvas != null)
            {
                var normal = hitCanvas.transform.forward;
                _dot.SetPositionAndRotation(end - normal * 0.003f, hitCanvas.transform.rotation);
                _dot.localScale = Vector3.one * (_down ? 0.009f : 0.012f);
            }
            _dot.gameObject.SetActive(hitCanvas != null);
            _line.enabled = true;
            _visible = true;
        }
    }
}
