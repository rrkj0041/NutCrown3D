using UnityEngine;

namespace NutCrown.Data
{
    /// <summary>Object colors for nut color indices 0..N. Bright, toy-like and distinguishable.</summary>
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

        [Range(0f, 1f)] public float NutSmoothness = 0.82f;
        public Color BoltColor = new Color(0.93f, 0.93f, 0.97f);
        public Color BoltBaseColor = new Color(0.97f, 0.96f, 1f);
        public Color BoardColor = new Color(0.36f, 0.27f, 0.62f);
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
                new Entry { Name = "Orange", Color = new Color(1.00f, 0.52f, 0.10f) },
                new Entry { Name = "Blue", Color = new Color(0.16f, 0.48f, 1.00f) },
                new Entry { Name = "Yellow", Color = new Color(1.00f, 0.84f, 0.12f) },
                new Entry { Name = "Pink", Color = new Color(1.00f, 0.38f, 0.70f) },
                new Entry { Name = "Green", Color = new Color(0.22f, 0.82f, 0.30f) },
                new Entry { Name = "Purple", Color = new Color(0.60f, 0.30f, 0.96f) },
                new Entry { Name = "Red", Color = new Color(0.94f, 0.18f, 0.20f) },
                new Entry { Name = "Teal", Color = new Color(0.08f, 0.80f, 0.80f) },
                new Entry { Name = "White", Color = new Color(0.96f, 0.96f, 0.98f) },
                new Entry { Name = "Lime", Color = new Color(0.72f, 0.96f, 0.16f) },
                new Entry { Name = "Brown", Color = new Color(0.58f, 0.36f, 0.18f) },
                new Entry { Name = "Navy", Color = new Color(0.20f, 0.22f, 0.62f) },
            };
        }

        public static NutColorPalette LoadOrDefault()
        {
            var p = Resources.Load<NutColorPalette>(ResourcePath);
            return p != null ? p : CreateInstance<NutColorPalette>();
        }
    }
}
