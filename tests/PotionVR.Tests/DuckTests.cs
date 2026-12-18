using PotionVR.Input;
using Xunit;

namespace PotionVR.Tests
{
    public class DuckTests
    {
        static void Run(Duck d, float trigger, int frames, bool allowed = true)
        {
            for (var i = 0; i < frames; i++)
                d.Update(trigger, allowed, 0.016f);
        }

        [Fact]
        public void Standing_ByDefault()
        {
            var d = new Duck();
            Assert.Equal(0f, d.Update(0f, true, 0.016f));
            Assert.False(d.Held);
        }

        [Fact]
        public void Toggle_PullDucks_ReleaseStaysDown_NextPullStandsUp()
        {
            var d = new Duck();
            Run(d, 1f, 3);
            Assert.True(d.Held);
            Run(d, 0f, 30);
            Assert.True(d.Held);
            Assert.Equal(0.7f, d.Offset, 4);
            Run(d, 1f, 3);
            Assert.False(d.Held);
            Run(d, 0f, 30);
            Assert.Equal(0f, d.Offset);
        }

        [Fact]
        public void Toggle_HoldingTheTriggerTogglesOnlyOnce()
        {
            var d = new Duck();
            Run(d, 1f, 100);
            Assert.True(d.Held);
        }

        [Fact]
        public void Hysteresis_RestingFingerAndHalfPullDoNotToggle()
        {
            var d = new Duck();
            Run(d, 0.05f, 10); // resting finger
            Run(d, 0.5f, 10);  // not past On
            Assert.False(d.Held);
            Run(d, 0.7f, 2);
            Assert.True(d.Held);
            Run(d, 0.45f, 5); // still pulled (above Off): no new edge
            Run(d, 0.7f, 2);
            Assert.True(d.Held);
            Run(d, 0.2f, 2);  // released
            Run(d, 0.7f, 2);  // second pull
            Assert.False(d.Held);
        }

        [Fact]
        public void Hold_DucksWhileHeld()
        {
            var d = new Duck { Toggle = false };
            Run(d, 1f, 30);
            Assert.True(d.Held);
            Assert.Equal(0.7f, d.Offset, 4);
            Run(d, 0f, 30);
            Assert.False(d.Held);
            Assert.Equal(0f, d.Offset);
        }

        [Fact]
        public void EasesDownOverSeconds()
        {
            var d = new Duck { Height = 0.7f, Seconds = 0.15f };
            var first = d.Update(1f, true, 0.05f);
            Assert.True(first > 0f && first < 0.7f);
            var second = d.Update(1f, true, 0.05f);
            Assert.True(second > first);
            d.Update(1f, true, 0.1f);
            Assert.Equal(0.7f, d.Offset, 4);
        }

        [Fact]
        public void NotAllowed_StandsUp_AndATriggerHeldThroughAMenuDoesNotToggleAfterwards()
        {
            var d = new Duck();
            Run(d, 1f, 20);
            Run(d, 0f, 2);
            Assert.True(d.Held);
            Run(d, 1f, 20, allowed: false); // menu opened, trigger pulled there
            Assert.False(d.Held);
            Assert.Equal(0f, d.Offset);
            Run(d, 1f, 5); // back in gameplay, still held: no new pull
            Assert.False(d.Held);
        }

        [Fact]
        public void Easing_IsMonotonicAndSmooth()
        {
            var d = new Duck { Seconds = 1f };
            var last = 0f;
            for (var i = 0; i < 10; i++)
            {
                var o = d.Update(1f, true, 0.1f);
                Assert.True(o >= last);
                last = o;
            }
            var e = new Duck { Seconds = 1f, Height = 1f };
            Assert.True(e.Update(1f, true, 0.1f) < 0.1f);
        }

        [Fact]
        public void Reset_StandsAtOnce()
        {
            var d = new Duck();
            Run(d, 1f, 20);
            d.Reset();
            Assert.Equal(0f, d.Offset);
        }
    }
}
