using PotionVR.XR;
using UnityEngine;

namespace PotionVR.Input
{
    /// <summary>One controller's state for this frame, in tracking space.</summary>
    internal struct HandState
    {
        public bool Tracked;
        public Vector3 Position;      // grip pose
        /// <summary>
        /// Hand frame: up runs along the fist (where a bottle held in it points), forward towards the knuckles. Real
        /// devices report the OpenXR grip pose, whose forward is the fist axis; it is turned by GripPitch (90) into
        /// this frame. Simulated hands set it directly.
        /// </summary>
        public Quaternion Rotation;
        public Vector3 AimPosition;   // aim (pointer) pose
        public Quaternion AimRotation;
        public float Trigger, Grip;
        public Vector2 Stick;
        public bool Primary, Secondary, StickClick, Menu;

        public static HandState Idle => new() { Rotation = Quaternion.identity, AimRotation = Quaternion.identity };
    }

    /// <summary>
    /// The headset and controllers, read once per frame. Everything else in the mod reads from here, so the test
    /// harness can drive the whole mod by writing <see cref="Simulated"/> state instead of real devices.
    /// </summary>
    internal static class VRInput
    {
        public static bool HeadTracked;
        public static Vector3 HeadPosition;
        public static Quaternion HeadRotation = Quaternion.identity;
        public static HandState Left = HandState.Idle, Right = HandState.Idle;
        public static HandState PrevLeft = HandState.Idle, PrevRight = HandState.Idle;

        /// <summary>When set, devices are not read: the test harness owns the state.</summary>
        public static bool Simulated;
        public static Vector3 SimHeadPosition = new(0f, 1.6f, 0f);
        public static Quaternion SimHeadRotation = Quaternion.identity;
        public static HandState SimLeft = HandState.Idle, SimRight = HandState.Idle;
        /// <summary>
        /// Simulated sensor noise like real controllers: grip and trigger rest a little above zero and flicker, sticks
        /// drift, poses tremble. 0 = exact values (default), 1 = typical Quest Touch noise.
        /// </summary>
        public static float SimNoise;
        /// <summary>
        /// Simulated controller geometry: when not zero, the grip pose is derived from the aim pose the way a real Touch
        /// controller reports them (the grip pitched by this many degrees against the aim ray, and a few centimetres
        /// behind/below it), instead of both being the same pose. Test scripts set "hand" as the aim pose.
        /// </summary>
        public static float SimGripPitch;
        static readonly System.Random _rng = new(1234);

        public static void Update()
        {
            PrevLeft = Left;
            PrevRight = Right;

            if (Simulated)
            {
                HeadTracked = true;
                HeadPosition = SimHeadPosition;
                HeadRotation = SimHeadRotation;
                Left = Noisy(SimLeft);
                Right = Noisy(SimRight);
                return;
            }

            if (!XRDevices.Ready)
                return;

            var head = XRDevices.Head();
            HeadTracked = XRDevices.Read(head, "CenterEyePosition", out HeadPosition)
                          || XRDevices.Read(head, "DevicePosition", out HeadPosition);
            if (!XRDevices.Read(head, "CenterEyeRotation", out HeadRotation))
                XRDevices.Read(head, "DeviceRotation", out HeadRotation);

            Left = ReadHand(XRDevices.Hand(false), false);
            Right = ReadHand(XRDevices.Hand(true), true);
        }

        static readonly bool[] _poseLogged = new bool[2];

        /// <summary>Once per controller: which poses the runtime gives and how the aim ray sits against the grip.</summary>
        static void LogPoses(bool right, in HandState h, bool aimRead)
        {
            var i = right ? 1 : 0;
            if (_poseLogged[i] || !h.Tracked)
                return;
            _poseLogged[i] = true;
            var aimFwd = h.AimRotation * Vector3.forward;
            var fist = h.Rotation * Vector3.up;
            Log.Msg($"input: {(right ? "right" : "left")} controller: aim pose {(aimRead ? "from the runtime" : "MISSING, using the grip pose")}, " +
                    $"aim ray {Vector3.Angle(fist, aimFwd):F0} deg from the fist axis (GripPitch {Settings.GripPitch:F0}); aim pitch {-Mathf.Asin(Mathf.Clamp(aimFwd.y, -1f, 1f)) * Mathf.Rad2Deg:F0}, fist {Vector3.Angle(fist, Vector3.up):F0} deg from upright");
        }

        static float Rnd(float amplitude) => (float)(_rng.NextDouble() * 2.0 - 1.0) * amplitude;

        static HandState Noisy(HandState h)
        {
            if (SimGripPitch != 0f)
            {
                h.Rotation = h.AimRotation * Quaternion.Euler(SimGripPitch, 0f, 0f);
                h.Position = h.AimPosition + h.AimRotation * new Vector3(0f, -0.03f, -0.05f);
            }
            var n = SimNoise;
            if (n <= 0f)
                return h;
            // resting fingers: squeeze and trigger read a few percent, flickering every frame
            h.Grip = Mathf.Clamp01(h.Grip + n * (0.04f + Rnd(0.03f)));
            h.Trigger = Mathf.Clamp01(h.Trigger + n * (0.015f + Rnd(0.015f)));
            h.Stick += new Vector2(Rnd(0.04f), Rnd(0.04f)) * n;
            var tremble = Quaternion.Euler(Rnd(0.4f) * n, Rnd(0.4f) * n, Rnd(0.4f) * n);
            h.Rotation = h.Rotation * tremble;
            h.AimRotation = h.AimRotation * tremble;
            var shift = new Vector3(Rnd(0.001f), Rnd(0.001f), Rnd(0.001f)) * n;
            h.Position += shift;
            h.AimPosition += shift;
            return h;
        }

        static HandState ReadHand(ulong id, bool right)
        {
            var h = HandState.Idle;
            if (id == 0)
                return h;
            h.Tracked = XRDevices.Read(id, "DevicePosition", out h.Position);
            XRDevices.Read(id, "DeviceRotation", out Quaternion grip);
            h.Rotation = grip * Quaternion.Euler(Settings.GripPitch, 0f, 0f);
            if (!XRDevices.Read(id, "PointerPosition", out h.AimPosition))
                h.AimPosition = h.Position;
            var aimRead = XRDevices.Read(id, "PointerRotation", out h.AimRotation);
            if (!aimRead)
                h.AimRotation = grip;
            XRDevices.Read(id, "Trigger", out h.Trigger);
            if (h.Trigger == 0f && XRDevices.ReadButton(id, "TriggerButton"))
                h.Trigger = 1f;
            XRDevices.Read(id, "Grip", out h.Grip);
            XRDevices.Read(id, "Primary2DAxis", out h.Stick);
            h.Primary = XRDevices.ReadButton(id, "PrimaryButton");
            h.Secondary = XRDevices.ReadButton(id, "SecondaryButton");
            h.StickClick = XRDevices.ReadButton(id, "Primary2DAxisClick");
            h.Menu = XRDevices.ReadButton(id, "MenuButton");
            LogPoses(right, h, aimRead);
            return h;
        }

        public static void Haptic(bool right, float amplitude, float seconds)
        {
            amplitude *= Settings.HapticStrength;
            if (amplitude <= 0f)
                return;
            if (Settings.DebugInput)
                Log.Msg($"input: haptic {(right ? "right" : "left")} {amplitude:F2} for {seconds * 1000f:F0} ms");
            if (!Simulated && XRDevices.Ready)
                XRDevices.Haptic(XRDevices.Hand(right), amplitude, seconds);
        }
    }
}
