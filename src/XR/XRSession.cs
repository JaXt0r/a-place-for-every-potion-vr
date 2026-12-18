using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SubsystemsImplementation;
using UnityEngine.XR;

namespace PotionVR.XR
{
    /// <summary>
    /// Replaces the OpenXR package's OpenXRLoader (not in this build). The call order is Unity's own
    /// (OpenXRLoader.InitializeInternal / StartInternal); features, analytics and editor plumbing are left out.
    /// Native events only set flags; <see cref="Pump"/> acts on them on the main thread, once per frame before rendering.
    /// </summary>
    internal static class XRSession
    {
        public enum State { Idle, WaitingForReady, Running, Stopped, Failed }

        public static State Current { get; private set; } = State.Idle;
        public static string FailureReason { get; private set; } = "";
        public static XRDisplaySubsystem Display { get; private set; }
        public static XRInputSubsystem Input { get; private set; }
        public static OpenXRNative.NativeEvent LastEvent { get; private set; } = OpenXRNative.NativeEvent.XrIdle;
        public static bool Focused => LastEvent == OpenXRNative.NativeEvent.XrFocused;
        /// <summary>The runtime moved the tracking space (recenter from the system menu): the rig should recenter.</summary>
        public static bool SpaceChanged;

        static OpenXRNative.ReceiveNativeEventDelegate _callback; // rooted: native code keeps the pointer
        static bool _readyPending, _stoppingPending, _exitPending, _sessionBegun, _actionsAttached;

        public static string PluginDir => Path.Combine(Application.dataPath, "Plugins", "x86_64");

        public static bool FilesPresent(out string missing)
        {
            foreach (var file in new[] { "UnityOpenXR.dll", "openxr_loader.dll" })
                if (!File.Exists(Path.Combine(PluginDir, file)))
                {
                    missing = "Plugins/x86_64/" + file;
                    return false;
                }
            if (!File.Exists(Path.Combine(Application.dataPath, "UnitySubsystems", "UnityOpenXR", "UnitySubsystemsManifest.json")))
            {
                missing = "UnitySubsystems/UnityOpenXR/UnitySubsystemsManifest.json";
                return false;
            }
            missing = null;
            return true;
        }

        /// <param name="loaderPath">openxr_loader.dll to use: the real Khronos loader, or the Unity mock runtime for tests.</param>
        public static bool Initialize(string loaderPath)
        {
            Log.Msg($"OpenXR: initializing with loader {loaderPath}");
            try
            {
                Step("init");
                OpenXRNative.Init(PluginDir);
                Step("SetSuccessfullyInitialized");
                OpenXRNative.SetSuccessfullyInitialized(false);
                OpenXRNative.SetXrTeardownInProgress(false);

                Step("LoadOpenXRLibrary");
                if (!OpenXRNative.LoadOpenXRLibrary(OpenXRNative.ToWChar(loaderPath)))
                    return Fail("the OpenXR loader library could not be loaded");

                Step("GetProcAddressPtr");
                var procAddr = OpenXRNative.GetProcAddressPtr(true);
                if (procAddr == IntPtr.Zero)
                    return Fail("the plugin returned no xrGetInstanceProcAddr");
                Step("LoadStage1");
                OpenXRNative.SetProcAddressPtrAndLoadStage1(procAddr);

                Step("InitializeSession");
                if (!OpenXRNative.InitializeSession())
                    return Fail("session_InitializeSession failed: is the VR runtime (WiVRn/SteamVR) running? " + OpenXRNative.LastError());

                Step("SetCallbacks");
                _callback = OnNativeEvent;
                OpenXRNative.SetCallbacks(_callback);

                // OpenXRSettings.ApplyRenderSettings. Multi-pass: the game was built without stereo-instanced
                // shader variants, so single-pass would render one eye only (or garbage).
                Step("render settings");
                OpenXRNative.SetSymmetricProjection(false);
                OpenXRNative.SetRenderMode(OpenXRNative.RenderMode.MultiPass);
                OpenXRNative.SetDepthSubmissionMode(OpenXRNative.DepthSubmissionMode.None);

                OpenXRNative.SetApplicationInfo(Application.productName, Application.version, VersionHash(Application.version), Application.unityVersion);

                Step("create display");
                Display = Create<XRDisplaySubsystem>("OpenXR Display");
                if (Display == null)
                    return Fail("the OpenXR display subsystem could not be created");
                Step("create input");
                Input = Create<XRInputSubsystem>("OpenXR Input");
                if (Input == null)
                    return Fail("the OpenXR input subsystem could not be created");

                Step("CreateSessionIfNeeded");
                if (!OpenXRNative.CreateSessionIfNeeded())
                    return Fail("no OpenXR session: headset not connected or runtime not ready. " + OpenXRNative.LastError());

                Current = State.WaitingForReady;
                Log.Msg($"OpenXR: initialized (runtime: {OpenXRNative.RuntimeName() ?? "?"}), waiting for the session to become ready");
                return true;
            }
            catch (DllNotFoundException e) { return Fail($"UnityOpenXR.dll could not be loaded ({e.Message})"); }
            catch (EntryPointNotFoundException e) { return Fail($"UnityOpenXR.dll has an unexpected version ({e.Message})"); }
            catch (Exception e) { return Fail($"{e.GetType().Name}: {e.Message}\n{e.StackTrace}"); }
        }

        /// <summary>Once per frame, before rendering.</summary>
        public static void Pump()
        {
            if (Current is State.Idle or State.Failed)
                return;

            OpenXRNative.PumpMessageLoop();

            if (_readyPending)
            {
                _readyPending = false;
                Start();
            }

            if (_stoppingPending)
            {
                _stoppingPending = false;
                StopSubsystems();
                if (_sessionBegun)
                {
                    OpenXRNative.EndSession();
                    _sessionBegun = false;
                }
                // A stopped session may come back: the runtime sends XrReady again.
                if (Current == State.Running)
                    Current = State.WaitingForReady;
            }

            if (_exitPending)
            {
                _exitPending = false;
                Log.Msg("OpenXR: the runtime ended the session");
                StopSubsystems();
                Current = State.Stopped;
            }
        }

        static void Start()
        {
            if (!OpenXRNative.CreateSessionIfNeeded())
            {
                Fail("session_CreateSessionIfNeeded failed on XrReady");
                return;
            }

            // Display before input: input needs the session the display creates.
            if (!Display.running)
                Display.Start();
            if (!Display.running)
            {
                Fail("the display subsystem did not start");
                return;
            }

            OpenXRNative.BeginSession();
            _sessionBegun = true;

            if (!_actionsAttached)
                _actionsAttached = XRActions.Attach();

            if (!Input.running)
                Input.Start();

            Current = State.Running;
            Log.Msg($"OpenXR: running (display={Display.running}, input={Input.running})");
        }

        public static void Shutdown()
        {
            if (Current is State.Idle)
                return;
            try
            {
                OpenXRNative.SetXrTeardownInProgress(true);
                OpenXRNative.RequestExitSession();
                OpenXRNative.PumpMessageLoop();
                StopSubsystems();
                if (_sessionBegun)
                    OpenXRNative.EndSession();
                _sessionBegun = false;
                OpenXRNative.DestroySession();
                OpenXRNative.PumpMessageLoop();
                OpenXRNative.UnloadOpenXRLibrary();
            }
            catch (Exception e) { Log.Warn($"OpenXR shutdown: {e.Message}"); }
            Current = State.Stopped;
        }

        static void StopSubsystems()
        {
            try
            {
                if (Input != null && Input.running) Input.Stop();
                if (Display != null && Display.running) Display.Stop();
            }
            catch (Exception e) { Log.Warn($"OpenXR: stopping subsystems: {e.Message}"); }
        }

        static void OnNativeEvent(OpenXRNative.NativeEvent e, ulong payload)
        {
            switch (e)
            {
                case OpenXRNative.NativeEvent.XrIdle:
                case OpenXRNative.NativeEvent.XrReady:
                case OpenXRNative.NativeEvent.XrSynchronized:
                case OpenXRNative.NativeEvent.XrVisible:
                case OpenXRNative.NativeEvent.XrFocused:
                case OpenXRNative.NativeEvent.XrStopping:
                case OpenXRNative.NativeEvent.XrExiting:
                case OpenXRNative.NativeEvent.XrLossPending:
                case OpenXRNative.NativeEvent.XrInstanceLossPending:
                    LastEvent = e;
                    Log.Msg($"OpenXR: {e}");
                    break;
            }

            switch (e)
            {
                case OpenXRNative.NativeEvent.XrReady: _readyPending = true; break;
                case OpenXRNative.NativeEvent.XrStopping: _stoppingPending = true; break;
                case OpenXRNative.NativeEvent.XrExiting:
                case OpenXRNative.NativeEvent.XrLossPending:
                case OpenXRNative.NativeEvent.XrInstanceLossPending: _exitPending = true; break;
                case OpenXRNative.NativeEvent.XrChangedSpaceApp: SpaceChanged = true; break;
            }
        }

        /// <summary>
        /// Creates an integrated subsystem from the descriptors the engine registered at boot from the
        /// UnitySubsystems manifests. The generic SubsystemManager APIs do not survive IL2CPP interop, so this reads
        /// the descriptor store directly and goes through the non-generic native binding.
        /// </summary>
        static T Create<T>(string id) where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
        {
            // The store is filled when SubsystemManager's static constructor runs; nothing in the game touches it.
            var klass = IL2CPP.GetIl2CppClass("UnityEngine.SubsystemsModule.dll", "UnityEngine", "SubsystemManager");
            if (klass != IntPtr.Zero)
                IL2CPP.il2cpp_runtime_class_init(klass);

            var store = SubsystemDescriptorStore.s_IntegratedDescriptors;
            if (store == null)
            {
                Log.Error("subsystem descriptor store is empty");
                return null;
            }
            var seen = new StringBuilder();
            for (var i = 0; i < store.Count; i++)
            {
                var descriptor = store[i];
                if (descriptor == null)
                    continue;
                seen.Append(descriptor.id).Append("; ");
                if (descriptor.id != id)
                    continue;
                var ptr = SubsystemDescriptorBindings.Create(descriptor.m_Ptr);
                if (ptr == IntPtr.Zero)
                {
                    Log.Error($"creating subsystem '{id}' returned null");
                    return null;
                }
                var subsystem = SubsystemManager.GetIntegratedSubsystemByPtr(ptr);
                return subsystem?.TryCast<T>();
            }
            Log.Error($"subsystem descriptor '{id}' not registered (found: {seen}). Is UnitySubsystemsManifest.json installed?");
            return null;
        }

        /// <summary>Startup breadcrumbs: a native crash leaves the last one as the culprit in the log.</summary>
        static void Step(string what) => Log.Msg("OpenXR step: " + what);

        static uint VersionHash(string version)
        {
            using var md5 = MD5.Create();
            var data = md5.ComputeHash(Encoding.UTF8.GetBytes(version ?? ""));
            if (BitConverter.IsLittleEndian)
                Array.Reverse(data);
            return BitConverter.ToUInt32(data, 0);
        }

        static bool Fail(string why)
        {
            FailureReason = why;
            Current = State.Failed;
            Log.Error("OpenXR: " + why);
            return false;
        }
    }
}
