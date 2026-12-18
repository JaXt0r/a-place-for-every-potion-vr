using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PotionVR.Input
{
    /// <summary>
    /// A gamepad that exists only in software: the mod writes VR controller input into it and the game reads it
    /// through its own gamepad bindings. State is sent as raw Input System state events, because the generic
    /// QueueStateEvent&lt;GamepadState&gt; does not survive IL2CPP interop.
    /// </summary>
    internal static unsafe class VirtualGamepad
    {
        // NativeInputEvent: type(4) size(2) deviceId(2) time(8 @8) eventId(4 @16) = 20; StateEvent adds format(4 @20) + state.
        const int HeaderSize = 24;
        const int StateSize = 28; // GamepadState: buttons(4) leftStick(8) rightStick(8) leftTrigger(4) rightTrigger(4)
        const int EventSize = HeaderSize + StateSize;
        static readonly int StateEventType = FourCC('S', 'T', 'A', 'T');
        static readonly int GamepadFormat = FourCC('G', 'P', 'A', 'D');

        static InputDevice _device;
        static IntPtr _buffer;

        public static bool Exists => _device != null && _device.added;

        public static void Create()
        {
            if (Exists)
                return;
            _device = InputSystem.AddDevice("Gamepad", "PotionVR Controllers", null);
            _buffer = Marshal.AllocHGlobal(EventSize);
            Log.Msg($"virtual gamepad added (device id {_device.deviceId})");
        }

        public static void Remove()
        {
            if (_device != null && _device.added)
                InputSystem.RemoveDevice(_device);
            _device = null;
        }

        public static void Send(in PadOut pad)
        {
            if (!Exists)
                return;
            var p = (byte*)_buffer;
            new Span<byte>(p, EventSize).Clear();
            *(int*)(p + 0) = StateEventType;
            *(ushort*)(p + 4) = EventSize;
            *(ushort*)(p + 6) = (ushort)_device.deviceId;
            *(double*)(p + 8) = Time.realtimeSinceStartupAsDouble;
            *(int*)(p + 20) = GamepadFormat;
            var s = p + HeaderSize;
            *(uint*)(s + 0) = (uint)pad.Buttons;
            *(float*)(s + 4) = pad.LeftX;
            *(float*)(s + 8) = pad.LeftY;
            *(float*)(s + 12) = pad.RightX;
            *(float*)(s + 16) = pad.RightY;
            *(float*)(s + 20) = pad.LeftTrigger;
            *(float*)(s + 24) = pad.RightTrigger;
            InputSystem.QueueEvent(InputEventPtr.From((InputEvent*)_buffer));
        }

        static int FourCC(char a, char b, char c, char d) => (a << 24) | (b << 16) | (c << 8) | d;
    }
}
