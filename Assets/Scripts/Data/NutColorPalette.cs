using UnityEngine;

namespace NutCrown.Data
{
    /// <summary>Object colors for nut color indices 0..N. Fully saturated, toy-like and distinguishable; most distinct hues first.</summary>
    [CreateAssetMenu(fileName = "NutColorPalette", menuName = "Nut Crown/Nut Color Palette")]
    public sealed class NutColorPalette : ScriptableObject
    {
        public const string ResourcePath = "NutCrown/NutColorPalette";

        [System.Serializable]
        public struct Entry
        {
            public string Name;
            public Color Color;
        }

        public Entry[] Colors = CreateDefaultEntries();

        [Range(0f, 1f)] public float NutSmoothness = 0.88f;
        public Color BoltColor = new Color(0.93f, 0.93f, 0.97f);
        public Color BoltBaseColor = new Color(0.97f, 0.96f, 1f);
        public Color BoardColor = new Color(0.24f, 0.17f, 0.60f); // deep indigo so purple nuts still stand out
        public Color GoldColor = new Color(1f, 0.78f, 0.22f);

        public Color Get(int index)
        {
            if (Colors == null || Colors.Length == 0) return Color.magenta;
            return Colors[((index % Colors.Length) + Colors.Length) % Colors.Length].Color;
        }

        public string GetName(int index)
        {
            if (Colors == null || Colors.Length == 0) return "?";
            return Colors[((index % Colors.Length) + Colors.Length) % Colors.Length].Name;
        }

        public static Entry[] CreateDefaultEntries()
        {
            return new[]
            {
                new Entry { Name = "Red", Color = new Color(1.00f, 0.08f, 0.16f) },
                new Entry { Name = "Blue", Color = new Color(0.05f, 0.45f, 1.00f) },
                new Entry { Name = "Yellow", Color = new Color(1.00f, 0.88f, 0.00f) },
                new Entry { Name = "Green", Color = new Color(0.10f, 0.92f, 0.20f) },
                new Entry { Name = "Purple", Color = new Color(0.62f, 0.16f, 1.00f) },
                new Entry { Name = "Orange", Color = new Color(1.00f, 0.50f, 0.00f) },
                new Entry { Name = "Cyan", Color = new Color(0.00f, 0.90f, 1.00f) },
                new Entry { Name = "Pink", Color = new Color(1.00f, 0.15f, 0.65f) },
                new Entry { Name = "Lime", Color = new Color(0.70f, 1.00f, 0.00f) },
                new Entry { Name = "White", Color = new Color(1.00f, 1.00f, 1.00f) },
                new Entry { Name = "Mint", Color = new Color(0.30f, 1.00f, 0.72f) },
                new Entry { Name = "Coral", Color = new Color(1.00f, 0.42f, 0.36f) },
            };
        }

        public static NutColorPalette LoadOrDefault()
        {
            var p = Resources.Load<NutColorPalette>(ResourcePath);
            return p != null ? p : CreateInstance<NutColorPalette>();
        }
    }
}
