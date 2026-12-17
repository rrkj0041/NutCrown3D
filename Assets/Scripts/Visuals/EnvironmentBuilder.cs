using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Visuals
{
    /// <summary>
    /// Builds the scene's look at runtime: camera, navy-to-purple gradient backdrop,
    /// key/fill lights, ambient gradient, a procedural reflection cubemap (for glossy
    /// plastic highlights) and slow floating dust particles.
    /// </summary>
    public sealed class EnvironmentBuilder
    {
        public static readonly Color TopColor = new Color(0.30f, 0.13f, 0.52f);
        public static readonly Color BottomColor = new Color(0.04f, 0.05f, 0.18f);
        public static readonly Color GlowColor = new Color(0.55f, 0.30f, 0.85f);

        public Camera Camera { get; private set; }
        public Light KeyLight { get; private set; }

        public Camera Build(Transform root, MaterialLibrary materials, bool shadows)
        {
            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(root, false);
            Camera = camGo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = BottomColor;
            Camera.fieldOfView = 38f;
            Camera.nearClipPlane = 0.3f;
            Camera.farClipPlane = 80f;
            Camera.allowHDR = false;
            Camera.allowMSAA = true;
            camGo.AddComponent<AudioListener>();

            BuildBackdrop(Camera, materials);

            // Lights
            var key = new GameObject("Key Light");
            key.transform.SetParent(root, false);
            key.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            KeyLight = key.AddComponent<Light>();
            KeyLight.type = LightType.Directional;
            KeyLight.color = new Color(1f, 0.96f, 0.9f);
            KeyLight.intensity = 1.15f;
            KeyLight.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            KeyLight.shadowStrength = 0.55f;

            var fill = new GameObject("Fill Light");
            fill.transform.SetParent(root, false);
            fill.transform.rotation = Quaternion.Euler(25f, 150f, 0f);
            Light fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.62f, 0.55f, 1f);
            fillLight.intensity = 0.45f;
            fillLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.55f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.30f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.10f, 0.22f);
            RenderSettings.fog = false;

            SetupReflections(root);
            BuildDust(root, materials);
            return Camera;
        }

        private static void BuildBackdrop(Camera cam, MaterialLibrary materials)
        {
            const int w = 4;
            const int h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "BackdropGradient"
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = Color.Lerp(BottomColor, TopColor, Mathf.SmoothStep(0f, 1f, t));
                // Soft glow band in the upper middle where the board sits.
                float glow = Mathf.Exp(-Mathf.Pow((t - 0.62f) / 0.18f, 2f)) * 0.35f;
                c = Color.Lerp(c, GlowColor, glow);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            var go = new GameObject("Backdrop");
            go.transform.SetParent(cam.transform, false);
            float dist = cam.farClipPlane * 0.9f;
            float height = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.3f;
            go.transform.localPosition = new Vector3(0f, 0f, dist);
            go.transform.localScale = new Vector3(height * 1.2f, height, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Quad();
            var mr = go.AddComponent<MeshRenderer>();
            Material m = materials.Transparent(Color.white, tex, "backdrop");
            m.renderQueue = (int)RenderQueue.Background;
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void SetupReflections(Transform root)
        {
            const int size = 32;
            var cube = new Cubemap(size, TextureFormat.RGBA32, false) { name = "StudioReflection" };
            for (int f = 0; f < 6; f++)
            {
                var face = (CubemapFace)f;
                var colors = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector3 dir = FaceDirection(face, (x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                        float up = dir.y;
                        Color c = Color.Lerp(new Color(0.10f, 0.08f, 0.22f), new Color(0.75f, 0.70f, 0.95f), Mathf.Clamp01(up * 0.5f + 0.5f));
                        // Two soft "softbox" highlights give the plastic its toy-like shine.
                        float box1 = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(dir, new Vector3(-0.4f, 0.8f, -0.45f).normalized)), 24f);
                        float box2 = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(dir, new Vector3(0.7f, 0.4f, -0.6f).normalized)), 40f);
                        c += Color.white * (box1 * 1.4f + box2 * 0.8f);
                        colors[y * size + x] = c;
                    }
                }
                cube.SetPixels(colors, face);
            }
            cube.Apply(false, false);

#if UNITY_2022_1_OR_NEWER
            RenderSettings.customReflectionTexture = cube;
#else
            RenderSettings.customReflection = cube;
#endif
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;

            var probeGo = new GameObject("Reflection Probe");
            probeGo.transform.SetParent(root, false);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cube;
            probe.size = new Vector3(200f, 200f, 200f);
            probe.importance = 1;
        }

        private static Vector3 FaceDirection(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u).normalized;
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u).normalized;
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v).normalized;
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v).normalized;
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f).normalized;
                default: return new Vector3(-u, -v, -1f).normalized;
            }
        }

        private static void BuildDust(Transform root, MaterialLibrary materials)
        {
            var go = new GameObject("Ambient Sparkles");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 2f, 3f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 1f, 0.7f), new Color(0.6f, 0.75f, 1f, 0.5f));
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 7f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 12f, 8f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materials.Transparent(Color.white, TextureFactory.SoftDot, "dust");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
        }
    }
}
