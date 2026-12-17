using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Visuals
{
    /// <summary>Assembles the original golden crown model from procedural meshes.</summary>
    public static class CrownFactory
    {
        private static readonly Color[] GemColors =
        {
            new Color(0.95f, 0.15f, 0.35f), // ruby
            new Color(0.15f, 0.55f, 1.00f), // sapphire
            new Color(0.20f, 0.90f, 0.45f), // emerald
            new Color(0.75f, 0.35f, 1.00f), // amethyst
            new Color(1.00f, 0.55f, 0.10f), // topaz
        };

        public static GameObject Create(Transform parent, MaterialLibrary materials, bool castShadows = true)
        {
            var root = new GameObject("Crown");
            root.transform.SetParent(parent, false);
            Material gold = materials.Lit(new Color(1f, 0.76f, 0.2f), 0.85f, 0.82f, "gold");

            AddPart(root.transform, "Band", ProceduralMeshes.CrownBand(), gold, Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
            AddPart(root.transform, "RingBottom", ProceduralMeshes.TorusMesh(0.5f, 0.045f), gold, new Vector3(0f, 0.02f, 0f), Quaternion.identity, Vector3.one, castShadows);
            AddPart(root.transform, "RingTop", ProceduralMeshes.TorusMesh(0.535f, 0.035f), gold, new Vector3(0f, 0.28f, 0f), Quaternion.identity, Vector3.one, castShadows);

            Vector3[] tips = ProceduralMeshes.CrownSpikeTips();
            for (int i = 0; i < tips.Length; i++)
            {
                Material pearl = materials.Lit(new Color(1f, 0.97f, 0.9f), 0.1f, 0.95f, "pearl");
                AddPart(root.transform, "Tip" + i, ProceduralMeshes.Gem(), pearl, tips[i], Quaternion.identity, Vector3.one * 0.11f, castShadows);
            }

            for (int i = 0; i < 5; i++)
            {
                float theta = i / 5f * Mathf.PI * 2f + Mathf.PI * 0.5f;
                float r = 0.535f;
                var pos = new Vector3(Mathf.Cos(theta) * r, 0.15f, Mathf.Sin(theta) * r);
                Vector3 outward = new Vector3(pos.x, 0f, pos.z).normalized;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, outward);
                Material gem = materials.Lit(GemColors[i % GemColors.Length], 0.2f, 0.95f, "gem");
                AddPart(root.transform, "Gem" + i, ProceduralMeshes.Gem(), gem, pos, rot, new Vector3(0.12f, 0.08f, 0.12f), castShadows);
            }
            return root;
        }

        private static void AddPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
