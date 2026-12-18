using System;

namespace PotionVR.Input
{
    /// <summary>
    /// Tilt the off hand (the bottles) to pour. The game pours with its PotionConfirm action: in "Raise" pour mode the
    /// first press lifts the selected bottle, and a press with a pourable target aimed at pours it (a press with no
    /// target lowers it again); in "Direct" mode a press pours straight at the aimed target.
    ///
    /// Tilting past <see cref="EnterDegrees"/> lifts the bottle (Raise mode) and pours once as soon as the aim offers a
    /// target. Straightening the hand below <see cref="ExitDegrees"/> lowers a bottle this gesture lifted, if nothing
    /// was poured and nothing pourable is aimed at (a press then would pour).
    /// </summary>
    public sealed class TiltPour
    {
        public float EnterDegrees = 100f;
        public float ExitDegrees = 60f;
        /// <summary>Minimum time between presses, so the game sees each one.</summary>
        public float PressGap = 0.25f;

        bool _tilted, _weRaised, _poured;
        float _cooldown;

        public bool Tilted => _tilted;

        /// <summary>Returns true when a PotionConfirm press should be sent this frame.</summary>
        /// <param name="tiltDegrees">Angle between the bottles' up axis and world up.</param>
        /// <param name="raiseMode">The game's pour mode is Raise (else Direct).</param>
        /// <param name="raised">A bottle is raised.</param>
        /// <param name="canPour">A press now would pour (the game's confirm target is not None).</param>
        public bool Update(float tiltDegrees, bool raiseMode, bool raised, bool canPour, float dt)
        {
            _cooldown -= dt;

            if (!_tilted)
            {
                if (tiltDegrees < EnterDegrees)
                    return false;
                _tilted = true;
                _weRaised = _poured = false;
            }
            else if (tiltDegrees <= ExitDegrees)
            {
                _tilted = false;
                var lower = raiseMode && _weRaised && !_poured && raised && !canPour;
                _weRaised = false;
                return lower && Press();
            }

            if (_cooldown > 0f || _poured)
                return false;
            if (raiseMode && !raised)
            {
                if (_weRaised)
                    return false; // pressed already; wait for the game to raise it
                _weRaised = true;
                return Press();
            }
            if (canPour)
            {
                _poured = true;
                return Press();
            }
            return false;
        }

        bool Press()
        {
            _cooldown = PressGap;
            return true;
        }
    }

    /// <summary>
    /// Throw: close the off hand's grip, swing, and open it while the hand moves fast. Detects the release; the speed
    /// is the peak over a short window before it (a hand slows down as it opens).
    /// </summary>
    public sealed class FlickThrow
    {
        public float MinSpeed = 1.8f;
        public float Window = 0.15f;
        public float GripOn = 0.6f, GripOff = 0.35f;

        bool _gripped;
        float _peak, _peakAge;

        public bool Gripped => _gripped;
        /// <summary>Peak speed (m/s) over the recent window.</summary>
        public float Peak => _peak;

        /// <summary>Returns true on the frame a fast release happens.</summary>
        public bool Update(float grip, float speed, float dt)
        {
            _peakAge += dt;
            if (speed >= _peak || _peakAge > Window)
            {
                _peak = speed;
                _peakAge = 0f;
            }

            if (!_gripped)
            {
                if (grip >= GripOn)
                    _gripped = true;
                return false;
            }
            if (grip > GripOff)
                return false;
            _gripped = false;
            return _peak >= MinSpeed;
        }
    }

    /// <summary>Turns one-off requests into presses the game's input system sees: held, then released, for a few frames.</summary>
    public sealed class ButtonPulse
    {
        public int HoldFrames = 2, ReleaseFrames = 2;
        int _hold, _release, _queued;

        public void Request() => _queued++;

        /// <summary>Whether the button is down this frame.</summary>
        public bool Tick()
        {
            if (_hold > 0)
            {
                if (--_hold == 0)
                    _release = ReleaseFrames;
                return true;
            }
            if (_release > 0)
            {
                _release--;
                return false;
            }
            if (_queued > 0)
            {
                _queued--;
                _hold = HoldFrames - 1;
                if (_hold == 0)
                    _release = ReleaseFrames;
                return true;
            }
            return false;
        }
    }
}
