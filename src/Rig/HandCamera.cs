using System.Collections;
using MelonLoader;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PotionVR.Rig
{
    /// <summary>
    /// The lab's hand overlay camera (Hero/HandRig/HandOverlayCamera) draws the hand layer: the bottles in the hands,
    /// on the belt and the aim ray. It sits on the game's hand rig, which follows the hero's eye and look, not the
    /// headset: when looking down, rolling the head or leaning, it no longer matched the main camera, so everything
    /// on that layer was drawn shifted (the aim ray looked far too high). For rendering, it gets the main camera's
    /// exact pose (restored at the end of the frame, so the game's hand logic sees its own pose), and it keeps the
    /// scene's depth so hand objects are hidden behind shelves and walls instead of drawn over everything.
    /// </summary>
    internal static class HandCamera
    {
        static Camera _cam;
        static Camera _forMain;
        static Vector3 _pos;
        static Quaternion _rot;
        static bool _moved, _restoreQueued;
        static readonly WaitForEndOfFrame EndOfFrame = new();

        static Camera Find(Camera main)
        {
            if (_cam != null && _forMain == main)
                return _cam;
            _cam = null;
            _forMain = main;
            var data = main.GetComponent<UniversalAdditionalCameraData>();
            var stack = data != null ? data.cameraStack : null;
            if (stack == null)
                return null;
            for (var i = 0; i < stack.Count; i++)
            {
                var c = stack[i];
                if (c == null || (c.cullingMask & (1 << 9)) == 0 || c.name != "HandOverlayCamera")
                    continue;
                _cam = c;
                var urp = c.GetComponent<UniversalAdditionalCameraData>();
                if (urp != null)
                    urp.m_ClearDepth = false; // depth-test against the scene (clearDepth has no setter)
                Log.Msg($"hand camera: \"{Diagnostics.Path(c.transform)}\" follows the headset, depth-tested against the scene");
                break;
            }
            return _cam;
        }

        /// <summary>Right before rendering, after the main camera got the head pose.</summary>
        public static void BeforeRender()
        {
            Restore();
            var main = VRRig.Camera;
            if (main == null)
                return;
            var cam = Find(main);
            if (cam == null)
                return;
            var t = cam.transform;
            _pos = t.position;
            _rot = t.rotation;
            var m = main.transform;
            t.SetPositionAndRotation(m.position, m.rotation);
            _moved = true;
            if (!_restoreQueued)
            {
                _restoreQueued = true;
                MelonCoroutines.Start(RestoreAtEndOfFrame());
            }
        }

        static IEnumerator RestoreAtEndOfFrame()
        {
            yield return EndOfFrame;
            _restoreQueued = false;
            Restore();
        }

        static void Restore()
        {
            if (!_moved)
                return;
            _moved = false;
            if (_cam != null)
                _cam.transform.SetPositionAndRotation(_pos, _rot);
        }

        public static void Forget()
        {
            Restore();
            _cam = null;
            _forMain = null;
        }
    }
}
