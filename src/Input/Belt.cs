using System;
using System.Collections.Generic;
using System.Numerics;

namespace PotionVR.Input
{
    /// <summary>
    /// The potion belt, pure logic (no Unity types; positions are tracking-space metres, y up, yaw in degrees as in
    /// Unity: 0 = +z, 90 = +x). The held bottles hang in a row at the waist; each hand can take one out with its grip,
    /// put it back by letting go, tilt it over the other hand's bottle to pour, and grab or shelve in the world.
    /// </summary>
    public sealed class BeltSettings
    {
        /// <summary>Belt height below the head.</summary>
        public float Drop = 0.35f;
        /// <summary>Belt distance in front of the body.</summary>
        public float Forward = 0.35f;
        /// <summary>Distance between bottles along the belt.</summary>
        public float Spacing = 0.11f;
        /// <summary>The belt curves around the body: bottles further out sit further back (metres per metre squared).</summary>
        public float Curve = 0.8f;
        /// <summary>Apron rows hang this far below the hand row.</summary>
        public float RowDrop = 0.14f;
        /// <summary>Bottles per apron row.</summary>
        public int ApronRowSize = 8;
        /// <summary>A grip closes on a bottle within this distance of the bottle's centre.</summary>
        public float TakeRadius = 0.12f;
        /// <summary>Bottle centre above its pivot (the game's bottles stand on their pivot).</summary>
        public float CenterHeight = 0.06f;
        /// <summary>Body yaw follows the head once they differ by more than this.</summary>
        public float YawDeadband = 30f;
        /// <summary>How fast the body yaw catches up (degrees per second per degree of difference).</summary>
        public float YawFollow = 4f;
        public float GripOn = 0.6f, GripOff = 0.35f;
    }

    public static class BeltMath
    {
        /// <summary>A vector rotated about +y by yaw degrees (Unity's convention).</summary>
        public static Vector3 Yaw(Vector3 v, float yawDegrees)
        {
            var r = yawDegrees * (MathF.PI / 180f);
            var c = MathF.Cos(r);
            var s = MathF.Sin(r);
            return new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
        }

        /// <summary>Signed difference b - a in degrees, in (-180, 180].</summary>
        public static float DeltaAngle(float a, float b)
        {
            var d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d <= -180f) d += 360f;
            return d;
        }

        /// <summary>
        /// Bottle pivots along the belt: the hand row first (index 0 is the player's left), then apron rows below.
        /// </summary>
        public static void Layout(Vector3 head, float bodyYaw, int handCount, int apronCount, BeltSettings s, List<Vector3> into)
        {
            into.Clear();
            Row(head, bodyYaw, handCount, 0, s, into);
            for (var row = 0; apronCount > 0; row++)
            {
                var n = Math.Min(apronCount, Math.Max(1, s.ApronRowSize));
                Row(head, bodyYaw, n, row + 1, s, into);
                apronCount -= n;
            }
        }

        static void Row(Vector3 head, float bodyYaw, int count, int row, BeltSettings s, List<Vector3> into)
        {
            for (var i = 0; i < count; i++)
            {
                var x = (i - (count - 1) * 0.5f) * s.Spacing;
                var local = new Vector3(x, -s.Drop - row * s.RowDrop, s.Forward - s.Curve * x * x);
                into.Add(head + Yaw(local, bodyYaw));
            }
        }

        /// <summary>
        /// Pour-over: the source bottle's mouth is above the target bottle's top and close to it horizontally.
        /// </summary>
        /// <param name="sourceMouth">The tilted source bottle's mouth.</param>
        /// <param name="targetTop">The target bottle's mouth.</param>
        public static bool PourOver(Vector3 sourceMouth, Vector3 targetTop, float radius = 0.15f, float below = 0.03f, float above = 0.35f)
        {
            var dy = sourceMouth.Y - targetTop.Y;
            if (dy < -below || dy > above)
                return false;
            var dx = sourceMouth.X - targetTop.X;
            var dz = sourceMouth.Z - targetTop.Z;
            return dx * dx + dz * dz <= radius * radius;
        }
    }

    /// <summary>The body's yaw: follows the head lazily, so looking around does not swing the belt.</summary>
    public sealed class BodyYaw
    {
        public float Value { get; private set; }
        bool _init;

        public float Update(float headYaw, float dt, BeltSettings s)
        {
            if (!_init)
            {
                _init = true;
                Value = headYaw;
                return Value;
            }
            var d = BeltMath.DeltaAngle(Value, headYaw);
            var excess = MathF.Abs(d) - s.YawDeadband;
            if (excess > 0f)
                Value += MathF.Sign(d) * MathF.Min(excess, excess * s.YawFollow * dt + 0.0001f);
            Value = BeltMath.DeltaAngle(0f, Value);
            return Value;
        }

        /// <summary>Jump to the head (recenter, snap turn).</summary>
        public void Reset() => _init = false;
    }

    public enum HandEvent
    {
        None,
        /// <summary>The grip closed on belt bottle <c>Slot</c>: the hand holds it now.</summary>
        Take,
        /// <summary>The grip closed with nothing from the belt in reach: look for a bottle in the world.</summary>
        GrabWorld,
        /// <summary>The grip opened while holding <c>Slot</c> (the driver decides: throw, shelve, or back to the belt).</summary>
        Release,
    }

    /// <summary>One hand's grip on the belt: Empty, or Holding a belt index.</summary>
    public sealed class BeltHand
    {
        public int Holding { get; private set; } = -1;
        public bool Gripped { get; private set; }

        /// <summary>A world grab is pending (the grip stays closed until the game hands the bottle over).</summary>
        public bool Grabbing { get; private set; }

        /// <param name="grip">Grip value 0..1.</param>
        /// <param name="handCenter">Where the hand holds things (tracking space).</param>
        /// <param name="slots">Belt pivots (tracking space), see <see cref="BeltMath.Layout"/>.</param>
        /// <param name="takenByOther">The other hand's held index, or -1.</param>
        public HandEvent Update(float grip, Vector3 handCenter, IReadOnlyList<Vector3> slots, int takenByOther, BeltSettings s, out int slot)
        {
            slot = -1;
            if (!Gripped)
            {
                if (grip < s.GripOn)
                    return HandEvent.None;
                Gripped = true;
                var best = -1;
                var bestDist = s.TakeRadius;
                for (var i = 0; i < slots.Count; i++)
                {
                    if (i == takenByOther)
                        continue;
                    var d = Vector3.Distance(handCenter, slots[i] + new Vector3(0f, s.CenterHeight, 0f));
                    if (d <= bestDist)
                    {
                        best = i;
                        bestDist = d;
                    }
                }
                if (best >= 0)
                {
                    Holding = slot = best;
                    return HandEvent.Take;
                }
                Grabbing = true;
                return HandEvent.GrabWorld;
            }

            if (grip > s.GripOff)
                return HandEvent.None;
            Gripped = false;
            Grabbing = false;
            if (Holding < 0)
                return HandEvent.None;
            slot = Holding;
            Holding = -1;
            return HandEvent.Release;
        }

        /// <summary>The game gave this hand a bottle (a world grab finished), at belt index <paramref name="index"/>.</summary>
        public void Hold(int index)
        {
            Holding = index;
            Grabbing = false;
        }

        /// <summary>The held bottle is gone (poured empty and dropped, thrown, shelved) or moved to another index.</summary>
        public void Drop()
        {
            Holding = -1;
            Grabbing = false;
        }

        public void GrabFailed() => Grabbing = false;
    }
}
