using System;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PotionVR.XR
{
    /// <summary>
    /// Reads headset and controllers from Unity's XR input layer through the engine's internal calls. The managed
    /// wrappers of UnityEngine.XR.InputDevices go through Il2CppInterop (allocation per read, struct returns that
    /// marshal badly); the internal calls are registered by UnityPlayer.dll whatever the game's code kept, take
    /// plain pointers and allocate nothing.
    /// Unity 6 signature: bool TryGetFeatureValue_float_Injected(ulong id, ref ManagedSpanWrapper usage, out float v),
    /// where ManagedSpanWrapper is { void* begin; int length; } over the UTF-16 usage name.
    /// </summary>
    internal static unsafe class XRDevices
    {
        struct Span
        {
            public char* Begin;
            public int Length;
        }

        public const int NodeCenterEye = 2, NodeHead = 3, NodeLeftHand = 4, NodeRightHand = 5;
        const uint HeadMounted = 1, HeldInHand = 4, Controller = 64, LeftFlag = 256, RightFlag = 512;

        static delegate* unmanaged<int, ulong> _deviceAtNode;
        static delegate* unmanaged<ulong, byte> _isValid;
        static delegate* unmanaged<ulong, uint> _characteristics;
        static delegate* unmanaged<ulong, Span*, Vector3*, byte> _readVector3;
        static delegate* unmanaged<ulong, Span*, Quaternion*, byte> _readQuaternion;
        static delegate* unmanaged<ulong, Span*, Vector2*, byte> _readVector2;
        static delegate* unmanaged<ulong, Span*, float*, byte> _readFloat;
        static delegate* unmanaged<ulong, Span*, byte*, byte> _readBool;
        static delegate* unmanaged<ulong, uint, float, float, byte> _haptic;

        public static bool Ready { get; private set; }

        public static bool Resolve()
        {
            if (Ready)
                return true;
            _deviceAtNode = (delegate* unmanaged<int, ulong>)Icall("UnityEngine.XR.InputTracking::GetDeviceIdAtXRNode");
            _isValid = (delegate* unmanaged<ulong, byte>)Icall("UnityEngine.XR.InputDevices::IsDeviceValid");
            _characteristics = (delegate* unmanaged<ulong, uint>)Icall("UnityEngine.XR.InputDevices::GetDeviceCharacteristics");
            _readVector3 = (delegate* unmanaged<ulong, Span*, Vector3*, byte>)Icall("UnityEngine.XR.InputDevices::TryGetFeatureValue_Vector3f_Injected");
            _readQuaternion = (delegate* unmanaged<ulong, Span*, Quaternion*, byte>)Icall("UnityEngine.XR.InputDevices::TryGetFeatureValue_Quaternionf_Injected");
            _readVector2 = (delegate* unmanaged<ulong, Span*, Vector2*, byte>)Icall("UnityEngine.XR.InputDevices::TryGetFeatureValue_Vector2f_Injected");
            _readFloat = (delegate* unmanaged<ulong, Span*, float*, byte>)Icall("UnityEngine.XR.InputDevices::TryGetFeatureValue_float_Injected");
            _readBool = (delegate* unmanaged<ulong, Span*, byte*, byte>)Icall("UnityEngine.XR.InputDevices::TryGetFeatureValue_bool_Injected");
            _haptic = (delegate* unmanaged<ulong, uint, float, float, byte>)Icall("UnityEngine.XR.InputDevices::SendHapticImpulse");
            Ready = _deviceAtNode != null && _isValid != null && _characteristics != null && _readVector3 != null
                    && _readQuaternion != null && _readVector2 != null && _readFloat != null && _readBool != null;
            if (!Ready)
                Log.Error("XR input: engine calls missing, tracking cannot work in this build");
            return Ready;
        }

        static IntPtr Icall(string name)
        {
            var p = IL2CPP.il2cpp_resolve_icall(name);
            if (p == IntPtr.Zero)
                Log.Warn($"XR input: engine call not found: {name}");
            return p;
        }

        public static ulong Head()
        {
            var id = At(NodeCenterEye);
            if (id == 0) id = At(NodeHead);
            return id != 0 ? id : Scan(HeadMounted, 0);
        }

        public static ulong Hand(bool right)
        {
            var id = At(right ? NodeRightHand : NodeLeftHand);
            return id != 0 ? id : Scan(HeldInHand | Controller | (right ? RightFlag : LeftFlag), right ? LeftFlag : RightFlag);
        }

        static ulong At(int node)
        {
            var id = _deviceAtNode(node);
            return id != 0 && _isValid(id) != 0 ? id : 0;
        }

        /// <summary>Device ids are small integers: when the node lookup does not know a device, enumerate the live ones.</summary>
        static ulong Scan(uint required, uint excluded)
        {
            for (var id = 1UL; id <= 64UL; id++)
            {
                if (_isValid(id) == 0)
                    continue;
                var flags = _characteristics(id);
                if ((flags & required) == required && (flags & excluded) == 0)
                    return id;
            }
            return 0;
        }

        public static bool Read(ulong device, string usage, out Vector3 value)
        {
            value = default;
            if (device == 0) return false;
            fixed (char* c = usage)
            fixed (Vector3* r = &value)
            {
                var s = new Span { Begin = c, Length = usage.Length };
                return _readVector3(device, &s, r) != 0;
            }
        }

        public static bool Read(ulong device, string usage, out Quaternion value)
        {
            value = Quaternion.identity;
            if (device == 0) return false;
            fixed (char* c = usage)
            fixed (Quaternion* r = &value)
            {
                var s = new Span { Begin = c, Length = usage.Length };
                return _readQuaternion(device, &s, r) != 0;
            }
        }

        public static bool Read(ulong device, string usage, out Vector2 value)
        {
            value = default;
            if (device == 0) return false;
            fixed (char* c = usage)
            fixed (Vector2* r = &value)
            {
                var s = new Span { Begin = c, Length = usage.Length };
                return _readVector2(device, &s, r) != 0;
            }
        }

        public static bool Read(ulong device, string usage, out float value)
        {
            value = 0f;
            if (device == 0) return false;
            fixed (char* c = usage)
            fixed (float* r = &value)
            {
                var s = new Span { Begin = c, Length = usage.Length };
                return _readFloat(device, &s, r) != 0;
            }
        }

        public static bool ReadButton(ulong device, string usage)
        {
            if (device == 0) return false;
            byte raw = 0;
            fixed (char* c = usage)
            {
                var s = new Span { Begin = c, Length = usage.Length };
                return _readBool(device, &s, &raw) != 0 && raw != 0;
            }
        }

        public static void Haptic(ulong device, float amplitude, float seconds)
        {
            if (device != 0 && _haptic != null)
                _haptic(device, 0, Mathf.Clamp01(amplitude), seconds);
        }
    }
}
