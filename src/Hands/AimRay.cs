using Il2Cpp;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// A short, faint ray from the main controller in gameplay, ending in a dot where it hits, so the player sees what
    /// the game will target now that aiming follows the hand rather than the head. Brighter when the game has a
    /// target there (grab, place, pour). Drawn on the hand view layer, so the hand overlay camera renders it in both eyes.
    /// </summary>
    internal static class AimRay
    {
        const int HandLayer = 9;
        const float MaxLength = 3.5f;
        static readonly Color Idle = new(1f, 0.92f, 0.7f, 0.25f);
        static readonly Color Live = new(1f, 0.85f, 0.45f, 0.75f);

        static LineRenderer _line;
        static Transform _dot;
        static Material _dotMaterial;
        static bool _shown;

        static void Create()
        {
            var material = new Material(Shader.Find("UI/Default")) { renderQueue = 4000 };
            var go = new GameObject("PotionVR Aim Ray") { layer = HandLayer };
            Object.DontDestroyOnLoad(go);
            _line = go.AddComponent<LineRenderer>();
            _line.sharedMaterial = material;
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.startWidth = 0.003f;
            _line.endWidth = 0.0015f;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;

            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "PotionVR Aim Dot";
            dot.layer = HandLayer;
            Object.Destroy(dot.GetComponent<Collider>());
            Object.DontDestroyOnLoad(dot);
            var r = dot.GetComponent<MeshRenderer>();
            _dotMaterial = new Material(material);
            r.sharedMaterial = _dotMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _dot = dot.transform;
            Show(false);
        }

        static void Show(bool on)
        {
            if (_shown == on)
                return;
            _shown = on;
            _line.enabled = on;
            _dot.gameObject.SetActive(on);
        }

        /// <summary>Right before rendering, with the freshest pose.</summary>
        public static void Draw()
        {
            if (_line == null)
                Create();
            if (!GameState.InGameplay || !ControllerAim.TryGetRay(out var origin, out var rotation))
            {
                Show(false);
                return;
            }
            var dir = rotation * Vector3.forward;
            var hit = Physics.Raycast(origin, dir, out var info, MaxLength, ~0, QueryTriggerInteraction.Ignore);
            var end = hit ? info.point : origin + dir * MaxLength;
            var live = AimTracker.Target is not (eAimTarget.None or eAimTarget.DropSurface);
            var c = live ? Live : Idle;

            _line.SetPosition(0, origin);
            _line.SetPosition(1, end);
            _line.startColor = c;
            _line.endColor = new Color(c.r, c.g, c.b, c.a * 0.4f);
            _dot.position = end;
            _dot.localScale = Vector3.one * (live ? 0.02f : 0.012f);
            _dotMaterial.color = c;
            Show(true);
            _dot.gameObject.SetActive(hit);
        }
    }
}
