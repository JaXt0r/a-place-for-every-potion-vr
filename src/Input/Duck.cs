using System;

namespace PotionVR.Input
{
    /// <summary>
    /// Virtual duck: hold the main stick down (gameplay) and the view, hands and belt sink, so a hand reaches bottles
    /// on the floor without bending down. View only: the game has no crouch, the hero's capsule stays as it is.
    /// Eased in and out (smoothstep) so the camera never jumps.
    /// </summary>
    public sealed class Duck
    {
        /// <summary>How far down the view goes (metres).</summary>
        public float Height = 0.7f;
        /// <summary>Time to go fully down or up.</summary>
        public float Seconds = 0.15f;
        /// <summary>Stick Y below -On starts ducking, above -Off stands up again.</summary>
        public float On = 0.7f, Off = 0.3f;

        bool _held;
        float _t;

        public bool Held => _held;
        /// <summary>0 standing .. 1 fully down.</summary>
        public float Progress => _t;
        /// <summary>Current view offset downwards (metres).</summary>
        public float Offset => Height * _t * _t * (3f - 2f * _t);

        /// <param name="stickY">Main stick Y (down is negative).</param>
        /// <param name="allowed">In gameplay; otherwise the player stands up.</param>
        public float Update(float stickY, bool allowed, float dt)
        {
            if (!allowed)
                _held = false;
            else if (!_held && stickY <= -On)
                _held = true;
            else if (_held && stickY > -Off)
                _held = false;
            var step = Seconds > 0f ? dt / Seconds : 1f;
            _t = Math.Clamp(_t + (_held ? step : -step), 0f, 1f);
            return Offset;
        }

        /// <summary>Stand up at once (scene change).</summary>
        public void Reset()
        {
            _held = false;
            _t = 0f;
        }
    }
}
