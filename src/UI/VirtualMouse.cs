using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PotionVR.UI
{
    /// <summary>
    /// A mouse that exists only in software, for the laser pointer: the game's UI input module reads it through its
    /// own &lt;Mouse&gt;/position and &lt;Mouse&gt;/leftButton bindings. Raw state events, as for the virtual gamepad.
    /// </summary>
    internal static unsafe class VirtualMouse
    {
        const int HeaderSize = 24;
        const int StateSize = 30; // MouseState: position(8) delta(8) scroll(8) buttons(2) displayIndex(2) clickCount(2)
        const int EventSize = HeaderSize + StateSize;
        static readonly int StateEventType = FourCC('S', 'T', 'A', 'T');
        static readonly int MouseFormat = FourCC('M', 'O', 'U', 'S');

        static InputDevice _device;
        static IntPtr _buffer;
        static Vector2 _lastPos = new(float.NaN, 0f);
        static bool _lastDown;

        public static bool Exists => _device != null && _device.added;

        public static void Create()
        {
            if (Exists)
                return;
            _device = InputSystem.AddDevice("Mouse", "PotionVR Pointer", null);
            _buffer = Marshal.AllocHGlobal(EventSize + 2);
            Log.Msg($"virtual mouse added (device id {_device.deviceId})");
        }

        /// <summary>Send position and left button; nothing is sent if neither changed.</summary>
        public static void Send(Vector2 position, bool leftDown)
        {
            if (!Exists || (position == _lastPos && leftDown == _lastDown))
                return;
            _lastPos = position;
            _lastDown = leftDown;
            var p = (byte*)_buffer;
            new Span<byte>(p, EventSize).Clear();
            *(int*)(p + 0) = StateEventType;
            *(ushort*)(p + 4) = EventSize;
            *(ushort*)(p + 6) = (ushort)_device.deviceId;
            *(double*)(p + 8) = Time.realtimeSinceStartupAsDouble;
            *(int*)(p + 20) = MouseFormat;
            var s = p + HeaderSize;
            *(float*)(s + 0) = position.x;
            *(float*)(s + 4) = position.y;
            *(ushort*)(s + 24) = (ushort)(leftDown ? 1 : 0);
            InputSystem.QueueEvent(InputEventPtr.From((InputEvent*)_buffer));
        }

        static int FourCC(char a, char b, char c, char d) => (a << 24) | (b << 16) | (c << 8) | d;
    }
}
