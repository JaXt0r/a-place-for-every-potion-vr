using PotionVR.Input;
using Xunit;

namespace PotionVR.Tests
{
    public class ControlMapperTests
    {
        const float Dt = 1f / 90f;

        static ControlMapper Mapper(MapperSettings s = null) => new(s ?? new MapperSettings());

        static PadIn Stick(float x, float y) => new() { StickX = x, StickY = y };

        static PadOut Play(ControlMapper m, PadIn main = default, PadIn off = default, float dt = Dt) => m.Map(main, off, true, dt);
        static PadOut Menu(ControlMapper m, PadIn main = default, PadIn off = default, float dt = Dt) => m.Map(main, off, false, dt);

        // ---------- deadzone ----------

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(0.1f, 0f)]
        [InlineData(0.15f, 0f)]
        [InlineData(0.1f, 0.1f)] // magnitude 0.141: inside
        public void Deadzone_InsideIsZero(float x, float y)
        {
            ControlMapper.Dead(x, y, 0.15f, out var ox, out var oy);
            Assert.Equal(0f, ox);
            Assert.Equal(0f, oy);
        }

        [Fact]
        public void Deadzone_RescalesFromEdgeToFull()
        {
            ControlMapper.Dead(0.575f, 0f, 0.15f, out var ox, out var oy);
            Assert.Equal(0.5f, ox, 4);
            Assert.Equal(0f, oy);

            ControlMapper.Dead(0f, -1f, 0.15f, out ox, out oy);
            Assert.Equal(0f, ox, 4);
            Assert.Equal(-1f, oy, 4);

            // Just outside starts near zero (no jump).
            ControlMapper.Dead(0.16f, 0f, 0.15f, out ox, out _);
            Assert.InRange(ox, 0f, 0.02f);
        }

        [Fact]
        public void Deadzone_IsRadial_KeepsDirection_ClampsMagnitude()
        {
            // A square-ish stick reaching (1, 1): magnitude clamped to 1, direction kept at 45 degrees.
            ControlMapper.Dead(1f, 1f, 0.15f, out var ox, out var oy);
            Assert.Equal(ox, oy, 5);
            Assert.Equal(1f, (float)System.Math.Sqrt(ox * ox + oy * oy), 4);
        }

        [Fact]
        public void Deadzone_AppliedToMovementStick()
        {
            var m = Mapper();
            var o = Play(m, off: Stick(0.1f, 0.1f));
            Assert.Equal(0f, o.LeftX);
            Assert.Equal(0f, o.LeftY);

            o = Play(m, off: Stick(0f, 1f));
            Assert.Equal(0f, o.LeftX, 4);
            Assert.Equal(1f, o.LeftY, 4);
        }

        [Fact]
        public void Deadzone_FromSettings()
        {
            var m = Mapper(new MapperSettings { Deadzone = 0.5f });
            Assert.Equal(0f, Play(m, off: Stick(0.4f, 0f)).LeftX);
            Assert.Equal(0.5f, Play(m, off: Stick(0.75f, 0f)).LeftX, 4);
        }

        // ---------- snap turn ----------

        [Fact]
        public void SnapTurn_OneStepPerPush()
        {
            var m = Mapper();
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
            // Held: no more steps.
            for (var i = 0; i < 20; i++)
                Assert.Equal(0f, Play(m, Stick(1f, 0f)).Turn);
            // Back to centre, push again.
            Assert.Equal(0f, Play(m, Stick(0f, 0f)).Turn);
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
        }

        [Fact]
        public void SnapTurn_LeftIsNegative()
        {
            var m = Mapper();
            Assert.Equal(-30f, Play(m, Stick(-1f, 0f)).Turn);
        }

        [Fact]
        public void SnapTurn_DegreesFromSettings()
        {
            var m = Mapper(new MapperSettings { SnapDegrees = 45f });
            Assert.Equal(45f, Play(m, Stick(1f, 0f)).Turn);
            Play(m);
            Assert.Equal(-45f, Play(m, Stick(-1f, 0f)).Turn);
        }

        [Fact]
        public void SnapTurn_FiresAbove07AfterDeadzone()
        {
            // 0.7 after rescaling (deadzone 0.15) is 0.745 raw.
            var m = Mapper();
            Assert.Equal(0f, Play(m, Stick(0.74f, 0f)).Turn);
            Assert.Equal(30f, Play(m, Stick(0.76f, 0f)).Turn);
        }

        [Fact]
        public void SnapTurn_RearmHysteresis()
        {
            var m = Mapper();
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
            // Easing off to the middle band (0.3..0.7 after deadzone) does not re-arm.
            Play(m, Stick(0.45f, 0f)); // 0.35 after deadzone
            Assert.Equal(0f, Play(m, Stick(1f, 0f)).Turn);
            // Below 0.3 after deadzone (0.405 raw) re-arms.
            Play(m, Stick(0.35f, 0f)); // 0.235 after deadzone
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
        }

        [Fact]
        public void SnapTurn_DirectReversalNeedsCentre()
        {
            var m = Mapper();
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
            // Flicking straight across passes the centre in reality, but a single sample on the other side must not
            // count unless the stick was seen near the centre.
            Assert.Equal(0f, Play(m, Stick(-1f, 0f)).Turn);
            Play(m, Stick(0f, 0f));
            Assert.Equal(-30f, Play(m, Stick(-1f, 0f)).Turn);
        }

        // ---------- smooth turn ----------

        [Fact]
        public void SmoothTurn_RateTimesDeltaTime()
        {
            var m = Mapper(new MapperSettings { SnapTurn = false, SmoothDegreesPerSecond = 120f });
            Assert.Equal(60f, Play(m, Stick(1f, 0f), dt: 0.5f).Turn, 3);
            Assert.Equal(-12f, Play(m, Stick(-1f, 0f), dt: 0.1f).Turn, 3);
            // Continuous: every frame turns.
            Assert.Equal(60f, Play(m, Stick(1f, 0f), dt: 0.5f).Turn, 3);
        }

        [Fact]
        public void SmoothTurn_ProportionalToDeflection()
        {
            var m = Mapper(new MapperSettings { SnapTurn = false, SmoothDegreesPerSecond = 100f });
            // 0.575 raw is 0.5 after the deadzone.
            Assert.Equal(50f, Play(m, Stick(0.575f, 0f), dt: 1f).Turn, 2);
            Assert.Equal(0f, Play(m, Stick(0.1f, 0f), dt: 1f).Turn);
        }

        [Fact]
        public void Turn_NeverInMenus()
        {
            Assert.Equal(0f, Menu(Mapper(), Stick(1f, 0f)).Turn);
            Assert.Equal(0f, Menu(Mapper(new MapperSettings { SnapTurn = false }), Stick(1f, 0f), dt: 1f).Turn);
        }

        [Fact]
        public void LeavingMenu_WithStickHeld_DoesNotTurnOrSwitchBottle()
        {
            var m = Mapper();
            Menu(m, Stick(1f, 0f));
            Assert.Equal(0f, Play(m, Stick(1f, 0f)).Turn);
            Play(m);
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);

            Menu(m, Stick(0f, 1f));
            Assert.Equal(PadButton.None, Play(m, Stick(0f, 1f)).Buttons & PadButton.RightShoulder);
            Play(m);
            Assert.True(Play(m, Stick(0f, 1f)).Buttons.HasFlag(PadButton.RightShoulder));
        }

        [Fact]
        public void LeavingMenu_WithStickCentred_TurnsOnFirstPush()
        {
            var m = Mapper();
            Menu(m);
            Play(m);
            Assert.Equal(30f, Play(m, Stick(1f, 0f)).Turn);
        }

        // ---------- bottle selection vs menu navigation ----------

        [Fact]
        public void Gameplay_MainStickUpDown_SelectsBottleOncePerPush()
        {
            var m = Mapper();
            var o = Play(m, Stick(0f, 1f));
            Assert.True(o.Buttons.HasFlag(PadButton.RightShoulder));
            Assert.False(o.Buttons.HasFlag(PadButton.LeftShoulder));
            // The stick itself does not reach the game in gameplay.
            Assert.Equal(0f, o.RightX);
            Assert.Equal(0f, o.RightY);
            Assert.Equal(0f, o.Turn);

            Assert.False(Play(m, Stick(0f, 1f)).Buttons.HasFlag(PadButton.RightShoulder));
            Play(m);
            o = Play(m, Stick(0f, -1f));
            Assert.True(o.Buttons.HasFlag(PadButton.LeftShoulder));
            Assert.False(o.Buttons.HasFlag(PadButton.RightShoulder));
        }

        [Fact]
        public void Gameplay_BottleSelect_Hysteresis()
        {
            var m = Mapper();
            Assert.True(Play(m, Stick(0f, 1f)).Buttons.HasFlag(PadButton.RightShoulder));
            Play(m, Stick(0f, 0.45f)); // 0.35 after deadzone: still in the band
            Assert.False(Play(m, Stick(0f, 1f)).Buttons.HasFlag(PadButton.RightShoulder));
            Play(m, Stick(0f, 0.35f)); // below 0.3: re-arms
            Assert.True(Play(m, Stick(0f, 1f)).Buttons.HasFlag(PadButton.RightShoulder));
        }

        [Fact]
        public void Gameplay_DiagonalPush_TurnsButDoesNotSelectBottle()
        {
            var m = Mapper();
            var o = Play(m, Stick(1f, 0.9f));
            Assert.Equal(30f, o.Turn);
            Assert.Equal(PadButton.None, o.Buttons & (PadButton.LeftShoulder | PadButton.RightShoulder));
        }

        [Fact]
        public void Menu_MainStick_IsRightStick()
        {
            var m = Mapper();
            var o = Menu(m, Stick(0f, 1f));
            Assert.Equal(1f, o.RightY, 4);
            Assert.Equal(0f, o.RightX, 4);
            Assert.Equal(PadButton.None, o.Buttons);
            o = Menu(m, Stick(-1f, 0f));
            Assert.Equal(-1f, o.RightX, 4);
        }

        [Fact]
        public void Menu_OffStick_StillMovesLeftStick()
        {
            var o = Menu(Mapper(), off: Stick(0f, -1f));
            Assert.Equal(-1f, o.LeftY, 4);
        }

        // ---------- trigger (Interact) ----------

        static PadIn Trigger(float v) => new() { Trigger = v };

        [Fact]
        public void Trigger_Hysteresis()
        {
            var m = Mapper();
            Assert.False(Play(m, Trigger(0.5f)).Buttons.HasFlag(PadButton.West));
            Assert.False(Play(m, Trigger(0.6f)).Buttons.HasFlag(PadButton.West));
            Assert.True(Play(m, Trigger(0.65f)).Buttons.HasFlag(PadButton.West));
            // Held down to 0.36: stays pressed.
            Assert.True(Play(m, Trigger(0.4f)).Buttons.HasFlag(PadButton.West));
            Assert.True(Play(m, Trigger(0.36f)).Buttons.HasFlag(PadButton.West));
            // Released below 0.35.
            Assert.False(Play(m, Trigger(0.3f)).Buttons.HasFlag(PadButton.West));
            // Must pass 0.6 again.
            Assert.False(Play(m, Trigger(0.5f)).Buttons.HasFlag(PadButton.West));
            Assert.True(Play(m, Trigger(1f)).Buttons.HasFlag(PadButton.West));
        }

        [Fact]
        public void Trigger_OffHand_DoesNothing()
        {
            var o = Play(Mapper(), off: Trigger(1f));
            Assert.Equal(PadButton.None, o.Buttons);
            Assert.Equal(0f, o.RightTrigger);
        }

        [Fact]
        public void Trigger_WorksInMenusToo()
        {
            Assert.True(Menu(Mapper(), Trigger(1f)).Buttons.HasFlag(PadButton.West));
        }

        // ---------- buttons ----------

        [Fact]
        public void Grip_IsAnalogRightTrigger()
        {
            var o = Play(Mapper(), new PadIn { Grip = 0.42f });
            Assert.Equal(0.42f, o.RightTrigger);
            Assert.Equal(0f, o.LeftTrigger);
            Assert.Equal(PadButton.None, o.Buttons);
        }

        [Theory]
        [InlineData(true, false, false, false, PadButton.South)]  // A: jump / submit
        [InlineData(false, true, false, false, PadButton.East)]   // B: drop / cancel
        [InlineData(false, false, true, false, PadButton.North)]  // X: undo
        [InlineData(false, false, false, true, PadButton.Select)] // Y: skills board
        public void FaceButtons(bool mainPrimary, bool mainSecondary, bool offPrimary, bool offSecondary, PadButton expected)
        {
            var main = new PadIn { Primary = mainPrimary, Secondary = mainSecondary };
            var off = new PadIn { Primary = offPrimary, Secondary = offSecondary };
            Assert.Equal(expected, Play(Mapper(), main, off).Buttons);
            Assert.Equal(expected, Menu(Mapper(), main, off).Buttons);
        }

        [Fact]
        public void MenuButton_EitherHand_IsStart()
        {
            Assert.Equal(PadButton.Start, Play(Mapper(), new PadIn { Menu = true }).Buttons);
            Assert.Equal(PadButton.Start, Play(Mapper(), off: new PadIn { Menu = true }).Buttons);
            Assert.Equal(PadButton.Start, Menu(Mapper(), off: new PadIn { Menu = true }).Buttons);
        }

        [Fact]
        public void OffStickClick_IsSprint()
        {
            Assert.Equal(PadButton.LeftStick, Play(Mapper(), off: new PadIn { StickClick = true }).Buttons);
        }

        [Fact]
        public void MainStickClick_IsNotAGameButton()
        {
            Assert.Equal(PadButton.None, Play(Mapper(), new PadIn { StickClick = true }).Buttons);
        }

        [Fact]
        public void ButtonsCombine()
        {
            var o = Play(Mapper(), new PadIn { Primary = true, Trigger = 1f }, new PadIn { StickClick = true, Primary = true });
            Assert.Equal(PadButton.South | PadButton.West | PadButton.LeftStick | PadButton.North, o.Buttons);
        }

        [Fact]
        public void IdleInput_IsNeutral()
        {
            var o = Play(Mapper());
            Assert.Equal(PadButton.None, o.Buttons);
            Assert.Equal(0f, o.LeftX);
            Assert.Equal(0f, o.LeftY);
            Assert.Equal(0f, o.RightX);
            Assert.Equal(0f, o.RightY);
            Assert.Equal(0f, o.RightTrigger);
            Assert.Equal(0f, o.Turn);
            Assert.False(o.Recenter);
        }

        [Fact]
        public void PadButtonBits_MatchUnityGamepadButton()
        {
            // UnityEngine.InputSystem.LowLevel.GamepadButton bit indices; the virtual gamepad sends these raw.
            Assert.Equal(1u << 4, (uint)PadButton.North);
            Assert.Equal(1u << 5, (uint)PadButton.East);
            Assert.Equal(1u << 6, (uint)PadButton.South);
            Assert.Equal(1u << 7, (uint)PadButton.West);
            Assert.Equal(1u << 8, (uint)PadButton.LeftStick);
            Assert.Equal(1u << 10, (uint)PadButton.LeftShoulder);
            Assert.Equal(1u << 11, (uint)PadButton.RightShoulder);
            Assert.Equal(1u << 12, (uint)PadButton.Start);
            Assert.Equal(1u << 13, (uint)PadButton.Select);
        }

        // ---------- recenter ----------

        [Fact]
        public void Recenter_AfterHoldingMainStickClick_Once()
        {
            var m = Mapper(); // 1 s
            var click = new PadIn { StickClick = true };
            for (var i = 0; i < 3; i++)
                Assert.False(Play(m, click, dt: 0.25f).Recenter);
            Assert.True(Play(m, click, dt: 0.25f).Recenter);
            // Still held: no repeat.
            for (var i = 0; i < 10; i++)
                Assert.False(Play(m, click, dt: 0.25f).Recenter);
            // Release and hold again: fires again after the full hold.
            Assert.False(Play(m, dt: 0.25f).Recenter);
            for (var i = 0; i < 3; i++)
                Assert.False(Play(m, click, dt: 0.25f).Recenter);
            Assert.True(Play(m, click, dt: 0.25f).Recenter);
        }

        [Fact]
        public void Recenter_ShortTapsDoNotAccumulate()
        {
            var m = Mapper();
            var click = new PadIn { StickClick = true };
            for (var i = 0; i < 10; i++)
            {
                Assert.False(Play(m, click, dt: 0.5f).Recenter);
                Assert.False(Play(m, dt: 0.5f).Recenter);
            }
        }

        [Fact]
        public void Recenter_NotWhileStickPushed_DuckingClicksDoNotRecenter()
        {
            // A stick pushed hard down (duck) often clicks too: no recenter however long it is held.
            var m = Mapper();
            var pushedAndClicked = new PadIn { StickClick = true, StickY = -1f };
            for (var i = 0; i < 20; i++)
                Assert.False(Play(m, pushedAndClicked, dt: 0.25f).Recenter);
        }

        [Fact]
        public void Recenter_CountsOnlyCentredTime()
        {
            var m = Mapper(); // 1 s
            var pushed = new PadIn { StickClick = true, StickX = 0.9f };
            var centred = new PadIn { StickClick = true, StickX = 0.1f };
            for (var i = 0; i < 3; i++)
                Assert.False(Play(m, centred, dt: 0.25f).Recenter); // 0.75 s centred
            Assert.False(Play(m, pushed, dt: 0.25f).Recenter);      // pushed: count restarts
            for (var i = 0; i < 3; i++)
                Assert.False(Play(m, centred, dt: 0.25f).Recenter);
            Assert.True(Play(m, centred, dt: 0.25f).Recenter);
        }

        [Fact]
        public void Recenter_HoldTimeFromSettings_AndWorksInMenus()
        {
            var m = Mapper(new MapperSettings { RecenterHoldSeconds = 0.5f });
            var click = new PadIn { StickClick = true };
            Assert.False(Menu(m, click, dt: 0.25f).Recenter);
            Assert.True(Menu(m, click, dt: 0.25f).Recenter);
        }

        [Fact]
        public void Recenter_OffHandClickDoesNotRecenter()
        {
            var m = Mapper();
            for (var i = 0; i < 10; i++)
                Assert.False(Play(m, off: new PadIn { StickClick = true }, dt: 0.5f).Recenter);
        }

        // ---------- left-handed ----------

        /// <summary>Hand roles as the mod assigns them (VRMod.MapControls): the mapper sees "main" and "off".</summary>
        static PadOut MapHands(ControlMapper m, MapperSettings s, PadIn left, PadIn right, bool gameplay = true) =>
            s.LeftHanded ? m.Map(left, right, gameplay, Dt) : m.Map(right, left, gameplay, Dt);

        [Fact]
        public void LeftHanded_SwapsRoles()
        {
            var s = new MapperSettings { LeftHanded = true };
            var m = Mapper(s);
            var left = new PadIn { Trigger = 1f, Primary = true, StickX = 1f };
            var right = new PadIn { StickY = 1f, Primary = true, StickClick = true };
            var o = MapHands(m, s, left, right);
            // Left hand is main: trigger interacts, its primary is A (South), its stick turns.
            Assert.True(o.Buttons.HasFlag(PadButton.West));
            Assert.True(o.Buttons.HasFlag(PadButton.South));
            Assert.Equal(30f, o.Turn);
            // Right hand is off: its stick moves, its primary is X (undo), its click sprints.
            Assert.Equal(1f, o.LeftY, 4);
            Assert.True(o.Buttons.HasFlag(PadButton.North));
            Assert.True(o.Buttons.HasFlag(PadButton.LeftStick));
        }

        [Fact]
        public void RightHanded_Default()
        {
            var s = new MapperSettings();
            var m = Mapper(s);
            var o = MapHands(m, s, new PadIn { StickY = 1f, Trigger = 1f }, new PadIn { StickX = -1f });
            Assert.Equal(1f, o.LeftY, 4);
            Assert.False(o.Buttons.HasFlag(PadButton.West));
            Assert.Equal(-30f, o.Turn);
        }
    }
}
