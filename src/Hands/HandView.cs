using System.Collections;
using Il2CppCodeBase.Components.Hand;
using MelonLoader;
using PotionVR.Input;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// The held bottles follow the off hand. The game draws them as a view model: a "Hand" with the bottles in a row,
    /// parked in a screen corner a few metres in front of the eye and rendered by an overlay camera. For rendering only,
    /// the Hand is moved onto the off-hand controller and scaled down to hand size; at the end of the frame it goes back
    /// to where the game put it, so the game's hand logic (fly-to-hand, drop reprojection) never sees the change.
    /// The view model's backdrop is hidden while in VR (it is a screen-corner vignette).
    /// </summary>
    internal static class HandView
    {
        /// <summary>Size of the bottles in the hand relative to the game's view model.</summary>
        public static float Scale = 0.4f;
        /// <summary>Where the row sits relative to the grip pose (metres, controller space).</summary>
        public static Vector3 Offset = new(0f, -0.02f, 0.04f);

        static Transform _hand, _apron, _backdrop;
        static Transform _rig;
        static Vector3 _handPos, _handScale, _apronPos, _apronScale;
        static Quaternion _handRot, _apronRot;
        static bool _moved, _restoreQueued;
        static readonly WaitForEndOfFrame EndOfFrame = new();

        /// <summary>World pose of the off hand's grip, if tracked and the headset drives the hero.</summary>
        public static bool TryGetGrip(out Vector3 position, out Quaternion rotation)
        {
            var hand = Settings.Mapper.LeftHanded ? VRInput.Right : VRInput.Left;
            if (!VRMod.Active || !VRRig.DrivesHero || !hand.Tracked)
            {
                position = default;
                rotation = Quaternion.identity;
                return false;
            }
            position = VRRig.TrackingToWorld(hand.Position);
            rotation = VRRig.TrackingToWorld(hand.Rotation);
            return true;
        }

        internal static bool Resolve()
        {
            if (_hand != null && _rig != null)
                return true;
            var hero = VRRig.Hero;
            if (hero == null || hero._picker == null || hero._picker._hand == null)
                return false;
            var hand = hero._picker._hand;
            _hand = hand.transform;
            _rig = _hand.parent;
            _apron = hero._picker._apron != null ? hero._picker._apron.transform : null;
            _backdrop = _rig != null ? _rig.Find("HandBackdrop") : null;
            if (_backdrop != null)
                _backdrop.gameObject.SetActive(false);
            Log.Msg($"hand view: hand \"{Diagnostics.Path(_hand)}\", apron {(_apron != null ? Diagnostics.Path(_apron) : "-")}");
            return true;
        }

        /// <summary>Right before rendering: put the bottles into the off hand.</summary>
        public static void BeforeRender()
        {
            if (_moved)
                Restore(); // a second render in the same frame: start from the game's pose
            if (PotionBelt.Enabled)
                return; // the belt draws the bottles
            if (!TryGetGrip(out var pos, out var rot) || !Resolve())
                return;

            _handPos = _hand.localPosition;
            _handRot = _hand.localRotation;
            _handScale = _hand.localScale;
            var lossy = _rig.lossyScale.x;
            _hand.SetPositionAndRotation(pos + rot * Offset, rot);
            _hand.localScale = _handScale * (Scale / Mathf.Max(lossy, 1e-4f));

            if (_apron != null)
            {
                // The apron row hangs under the hand.
                _apronPos = _apron.localPosition;
                _apronRot = _apron.localRotation;
                _apronScale = _apron.localScale;
                _apron.SetPositionAndRotation(pos + rot * (Offset + new Vector3(0f, -0.16f, 0f)), rot);
                _apron.localScale = _apronScale * (Scale / Mathf.Max(lossy, 1e-4f));
            }
            _moved = true;

            if (!_restoreQueued)
            {
                _restoreQueued = true;
                MelonCoroutines.Start(RestoreAtEndOfFrame());
            }
        }

        static IEnumerator RestoreAtEndOfFrame()
        {
            yield return EndOfFrame;
            _restoreQueued = false;
            Restore();
        }

        static void Restore()
        {
            if (!_moved)
                return;
            _moved = false;
            if (_hand != null)
            {
                _hand.localPosition = _handPos;
                _hand.localRotation = _handRot;
                _hand.localScale = _handScale;
            }
            if (_apron != null)
            {
                _apron.localPosition = _apronPos;
                _apron.localRotation = _apronRot;
                _apron.localScale = _apronScale;
            }
        }

        public static void Forget()
        {
            Restore();
            _hand = _apron = _backdrop = _rig = null;
        }
    }
}
