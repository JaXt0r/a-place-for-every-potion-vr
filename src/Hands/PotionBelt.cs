using System.Collections;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppCodeBase.Components.Hero;
using Il2CppCodeBase.Components.Potions;
using Il2CppCodeBase.Components.Slots;
using MelonLoader;
using PotionVR.Input;
using PotionVR.Rig;
using UnityEngine;
using NVec = System.Numerics.Vector3;

namespace PotionVR.Hands
{
    /// <summary>
    /// The potion belt (HandMode = belt). The bottles the hero carries (hand row, then apron rows) hang at the waist;
    /// either hand takes one out with its grip and puts it back by letting go. A bottle in a hand:
    ///  - tilted over the other hand's bottle pours into it (the game's hand-slot pour: validated, animated, co-op synced),
    ///  - tilted towards a vat or shelved bottle pours there (the tilt gesture, aimed from that hand),
    ///  - let go next to a free shelf slot is shelved there, let go during a fast swing is thrown.
    /// An empty hand closing on a bottle in the world grabs it (the game's own grab, aimed at that bottle).
    ///
    /// Everything that changes the game goes through the game's actions (Interact, Drop, hand slots, select); the
    /// belt itself is drawn by moving the bottles for rendering only (restored at the end of the frame), like HandView.
    /// </summary>
    internal static class PotionBelt
    {
        public static readonly BeltSettings S = new();
        /// <summary>Bottle size relative to the same bottle on a shelf (setting BottleScale).</summary>
        static float BottleScale => Settings.BottleScale;
        /// <summary>Bottle pivot relative to the grip pose (controller space): the bottle stands in the fist (setting BottleOffset*).</summary>
        static Vector3 HoldOffset => Settings.BottleOffset;
        /// <summary>Mouth above the pivot.</summary>
        public const float MouthHeight = 0.13f;
        static float ShelveRadius => Settings.ShelveRadius;
        static float GrabRadius => Settings.GrabRadius;
        static float ThrowSpeed => Settings.ThrowSpeed;

        public static bool Enabled => Settings.HandMode == "belt";
        public static bool Active { get; private set; }

        sealed class Side
        {
            public bool Right;
            public readonly BeltHand Hand = new();
            public PotionFacade Potion;
            public Vector3 LastPos, Velocity; // tracking space
            public bool HasLast;
            public PotionFacade Grabbing; // a world grab in progress
            public float GrabUntil;
            public bool GrabPressed;
            public readonly HashSet<System.IntPtr> Before = new();
            public float Tilt;
        }

        static readonly Side Left = new() { Right = false }, Right = new() { Right = true };
        static readonly BodyYaw Body = new();
        static readonly List<NVec> Slots = new();
        static readonly List<PotionFacade> Potions = new();
        static int _handCount;
        static HeroHandSlotResolver _resolver;
        static UnityEngine.Object _resolverOwner;
        static float _worldScale = -1f;
        static readonly ButtonPulse Interact = new();

        // Shelving and pour bookkeeping
        static PotionFacade _shelving;
        static SlotFacade _shelveSlot;
        static float _shelveUntil;
        static bool _shelvePressed;
        static (PotionFacade src, PotionFacade dst, int before, float at, bool right) _pourCheck;
        static bool _pourDone;

        /// <summary>For tests: what each hand holds and the last events.</summary>
        public static string Describe() =>
            $"belt={Potions.Count} (hand {_handCount}) left={Name(Left.Potion)}{(Left.Grabbing != null ? "+grabbing" : "")} right={Name(Right.Potion)}{(Right.Grabbing != null ? "+grabbing" : "")} bodyYaw={Body.Value:F0} last={LastEvent}";
        public static string LastEvent = "-";

        static string Name(PotionFacade p) => p != null ? $"{p.name}#{p.Uid}" : "-";

        static HeroHandSlotResolver Resolver
        {
            get
            {
                var hero = VRRig.Hero;
                if (hero == null)
                    return null;
                if (_resolver == null || _resolverOwner != hero)
                {
                    _resolver = hero.GetComponentInChildren<HeroHandSlotResolver>();
                    _resolverOwner = hero;
                }
                return _resolver;
            }
        }

        static Side SideOf(bool right) => right ? Right : Left;

        /// <summary>Belt pivot of index i in the world (tests).</summary>
        public static bool TryGetSlotWorld(int i, out Vector3 world)
        {
            world = default;
            if (i < 0 || i >= Slots.Count)
                return false;
            world = VRRig.TrackingToWorld(ToU(Slots[i]));
            return true;
        }

        /// <summary>Belt pivot of index i in tracking space plus the bottle centre height (tests: where to put a hand).</summary>
        public static bool TryGetSlotTracking(int i, out Vector3 tracking)
        {
            tracking = default;
            if (i < 0 || i >= Slots.Count)
                return false;
            tracking = ToU(Slots[i]) + Vector3.up * S.CenterHeight;
            return true;
        }

        /// <summary>The hand holding a bottle and tilting it the most (for the tilt gesture), if any.</summary>
        public static bool TryGetTilting(out bool right, out float tilt, out PotionFacade potion, out PotionFacade over)
        {
            right = false;
            tilt = 0f;
            potion = over = null;
            if (!Active)
                return false;
            Side best = null;
            foreach (var s in new[] { Left, Right })
                if (s.Potion != null && (best == null || s.Tilt > best.Tilt))
                    best = s;
            if (best == null)
                return false;
            right = best.Right;
            tilt = best.Tilt;
            potion = best.Potion;
            over = PourTargetUnder(best);
            return true;
        }

        /// <summary>Per frame in gameplay, before the gamepad is sent.</summary>
        public static void Tick(ref PadOut pad, float dt)
        {
            Active = Enabled && VRMod.Active && VRRig.DrivesHero && GameState.InGameplay;
            var d = AimTracker.Data;
            if (!Active || d == null)
            {
                Reset();
                if (Interact.Tick())
                    pad.Buttons |= PadButton.West;
                return;
            }

            // What the hero carries, hand row then apron.
            Potions.Clear();
            for (var i = 0; i < d.HeldPotions.Count; i++)
                Potions.Add(d.HeldPotions._innerList[i]);
            _handCount = Potions.Count;
            for (var i = 0; i < d.ApronPotions.Count; i++)
                Potions.Add(d.ApronPotions._innerList[i]);

            var head = VRInput.HeadPosition;
            Body.Update(VRRig.Flat(VRInput.HeadRotation), dt, S);
            BeltMath.Layout(ToN(head), Body.Value, _handCount, Potions.Count - _handCount, S, Slots);

            foreach (var s in new[] { Left, Right })
                Resync(s);
            foreach (var s in new[] { Left, Right })
                UpdateSide(s, dt);

            UpdateShelving();
            CheckPour();
            KeepSelection(d);
            KeepDown(d);

            if (Interact.Tick())
                pad.Buttons |= PadButton.West;
        }

        static void Reset()
        {
            foreach (var s in new[] { Left, Right })
            {
                s.Hand.Drop();
                s.Potion = s.Grabbing = null;
                s.HasLast = false;
            }
            ControllerAim.Override = false;
            ControllerAim.AimHandRight = null;
            _shelving = null;
            Body.Reset();
        }

        /// <summary>Follow the hand's bottle through index changes; forget it once it left the hero.</summary>
        static void Resync(Side s)
        {
            if (s.Grabbing != null)
            {
                // Press Interact once the game's aim is on a grabbable bottle (the override takes a frame to land).
                if (!s.GrabPressed && AimTracker.Target == eAimTarget.GrabbablePotion)
                {
                    s.GrabPressed = true;
                    Interact.Request();
                }
                // The game may hand over a neighbour of the bottle reached for (a pile): take whichever is new.
                var gi = Potions.IndexOf(s.Grabbing);
                for (var k = 0; gi < 0 && k < Potions.Count; k++)
                    if (Potions[k] != null && !s.Before.Contains(Potions[k].Pointer))
                        gi = k;
                if (gi >= 0)
                {
                    s.Grabbing = Potions[gi];
                    s.Potion = s.Grabbing;
                    s.Grabbing = null;
                    s.Hand.Hold(gi);
                    ControllerAim.Override = false;
                    VRInput.Haptic(s.Right, 0.5f, 0.06f);
                    Event($"{Hand(s)} grabbed {Name(s.Potion)} from the world");
                }
                else if (Time.unscaledTime > s.GrabUntil)
                {
                    Event($"{Hand(s)} grab of {Name(s.Grabbing)} refused (aim {AimTracker.Target} on {AimTracker.Focused}, pressed {s.GrabPressed})");
                    s.Grabbing = null;
                    s.Hand.GrabFailed();
                    ControllerAim.Override = false;
                    Buzz2(s.Right);
                }
            }
            if (s.Potion == null)
                return;
            var i = Potions.IndexOf(s.Potion);
            if (i < 0)
            {
                Event($"{Hand(s)}: {Name(s.Potion)} left the belt");
                s.Potion = null;
                s.Hand.Drop();
            }
            else if (i != s.Hand.Holding)
                s.Hand.Hold(i);
        }

        static void UpdateSide(Side s, float dt)
        {
            var h = s.Right ? VRInput.Right : VRInput.Left;
            if (!h.Tracked)
            {
                s.HasLast = false;
                return;
            }
            if (s.HasLast && dt > 0f)
                s.Velocity = Vector3.Lerp(s.Velocity, (h.Position - s.LastPos) / dt, 0.6f);
            s.LastPos = h.Position;
            s.HasLast = true;
            s.Tilt = Vector3.Angle(h.Rotation * Vector3.up, Vector3.up);

            var other = SideOf(!s.Right);
            var ev = s.Hand.Update(h.Grip, ToN(GripCenter(h)), Slots, other.Hand.Holding, S, out var slot);
            switch (ev)
            {
                case HandEvent.Take:
                    s.Potion = Potions[slot];
                    VRInput.Haptic(s.Right, 0.3f, 0.03f);
                    Event($"{Hand(s)} took {Name(s.Potion)} (belt {slot})");
                    if (AimTracker.Data != null && AimTracker.Data.RaisedPotion.Value == null)
                        SelectFor(s.Potion); // the last bottle taken is the game's selected one
                    break;
                case HandEvent.GrabWorld:
                    TryWorldGrab(s, h);
                    break;
                case HandEvent.Release:
                    Release(s, slot);
                    break;
            }
        }

        static Vector3 GripCenter(in HandState h) => h.Position;

        /// <summary>Where a held bottle's pivot is, in the world.</summary>
        static void HeldPose(in HandState h, out Vector3 pos, out Quaternion rot)
        {
            rot = VRRig.TrackingToWorld(h.Rotation);
            pos = VRRig.TrackingToWorld(h.Position) + rot * HoldOffset;
        }

        static Vector3 Mouth(Side s)
        {
            var h = s.Right ? VRInput.Right : VRInput.Left;
            HeldPose(h, out var pos, out var rot);
            return pos + rot * (Vector3.up * MouthHeight);
        }

        /// <summary>The other hand's bottle, if this hand's tilted bottle pours over it.</summary>
        static PotionFacade PourTargetUnder(Side s)
        {
            var other = SideOf(!s.Right);
            if (s.Potion == null || other.Potion == null || s.Tilt < 60f)
                return null;
            var oh = other.Right ? VRInput.Right : VRInput.Left;
            HeldPose(oh, out var opos, out var orot);
            var top = opos + orot * (Vector3.up * MouthHeight);
            return BeltMath.PourOver(ToN(Mouth(s)), ToN(top), Settings.PourOverRadius) ? other.Potion : null;
        }

        // ---- world grab ----

        static void TryWorldGrab(Side s, in HandState h)
        {
            var center = VRRig.TrackingToWorld(GripCenter(h));
            PotionFacade best = null;
            var bestDist = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(center, GrabRadius, Physics.DefaultRaycastLayers | (1 << 8), QueryTriggerInteraction.Ignore))
            {
                var p = c != null ? c.GetComponentInParent<PotionFacade>() : null;
                if (p == null || Potions.Contains(p))
                    continue;
                var dist = (c.ClosestPoint(center) - center).sqrMagnitude;
                if (dist < bestDist)
                {
                    best = p;
                    bestDist = dist;
                }
            }
            if (best == null)
            {
                s.Hand.GrabFailed();
                return;
            }
            // Aim the game's sensor at that bottle from the eye, and let the game grab it (it checks reach and room).
            var target = best.GetComponentInChildren<Collider>() is { } col ? col.bounds.center : best.transform.position;
            var eye = VRRig.Camera != null ? VRRig.Camera.transform.position : center + Vector3.up;
            ControllerAim.SetOverride(eye, Quaternion.LookRotation((target - eye).normalized, Vector3.up));
            s.Before.Clear();
            foreach (var p in Potions)
                if (p != null)
                    s.Before.Add(p.Pointer);
            s.Grabbing = best;
            s.GrabPressed = false;
            s.GrabUntil = Time.unscaledTime + 1f;
            Event($"{Hand(s)} reaches for {Name(best)}");
        }

        // ---- release: throw, shelve, back to the belt ----

        static void Release(Side s, int slot)
        {
            var p = s.Potion;
            s.Potion = null;
            if (p == null)
                return;
            var speed = (VRRig.TrackingToWorldRotation * s.Velocity).magnitude;
            var index = Potions.IndexOf(p);
            if (speed >= ThrowSpeed && index >= 0 && index < _handCount)
            {
                SelectFor(p);
                HandGestures.Throw(p, VRRig.TrackingToWorldRotation * s.Velocity);
                Event($"{Hand(s)} threw {Name(p)} at {speed:F1} m/s");
                return;
            }
            var freeSlot = FreeSlotNear(Mouth(s) - (VRRig.TrackingToWorld(s.Right ? VRInput.Right.Rotation : VRInput.Left.Rotation) * Vector3.up) * (MouthHeight * 0.5f));
            if (freeSlot != null && index >= 0 && index < _handCount && _shelving == null)
            {
                SelectFor(p);
                _shelving = p;
                _shelveSlot = freeSlot;
                _shelveUntil = Time.unscaledTime + 1f;
                _shelvePressed = false;
                AimAt(freeSlot.transform.position + Vector3.up * 0.05f);
                Event($"{Hand(s)} shelves {Name(p)} into {freeSlot.name}");
                return;
            }
            VRInput.Haptic(s.Right, 0.2f, 0.02f);
            Event($"{Hand(s)} put {Name(p)} back (belt {slot})");
        }

        static SlotFacade FreeSlotNear(Vector3 center)
        {
            SlotFacade best = null;
            var bestDist = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(center, ShelveRadius, 1 << 10, QueryTriggerInteraction.Collide))
            {
                var slot = c != null ? c.GetComponentInParent<SlotFacade>() : null;
                if (slot == null || slot._potion != null)
                    continue;
                var dist = (slot.transform.position - center).sqrMagnitude;
                if (dist < bestDist)
                {
                    best = slot;
                    bestDist = dist;
                }
            }
            return best;
        }

        static void UpdateShelving()
        {
            if (_shelving == null)
                return;
            if (!_shelvePressed && AimTracker.Target == eAimTarget.PlaceableSlot)
            {
                _shelvePressed = true;
                Interact.Request();
            }
            if (!Potions.Contains(_shelving))
            {
                var placed = _shelveSlot != null && _shelveSlot._potion == _shelving;
                Event($"shelved {Name(_shelving)}: {(placed ? "in the slot" : "left the hand")}");
                VRInput.Haptic(true, 0.4f, 0.05f);
                _shelving = null;
                ControllerAim.Override = false;
            }
            else if (Time.unscaledTime > _shelveUntil)
            {
                Event($"shelving {Name(_shelving)} refused (aim {AimTracker.Target} on {AimTracker.Focused}, pressed {_shelvePressed})");
                Buzz2(true);
                _shelving = null;
                ControllerAim.Override = false;
            }
        }

        static void AimAt(Vector3 target)
        {
            var eye = VRRig.Camera != null ? VRRig.Camera.transform.position : target - Vector3.forward;
            ControllerAim.SetOverride(eye, Quaternion.LookRotation((target - eye).normalized, Vector3.up));
        }

        // ---- selection and hand-to-hand pouring ----

        /// <summary>Make the game's selected bottle this one (lowering another raised bottle first).</summary>
        static void SelectFor(PotionFacade p)
        {
            var d = AimTracker.Data;
            var r = Resolver;
            var i = Potions.IndexOf(p);
            if (d == null || r == null || i < 0 || i >= _handCount)
                return;
            var raised = d.RaisedPotion.Value;
            if (raised != null && raised != p && r._raiser != null)
                r._raiser.Lower(true);
            if (d.SelectedIndex.Value != i && r._selector != null)
            {
                var before = d.SelectedIndex.Value;
                r._selector.Select(i, true);
                Event($"select {Name(p)}: index {before} -> {d.SelectedIndex.Value} (wanted {i}, can select {r._selector.CanSelect()})");
                // In the Raise pour mode selecting also raises; a bottle in the hand stays down until it is tilted
                // (a raised bottle would turn the next Interact on a shelved bottle into a pour).
                if (!_tiltWantsRaise)
                {
                    _keepDown = p;
                    _keepDownUntil = Time.unscaledTime + 0.5f;
                }
            }
        }

        static bool _tiltWantsRaise;
        static PotionFacade _keepDown;
        static float _keepDownUntil;

        /// <summary>The game raises a selected bottle a frame later (Raise mode): lower it unless a tilt wants it up.</summary>
        static void KeepDown(Il2CppCodeBase.Services.RuntimeDataService.PlayerRuntimeData d)
        {
            if (_keepDown == null)
                return;
            if (Time.unscaledTime > _keepDownUntil || (Left.Potion == _keepDown && Left.Tilt > 45f) || (Right.Potion == _keepDown && Right.Tilt > 45f))
            {
                _keepDown = null;
                return;
            }
            var r = Resolver;
            if (d.RaisedPotion.Value == _keepDown && r != null && r._raiser != null)
            {
                r._raiser.Lower(true);
                Event($"kept {Name(_keepDown)} down after selecting it");
                _keepDown = null;
            }
        }

        /// <summary>Lower the raised bottle (the tilt ended).</summary>
        public static void Lower()
        {
            var r = Resolver;
            var d = AimTracker.Data;
            if (r != null && r._raiser != null && d != null && d.RaisedPotion.Value != null)
            {
                r._raiser.Lower(true);
                Event("lowered after the tilt");
            }
        }

        /// <summary>The selected bottle follows the hands: the tilting one, else the last one taken.</summary>
        static void KeepSelection(Il2CppCodeBase.Services.RuntimeDataService.PlayerRuntimeData d)
        {
            if (d.RaisedPotion.Value != null || _shelving != null)
                return;
            Side s = null;
            if (Left.Potion != null && Left.Tilt > 45f) s = Left;
            if (Right.Potion != null && Right.Tilt > 45f && (s == null || Right.Tilt > s.Tilt)) s = Right;
            if (s == null)
                return;
            _tiltWantsRaise = true;
            SelectFor(s.Potion);
            _tiltWantsRaise = false;
        }

        /// <summary>Called by the tilt gesture once the source is raised and tilted over the other hand's bottle.</summary>
        public static void PourIntoOtherHand(PotionFacade src, PotionFacade dst, bool srcRight)
        {
            var r = Resolver;
            var j = Potions.IndexOf(dst);
            if (r == null || j < 0 || j >= _handCount || !r.CanResolve())
                return;
            _pourCheck = (src, dst, dst.Contents != null ? dst.Contents.Count : -1, Time.unscaledTime + 1.5f, srcRight);
            _pourDone = false;
            Event($"pour {Name(src)} {Liquid(src)} into {Name(dst)} {Liquid(dst)}");
            r.HandSlot_Performed(j);
        }

        /// <summary>Direct pour mode: raise the source with the game's hand slot action (select + raise).</summary>
        public static void RaiseForPour(PotionFacade src)
        {
            var r = Resolver;
            var i = Potions.IndexOf(src);
            if (r == null || i < 0 || i >= _handCount || !r.CanResolve())
                return;
            r.HandSlot_Performed(i);
        }

        static void CheckPour()
        {
            if (_pourCheck.src == null || _pourDone || Time.unscaledTime < _pourCheck.at)
                return;
            _pourDone = true;
            var dst = _pourCheck.dst;
            var after = dst != null && dst.Contents != null ? dst.Contents.Count : -1;
            var poured = after != _pourCheck.before;
            Event($"poured {(poured ? "ok" : "REFUSED")}: {Name(_pourCheck.src)} {Liquid(_pourCheck.src)}, {Name(dst)} {Liquid(dst)}");
            if (poured)
            {
                VRInput.Haptic(true, 0.5f, 0.08f);
                VRInput.Haptic(false, 0.5f, 0.08f);
            }
            else
                Buzz2(_pourCheck.right);
            _pourCheck = default;
        }

        static string Liquid(PotionFacade p) => p != null && p.Contents != null ? $"{p.Contents.Count}/{p.Contents.Capacity}" : "?";

        // ---- rendering ----

        struct Saved { public Transform T; public Vector3 Pos, Scale; public Quaternion Rot; }
        static readonly List<Saved> _saved = new();
        static bool _restoreQueued;
        static readonly WaitForEndOfFrame EndOfFrame = new();

        /// <summary>Right before rendering: hang the bottles on the belt and put the held ones into the hands.</summary>
        public static void BeforeRender()
        {
            Restore();
            if (!Active || Potions.Count == 0 || !HandView.Resolve())
                return;
            var scale = WorldScale();
            var beltRot = VRRig.TrackingToWorldRotation * Quaternion.Euler(0f, Body.Value, 0f);
            for (var i = 0; i < Potions.Count && i < Slots.Count; i++)
            {
                var p = Potions[i];
                if (p == null)
                    continue;
                Vector3 pos;
                Quaternion rot;
                if (p == Left.Potion || p == Right.Potion)
                {
                    var h = p == Left.Potion ? VRInput.Left : VRInput.Right;
                    HeldPose(h, out pos, out rot);
                }
                else
                {
                    pos = VRRig.TrackingToWorld(ToU(Slots[i]));
                    rot = beltRot;
                }
                var t = p.transform;
                _saved.Add(new Saved { T = t, Pos = t.localPosition, Rot = t.localRotation, Scale = t.localScale });
                t.SetPositionAndRotation(pos, rot);
                var lossy = t.lossyScale.x;
                if (lossy > 1e-5f && scale > 0f)
                    t.localScale *= scale * BottleScale / lossy;
            }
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
            for (var i = _saved.Count - 1; i >= 0; i--)
            {
                var s = _saved[i];
                if (s.T == null)
                    continue;
                s.T.localPosition = s.Pos;
                s.T.localRotation = s.Rot;
                s.T.localScale = s.Scale;
            }
            _saved.Clear();
        }

        /// <summary>The scale of a bottle standing in the world (shelves, pile), measured once per scene.</summary>
        static float WorldScale()
        {
            if (_worldScale > 0f)
                return _worldScale;
            var hero = VRRig.Hero;
            foreach (var p in Object.FindObjectsByType<PotionFacade>(FindObjectsSortMode.None))
            {
                if (hero != null && p.transform.IsChildOf(hero.transform))
                    continue;
                _worldScale = p.transform.lossyScale.x;
                Log.Msg($"belt: world bottle scale {_worldScale:F3} ({p.name})");
                break;
            }
            return _worldScale;
        }

        public static void Forget()
        {
            Restore();
            Reset();
            _worldScale = -1f;
            _resolver = null;
        }

        // ---- helpers ----

        static void Buzz2(bool right)
        {
            VRInput.Haptic(right, 0.6f, 0.04f);
            MelonCoroutines.Start(Later(0.1f, () => VRInput.Haptic(right, 0.6f, 0.04f)));
        }

        static IEnumerator Later(float seconds, System.Action a)
        {
            var until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
                yield return null;
            a();
        }

        static string Hand(Side s) => s.Right ? "right hand" : "left hand";

        static void Event(string e)
        {
            LastEvent = e;
            Log.Msg("belt: " + e);
        }

        static NVec ToN(Vector3 v) => new(v.x, v.y, v.z);
        static Vector3 ToU(NVec v) => new(v.X, v.Y, v.Z);
    }
}
