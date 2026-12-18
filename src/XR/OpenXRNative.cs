using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PotionVR.XR
{
    /// <summary>
    /// The native interface of Unity's OpenXR plugin (UnityOpenXR.dll, package com.unity.xr.openxr 1.18).
    /// In a normal Unity project the package's managed code drives these functions; the game was built without
    /// that package, so the mod drives them itself. Names and signatures mirror the package's DllImports.
    /// </summary>
    internal static class OpenXRNative
    {
        const string Lib = "UnityOpenXR";

        public enum NativeEvent
        {
            XrSetupConfigValues, XrSystemIdChanged, XrInstanceChanged, XrSessionChanged, XrBeginSession,
            XrSessionStateChanged, XrChangedSpaceApp,
            XrEndSession, XrDestroySession, XrDestroyInstance,
            XrIdle, XrReady, XrSynchronized, XrVisible, XrFocused, XrStopping, XrExiting, XrLossPending,
            XrInstanceLossPending, XrRestartRequested, XrRequestRestartLoop, XrRequestGetSystemLoop,
        }

        public enum ActionType : uint { Binary, Axis1D, Axis2D, Pose, Vibrate }

        public enum RenderMode { MultiPass, SinglePassInstanced }

        public enum DepthSubmissionMode { None, Depth16Bit, Depth24Bit }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReceiveNativeEventDelegate(NativeEvent e, ulong payload);

        [StructLayout(LayoutKind.Explicit)]
        public struct SerializedGuid
        {
            [FieldOffset(0)] public Guid guid;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct SerializedBinding
        {
            public ulong actionId;
            public string path;
        }

        static string _pluginDir;

        /// <summary>Make [DllImport("UnityOpenXR")] resolve to the copy Unity itself loaded from the game's Plugins folder.</summary>
        public static void Init(string pluginDir)
        {
            _pluginDir = pluginDir;
            NativeLibrary.SetDllImportResolver(typeof(OpenXRNative).Assembly, Resolve);
        }

        static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
        {
            if (name != Lib || _pluginDir == null)
                return IntPtr.Zero;
            var full = Path.Combine(_pluginDir, Lib + ".dll");
            return NativeLibrary.TryLoad(full, out var handle) ? handle : IntPtr.Zero;
        }

        // ---- loader / session (OpenXRLoaderBase) ----

        [DllImport(Lib, EntryPoint = "main_LoadOpenXRLibrary")]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool LoadOpenXRLibrary(byte[] loaderPath);

        [DllImport(Lib, EntryPoint = "main_UnloadOpenXRLibrary")]
        public static extern void UnloadOpenXRLibrary();

        /// <summary>OpenXRFeature.HookGetInstanceProcAddr: the default xrGetInstanceProcAddr...</summary>
        [DllImport(Lib, EntryPoint = "NativeConfig_GetProcAddressPtr")]
        public static extern IntPtr GetProcAddressPtr([MarshalAs(UnmanagedType.I1)] bool loaderDefault);

        /// <summary>...handed back (no features hook it). Mandatory: this loads the plugin's stage 1.</summary>
        [DllImport(Lib, EntryPoint = "NativeConfig_SetProcAddressPtrAndLoadStage1")]
        public static extern void SetProcAddressPtrAndLoadStage1(IntPtr func);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetCallbacks")]
        public static extern void SetCallbacks(ReceiveNativeEventDelegate callback);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetApplicationInfo", CharSet = CharSet.Ansi)]
        public static extern void SetApplicationInfo(string applicationName, string applicationVersion, uint applicationVersionHash, string engineVersion);

        [DllImport(Lib, EntryPoint = "session_RequestExitSession")]
        public static extern void RequestExitSession();

        [DllImport(Lib, EntryPoint = "session_InitializeSession")]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool InitializeSession();

        [DllImport(Lib, EntryPoint = "session_CreateSessionIfNeeded")]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool CreateSessionIfNeeded();

        [DllImport(Lib, EntryPoint = "session_BeginSession")]
        public static extern void BeginSession();

        [DllImport(Lib, EntryPoint = "session_EndSession")]
        public static extern void EndSession();

        [DllImport(Lib, EntryPoint = "session_DestroySession")]
        public static extern void DestroySession();

        [DllImport(Lib, EntryPoint = "messagepump_PumpMessageLoop")]
        public static extern void PumpMessageLoop();

        [DllImport(Lib, EntryPoint = "session_SetSuccessfullyInitialized")]
        public static extern void SetSuccessfullyInitialized([MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetXrTeardownInProgress")]
        public static extern void SetXrTeardownInProgress([MarshalAs(UnmanagedType.I1)] bool inProgress);

        [DllImport(Lib, EntryPoint = "unity_ext_RequestEnableExtensionString", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool RequestEnableExtensionString(string extensionString);

        // ---- render settings (OpenXRRenderSettings) ----

        [DllImport(Lib, EntryPoint = "NativeConfig_SetRenderMode")]
        public static extern void SetRenderMode(RenderMode renderMode);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetDepthSubmissionMode")]
        public static extern void SetDepthSubmissionMode(DepthSubmissionMode mode);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetSymmetricProjection")]
        public static extern void SetSymmetricProjection([MarshalAs(UnmanagedType.I1)] bool enabled);

        [DllImport(Lib, EntryPoint = "NativeConfig_SetUseOpenXRPredictedTime")]
        public static extern void SetUseOpenXRPredictedTime([MarshalAs(UnmanagedType.I1)] bool enabled);

        // ---- space (OpenXRSpaceSettings) ----

        [DllImport(Lib, EntryPoint = "NativeConfig_SetAllowRecentering")]
        public static extern void SetAllowRecentering([MarshalAs(UnmanagedType.U1)] bool active, float height);

        // ---- input (OpenXRInput) ----

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_RegisterDeviceDefinition", CharSet = CharSet.Ansi)]
        public static extern ulong RegisterDeviceDefinition(string userPath, string interactionProfile, [MarshalAs(UnmanagedType.I1)] bool isAdditive, uint characteristics, string name, string manufacturer, string serialNumber);

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_CreateActionSet", CharSet = CharSet.Ansi)]
        public static extern ulong CreateActionSet(string name, string localizedName, SerializedGuid guid);

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_CreateAction", CharSet = CharSet.Ansi)]
        public static extern ulong CreateAction(ulong actionSetId, string name, string localizedName, uint actionType, SerializedGuid guid, string[] userPaths, uint userPathCount, [MarshalAs(UnmanagedType.I1)] bool isAdditive, string[] usages, uint usageCount);

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_SuggestBindings", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool SuggestBindings(string interactionProfile, SerializedBinding[] serializedBindings, uint serializedBindingCount);

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_AttachActionSets", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool AttachActionSets();

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_SendHapticImpulseNoISX", CallingConvention = CallingConvention.Cdecl)]
        public static extern void SendHapticImpulse(uint deviceId, float amplitude, float frequency, float duration);

        [DllImport(Lib, EntryPoint = "OpenXRInputProvider_GetDeviceId", CharSet = CharSet.Ansi)]
        public static extern uint GetDeviceId(uint characteristics, string name);

        // ---- diagnostics ----

        [DllImport(Lib, EntryPoint = "NativeConfig_GetRuntimeName")]
        [return: MarshalAs(UnmanagedType.U1)]
        static extern bool GetRuntimeNamePtr(out IntPtr name);

        public static string RuntimeName()
        {
            try { return GetRuntimeNamePtr(out var p) ? Marshal.PtrToStringAnsi(p) : null; }
            catch (Exception) { return null; }
        }

        [DllImport(Lib, EntryPoint = "session_GetLastError", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        static extern bool GetLastErrorPtr(out IntPtr error);

        public static string LastError()
        {
            try { return GetLastErrorPtr(out var p) ? Marshal.PtrToStringAnsi(p) : null; }
            catch (Exception) { return null; }
        }

        /// <summary>The loader path is passed as wchar_t (UTF-16 on Windows, which is what the game is, even under Proton).</summary>
        public static byte[] ToWChar(string s) => System.Text.Encoding.Unicode.GetBytes(s + '\0');
    }
}
