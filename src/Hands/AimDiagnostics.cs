using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>Compares the drawn aim ray with what the game actually targets (tests and DebugInput).</summary>
    internal static class AimDiagnostics
    {
        /// <summary>Angle between the aim ray and the direction to the game's focused target; NaN without one.</summary>
        /// <summary>Angle between the drawn ray and the ray the game's aim sensor last used (NaN: none yet).</summary>
        public static float GameRayAngle()
        {
            if (ControllerAim.LastGameRayTime < 0f || !ControllerAim.TryGetRay(out _, out var r))
                return float.NaN;
            return Vector3.Angle(r * Vector3.forward, ControllerAim.LastGameRayDir);
        }

        public static float FocusAngle()
        {
            if (!ControllerAim.TryGetRay(out var o, out var r) || float.IsNaN(AimTracker.FocusedPosition.x))
                return float.NaN;
            var to = AimTracker.FocusedPosition - o;
            return Vector3.Angle(r * Vector3.forward, to);
        }

        public static string Report()
        {
            if (!ControllerAim.TryGetRay(out var o, out var r))
                return "aim: no ray";
            var dir = r * Vector3.forward;
            var hit = Physics.Raycast(o, dir, out var info, 6f, ~0, QueryTriggerInteraction.Ignore);
            var look = VRRig.Look;
            var eye = look != null && look._eye != null ? look._eye.forward : Vector3.zero;
            var cam = VRRig.Camera;
            return $"aim: ray {o} dir {dir} pitch {-Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg:F0}" +
                   $" hit {(hit ? $"{info.point} {info.collider.name}" : "-")}" +
                   $" game {AimTracker.Target}/{AimTracker.Confirm} on {AimTracker.Focused} at {AimTracker.FocusedPosition}" +
                   $" off {FocusAngle():F1} deg | eye fwd {eye} cam fwd {(cam != null ? cam.transform.forward.ToString() : "-")}" +
                   $" look pitch {(look != null ? look._pitch : float.NaN):F0}";
        }
    }
}
