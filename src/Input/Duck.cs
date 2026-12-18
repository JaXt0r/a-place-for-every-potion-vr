using System;

namespace PotionVR.Input
{
    /// <summary>
    /// Virtual duck: the off-hand trigger (gameplay) lowers the view, hands and belt, so a hand reaches bottles on the
    /// floor without bending down. As a toggle (default) one pull ducks and the next stands up; otherwise the view stays
    /// down while the trigger is held. View only: the game has no crouch, the hero's capsule stays as it is. Eased in
    /// and out (smoothstep) so the camera never jumps.
    /// </summary>
    public sealed class Duck
    {
        /// <summary>How far down the view goes (metres).</summary>
        public float Height = 0.7f;
        /// <summary>Time to go fully down or up.</summary>
        public float Seconds = 0.15f;
        /// <summary>True: a pull switches between ducked and standing. False: ducked while the trigger is held.</summary>
        public bool Toggle = true;
        /// <summary>Trigger above On counts as pulled, below Off as released (hysteresis against resting fingers).</summary>
        public float On = 0.6f, Off = 0.35f;

        bool _down, _pulled;
        float _t;

        /// <summary>Ducked (or going down).</summary>
        public bool Held => _down;
        /// <summary>0 standing .. 1 fully down.</summary>
        public float Progress => _t;
        /// <summary>Current view offset downwards (metres).</summary>
        public float Offset => Height * _t * _t * (3f - 2f * _t);

        /// <param name="trigger">Off-hand trigger value (0..1).</param>
        /// <param name="allowed">In gameplay; otherwise the player stands up.</param>
        public float Update(float trigger, bool allowed, float dt)
        {
            var wasPulled = _pulled;
            _pulled = _pulled ? trigger > Off : trigger > On;
            if (!allowed)
                _down = false;
            else if (Toggle)
            {
                if (_pulled && !wasPulled)
                    _down = !_down;
            }
            else
                _down = _pulled;
            var step = Seconds > 0f ? dt / Seconds : 1f;
            _t = Math.Clamp(_t + (_down ? step : -step), 0f, 1f);
            return Offset;
        }

        /// <summary>Stand up at once (scene change).</summary>
        public void Reset()
        {
            _down = false;
            _t = 0f;
        }
    }
}
