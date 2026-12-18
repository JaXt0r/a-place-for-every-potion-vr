using PotionVR.Input;
using Xunit;

namespace PotionVR.Tests
{
    public class DuckTests
    {
        [Fact]
        public void Standing_ByDefault()
        {
            var d = new Duck();
            Assert.Equal(0f, d.Update(0f, true, 0.016f));
            Assert.False(d.Held);
        }

        [Fact]
        public void StickDown_EasesDownOverSeconds()
        {
            var d = new Duck { Height = 0.7f, Seconds = 0.15f };
            var first = d.Update(-1f, true, 0.05f);
            Assert.True(d.Held);
            Assert.True(first > 0f && first < 0.7f);
            var second = d.Update(-1f, true, 0.05f);
            Assert.True(second > first);
            d.Update(-1f, true, 0.1f);
            Assert.Equal(0.7f, d.Offset, 4);
        }

        [Fact]
        public void Hysteresis_HalfwayStickKeepsDucking()
        {
            var d = new Duck();
            d.Update(-0.5f, true, 0.016f);
            Assert.False(d.Held); // not far enough to start
            d.Update(-0.8f, true, 0.016f);
            Assert.True(d.Held);
            d.Update(-0.4f, true, 0.016f);
            Assert.True(d.Held); // still beyond -Off
            d.Update(-0.2f, true, 0.016f);
            Assert.False(d.Held);
        }

        [Fact]
        public void Release_StandsUpAgain()
        {
            var d = new Duck();
            for (var i = 0; i < 20; i++) d.Update(-1f, true, 0.016f);
            for (var i = 0; i < 20; i++) d.Update(0f, true, 0.016f);
            Assert.Equal(0f, d.Offset);
        }

        [Fact]
        public void NotAllowed_StandsUp()
        {
            var d = new Duck();
            for (var i = 0; i < 20; i++) d.Update(-1f, true, 0.016f);
            d.Update(-1f, false, 0.016f);
            Assert.False(d.Held);
            for (var i = 0; i < 20; i++) d.Update(-1f, false, 0.016f);
            Assert.Equal(0f, d.Offset);
        }

        [Fact]
        public void Easing_IsMonotonicAndSmooth()
        {
            var d = new Duck { Seconds = 1f };
            var last = 0f;
            for (var i = 0; i < 10; i++)
            {
                var o = d.Update(-1f, true, 0.1f);
                Assert.True(o >= last);
                last = o;
            }
            // smoothstep: slow start
            var e = new Duck { Seconds = 1f, Height = 1f };
            Assert.True(e.Update(-1f, true, 0.1f) < 0.1f);
        }

        [Fact]
        public void Reset_StandsAtOnce()
        {
            var d = new Duck();
            for (var i = 0; i < 20; i++) d.Update(-1f, true, 0.016f);
            d.Reset();
            Assert.Equal(0f, d.Offset);
        }
    }
}
