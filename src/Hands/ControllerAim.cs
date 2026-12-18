using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppCodeBase.Components.Hero;
using PotionVR.Input;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// Aim with a controller: the one whose trigger moved last (or the one tilting a bottle). The game resolves its targets (grab, shelve, pour, drop point) from the view:
    /// while its aim sensor and potion picker run, the hero's eye and the main camera are moved onto the controller's
    /// aim pose, and put back right after. Everything else (walking, the co-op mod's GetCameraForward calls, rendering)
    /// keeps the head pose.
    /// </summary>
    internal static class ControllerAim
    {
        static int _depth;
        static Transform _eye, _cam;
        static Vector3 _eyePos, _camPos;
        static Quaternion _eyeRot, _camRot;

        /// <summary>A world-space ray that replaces the controller (the belt aims at a bottle to grab or a slot to fill).</summary>
        public static bool Override;
        static Vector3 _overridePos;
        static Quaternion _overrideRot;

        /// <summary>Aim from this hand instead of the trigger hand (the hand tilting a bottle); null: the trigger hand.</summary>
        public static bool? AimHandRight;
        /// <summary>The hand whose trigger moved last (set every frame by the control mapping).</summary>
        public static bool TriggerAimRight = true;

        /// <summary>The hand the game aims from now.</summary>
        public static bool AimRight => AimHandRight ?? TriggerAimRight;

        public static void SetOverride(Vector3 origin, Quaternion rotation)
        {
            Override = true;
            _overridePos = origin;
            _overrideRot = rotation;
        }

        /// <summary>The aim ray in the world: the override, else the aiming controller, when the headset drives the hero.</summary>
        public static bool TryGetRay(out Vector3 origin, out Quaternion rotation)
        {
            if (Override && VRMod.Active && VRRig.DrivesHero)
            {
                origin = _overridePos;
                rotation = _overrideRot;
                return true;
            }
            var hand = AimRight ? VRInput.Right : VRInput.Left;
            if (!VRMod.Active || !VRRig.DrivesHero || !hand.Tracked)
            {
                origin = default;
                rotation = Quaternion.identity;
                return false;
            }
            origin = VRRig.TrackingToWorld(hand.AimPosition);
            rotation = VRRig.TrackingToWorld(hand.AimRotation);
            return true;
        }

        internal static void Enter()
        {
            if (_depth++ > 0)
                return;
            _eye = _cam = null;
            if (!TryGetRay(out var pos, out var rot))
                return;
            var look = VRRig.Look;
            if (look != null && look._eye != null)
            {
                _eye = look._eye;
                _eyePos = _eye.position;
                _eyeRot = _eye.rotation;
                _eye.SetPositionAndRotation(pos, rot);
                // What the game's aim sensor really gets (diagnostics compare it with the drawn ray).
                LastGameRayOrigin = _eye.position;
                LastGameRayDir = _eye.forward;
                LastGameRayTime = UnityEngine.Time.unscaledTime;
            }
            var cam = VRRig.Camera;
            if (cam != null)
            {
                _cam = cam.transform;
                _camPos = _cam.position;
                _camRot = _cam.rotation;
                _cam.SetPositionAndRotation(pos, rot);
            }
            if (Debug && UnityEngine.Time.unscaledTime >= _nextDebug)
            {
                _nextDebug = UnityEngine.Time.unscaledTime + 2f;
                var c = VRRig.Camera;
                var r = c != null ? c.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f)) : default;
                var r2 = c != null ? c.ViewportPointToRay(new Vector3(0.5f, 0.5f)) : default;
                Log.Msg($"aim debug: ray {pos} {rot * Vector3.forward} eye {(_eye != null ? _eye.forward.ToString() : "-")} cam {(_cam != null ? _cam.forward.ToString() : "-")} screenRay {r.origin} {r.direction} vpRay {r2.direction} main={(Camera.main != null ? Camera.main.name : "-")} fwd={VRRig.Hero?.GetCameraForward()}");
            }
        }

        public static bool Debug;
        public static Vector3 LastGameRayOrigin, LastGameRayDir;
        public static float LastGameRayTime = -1f;
        static float _nextDebug;

        internal static void Exit()
        {
            if (_depth == 0 || --_depth > 0)
                return;
            if (_eye != null)
                _eye.SetPositionAndRotation(_eyePos, _eyeRot);
            if (_cam != null)
                _cam.SetPositionAndRotation(_camPos, _camRot);
            _eye = _cam = null;
        }
    }

    /// <summary>Every aim sensor method and the picker's per-frame and drop paths run with the controller as the view.</summary>
    [HarmonyPatch]
    static class ControllerAimPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            // Only methods without by-ref Il2Cpp parameters can be patched (Il2CppInterop trampolines break on those);
            // the sensor's Update resolves everything per frame through its TryResolve* helpers.
            yield return AccessTools.Method(typeof(HeroAimSensor), nameof(HeroAimSensor.Update));
            yield return AccessTools.Method(typeof(HeroAimSensor), nameof(HeroAimSensor.ClampReleasePoint));
            foreach (var name in new[] { "Update", "Interact", "TryDrop", "ConfirmAtAim", "TryGrab", "TryPlaceInSlot", "TryPourIntoVat", "TryDrawFromVat", "PourRaisedIntoShelvedPotion", "TryHangToPour", "PetCat", "StepVatLink" })
            {
                var m = AccessTools.Method(typeof(HeroPotionPicker), name);
                if (m != null)
                    yield return m;
            }
        }

        static void Prefix() => ControllerAim.Enter();

        static System.Exception Finalizer(System.Exception __exception)
        {
            ControllerAim.Exit();
            return __exception;
        }
    }
}
