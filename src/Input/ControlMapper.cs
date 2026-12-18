using System;

namespace PotionVR.Input
{
    /// <summary>Plain controller values (no Unity types, so the mapping can be unit-tested outside the game).</summary>
    public struct PadIn
    {
        public float StickX, StickY, Trigger, Grip;
        public bool Primary, Secondary, StickClick, Menu;
    }

    /// <summary>Gamepad button bits, as in UnityEngine.InputSystem.LowLevel.GamepadButton.</summary>
    [Flags]
    public enum PadButton : uint
    {
        None = 0,
        DpadUp = 1 << 0, DpadDown = 1 << 1, DpadLeft = 1 << 2, DpadRight = 1 << 3,
        North = 1 << 4, East = 1 << 5, South = 1 << 6, West = 1 << 7,
        LeftStick = 1 << 8, RightStick = 1 << 9,
        LeftShoulder = 1 << 10, RightShoulder = 1 << 11,
        Start = 1 << 12, Select = 1 << 13,
    }

    /// <summary>What the virtual gamepad should report this frame, plus the VR-only actions.</summary>
    public struct PadOut
    {
        public PadButton Buttons;
        public float LeftX, LeftY, RightX, RightY, LeftTrigger, RightTrigger;
        /// <summary>Degrees to turn the player this frame (snap or smooth).</summary>
        public float Turn;
        public bool Recenter;
    }

    public sealed class MapperSettings
    {
        public bool SnapTurn = true;
        public float SnapDegrees = 30f;
        public float SmoothDegreesPerSecond = 120f;
        public bool LeftHanded;
        public float Deadzone = 0.15f;
        public float RecenterHoldSeconds = 1f;
        /// <summary>The stick must be within this deflection while its click is held for a recenter.</summary>
        public float RecenterMaxStick = 0.5f;
    }

    /// <summary>
    /// Maps VR controllers onto the game's own gamepad layout, so every game action works with no game code changed.
    ///
    /// Game gamepad layout (from its input asset): Move=left stick, Sprint=left stick press, Jump=South, Interact=West,
    /// Drop=East, Undo=North, PotionConfirm=right trigger, Zoom=left trigger, previous/next bottle=shoulders,
    /// Skills=Select, Pause=Start. Menus: Navigate=sticks/dpad, Submit=South, Cancel=East.
    ///
    /// VR layout (right-handed; mirrored for left-handed):
    ///   left stick: move · left stick click: sprint · right stick X: turn · right stick Y: next/previous bottle
    ///   right trigger: grab/place (Interact) · right grip: raise/pour (PotionConfirm)
    ///   A: jump/submit · B: drop/cancel · X: undo · Y: skills board · menu: pause · hold right stick click: recenter
    /// Gestures on top (see Gestures.cs, Hands/HandGestures.cs): tilt the off hand's bottles to raise/pour, swing the
    /// off hand with its grip closed and open it to throw the selected bottle. Aiming follows the main controller.
    /// </summary>
    public sealed class ControlMapper
    {
        readonly MapperSettings _s;
        bool _turnArmed = true;
        bool _interactDown;
        bool _bottleArmed = true;
        float _recenterHeld;
        bool _recenterFired;

        public ControlMapper(MapperSettings settings) => _s = settings;

        /// <param name="main">The dominant hand (right unless left-handed).</param>
        /// <param name="off">The other hand.</param>
        /// <param name="inGameplay">False in menus/pause: sticks navigate instead of turning.</param>
        public PadOut Map(PadIn main, PadIn off, bool inGameplay, float deltaTime)
        {
            var o = new PadOut();

            // Movement and menu navigation: off-hand stick.
            Dead(off.StickX, off.StickY, _s.Deadzone, out o.LeftX, out o.LeftY);
            if (off.StickClick) o.Buttons |= PadButton.LeftStick;

            Dead(main.StickX, main.StickY, _s.Deadzone, out var mx, out var my);
            if (inGameplay)
            {
                o.Turn = Turn(mx, deltaTime);
                // Bottle selection on the main stick's vertical axis: one step per push.
                if (_bottleArmed && Math.Abs(my) > 0.7f && Math.Abs(my) > Math.Abs(mx))
                {
                    o.Buttons |= my > 0 ? PadButton.RightShoulder : PadButton.LeftShoulder;
                    _bottleArmed = false;
                }
                else if (Math.Abs(my) < 0.3f)
                    _bottleArmed = true;
            }
            else
            {
                // Menus: the main stick navigates too (the game binds the right stick to Navigate).
                o.RightX = mx;
                o.RightY = my;
                // Disarm until the stick is back near the centre, so a stick still held when a menu closes does not
                // snap-turn or switch bottles the moment gameplay resumes.
                _turnArmed = false;
                _bottleArmed = false;
            }

            // Trigger with hysteresis so a half-pressed trigger does not chatter.
            if (_interactDown ? main.Trigger > 0.35f : main.Trigger > 0.6f)
            {
                _interactDown = true;
                o.Buttons |= PadButton.West;
            }
            else
                _interactDown = false;

            o.RightTrigger = main.Grip;
            if (main.Primary) o.Buttons |= PadButton.South;
            if (main.Secondary) o.Buttons |= PadButton.East;
            if (off.Primary) o.Buttons |= PadButton.North;
            if (off.Secondary) o.Buttons |= PadButton.Select;
            if (off.Menu || main.Menu) o.Buttons |= PadButton.Start;

            // Recenter: hold the main stick click with the stick centred. Pushing the stick hard (ducking, turning) often
            // clicks it as well; that must not recenter.
            var centred = main.StickX * main.StickX + main.StickY * main.StickY < _s.RecenterMaxStick * _s.RecenterMaxStick;
            if (main.StickClick && centred)
            {
                _recenterHeld += deltaTime;
                if (!_recenterFired && _recenterHeld >= _s.RecenterHoldSeconds)
                {
                    o.Recenter = true;
                    _recenterFired = true;
                }
            }
            else if (!main.StickClick)
            {
                _recenterHeld = 0f;
                _recenterFired = false;
            }
            else
                _recenterHeld = 0f; // clicked while pushed: start counting again once centred

            return o;
        }

        float Turn(float x, float dt)
        {
            if (!_s.SnapTurn)
                return x * _s.SmoothDegreesPerSecond * dt;
            if (_turnArmed && Math.Abs(x) > 0.7f)
            {
                _turnArmed = false;
                return Math.Sign(x) * _s.SnapDegrees;
            }
            if (Math.Abs(x) < 0.3f)
                _turnArmed = true;
            return 0f;
        }

        /// <summary>Radial deadzone, rescaled so output starts at 0 just outside it.</summary>
        public static void Dead(float x, float y, float deadzone, out float ox, out float oy)
        {
            var m = (float)Math.Sqrt(x * x + y * y);
            if (m <= deadzone)
            {
                ox = oy = 0f;
                return;
            }
            var scaled = Math.Min(1f, (m - deadzone) / (1f - deadzone));
            ox = x / m * scaled;
            oy = y / m * scaled;
        }
    }
}
