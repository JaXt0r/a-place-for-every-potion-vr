using System.Collections.Generic;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.UI
{
    /// <summary>
    /// Screen-space overlay canvases are drawn straight onto the desktop window and never reach the headset. This
    /// moves them into the 3D view as a screen-space-camera plane in front of the eyes (loading screens and the like).
    /// The game's own windows are on its UI camera instead; VRMenus world-locks those while a menu is open.
    /// </summary>
    internal static class VRCanvases
    {
        static float _nextScan;
        static readonly HashSet<int> Converted = new();

        public static float Distance = 1.0f;

        public static void Tick()
        {
            if (Time.unscaledTime < _nextScan)
                return;
            _nextScan = Time.unscaledTime + 0.5f;

            var camera = VRRig.Camera;
            if (camera == null)
                return;

            var changed = false;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas == null || !canvas.isRootCanvas)
                    continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = Distance;
                    changed |= Converted.Add(canvas.GetInstanceID());
                }
                else if (canvas.renderMode == RenderMode.ScreenSpaceCamera && Converted.Contains(canvas.GetInstanceID()) && canvas.worldCamera != camera)
                    canvas.worldCamera = camera; // the main camera changed with the scene
            }
            if (changed)
                Diagnostics.DumpCanvases();
        }

        public static void Forget() => Converted.Clear();
    }
}
