using Il2Cpp;
using Il2CppCodeBase.Components.Hero;
using Il2CppCodeBase.Components.Potions;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Hands
{
    /// <summary>
    /// Each empty hand outlines the bottle its grip would take now (the one under the hand, else the one its laser
    /// points at), with the game's own focus outline. Both hands at once, independent of which hand aims for the game.
    ///
    /// The outline is the game's "Focused" highlight context, which the game also uses for the bottle its aim is on.
    /// The two never fight: a bottle the game focuses is not switched off here, and a bottle a hand targets gets its
    /// outline back if the game switches it off (it does when its own focus moves on).
    /// </summary>
    internal static class HandHighlight
    {
        const ePotionHighlightContext Context = ePotionHighlightContext.Focused;
        static int Ctx => (int)Context;

        static PotionFacade _left, _right;
        static PotionHighlightPresenter _presenter;
        static Object _presenterOwner;

        // The game's own focus style, copied from the first bottle it outlines (defaults until then).
        static bool _styleKnown;
        static Color _color = new(1f, 0.9f, 0.6f, 1f);
        static float _fill, _opacity = 1f, _width = 1f, _blur = 1f;

        /// <summary>Per frame: the bottle each hand would grab (null: none).</summary>
        public static void Set(bool right, PotionFacade target)
        {
            if (!Settings.HandHighlight)
                target = null;
            ref var current = ref right ? ref _right : ref _left;
            var other = right ? _left : _right;
            if (current != null && (target == null || current.Pointer != target.Pointer))
            {
                var old = current;
                current = null;
                if (other == null || other.Pointer != old.Pointer)
                    Off(old);
            }
            if (target == null)
                return;
            current = target;
            On(target);
        }

        public static void Clear()
        {
            Set(false, null);
            Set(true, null);
        }

        /// <summary>The scene changed: the bottles are gone.</summary>
        public static void Forget()
        {
            _left = _right = null;
            _presenter = null;
            _presenterOwner = null;
        }

        static void On(PotionFacade p)
        {
            var h = Highlight(p);
            if (h == null)
                return;
            LearnStyle();
            var requested = h._outlineRequested;
            if (requested != null && Ctx < requested.Length && requested[Ctx])
                return;
            try
            {
                h.SetOutline(true, _color, Context, _fill, _opacity, false, _width, _blur);
            }
            catch (System.Exception e) { Log.Warn($"hand highlight: {e.Message}"); }
        }

        static void Off(PotionFacade p)
        {
            if (p == null || p == null)
                return;
            if (GameFocused(p))
                return; // the game's own focus outline: it switches that off itself
            var h = Highlight(p);
            if (h == null)
                return;
            try
            {
                h.SetOutline(false, _color, Context, _fill, _opacity, false, _width, _blur);
            }
            catch (System.Exception e) { Log.Warn($"hand highlight: {e.Message}"); }
        }

        /// <summary>The bottle's highlight component (beakers do not reference theirs from the facade).</summary>
        static PotionHighlight Highlight(PotionFacade p)
        {
            if (p == null)
                return null;
            var h = p._highlight;
            if (h == null)
            {
                h = p.GetComponentInChildren<PotionHighlight>(true);
                if (h == null)
                    h = p.GetComponentInParent<PotionHighlight>();
            }
            return h;
        }

        static bool GameFocused(PotionFacade p)
        {
            var presenter = Presenter;
            var focused = presenter != null ? presenter._focused : null;
            if (focused == null)
            {
                var d = AimTracker.Data;
                focused = d != null ? d.FocusedPotion.Value : null;
            }
            return focused != null && focused.Pointer == p.Pointer;
        }

        static PotionHighlightPresenter Presenter
        {
            get
            {
                var hero = VRRig.Hero;
                if (hero == null)
                    return null;
                if (_presenter == null || _presenterOwner != hero)
                {
                    _presenterOwner = hero;
                    _presenter = Object.FindObjectOfType<PotionHighlightPresenter>();
                }
                return _presenter;
            }
        }

        /// <summary>Copy the outline the game gives its focused bottle (colour, opacity, width), once.</summary>
        static void LearnStyle()
        {
            if (_styleKnown)
                return;
            var presenter = Presenter;
            var focused = presenter != null ? presenter._focused : null;
            if (presenter != null && !_styleKnown)
                _color = presenter._floorColor;
            var h = Highlight(focused);
            if (h == null || h._outlineRequested == null || Ctx >= h._outlineRequested.Length || !h._outlineRequested[Ctx])
                return;
            if (_left != null && focused.Pointer == _left.Pointer || _right != null && focused.Pointer == _right.Pointer)
                return; // that may be our own outline
            _color = h._outlineColors[Ctx];
            _opacity = h._outlineOpacities[Ctx];
            _fill = h._outlineFillOpacities[Ctx];
            _width = h._outlineWidths[Ctx];
            _blur = h._outlineBlurs[Ctx];
            _styleKnown = true;
            Log.Msg($"hand highlight: the game's focus style: colour {_color}, opacity {_opacity:F2}, fill {_fill:F2}, width {_width:F2}, blur {_blur:F2}");
        }

        /// <summary>Tests: what each hand outlines and the outline requests on those bottles and on the game's focus.</summary>
        public static string Describe()
        {
            var presenter = Presenter;
            var focused = presenter != null ? presenter._focused : null;
            return $"left={Describe(_left)} right={Describe(_right)} game={Describe(focused)} style known {_styleKnown} (colour {_color}, opacity {_opacity:F2}, fill {_fill:F2}, width {_width:F2}, blur {_blur:F2})";
        }

        static string Describe(PotionFacade p)
        {
            if (p == null)
                return "-";
            var h = Highlight(p);
            if (h == null || h._outlineRequested == null)
                return $"{p.name}#{p.Uid} ({(h == null ? "no highlight component" : "no outline requests yet")})";
            var sb = new System.Text.StringBuilder($"{p.name}#{p.Uid} [");
            for (var i = 0; i < h._outlineRequested.Length; i++)
                if (h._outlineRequested[i])
                    sb.Append($" {(ePotionHighlightContext)i}: opacity {h._outlineOpacities[i]:F2} fill {h._outlineFillOpacities[i]:F2} width {h._outlineWidths[i]:F2} blur {h._outlineBlurs[i]:F2} colour {h._outlineColors[i]}");
            return sb.Append(" ]").ToString();
        }
    }
}
