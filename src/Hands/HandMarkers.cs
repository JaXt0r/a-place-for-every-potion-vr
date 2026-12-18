using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// A small dot where each open, empty hand closes (the grip pose's centre), so the player sees where the hand
    /// grabs without hand models. It lights up when a bottle is within reach (see PotionBelt.InReach). Belt mode,
    /// gameplay only; setting HandMarkers. Drawn on the hand layer (the hand camera, depth-tested like the bottles).
    /// </summary>
    internal static class HandMarkers
    {
        const int HandLayer = 9;
        static readonly Color Idle = new(1f, 1f, 1f, 0.18f);
        static readonly Color Reach = new(1f, 0.85f, 0.45f, 0.8f);
        static Transform _left, _right;
        static Material _leftMat, _rightMat;

        static Transform Create(string name, out Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.layer = HandLayer;
            Object.Destroy(go.GetComponent<Collider>());
            Object.DontDestroyOnLoad(go);
            var r = go.GetComponent<MeshRenderer>();
            material = new Material(Shader.Find("UI/Default")) { renderQueue = 4000 };
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Right before rendering, with the freshest poses.</summary>
        public static void Draw()
        {
            if (_left == null)
                _left = Create("PotionVR Hand Marker L", out _leftMat);
            if (_right == null)
                _right = Create("PotionVR Hand Marker R", out _rightMat);
            Draw(_left, _leftMat, false);
            Draw(_right, _rightMat, true);
        }

        static void Draw(Transform marker, Material material, bool right)
        {
            var h = right ? Input.VRInput.Right : Input.VRInput.Left;
            var show = Settings.HandMarkers && PotionBelt.Active && h.Tracked && !PotionBelt.Busy(right);
            if (marker.gameObject.activeSelf != show)
                marker.gameObject.SetActive(show);
            if (!show)
                return;
            var reach = PotionBelt.InReach(right);
            marker.position = VRRig.TrackingToWorld(h.Position);
            marker.localScale = Vector3.one * (reach ? 0.028f : 0.018f);
            material.color = reach ? Reach : Idle;
        }
    }
}
