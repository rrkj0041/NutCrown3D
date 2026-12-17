using System.Collections.Generic;
using NutCrown.Progression;
using UnityEngine;

namespace NutCrown.Data
{
    /// <summary>
    /// Level configuration / difficulty settings. Each band describes a range of levels;
    /// add bands or raise <see cref="LevelCount"/> to ship more levels without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Nut Crown/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        public const string ResourcePath = "NutCrown/LevelCatalog";

        [Min(1)] public int LevelCount = LevelCatalogDefinition.CuratedLevelCount;
        [Tooltip("Changing this reshuffles every level.")]
        public int GlobalSeed = 20261216;
        public List<DifficultyBand> Bands = LevelCatalogDefinition.CreateDefaultBands();

        public LevelCatalogDefinition ToDefinition()
        {
            List<DifficultyBand> bands = (Bands == null || Bands.Count == 0) ? LevelCatalogDefinition.CreateDefaultBands() : Bands;
            return new LevelCatalogDefinition(bands, LevelCount, GlobalSeed);
        }

        public static LevelCatalog LoadOrDefault()
        {
            var cat = Resources.Load<LevelCatalog>(ResourcePath);
            return cat != null ? cat : CreateInstance<LevelCatalog>();
        }
    }
}
