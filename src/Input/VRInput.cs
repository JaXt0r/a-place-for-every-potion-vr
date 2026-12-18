using PotionVR.XR;
using UnityEngine;

namespace PotionVR.Input
{
    /// <summary>One controller's state for this frame, in tracking space.</summary>
    internal struct HandState
    {
        public bool Tracked;
        public Vector3 Position;      // grip pose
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

        public static void Update()
        {
            PrevLeft = Left;
            PrevRight = Right;

            if (Simulated)
            {
                HeadTracked = true;
                HeadPosition = SimHeadPosition;
                HeadRotation = SimHeadRotation;
                Left = SimLeft;
                Right = SimRight;
                return;
            }

            if (!XRDevices.Ready)
                return;

            var head = XRDevices.Head();
            HeadTracked = XRDevices.Read(head, "CenterEyePosition", out HeadPosition)
                          || XRDevices.Read(head, "DevicePosition", out HeadPosition);
            if (!XRDevices.Read(head, "CenterEyeRotation", out HeadRotation))
                XRDevices.Read(head, "DeviceRotation", out HeadRotation);

            Left = ReadHand(XRDevices.Hand(false));
            Right = ReadHand(XRDevices.Hand(true));
        }

        static HandState ReadHand(ulong id)
        {
            var h = HandState.Idle;
            if (id == 0)
                return h;
            h.Tracked = XRDevices.Read(id, "DevicePosition", out h.Position);
            XRDevices.Read(id, "DeviceRotation", out h.Rotation);
            if (!XRDevices.Read(id, "PointerPosition", out h.AimPosition))
                h.AimPosition = h.Position;
            if (!XRDevices.Read(id, "PointerRotation", out h.AimRotation))
                h.AimRotation = h.Rotation;
            XRDevices.Read(id, "Trigger", out h.Trigger);
            if (h.Trigger == 0f && XRDevices.ReadButton(id, "TriggerButton"))
                h.Trigger = 1f;
            XRDevices.Read(id, "Grip", out h.Grip);
            XRDevices.Read(id, "Primary2DAxis", out h.Stick);
            h.Primary = XRDevices.ReadButton(id, "PrimaryButton");
            h.Secondary = XRDevices.ReadButton(id, "SecondaryButton");
            h.StickClick = XRDevices.ReadButton(id, "Primary2DAxisClick");
            h.Menu = XRDevices.ReadButton(id, "MenuButton");
            return h;
        }

        public static void Haptic(bool right, float amplitude, float seconds)
        {
            if (!Simulated && XRDevices.Ready)
                XRDevices.Haptic(XRDevices.Hand(right), amplitude, seconds);
        }
    }
}
