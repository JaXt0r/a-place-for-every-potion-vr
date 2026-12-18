using System;

namespace PotionVR.Input
{
    /// <summary>What a gesture wants pressed this frame.</summary>
    public enum TiltPress
    {
        None,
        /// <summary>PotionConfirm: raises the selected bottle, or lowers a raised one (a toggle).</summary>
        Confirm,
        /// <summary>Interact: the game's context action, which pours when the aim is on a pour target.</summary>
        Interact,
    }

    /// <summary>
    /// Tilt the off hand (the bottles) to pour. Verified against the game (pour tests): PotionConfirm only toggles the
    /// selected bottle raised/lowered; the pour itself is Interact while the aim is on a pour target. A vat is a pour
    /// target as is; a shelved bottle only once the selected bottle is raised (before that, Interact grabs it).
    ///
    /// Tilting past <see cref="EnterDegrees"/> raises the selected bottle (Raise mode) and presses Interact once as soon
    /// as the aim is on a pour target. Straightening below <see cref="ExitDegrees"/> lowers a bottle this gesture
    /// raised.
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

        /// <param name="tiltDegrees">Angle between the bottles' up axis and world up.</param>
        /// <param name="raiseMode">The game's pour mode is Raise (else Direct: no raising needed).</param>
        /// <param name="raised">A bottle is raised.</param>
        /// <param name="pourTarget">The aim is on a pour target now (Interact would pour).</param>
        public TiltPress Update(float tiltDegrees, bool raiseMode, bool raised, bool pourTarget, float dt)
        {
            _cooldown -= dt;

            if (!_tilted)
            {
                if (tiltDegrees < EnterDegrees)
                    return TiltPress.None;
                _tilted = true;
                _weRaised = _poured = false;
            }
            else if (tiltDegrees <= ExitDegrees)
            {
                _tilted = false;
                var lower = _weRaised && raised;
                _weRaised = false;
                return lower ? Press(TiltPress.Confirm) : TiltPress.None;
            }

            if (_cooldown > 0f || _poured)
                return TiltPress.None;
            if (raiseMode && !raised)
            {
                if (_weRaised)
                    return TiltPress.None; // pressed already; wait for the game to raise it
                _weRaised = true;
                return Press(TiltPress.Confirm);
            }
            if (pourTarget)
            {
                _poured = true;
                return Press(TiltPress.Interact);
            }
            return TiltPress.None;
        }

        TiltPress Press(TiltPress p)
        {
            _cooldown = PressGap;
            return p;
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
