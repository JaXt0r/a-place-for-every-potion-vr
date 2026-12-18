using HarmonyLib;
using Il2Cpp;
using Il2CppCodeBase.Components.Hero;
using Il2CppCodeBase.Services.GameStateMachineService;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR
{
    /// <summary>
    /// Application.onBeforeRender cannot be subscribed to through interop in this build (the registration method is
    /// stripped), so hook the engine's per-frame call that raises it: after all LateUpdates, right before rendering.
    /// </summary>
    [HarmonyPatch(typeof(Application), nameof(Application.InvokeOnBeforeRender))]
    static class BeforeRenderPatch
    {
        static void Postfix() => VRMod.OnBeforeRender();
    }

    [HarmonyPatch(typeof(GameStateMachine), nameof(GameStateMachine.Enter), new[] { typeof(eGameState) })]
    static class GameStatePatch
    {
        static void Postfix(eGameState __0)
        {
            GameState.Current = __0;
            Log.Msg($"game state: {__0}");
        }
    }

    /// <summary>
    /// The headset decides where the hero looks. HeroLook only turns the hero by look input deltas (setting _yaw/_pitch
    /// alone changes nothing), so after its Update the body is turned to the head's world yaw and the eye pitched to
    /// the head's pitch, with _yaw/_pitch kept in step. Walking direction, the aim ray (camera forward is the eye's
    /// forward) and the co-op mod's pose sync then follow the player's head.
    /// </summary>
    [HarmonyPatch(typeof(HeroLook), nameof(HeroLook.Update))]
    static class HeroLookPatch
    {
        static void Postfix(HeroLook __instance)
        {
            if (!VRMod.Active || !VRRig.DrivesHero)
                return;
            var look = __instance;
            var hero = VRRig.Hero;
            var rot = VRRig.HeadWorldRotation;
            var yaw = VRRig.Flat(rot);
            var pitch = Mathf.Clamp(HeroLook.NormalizePitch(rot.eulerAngles.x), look._minPitch, look._maxPitch);
            look._yaw = yaw;
            look._pitch = pitch;
            if (hero != null)
                hero.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var eye = look._eye;
            if (eye != null)
                eye.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    /// <summary>Head bobbing and the landing spring move the view without the player moving: sickening in VR.</summary>
    [HarmonyPatch(typeof(HeroHeadBobbing), nameof(HeroHeadBobbing.BobOffset), MethodType.Getter)]
    static class NoHeadBobPatch
    {
        static void Postfix(ref Vector3 __result)
        {
            if (VRMod.Active)
                __result = Vector3.zero;
        }
    }

    [HarmonyPatch(typeof(HeroHeadSpring), nameof(HeroHeadSpring.SpringOffset), MethodType.Getter)]
    static class NoHeadSpringPatch
    {
        static void Postfix(ref Vector3 __result)
        {
            if (VRMod.Active)
                __result = Vector3.zero;
        }
    }

    /// <summary>The zoom narrows the field of view: impossible in a headset (and disorienting if faked).</summary>
    [HarmonyPatch(typeof(HeroZoomer), nameof(HeroZoomer.Update))]
    static class NoZoomPatch
    {
        static bool Prefix() => !VRMod.Active;
    }
}

namespace PotionVR
{
    /// <summary>
    /// With DebugInput (or in a test run): log what the game records about bottles. The co-op mod syncs through these
    /// same records, so a hand action that shows up here is seen by the other player too.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence))]
    static class PersistenceLogPatch
    {
        static bool On => Settings.DebugInput || Test.TestHarness.Running;
        static string N(Il2CppCodeBase.Components.Potions.PotionFacade p) => p != null ? $"{p.name}#{p.Uid}" : "-";

        [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence.RecordDropped))]
        static void Dropped(Il2CppCodeBase.Components.Potions.PotionFacade potion) { if (On) Log.Msg($"persist: dropped {N(potion)} at {potion?.transform.position}"); }

        [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence.RecordPlaced))]
        static void Placed(Il2CppCodeBase.Components.Potions.PotionFacade potion) { if (On) Log.Msg($"persist: placed {N(potion)} at {potion?.transform.position}"); }

        [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence.RecordShelved))]
        static void Shelved(Il2CppCodeBase.Components.Potions.PotionFacade potion, Il2CppCodeBase.Components.Slots.SlotFacade slot) { if (On) Log.Msg($"persist: shelved {N(potion)} in {(slot != null ? slot.name : "-")}"); }

        [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence.RecordHandRow))]
        static void HandRow() { if (On) Log.Msg($"persist: hand row ({Hands.AimTracker.Data?.HeldPotions.Count} bottles)"); }

        [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(Il2CppCodeBase.Services.PotionsPersistenceService.PotionsPersistence.RecordApronRow))]
        static void ApronRow() { if (On) Log.Msg($"persist: apron row ({Hands.AimTracker.Data?.ApronPotions.Count} bottles)"); }
    }

    /// <summary>
    /// Our menu entries and window buttons are copies of the game's buttons: their press runs our action (the VR
    /// settings). A prefix, so it runs even if one of the game's button modules (sounds...) fails afterwards.
    /// </summary>
    [HarmonyPatch(typeof(Il2CppCodeBase.Components.UI.BaseButton), nameof(Il2CppCodeBase.Components.UI.BaseButton.UpImpl))]
    static class VRMenuButtonClickPatch
    {
        static void Prefix(Il2CppCodeBase.Components.UI.BaseButton __instance)
        {
            try
            {
                if (__instance != null)
                    UI.UiClone.TryClick(__instance);
            }
            catch (System.Exception e) { Log.Error($"VR settings click: {e}"); }
        }
    }
}
