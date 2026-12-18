using System;
using MelonLoader;
using PotionVR.Input;

namespace PotionVR
{
    /// <summary>Stored in UserData/MelonPreferences.cfg, section [PotionVR]. Command-line flags override for test runs.</summary>
    internal static class Settings
    {
        static MelonPreferences_Category _cat;
        static MelonPreferences_Entry<bool> _enabled, _snapTurn, _leftHanded;
        static MelonPreferences_Entry<float> _snapDegrees, _smoothSpeed, _uiDistance, _duckHeight;
        static MelonPreferences_Entry<string> _runtime, _testScript, _handMode;

        public static bool Enabled => _enabled.Value && !HasFlag("--no-vr");
        /// <summary>"default": the system's OpenXR runtime. "mock": Unity's mock runtime (no headset needed).</summary>
        public static string Runtime => Arg("--vr-runtime") ?? _runtime.Value;
        /// <summary>Path of a test script to run (see TestHarness).</summary>
        public static string TestScript => Arg("--vr-test") ?? (string.IsNullOrWhiteSpace(_testScript.Value) ? null : _testScript.Value);
        public static float UiDistance => _uiDistance.Value;
        /// <summary>"belt": bottles at the waist, taken out with either hand. "row": the game's bottle row in the off hand.</summary>
        public static string HandMode => (HandModeOverride ?? Arg("--vr-hands") ?? _handMode.Value ?? "belt").Trim().ToLowerInvariant();
        /// <summary>Test scripts switch the hand mode for one run (not saved).</summary>
        public static string HandModeOverride;
        public static readonly MapperSettings Mapper = new();
        public static float DuckHeight => _duckHeight.Value;

        public static void Init()
        {
            _cat = MelonPreferences.CreateCategory("PotionVR", "Potion VR");
            _enabled = _cat.CreateEntry("Enabled", true, description: "Start the game in VR");
            _runtime = _cat.CreateEntry("Runtime", "default", description: "OpenXR runtime: default, or mock (testing without a headset)");
            _testScript = _cat.CreateEntry("TestScript", "", description: "Developer testing: path of a test script to run (empty: none)");
            _snapTurn = _cat.CreateEntry("SnapTurn", true, description: "Turn in steps (true) or smoothly (false)");
            _snapDegrees = _cat.CreateEntry("SnapTurnDegrees", 30f);
            _smoothSpeed = _cat.CreateEntry("SmoothTurnDegreesPerSecond", 120f);
            _leftHanded = _cat.CreateEntry("LeftHanded", false, description: "Swap the controller roles");
            _uiDistance = _cat.CreateEntry("UiDistance", 1.0f, description: "Distance of menus and HUD in meters");
            _duckHeight = _cat.CreateEntry("DuckHeight", 0.7f, description: "How far the view goes down while ducking (main stick held down), in meters");
            _handMode = _cat.CreateEntry("HandMode", "belt", description: "belt: bottles hang at the waist, take them out with either hand. row: the game's bottle row follows the off hand");
            Apply();
            _cat.SaveToFile(false);
        }

        static void Apply()
        {
            Mapper.SnapTurn = _snapTurn.Value;
            Mapper.SnapDegrees = _snapDegrees.Value;
            Mapper.SmoothDegreesPerSecond = _smoothSpeed.Value;
            Mapper.LeftHanded = _leftHanded.Value;
        }

        static bool HasFlag(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;

        static string Arg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
