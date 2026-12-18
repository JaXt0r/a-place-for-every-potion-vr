using UnityEngine.InputSystem;

namespace PotionVR.Input
{
    /// <summary>
    /// Unity also reports the headset and the controllers to the game's Input System (as XRInputV1 devices: "Oculus
    /// Touch Controller", "HeadTrackingOpenXR"...). The game never expected them, but its UI "Click" action is bound to
    /// <c>&lt;XRController&gt;/trigger</c> among others. A real trigger press therefore clicks too, a frame before the
    /// laser pointer's virtual mouse button: the action is already held by the controller, so the mouse press is
    /// swallowed and the menu entry under the laser only gets selected, never activated. Their constant pose updates
    /// would also count as "device used" for the game's control-scheme switching.
    /// The mod reads the controllers through Unity's XR input API, which these devices do not feed, so they are simply
    /// disabled in the Input System, the moment they appear.
    /// </summary>
    internal static class XRDeviceGuard
    {
        static float _next;

        public static void Tick(float now)
        {
            if (now < _next)
                return;
            _next = now + 1f;
            foreach (var d in InputSystem.devices)
            {
                if (!d.enabled || d.layout == null || !d.layout.StartsWith("XRInputV1"))
                    continue;
                InputSystem.DisableDevice(d);
                Log.Msg($"input: disabled the game's view of XR device \"{d.name}\" ({d.layout}); the mod reads it directly");
            }
        }

        /// <summary>For tests: how many XR devices the game's Input System still listens to.</summary>
        public static int EnabledCount()
        {
            var n = 0;
            foreach (var d in InputSystem.devices)
                if (d.enabled && d.layout != null && d.layout.StartsWith("XRInputV1"))
                    n++;
            return n;
        }
    }
}
