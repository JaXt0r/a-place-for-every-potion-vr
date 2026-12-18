using Il2Cpp;

namespace PotionVR
{
    /// <summary>The game's state machine state, tracked by a patch on GameStateMachine.Enter.</summary>
    internal static class GameState
    {
        public static eGameState Current { get; set; } = eGameState.None;

        /// <summary>The lab is loaded and the hero is playable or about to be (overlays like Skills keep the lab around).</summary>
        public static bool InLevel => Current is eGameState.Playing or eGameState.Paused or eGameState.Skills
            or eGameState.PourModeQuestion or eGameState.AccessibilityTip or eGameState.IntroLetter
            or eGameState.BeakerHighlightQuestion;

        /// <summary>The player walks around and acts: sticks turn and select bottles instead of navigating menus.</summary>
        public static bool InGameplay => Current == eGameState.Playing;
    }
}
