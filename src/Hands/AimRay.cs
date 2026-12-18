using Il2Cpp;
using PotionVR.Input;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// A short, faint ray from each controller in gameplay, ending in a dot where it hits, so the player sees what the
    /// game will target now that aiming follows the hand rather than the head. The aiming hand's ray (the hand whose
    /// trigger moved last) is brighter when the game has a target there (grab, place, pour); the other hand's stays
    /// faint. Drawn on the hand view layer, so the hand overlay camera renders it in both eyes.
    /// </summary>
    internal static class AimRay
    {
        const int HandLayer = 9;
        const float MaxLength = 3.5f;
        static readonly Color Idle = new(1f, 0.92f, 0.7f, 0.25f);
        static readonly Color Live = new(1f, 0.85f, 0.45f, 0.75f);
        static readonly Color Other = new(1f, 0.92f, 0.7f, 0.12f);

        sealed class Ray
        {
            public LineRenderer Line;
            public Transform Dot;
            public Material DotMaterial;
            public bool Shown = true;

            public void Show(bool on)
            {
                if (Shown == on)
                    return;
                Shown = on;
                Line.enabled = on;
                Dot.gameObject.SetActive(on);
            }
        }

        static Ray _aim, _other;

        static Ray Create(string name)
        {
            var r = new Ray();
            var material = new Material(Shader.Find("UI/Default")) { renderQueue = 4000 };
            var go = new GameObject($"PotionVR Aim Ray ({name})") { layer = HandLayer };
            Object.DontDestroyOnLoad(go);
            r.Line = go.AddComponent<LineRenderer>();
            r.Line.sharedMaterial = material;
            r.Line.useWorldSpace = true;
            r.Line.positionCount = 2;
            r.Line.startWidth = 0.003f;
            r.Line.endWidth = 0.0015f;
            r.Line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.Line.receiveShadows = false;

            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = $"PotionVR Aim Dot ({name})";
            dot.layer = HandLayer;
            Object.Destroy(dot.GetComponent<Collider>());
            Object.DontDestroyOnLoad(dot);
            var mr = dot.GetComponent<MeshRenderer>();
            r.DotMaterial = new Material(material);
            mr.sharedMaterial = r.DotMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.Dot = dot.transform;
            r.Show(false);
            return r;
        }

        /// <summary>Right before rendering, with the freshest pose.</summary>
        public static void Draw()
        {
            if (_aim == null)
            {
                _aim = Create("aim");
                _other = Create("other hand");
            }
            if (!GameState.InGameplay || !ControllerAim.TryGetRay(out var origin, out var rotation))
            {
                _aim.Show(false);
                _other.Show(false);
                return;
            }
            var live = AimTracker.Target is not (eAimTarget.None or eAimTarget.DropSurface);
            Place(_aim, origin, rotation, live ? Live : Idle, live ? 0.02f : 0.012f);

            var otherHand = ControllerAim.AimRight ? VRInput.Left : VRInput.Right;
            if (otherHand.Tracked && VRRig.DrivesHero)
                Place(_other, VRRig.TrackingToWorld(otherHand.AimPosition), VRRig.TrackingToWorld(otherHand.AimRotation), Other, 0.008f);
            else
                _other.Show(false);
        }

        /// <summary>The nearest hit along a ray that is not the hero's own body (the hands start inside or near it).</summary>
        public static bool RaycastWorld(Vector3 origin, Vector3 dir, float max, int mask, out RaycastHit nearest)
        {
            nearest = default;
            var found = false;
            var hero = VRRig.Hero != null ? VRRig.Hero.transform : null;
            foreach (var h in Physics.RaycastAll(origin, dir, max, mask, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == null || (hero != null && h.collider.transform.IsChildOf(hero)))
                    continue;
                if (!found || h.distance < nearest.distance)
                {
                    nearest = h;
                    found = true;
                }
            }
            return found;
        }

        static void Place(Ray r, Vector3 origin, Quaternion rotation, Color c, float dotSize)
        {
            var dir = rotation * Vector3.forward;
            var hit = RaycastWorld(origin, dir, MaxLength, ~0, out var info);
            var end = hit ? info.point : origin + dir * MaxLength;
            r.Line.SetPosition(0, origin);
            r.Line.SetPosition(1, end);
            r.Line.startColor = c;
            r.Line.endColor = new Color(c.r, c.g, c.b, c.a * 0.4f);
            r.Dot.position = end;
            r.Dot.localScale = Vector3.one * dotSize;
            r.DotMaterial.color = c;
            r.Show(true);
            r.Dot.gameObject.SetActive(hit);
        }
    }
}
