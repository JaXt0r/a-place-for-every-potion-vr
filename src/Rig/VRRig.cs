using Il2CppCodeBase.Components.Hero;
using PotionVR.Input;
using UnityEngine;

namespace PotionVR.Rig
{
    /// <summary>
    /// Puts the headset pose onto the game's cameras.
    ///
    /// Main camera, in the lab: the rig owns the view direction. <see cref="Yaw"/> is the world yaw of tracking space
    /// and HeroLook's yaw/pitch are set from the headset (see Patches), so walking, aiming and the co-op mod's pose
    /// sync follow where the player looks. The game's camera position (Cinemachine following the hero's eye) is the
    /// anchor the head moves around.
    ///
    /// Main camera, in menus: world-locked. The game's camera pose stays the anchor and the head looks around it.
    /// The UI camera and the menu panels are handled by <see cref="UI.VRMenus"/>; during gameplay the UI camera is
    /// left alone, so the HUD stays in view (head-locked).
    ///
    /// Poses are written twice per frame: in LateUpdate (gameplay next frame sees a current camera) and right before
    /// rendering with the freshest predicted pose (no jitter).
    /// </summary>
    internal static class VRRig
    {
        static TrackedCamera _main;
        static HeroFacade _hero;
        static float _nextHeroSearch, _nextFixCheck;

        /// <summary>In the lab: world yaw of tracking space. In menus: offset to the game camera's yaw.</summary>
        public static float Yaw;
        static Vector3 _origin;
        static bool _recenterPending = true, _recenteredInLevel;

        /// <summary>The headset drives the hero: in a level and recentered onto the game's spawn direction.</summary>
        public static bool DrivesHero => InLevel && _recenteredInLevel && !_recenterPending;
        static bool _wasInLevel;

        public static Camera Camera => _main != null && _main.Alive ? _main.Camera : null;
        public static HeroFacade Hero => _hero is not null && _hero != null ? _hero : null;
        public static HeroLook Look => Hero != null ? _hero._look : null;
        public static bool InLevel => Hero != null && GameState.InLevel;
        /// <summary>A menu is up (main menu, pause, skills...): UI is world-locked, sticks navigate.</summary>
        public static bool MenuOpen => !GameState.InGameplay;

        static string _recenterReason = "start";

        public static void RequestRecenter(string reason = "auto")
        {
            _recenterPending = true;
            _recenterReason = reason;
            if (reason == "button")
                RecenterCount++;
        }

        public static void Forget()
        {
            _main = null;
            _hero = null;
            RequestRecenter();
        }

        public static Quaternion TrackingToWorldRotation =>
            Quaternion.Euler(0f, InLevel ? Yaw : (_main?.GameRotation.eulerAngles.y ?? 0f) + Yaw, 0f);

        /// <summary>The virtual duck lowers view, hands and belt by this much (metres), see <see cref="PotionVR.Input.Duck"/>.</summary>
        public static float DuckOffset;
        /// <summary>Recenters so far (tests and diagnostics).</summary>
        public static int RecenterCount;

        public static Vector3 TrackingToWorld(Vector3 trackingPos) =>
            (_main?.GamePosition ?? Vector3.zero) + TrackingToWorldRotation * (trackingPos - _origin) + Vector3.down * DuckOffset;

        /// <summary>Inverse of <see cref="TrackingToWorld(Vector3)"/> (tests: put a simulated hand on a world point).</summary>
        public static Vector3 WorldToTracking(Vector3 world) =>
            Quaternion.Inverse(TrackingToWorldRotation) * (world + Vector3.up * DuckOffset - (_main?.GamePosition ?? Vector3.zero)) + _origin;

        public static Quaternion TrackingToWorld(Quaternion trackingRot) => TrackingToWorldRotation * trackingRot;

        /// <summary>The headset's rotation in the world (main camera).</summary>
        public static Quaternion HeadWorldRotation => TrackingToWorld(VRInput.HeadRotation);

        /// <summary>Turn the player about the head (not the body pivot), so the view does not swing.</summary>
        public static void Turn(float degrees)
        {
            if (degrees == 0f)
                return;
            var head = VRInput.HeadPosition;
            _origin = head - Quaternion.Euler(0f, -degrees, 0f) * (head - _origin);
            Yaw += degrees;
        }

        public static void Resolve()
        {
            var main = Camera.main;
            if (main is not null && main != null && (_main == null || !_main.Alive || main.Pointer != _main.Camera.Pointer))
            {
                _main = new TrackedCamera(main);
                _nextFixCheck = 0f;
                Log.Msg($"rig: camera \"{main.name}\"");
                Diagnostics.DumpCameras();
            }

            // The game rebuilds its camera stack per scene: re-check it now and then.
            if (_main != null && _main.Alive && Time.unscaledTime >= _nextFixCheck)
            {
                _nextFixCheck = Time.unscaledTime + 2f;
                CameraFixes.Apply(_main.Camera);
            }

            if (Hero == null && Time.unscaledTime >= _nextHeroSearch)
            {
                _nextHeroSearch = Time.unscaledTime + 1f;
                _hero = Object.FindFirstObjectByType<HeroFacade>();
                if (_hero != null)
                    Log.Msg("rig: hero found");
            }

            if (InLevel != _wasInLevel)
            {
                _wasInLevel = InLevel;
                _recenterPending = true;
            }
        }

        /// <summary>Write the camera poses. Called from LateUpdate and right before rendering.</summary>
        public static void Apply()
        {
            if (_main == null || !_main.Alive || !VRInput.HeadTracked)
                return;

            _main.Sample();
            if (_recenterPending)
                Recenter();
            _main.Track(InLevel ? Yaw : _main.GameRotation.eulerAngles.y + Yaw, _origin);
            UI.VRMenus.Apply();
        }

        static void Recenter()
        {
            _recenterPending = false;
            _recenteredInLevel = InLevel;
            _origin = VRInput.HeadPosition;
            var headYaw = Flat(VRInput.HeadRotation);
            var hero = Hero;
            Yaw = InLevel && hero != null ? Flat(hero.transform.rotation) - headYaw : -headYaw;
            Log.Msg($"rig: recentered by {_recenterReason} (yaw {Yaw:F0}, in level {InLevel})");
            _recenterReason = "auto";
        }

        /// <summary>Yaw of a rotation's forward direction (robust when looking up or down).</summary>
        public static float Flat(Quaternion q)
        {
            var f = q * Vector3.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }
    }
}
