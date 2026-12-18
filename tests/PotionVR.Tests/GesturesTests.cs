using PotionVR.Input;
using Xunit;

namespace PotionVR.Tests
{
    public class TiltPourTests
    {
        const float Dt = 1f / 72f;
        const TiltPress None = TiltPress.None, Confirm = TiltPress.Confirm, Interact = TiltPress.Interact;

        /// <summary>Runs frames; returns the first press seen (None if none).</summary>
        static TiltPress Step(TiltPour t, float tilt, bool raiseMode, bool raised, bool pourTarget, int frames = 1)
        {
            var first = None;
            for (var i = 0; i < frames; i++)
            {
                var p = t.Update(tilt, raiseMode, raised, pourTarget, Dt);
                if (first == None)
                    first = p;
            }
            return first;
        }

        [Fact]
        public void Upright_NeverPresses()
        {
            var t = new TiltPour();
            Assert.Equal(None, Step(t, 10f, true, false, true, 200));
            Assert.False(t.Tilted);
        }

        [Fact]
        public void RaiseMode_TiltRaisesOnce_ThenWaits()
        {
            var t = new TiltPour();
            Assert.Equal(Confirm, t.Update(120f, true, false, false, Dt));
            // the game has not raised it yet: no second press
            Assert.Equal(None, Step(t, 120f, true, false, false, 100));
        }

        [Fact]
        public void RaiseMode_PoursWithInteract_WhenTargetAppears()
        {
            var t = new TiltPour();
            Assert.Equal(Confirm, t.Update(120f, true, false, false, Dt)); // raise
            Assert.Equal(None, Step(t, 120f, true, true, false, 30)); // raised, no target
            Assert.Equal(Interact, Step(t, 120f, true, true, true, 30)); // target: pour
            Assert.Equal(None, Step(t, 120f, true, true, true, 200)); // only once per tilt
        }

        [Fact]
        public void RaiseMode_AlreadyRaised_PoursWithoutRaising()
        {
            var t = new TiltPour();
            Assert.Equal(Interact, t.Update(120f, true, true, true, Dt));
            Assert.Equal(None, Step(t, 120f, true, true, true, 100));
        }

        [Fact]
        public void RaiseMode_NotRaised_RaisesBeforePouring()
        {
            // a vat is a pour target even before raising, but Raise mode raises first (the game's own flow)
            var t = new TiltPour();
            Assert.Equal(Confirm, t.Update(120f, true, false, true, Dt));
            Assert.Equal(Interact, Step(t, 120f, true, true, true, 30));
        }

        [Fact]
        public void PressesAreSpacedByTheGap()
        {
            var t = new TiltPour { PressGap = 0.25f };
            Assert.Equal(Confirm, t.Update(120f, true, false, false, Dt)); // raise at t=0
            // raised and a target right away: the pour press must wait for the gap
            Assert.Equal(None, Step(t, 120f, true, true, true, 10)); // ~0.14 s
            Assert.Equal(Interact, Step(t, 120f, true, true, true, 20));
        }

        [Fact]
        public void Untilt_LowersWhatTheGestureRaised()
        {
            var t = new TiltPour();
            Assert.Equal(Confirm, t.Update(120f, true, false, false, Dt));
            Step(t, 120f, true, true, false, 30);
            Assert.Equal(Confirm, t.Update(30f, true, true, false, Dt)); // lower again
            Assert.False(t.Tilted);
        }

        [Fact]
        public void Untilt_AfterPour_StillLowers_WhenTheBottleStayedRaised()
        {
            // the game keeps a bottle raised after a pour (raiseSurvivesPour)
            var t = new TiltPour();
            t.Update(120f, true, false, false, Dt);
            Step(t, 120f, true, true, false, 30);
            Assert.Equal(Interact, Step(t, 120f, true, true, true, 30));
            Assert.Equal(Confirm, t.Update(30f, true, true, false, Dt));
        }

        [Fact]
        public void Untilt_NothingToLower_WhenTheGameLoweredIt()
        {
            var t = new TiltPour();
            t.Update(120f, true, false, false, Dt);
            Step(t, 120f, true, true, true, 30);
            Assert.Equal(None, t.Update(30f, true, false, false, Dt));
        }

        [Fact]
        public void Untilt_DoesNotLowerABottleRaisedBeforeTheGesture()
        {
            var t = new TiltPour();
            Assert.Equal(None, Step(t, 120f, true, true, false, 30)); // raised by the player, no target
            Assert.Equal(None, t.Update(30f, true, true, false, Dt));
        }

        [Fact]
        public void Hysteresis_BetweenExitAndEnter_KeepsState()
        {
            var t = new TiltPour();
            t.Update(120f, true, false, false, Dt);
            Assert.Equal(None, Step(t, 80f, true, true, false, 50)); // between 60 and 100: still tilted
            Assert.True(t.Tilted);
            Assert.Equal(None, Step(t, 80f, true, true, false, 50));
        }

        [Fact]
        public void DirectMode_PoursOnlyWithTarget()
        {
            var t = new TiltPour();
            Assert.Equal(None, Step(t, 120f, false, false, false, 50));
            Assert.Equal(Interact, Step(t, 120f, false, false, true, 5));
            Assert.Equal(None, Step(t, 120f, false, false, true, 100));
        }

        [Fact]
        public void NewTilt_CanPourAgain()
        {
            var t = new TiltPour();
            Assert.Equal(Interact, t.Update(120f, false, false, true, Dt));
            t.Update(20f, false, false, true, Dt);
            Assert.Equal(Interact, Step(t, 120f, false, false, true, 30));
        }
    }

    public class FlickThrowTests
    {
        const float Dt = 1f / 72f;

        [Fact]
        public void FastRelease_Throws()
        {
            var f = new FlickThrow();
            for (var i = 0; i < 10; i++) Assert.False(f.Update(1f, 0.2f, Dt));
            for (var i = 0; i < 8; i++) Assert.False(f.Update(1f, 3f, Dt));
            Assert.True(f.Update(0f, 2.5f, Dt));
        }

        [Fact]
        public void SlowRelease_DoesNotThrow()
        {
            var f = new FlickThrow();
            for (var i = 0; i < 20; i++) f.Update(1f, 0.3f, Dt);
            Assert.False(f.Update(0f, 0.3f, Dt));
        }

        [Fact]
        public void ReleaseShortlyAfterTheSwing_UsesThePeak()
        {
            var f = new FlickThrow { Window = 0.15f };
            for (var i = 0; i < 5; i++) f.Update(1f, 3f, Dt);
            // the hand slows down while opening, within the window
            for (var i = 0; i < 5; i++) Assert.False(f.Update(1f, 0.5f, Dt));
            Assert.True(f.Update(0f, 0.4f, Dt));
        }

        [Fact]
        public void ReleaseLongAfterTheSwing_DoesNotThrow()
        {
            var f = new FlickThrow { Window = 0.15f };
            for (var i = 0; i < 5; i++) f.Update(1f, 3f, Dt);
            for (var i = 0; i < 40; i++) f.Update(1f, 0.2f, Dt);
            Assert.False(f.Update(0f, 0.2f, Dt));
        }

        [Fact]
        public void FastMotionWithoutGrip_DoesNotThrow()
        {
            var f = new FlickThrow();
            for (var i = 0; i < 20; i++) Assert.False(f.Update(0f, 4f, Dt));
        }

        [Fact]
        public void GripHysteresis_PartialOpeningDoesNotRelease()
        {
            var f = new FlickThrow();
            for (var i = 0; i < 5; i++) f.Update(1f, 3f, Dt);
            Assert.False(f.Update(0.5f, 3f, Dt)); // between 0.35 and 0.6: still gripped
            Assert.True(f.Gripped);
            Assert.True(f.Update(0.2f, 3f, Dt));
        }
    }

    public class ButtonPulseTests
    {
        [Fact]
        public void Idle_IsUp()
        {
            var p = new ButtonPulse();
            for (var i = 0; i < 5; i++) Assert.False(p.Tick());
        }

        [Fact]
        public void Request_HoldsThenReleases()
        {
            var p = new ButtonPulse { HoldFrames = 2, ReleaseFrames = 2 };
            p.Request();
            Assert.True(p.Tick());
            Assert.True(p.Tick());
            Assert.False(p.Tick());
            Assert.False(p.Tick());
            Assert.False(p.Tick());
        }

        [Fact]
        public void TwoRequests_GiveTwoSeparatePresses()
        {
            var p = new ButtonPulse { HoldFrames = 2, ReleaseFrames = 2 };
            p.Request();
            p.Request();
            var seq = new bool[8];
            for (var i = 0; i < seq.Length; i++) seq[i] = p.Tick();
            Assert.Equal(new[] { true, true, false, false, true, true, false, false }, seq);
        }

        [Fact]
        public void SingleFrameHold_Works()
        {
            var p = new ButtonPulse { HoldFrames = 1, ReleaseFrames = 1 };
            p.Request();
            p.Request();
            var seq = new bool[4];
            for (var i = 0; i < seq.Length; i++) seq[i] = p.Tick();
            Assert.Equal(new[] { true, false, true, false }, seq);
        }
    }
}
