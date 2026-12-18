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
        /// <summary>The aiming hand's trigger is pressed (also sent as West): interact, or click with the laser.</summary>
        public bool Interact;
        /// <summary>The main hand aims (its laser is the live one); false: the off hand.</summary>
        public bool AimMain;
    }

    /// <summary>Where the player is: the sticks and some buttons mean different things.</summary>
    public enum PadContext
    {
        /// <summary>Walking around the lab.</summary>
        Gameplay,
        /// <summary>A menu (pause, settings, dialogs).</summary>
        Menu,
        /// <summary>The skills board: a menu whose zoom is on the main stick.</summary>
        SkillsBoard,
    }

    public sealed class MapperSettings
    {
        public bool SnapTurn = true;
        public float SnapDegrees = 30f;
        public float SmoothDegreesPerSecond = 120f;
        public bool LeftHanded;
        public float Deadzone = 0.15f;
        public float RecenterHoldSeconds = 1f;
        /// <summary>The stick must be within this deflection while its click is held for a recenter or a tap.</summary>
        public float RecenterMaxStick = 0.5f;
        /// <summary>A main stick click released within this time is a tap (skills board).</summary>
        public float TapSeconds = 0.5f;
    }

    /// <summary>
    /// Maps VR controllers onto the game's own gamepad layout, so every game action works with no game code changed.
    ///
    /// Game gamepad layout (from its input asset): Move=left stick, Sprint=left stick press, Jump=South, Interact=West,
    /// Drop=East, Undo=North, PotionConfirm=right trigger, Zoom=left trigger, previous/next bottle=shoulders,
    /// Skills=Select, Pause=Start. Menus: Navigate=sticks/dpad, Submit=South, Cancel=East. Skills board zoom=triggers.
    ///
    /// VR layout (right-handed; mirrored for left-handed), see CONTROLS.md:
    ///   left stick: move · left stick click: sprint · X / Y: previous / next bottle · menu: pause
    ///   right stick X: turn · right stick down: undo · right stick click: tap = skills board, hold 1 s = recenter
    ///   either trigger: interact at that hand's laser (the hand whose trigger moved last aims)
    ///   A: jump / submit · B: duck (Duck.cs, wired in VRMod) / cancel in menus · right grip: raise/pour (row mode)
    ///   skills board: right stick up / down zooms
    /// Gestures on top (Gestures.cs, Hands/HandGestures.cs, Hands/PotionBelt.cs) use the grips.
    /// </summary>
    public sealed class ControlMapper
    {
        /// <summary>A trigger past this (a finger starting to pull) makes that hand the aiming one.</summary>
        public const float AimTouch = 0.15f;
        /// <summary>Frames an interact waits after the aim changed hands, so the game sees the new aim first.</summary>
        public const int SettleFrames = 2;

        readonly MapperSettings _s;
        bool _turnArmed = true;
        bool _mainDown, _offDown, _mainTouch, _offTouch;
        bool _aimMain = true;
        int _settle;
        bool _undoArmed = true;
        float _recenterHeld;
        bool _recenterFired;
        float _clickHeld;
        bool _clickWasDown, _clickPushed;
        int _selectFrames;

        public ControlMapper(MapperSettings settings) => _s = settings;

        /// <summary>The main hand aims (as of the last <see cref="Map"/>).</summary>
        public bool AimMain => _aimMain;

        /// <param name="main">The dominant hand (right unless left-handed).</param>
        /// <param name="off">The other hand.</param>
        /// <param name="inGameplay">False in menus/pause: sticks navigate instead of turning.</param>
        public PadOut Map(PadIn main, PadIn off, bool inGameplay, float deltaTime) =>
            Map(main, off, inGameplay ? PadContext.Gameplay : PadContext.Menu, deltaTime);

        public PadOut Map(PadIn main, PadIn off, PadContext context, float deltaTime)
        {
            var o = new PadOut();
            var gameplay = context == PadContext.Gameplay;

            // Movement and menu navigation: off-hand stick.
            Dead(off.StickX, off.StickY, _s.Deadzone, out o.LeftX, out o.LeftY);
            if (off.StickClick) o.Buttons |= PadButton.LeftStick;

            Dead(main.StickX, main.StickY, _s.Deadzone, out var mx, out var my);
            if (gameplay)
            {
                o.Turn = Turn(mx, deltaTime);
                // Undo on the main stick pushed down: one step per push.
                if (_undoArmed && my < -0.7f && Math.Abs(my) > Math.Abs(mx))
                {
                    o.Buttons |= PadButton.North;
                    _undoArmed = false;
                }
                else if (Math.Abs(my) < 0.3f)
                    _undoArmed = true;
            }
            else
            {
                if (context == PadContext.SkillsBoard)
                {
                    // The board zooms on the triggers (BoardZoomIn/Out); in VR the triggers click, so the stick zooms.
                    o.RightX = mx;
                    o.RightTrigger = Math.Max(0f, my);
                    o.LeftTrigger = Math.Max(0f, -my);
                }
                else
                {
                    // Menus: the main stick navigates too (the game binds the right stick to Navigate).
                    o.RightX = mx;
                    o.RightY = my;
                }
                // Disarm until the stick is back near the centre, so a stick still held when a menu closes does not
                // snap-turn or undo the moment gameplay resumes.
                _turnArmed = false;
                _undoArmed = false;
            }

            Triggers(main.Trigger, off.Trigger);
            o.AimMain = _aimMain;
            o.Interact = (_aimMain ? _mainDown : _offDown) && _settle == 0;
            if (o.Interact)
                o.Buttons |= PadButton.West;

            if (context != PadContext.SkillsBoard)
                o.RightTrigger = main.Grip; // row mode: raise / pour (the belt zeroes it)
            if (main.Primary) o.Buttons |= PadButton.South;
            if (main.Secondary && !gameplay) o.Buttons |= PadButton.East; // in the lab B ducks
            if (gameplay)
            {
                if (off.Primary) o.Buttons |= PadButton.LeftShoulder;
                if (off.Secondary) o.Buttons |= PadButton.RightShoulder;
            }
            if (off.Menu || main.Menu) o.Buttons |= PadButton.Start;

            StickClick(main, context, deltaTime, ref o);
            return o;
        }

        /// <summary>Both triggers: pressed with hysteresis; the hand whose trigger starts moving takes the aim.</summary>
        void Triggers(float main, float off)
        {
            _mainDown = _mainDown ? main > 0.35f : main > 0.6f;
            _offDown = _offDown ? off > 0.35f : off > 0.6f;
            var mainTouch = main > AimTouch;
            var offTouch = off > AimTouch;
            var aim = _aimMain;
            if (mainTouch && !_mainTouch) aim = true;
            else if (offTouch && !_offTouch) aim = false;
            _mainTouch = mainTouch;
            _offTouch = offTouch;
            if (_settle > 0)
                _settle--;
            if (aim != _aimMain)
            {
                _aimMain = aim;
                _settle = SettleFrames;
            }
        }

        /// <summary>
        /// Main stick click: a tap (released within TapSeconds, stick centred) opens or closes the skills board; held
        /// with the stick centred it recenters. Pushing the stick hard (turning, undo) often clicks it as well; that does
        /// neither.
        /// </summary>
        void StickClick(in PadIn main, PadContext context, float deltaTime, ref PadOut o)
        {
            var centred = main.StickX * main.StickX + main.StickY * main.StickY < _s.RecenterMaxStick * _s.RecenterMaxStick;
            if (main.StickClick)
            {
                if (!_clickWasDown)
                {
                    _clickHeld = 0f;
                    _clickPushed = false;
                }
                _clickHeld += deltaTime;
                if (!centred)
                    _clickPushed = true;
            }
            else if (_clickWasDown && !_clickPushed && !_recenterFired && _clickHeld <= _s.TapSeconds
                     && context != PadContext.Menu)
                _selectFrames = 2;
            _clickWasDown = main.StickClick;

            if (_selectFrames > 0)
            {
                _selectFrames--;
                o.Buttons |= PadButton.Select;
            }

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
