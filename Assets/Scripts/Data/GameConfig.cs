using NutCrown.Economy;
using NutCrown.Monetization;
using UnityEngine;

namespace NutCrown.Data
{
    /// <summary>
    /// Global game settings and reward definitions, editable in the Inspector.
    /// Lives at Resources/NutCrown/GameConfig.asset (created by Nut Crown > Run Project Setup).
    /// If the asset is missing the defaults below are used, so the game always runs.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Nut Crown/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const string ResourcePath = "NutCrown/GameConfig";

        [Header("Economy & rewards")]
        public EconomyConfig Economy = new EconomyConfig();

        [Header("Ads frequency")]
        public AdFrequencyConfig AdFrequency = new AdFrequencyConfig();

        [Header("Gameplay feel")]
        [Tooltip("Seconds for a nut to travel between bolts.")]
        public float NutMoveDuration = 0.42f;
        [Tooltip("Height above the tallest bolt that nuts lift to while moving.")]
        public float NutLiftHeight = 0.6f;
        [Tooltip("Drag distance in pixels before a press becomes a drag.")]
        public float DragThresholdPixels = 18f;

        [Header("Performance")]
        public int TargetFrameRate = 60;
        public bool EnableShadows = true;

        [Header("Links (set before release)")]
        public string PrivacyPolicyUrl = "";
        public string TermsUrl = "";

        public static GameConfig LoadOrDefault()
        {
            var cfg = Resources.Load<GameConfig>(ResourcePath);
            return cfg != null ? cfg : CreateInstance<GameConfig>();
        }
    }
}
