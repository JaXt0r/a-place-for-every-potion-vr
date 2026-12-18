using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PotionVR
{
    /// <summary>Logs what the mod needs to know about the scene: cameras, canvases, the hero's transform tree.</summary>
    internal static class Diagnostics
    {
        public static void DumpCameras()
        {
            var sb = new StringBuilder("cameras:");
            foreach (var c in Camera.allCameras)
            {
                sb.Append($"\n  {Path(c.transform)} depth={c.depth} eye={c.stereoTargetEye} target={(c.targetTexture != null ? c.targetTexture.name : "-")} mask={c.cullingMask:X} main={c.CompareTag("MainCamera")} clear={c.clearFlags} bg={c.backgroundColor} enabled={c.enabled}");
                var urp = c.GetComponent<UniversalAdditionalCameraData>();
                if (urp != null)
                {
                    sb.Append($" urp={urp.renderType} xr={urp.allowXRRendering} clearDepth={urp.clearDepth} post={urp.renderPostProcessing}");
                    var stack = urp.cameraStack;
                    if (stack != null && stack.Count > 0)
                    {
                        sb.Append(" stack=[");
                        for (var i = 0; i < stack.Count; i++)
                            sb.Append(stack[i] != null ? stack[i].name : "null").Append(' ');
                        sb.Append(']');
                    }
                }
            }
            Log.Msg(sb.ToString());
        }

        static Il2CppCodeBase.Services.InputService.InputService _input;

        /// <summary>The game's control scheme (it switches to whichever device was used last) and PlayerInput's pairing.</summary>
        public static string ControlScheme()
        {
            if (_input == null)
                _input = Object.FindFirstObjectByType<Il2CppCodeBase.Services.InputService.InputService>();
            if (_input == null)
                return "-";
            var pi = _input._playerInput;
            var devices = "";
            if (pi != null)
                foreach (var d in pi.devices)
                    devices += d.name + " ";
            return $"{_input.CurrentControlScheme} (PlayerInput {(pi != null ? pi.currentControlScheme : "-")}: {devices.Trim()})";
        }

        public static void DumpCanvases()
        {
            var sb = new StringBuilder("canvases:");
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas)
                    sb.Append($"\n  {Path(c.transform)} mode={c.renderMode} active={c.isActiveAndEnabled} order={c.sortingOrder} cam={(c.worldCamera != null ? c.worldCamera.name : "-")}");
            Log.Msg(sb.ToString());
        }

        public static void DumpTree(Transform root, int maxDepth = 4)
        {
            var sb = new StringBuilder($"tree of {Path(root)}:");
            Walk(root, 0, maxDepth, sb);
            Log.Msg(sb.ToString());
        }

        static void Walk(Transform t, int depth, int maxDepth, StringBuilder sb)
        {
            sb.Append('\n').Append(' ', depth * 2 + 2).Append(t.name)
              .Append($" lp={t.localPosition} lr={t.localEulerAngles} wp={t.position} layer={t.gameObject.layer}{(t.gameObject.activeSelf ? "" : " (off)")}");
            if (depth >= maxDepth)
                return;
            for (var i = 0; i < t.childCount; i++)
                Walk(t.GetChild(i), depth + 1, maxDepth, sb);
        }

        public static string Path(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null; p = p.parent)
                s = p.name + "/" + s;
            return s;
        }
    }
}
