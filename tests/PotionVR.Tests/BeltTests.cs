using System.Collections.Generic;
using System.Numerics;
using PotionVR.Input;
using Xunit;

namespace PotionVR.Tests
{
    public class BeltTests
    {
        static readonly BeltSettings S = new();
        static readonly Vector3 Head = new(0f, 1.6f, 0f);

        static List<Vector3> Layout(float yaw, int hand, int apron = 0)
        {
            var l = new List<Vector3>();
            BeltMath.Layout(Head, yaw, hand, apron, S, l);
            return l;
        }

        static Vector3 Center(Vector3 pivot) => pivot + new Vector3(0f, S.CenterHeight, 0f);

        [Fact]
        public void Yaw_MatchesUnityConvention()
        {
            var f = BeltMath.Yaw(Vector3.UnitZ, 90f);
            Assert.Equal(1f, f.X, 4);
            Assert.Equal(0f, f.Z, 4);
            var r = BeltMath.Yaw(Vector3.UnitX, 90f);
            Assert.Equal(-1f, r.Z, 4);
        }

        [Theory]
        [InlineData(10f, 350f, -20f)]
        [InlineData(350f, 10f, 20f)]
        [InlineData(0f, 180f, 180f)]
        [InlineData(-90f, 90f, 180f)]
        public void DeltaAngle_Wraps(float a, float b, float expected) => Assert.Equal(expected, BeltMath.DeltaAngle(a, b), 3);

        [Fact]
        public void Layout_HandRowAtWaistInFront_LeftToRight()
        {
            var l = Layout(0f, 3);
            Assert.Equal(3, l.Count);
            foreach (var p in l)
            {
                Assert.Equal(1.6f - S.Drop, p.Y, 4);
                Assert.True(p.Z > 0.2f && p.Z <= S.Forward + 1e-4f);
            }
            Assert.True(l[0].X < l[1].X && l[1].X < l[2].X);
            Assert.Equal(0f, l[1].X, 4);
            Assert.Equal(S.Spacing, l[2].X - l[1].X, 4);
            // curved: the outer bottles sit a little further back
            Assert.True(l[0].Z < l[1].Z);
        }

        [Fact]
        public void Layout_FollowsBodyYaw()
        {
            var l = Layout(90f, 1);
            Assert.Equal(S.Forward, l[0].X, 4);
            Assert.Equal(0f, l[0].Z, 4);
        }

        [Fact]
        public void Layout_ApronRowsBelow()
        {
            var l = Layout(0f, 3, 10);
            Assert.Equal(13, l.Count);
            Assert.Equal(1.6f - S.Drop - S.RowDrop, l[3].Y, 4);
            Assert.Equal(1.6f - S.Drop - S.RowDrop, l[10].Y, 4);
            Assert.Equal(1.6f - S.Drop - 2 * S.RowDrop, l[11].Y, 4);
            Assert.Equal(1.6f - S.Drop - 2 * S.RowDrop, l[12].Y, 4);
        }

        [Fact]
        public void BodyYaw_IgnoresSmallHeadTurns_FollowsLargeOnes()
        {
            var b = new BodyYaw();
            Assert.Equal(0f, b.Update(0f, 0.016f, S));
            for (var i = 0; i < 100; i++) b.Update(20f, 0.016f, S);
            Assert.Equal(0f, b.Value, 3);
            for (var i = 0; i < 300; i++) b.Update(90f, 0.016f, S);
            Assert.Equal(90f - S.YawDeadband, b.Value, 1);
        }

        [Fact]
        public void BodyYaw_WrapsAround()
        {
            var b = new BodyYaw();
            b.Update(170f, 0.016f, S);
            for (var i = 0; i < 300; i++) b.Update(-120f, 0.016f, S); // 70 degrees to the right across +-180
            Assert.Equal(-150f, b.Value, 1);
        }

        [Fact]
        public void Hand_TakesNearestBottleInReach()
        {
            var l = Layout(0f, 3);
            var h = new BeltHand();
            Assert.Equal(HandEvent.None, h.Update(0f, Center(l[2]), l, -1, S, out _));
            Assert.Equal(HandEvent.Take, h.Update(1f, Center(l[2]) + new Vector3(0.02f, 0f, 0f), l, -1, S, out var slot));
            Assert.Equal(2, slot);
            Assert.Equal(2, h.Holding);
            // holding: no new event while the grip stays closed
            Assert.Equal(HandEvent.None, h.Update(1f, Vector3.Zero, l, -1, S, out _));
        }

        [Fact]
        public void Hand_CannotTakeTheOtherHandsBottle()
        {
            var l = Layout(0f, 1);
            var h = new BeltHand();
            Assert.Equal(HandEvent.GrabWorld, h.Update(1f, Center(l[0]), l, 0, S, out _));
            Assert.True(h.Grabbing);
        }

        [Fact]
        public void Hand_OutOfReach_IsWorldGrab()
        {
            var l = Layout(0f, 3);
            var h = new BeltHand();
            Assert.Equal(HandEvent.GrabWorld, h.Update(1f, Center(l[1]) + new Vector3(0f, 0.2f, 0f), l, -1, S, out _));
            Assert.Equal(-1, h.Holding);
            // opening without having been handed a bottle: nothing to release
            Assert.Equal(HandEvent.None, h.Update(0f, Vector3.Zero, l, -1, S, out _));
            Assert.False(h.Grabbing);
        }

        [Fact]
        public void Hand_WorldGrabHandedOver_ThenReleases()
        {
            var l = Layout(0f, 3);
            var h = new BeltHand();
            h.Update(1f, new Vector3(5f, 0f, 0f), l, -1, S, out _);
            h.Hold(1);
            Assert.False(h.Grabbing);
            Assert.Equal(HandEvent.Release, h.Update(0f, Vector3.Zero, l, -1, S, out var slot));
            Assert.Equal(1, slot);
            Assert.Equal(-1, h.Holding);
        }

        [Fact]
        public void Hand_GripHysteresis()
        {
            var l = Layout(0f, 1);
            var h = new BeltHand();
            Assert.Equal(HandEvent.None, h.Update(0.5f, Center(l[0]), l, -1, S, out _));
            Assert.Equal(HandEvent.Take, h.Update(0.65f, Center(l[0]), l, -1, S, out _));
            Assert.Equal(HandEvent.None, h.Update(0.4f, Center(l[0]), l, -1, S, out _));
            Assert.Equal(HandEvent.Release, h.Update(0.3f, Center(l[0]), l, -1, S, out _));
        }

        [Fact]
        public void Hand_DropForgetsTheBottle()
        {
            var l = Layout(0f, 1);
            var h = new BeltHand();
            h.Update(1f, Center(l[0]), l, -1, S, out _);
            h.Drop();
            Assert.Equal(HandEvent.None, h.Update(0f, Vector3.Zero, l, -1, S, out _));
        }

        [Theory]
        [InlineData(0f, 0.05f, 0f, true)]     // just above
        [InlineData(0.1f, 0.05f, 0.05f, true)] // off to the side, within the radius
        [InlineData(0.2f, 0.05f, 0f, false)]   // too far to the side
        [InlineData(0f, -0.1f, 0f, false)]     // below the target's mouth
        [InlineData(0f, 0.5f, 0f, false)]      // far above
        public void PourOver_Geometry(float dx, float dy, float dz, bool expected)
        {
            var target = new Vector3(0.3f, 1.1f, 0.4f);
            Assert.Equal(expected, BeltMath.PourOver(target + new Vector3(dx, dy, dz), target));
        }
    }
}
