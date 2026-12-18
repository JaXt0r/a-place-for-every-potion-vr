using System.Collections.Generic;
using System.Linq;

namespace PotionVR.XR
{
    /// <summary>
    /// Declares the controllers to OpenXR: one action set per supported interaction profile, like the OpenXR package's
    /// interaction features do. The native provider then publishes the controllers as XR input devices whose feature
    /// usages ("Trigger", "Primary2DAxis", "DevicePosition"...) <see cref="VRInput"/> reads.
    /// </summary>
    internal static class XRActions
    {
        const string Left = "/user/hand/left";
        const string Right = "/user/hand/right";

        // UnityEngine.XR.InputDeviceCharacteristics
        const uint HeldInHand = 4, TrackedDevice = 32, Controller = 64, LeftFlag = 256, RightFlag = 512;
        const uint LeftController = HeldInHand | TrackedDevice | Controller | LeftFlag;
        const uint RightController = HeldInHand | TrackedDevice | Controller | RightFlag;

        sealed class Act
        {
            public string Name;
            public OpenXRNative.ActionType Type;
            public string[] Usages;
            public string LeftPath, RightPath; // null: not on that hand
        }

        sealed class Profile
        {
            public string Name, Path, Manufacturer, Display;
            public Act[] Actions;
        }

        static Act A(string name, OpenXRNative.ActionType type, string usage, string left, string right) =>
            new() { Name = name, Type = type, Usages = new[] { usage }, LeftPath = left, RightPath = right };

        static Act Both(string name, OpenXRNative.ActionType type, string usage, string path) => A(name, type, usage, path, path);

        static readonly Profile[] Profiles =
        {
            new()
            {
                Name = "oculustouchcontroller", Path = "/interaction_profiles/oculus/touch_controller",
                Manufacturer = "Oculus", Display = "Oculus Touch Controller OpenXR",
                Actions = new[]
                {
                    Both("thumbstick", OpenXRNative.ActionType.Axis2D, "Primary2DAxis", "/input/thumbstick"),
                    Both("grip", OpenXRNative.ActionType.Axis1D, "Grip", "/input/squeeze/value"),
                    Both("gripPressed", OpenXRNative.ActionType.Binary, "GripButton", "/input/squeeze/value"),
                    A("menu", OpenXRNative.ActionType.Binary, "MenuButton", "/input/menu/click", null),
                    A("primaryButton", OpenXRNative.ActionType.Binary, "PrimaryButton", "/input/x/click", "/input/a/click"),
                    A("secondaryButton", OpenXRNative.ActionType.Binary, "SecondaryButton", "/input/y/click", "/input/b/click"),
                    Both("trigger", OpenXRNative.ActionType.Axis1D, "Trigger", "/input/trigger/value"),
                    Both("triggerPressed", OpenXRNative.ActionType.Binary, "TriggerButton", "/input/trigger/value"),
                    Both("thumbstickClicked", OpenXRNative.ActionType.Binary, "Primary2DAxisClick", "/input/thumbstick/click"),
                    Both("devicePose", OpenXRNative.ActionType.Pose, "Device", "/input/grip/pose"),
                    Both("pointer", OpenXRNative.ActionType.Pose, "Pointer", "/input/aim/pose"),
                    Both("haptic", OpenXRNative.ActionType.Vibrate, "Haptic", "/output/haptic"),
                },
            },
            new()
            {
                Name = "valveindexcontroller", Path = "/interaction_profiles/valve/index_controller",
                Manufacturer = "Valve", Display = "Index Controller OpenXR",
                Actions = new[]
                {
                    Both("thumbstick", OpenXRNative.ActionType.Axis2D, "Primary2DAxis", "/input/thumbstick"),
                    Both("grip", OpenXRNative.ActionType.Axis1D, "Grip", "/input/squeeze/value"),
                    Both("gripPressed", OpenXRNative.ActionType.Binary, "GripButton", "/input/squeeze/value"),
                    // Index has no menu button or X/Y: left A / B are X / Y, and pressing the left trackpad down
                    // (it has no click, only force; a boolean action on it gets the runtime's threshold) is menu.
                    A("menu", OpenXRNative.ActionType.Binary, "MenuButton", "/input/trackpad/force", null),
                    Both("primaryButton", OpenXRNative.ActionType.Binary, "PrimaryButton", "/input/a/click"),
                    Both("secondaryButton", OpenXRNative.ActionType.Binary, "SecondaryButton", "/input/b/click"),
                    Both("trigger", OpenXRNative.ActionType.Axis1D, "Trigger", "/input/trigger/value"),
                    Both("triggerPressed", OpenXRNative.ActionType.Binary, "TriggerButton", "/input/trigger/click"),
                    Both("thumbstickClicked", OpenXRNative.ActionType.Binary, "Primary2DAxisClick", "/input/thumbstick/click"),
                    Both("devicePose", OpenXRNative.ActionType.Pose, "Device", "/input/grip/pose"),
                    Both("pointer", OpenXRNative.ActionType.Pose, "Pointer", "/input/aim/pose"),
                    Both("haptic", OpenXRNative.ActionType.Vibrate, "Haptic", "/output/haptic"),
                },
            },
            new()
            {
                Name = "khrsimplecontroller", Path = "/interaction_profiles/khr/simple_controller",
                Manufacturer = "Khronos", Display = "KHR Simple Controller OpenXR",
                Actions = new[]
                {
                    Both("select", OpenXRNative.ActionType.Binary, "TriggerButton", "/input/select/click"),
                    Both("menu", OpenXRNative.ActionType.Binary, "MenuButton", "/input/menu/click"),
                    Both("devicePose", OpenXRNative.ActionType.Pose, "Device", "/input/grip/pose"),
                    Both("pointer", OpenXRNative.ActionType.Pose, "Pointer", "/input/aim/pose"),
                    Both("haptic", OpenXRNative.ActionType.Vibrate, "Haptic", "/output/haptic"),
                },
            },
        };

        /// <summary>Create the action sets, suggest bindings and attach. Call once per session, after xrBeginSession.</summary>
        public static bool Attach()
        {
            var ok = true;
            foreach (var profile in Profiles)
            {
                if (0 == OpenXRNative.RegisterDeviceDefinition(Left, profile.Path, false, LeftController,
                        $"{profile.Display} (L)", profile.Manufacturer, ""))
                    Log.Warn($"register left device for {profile.Name}: {OpenXRNative.LastError()}");
                if (0 == OpenXRNative.RegisterDeviceDefinition(Right, profile.Path, false, RightController,
                        $"{profile.Display} (R)", profile.Manufacturer, ""))
                    Log.Warn($"register right device for {profile.Name}: {OpenXRNative.LastError()}");

                var set = OpenXRNative.CreateActionSet(profile.Name, profile.Display, default);
                if (set == 0)
                {
                    Log.Warn($"action set {profile.Name}: {OpenXRNative.LastError()}");
                    ok = false;
                    continue;
                }

                var bindings = new List<OpenXRNative.SerializedBinding>();
                foreach (var act in profile.Actions)
                {
                    // Like the package: an action is declared for every hand of the device even if one side is unbound.
                    var userPaths = new[] { Left, Right };
                    // OpenXR action names must be lowercase.
                    var id = OpenXRNative.CreateAction(set, act.Name.ToLowerInvariant(), act.Name, (uint)act.Type, default,
                        userPaths, (uint)userPaths.Length, false, act.Usages, (uint)act.Usages.Length);
                    if (id == 0)
                    {
                        Log.Warn($"action {profile.Name}/{act.Name}: {OpenXRNative.LastError()}");
                        continue;
                    }
                    if (act.LeftPath != null)
                        bindings.Add(new OpenXRNative.SerializedBinding { actionId = id, path = Left + act.LeftPath });
                    if (act.RightPath != null)
                        bindings.Add(new OpenXRNative.SerializedBinding { actionId = id, path = Right + act.RightPath });
                }

                if (!OpenXRNative.SuggestBindings(profile.Path, bindings.ToArray(), (uint)bindings.Count))
                    Log.Warn($"bindings for {profile.Name} refused: {OpenXRNative.LastError()}");
            }

            if (!OpenXRNative.AttachActionSets())
            {
                Log.Error($"attaching action sets failed: {OpenXRNative.LastError()}");
                return false;
            }
            Log.Msg($"controller actions attached ({string.Join(", ", Profiles.Select(p => p.Name))})");
            return ok;
        }
    }
}
