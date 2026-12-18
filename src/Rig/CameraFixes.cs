using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PotionVR.Rig
{
    /// <summary>
    /// URP post-processing renders black under OpenXR multi-pass in this build (the XR variants of the post shaders
    /// are stripped from a game that never shipped XR). The lab's main camera stacks two overlays (hands, UI) and the
    /// post pass sits on the hand overlay, so the whole view went black. Turn post-processing off on the base camera
    /// and every overlay in its stack; the scene loses bloom/grading but renders.
    /// </summary>
    internal static class CameraFixes
    {
        public static void Apply(Camera main)
        {
            var baseData = main.GetComponent<UniversalAdditionalCameraData>();
            if (baseData == null)
                return;
            NoPost(main, baseData);
            var stack = baseData.cameraStack;
            if (stack == null)
                return;
            for (var i = 0; i < stack.Count; i++)
            {
                var overlay = stack[i];
                if (overlay != null)
                    NoPost(overlay, overlay.GetComponent<UniversalAdditionalCameraData>());
            }
        }

        static void NoPost(Camera cam, UniversalAdditionalCameraData data)
        {
            if (data == null || !data.renderPostProcessing)
                return;
            data.renderPostProcessing = false;
            Log.Msg($"camera fix: post-processing off on \"{cam.name}\" (renders black in XR)");
        }
    }
}
