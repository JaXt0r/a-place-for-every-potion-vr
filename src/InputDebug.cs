using System.Globalization;
using PotionVR.Hands;
using PotionVR.Input;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR
{
    /// <summary>
    /// Setting DebugInput: once per second, everything needed to understand a headset session from its log alone —
    /// tracking-space poses, controller values, the drawn aim ray against the ray the game's aim sensor actually used,
    /// the game's target, belt and duck. Events (clicks, turns, ducks, recenters, haptics) are logged where they happen.
    /// </summary>
    internal static class InputDebug
    {
        static float _next;

        public static void Tick(float now)
        {
            if (!Settings.DebugInput || now < _next)
                return;
            _next = now + 1f;
            Log.Msg("input: " + Report());
        }

        static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z);
        static string R(Quaternion q) { var e = q.eulerAngles; return string.Format(CultureInfo.InvariantCulture, "[p{0:F0} y{1:F0} r{2:F0}]", Signed(e.x), Signed(e.y), Signed(e.z)); }
        static float Signed(float a) => a > 180f ? a - 360f : a;

        static string Hand(string name, in HandState h) =>
            $"{name} {(h.Tracked ? "" : "UNTRACKED ")}grip {V(h.Position)}{R(h.Rotation)} aim {V(h.AimPosition)}{R(h.AimRotation)}" +
            string.Format(CultureInfo.InvariantCulture, " trig {0:F2} grip {1:F2} stick ({2:F2},{3:F2})", h.Trigger, h.Grip, h.Stick.x, h.Stick.y) +
            $"{(h.Primary ? " A/X" : "")}{(h.Secondary ? " B/Y" : "")}{(h.StickClick ? " CLICK" : "")}{(h.Menu ? " MENU" : "")}";

        public static string Report()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"state {GameState.Current} scheme {Diagnostics.ControlScheme()}");
            sb.Append($"\n  head {(VRInput.HeadTracked ? "" : "UNTRACKED ")}{V(VRInput.HeadPosition)}{R(VRInput.HeadRotation)}");
            sb.Append("\n  " + Hand("left", VRInput.Left));
            sb.Append("\n  " + Hand("right", VRInput.Right));
            if (ControllerAim.TryGetRay(out var o, out var r))
            {
                var dir = r * Vector3.forward;
                sb.Append($"\n  drawn ray {V(o)} dir {V(dir)}");
                if (ControllerAim.LastGameRayTime >= 0f)
                    sb.Append($" | game ray {V(ControllerAim.LastGameRayOrigin)} dir {V(ControllerAim.LastGameRayDir)}" +
                              $" ({Vector3.Angle(dir, ControllerAim.LastGameRayDir):F1} deg apart, {Time.unscaledTime - ControllerAim.LastGameRayTime:F2} s ago)");
            }
            sb.Append($"\n  target {AimTracker.Target}/{AimTracker.Confirm} on {AimTracker.Focused} at {V(AimTracker.FocusedPosition)}, {AimDiagnostics.FocusAngle():F1} deg off the drawn ray; held {AimTracker.Held} raised {AimTracker.Raised}");
            sb.Append($"\n  belt {PotionBelt.S.Drop:F2} m below the eyes, {PotionBelt.S.Forward:F2} m ahead: {PotionBelt.Describe()} | duck {VRRig.DuckOffset:F2} m | rig yaw {VRRig.Yaw:F0} | camera {(VRRig.Camera != null ? V(VRRig.Camera.transform.position) : "-")}");
            return sb.ToString();
        }
    }
}
