using System.Collections;
using NutCrown.Data;
using UnityEngine;

namespace NutCrown.Progression
{
    /// <summary>
    /// Unity-side level access: builds the <see cref="LevelRepository"/> from the
    /// LevelCatalog ScriptableObject and pre-generates levels during the splash screen.
    /// </summary>
    public sealed class LevelManager
    {
        public LevelRepository Repository { get; }

        public LevelManager(LevelCatalog catalog)
        {
            Repository = new LevelRepository(catalog.ToDefinition());
        }

        public int LevelCount => Repository.LevelCount;

        /// <summary>Generates levels a few per frame, reporting progress 0..1.</summary>
        public IEnumerator Prewarm(int upTo, System.Action<float> progress)
        {
            upTo = Mathf.Min(upTo, Repository.LevelCount);
            float frameBudget = 0.012f;
            float start = Time.realtimeSinceStartup;
            for (int i = 1; i <= upTo; i++)
            {
                Repository.GetLevel(i);
                progress?.Invoke(i / (float)upTo);
                if (Time.realtimeSinceStartup - start > frameBudget)
                {
                    yield return null;
                    start = Time.realtimeSinceStartup;
                }
            }
        }
    }
}
