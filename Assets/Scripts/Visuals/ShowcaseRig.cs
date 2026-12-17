using System.Collections;
using NutCrown.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Visuals
{
    /// <summary>
    /// The "crown floating above colorful nuts" display shown behind the main menu and the
    /// victory screen. Lives off to the side of the board; the CameraDirector swings over to it.
    /// </summary>
    public sealed class ShowcaseRig : MonoBehaviour
    {
        public static readonly Vector3 WorldPosition = new Vector3(40f, 0f, 0f);

        private Transform _crown;
        private Transform _rays;
        private ParticleSystem _sparkles;
        private float _time;
        private Coroutine _celebrate;

        public Transform Anchor { get; private set; }

        public void Build(MaterialLibrary materials, NutColorPalette palette)
        {
            transform.position = WorldPosition;

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(transform, false);
            // Aim slightly above the crown so it sits below the menu title.
            anchor.localPosition = new Vector3(0f, 1.45f, 0f);
            Anchor = anchor;

            // Rays behind the crown.
            var rays = new GameObject("Rays");
            rays.transform.SetParent(transform, false);
            rays.transform.localPosition = new Vector3(0f, 1.9f, 3.5f);
            rays.transform.localScale = Vector3.one * 9f;
            rays.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Quad();
            var rr = rays.AddComponent<MeshRenderer>();
            rr.sharedMaterial = materials.Transparent(new Color(1f, 0.78f, 0.55f, 0.35f), TextureFactory.Rays.texture, "rays");
            rr.shadowCastingMode = ShadowCastingMode.Off;
            rr.receiveShadows = false;
            _rays = rays.transform;

            // Pedestal of nuts: a small mound of colorful nuts.
            Mesh nutMesh = ProceduralMeshes.Nut();
            var rng = new System.Random(7);
            int[] ringCounts = { 9, 6, 3 };
            float[] ringRadius = { 1.45f, 0.95f, 0.45f };
            int colorIndex = 0;
            for (int ring = 0; ring < ringCounts.Length; ring++)
            {
                for (int i = 0; i < ringCounts[ring]; i++)
                {
                    float a = (i + ring * 0.37f) / ringCounts[ring] * Mathf.PI * 2f;
                    var nut = new GameObject("ShowNut");
                    nut.transform.SetParent(transform, false);
                    nut.transform.localPosition = new Vector3(Mathf.Cos(a) * ringRadius[ring], ring * 0.26f, Mathf.Sin(a) * ringRadius[ring] * 0.75f);
                    nut.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f - 15f);
                    nut.AddComponent<MeshFilter>().sharedMesh = nutMesh;
                    var mr = nut.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = materials.Lit(palette.Get(colorIndex++ % 6), 0f, palette.NutSmoothness, "nut" + ((colorIndex - 1) % 6));
                }
            }

            GameObject crown = CrownFactory.Create(transform, materials, true);
            crown.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            crown.transform.localScale = Vector3.one * 1.5f;
            crown.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            _crown = crown.transform;

            // Looping sparkles around the crown.
            var sp = new GameObject("CrownSparkles");
            sp.transform.SetParent(transform, false);
            sp.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            _sparkles = sp.AddComponent<ParticleSystem>();
            _sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _sparkles.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.8f, 1f));
            main.maxParticles = 50;
            main.playOnAwake = true;
            ParticleSystem.EmissionModule em = _sparkles.emission;
            em.rateOverTime = 14f;
            ParticleSystem.ShapeModule shape = _sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.3f;
            ParticleSystem.SizeOverLifetimeModule sol = _sparkles.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0f, 1f, 0f));
            var psr = sp.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = materials.Transparent(Color.white, TextureFactory.Sparkle, "fx_sparkle");
            psr.shadowCastingMode = ShadowCastingMode.Off;
            _sparkles.Play();
        }

        private void Update()
        {
            if (_crown == null) return;
            _time += Time.unscaledDeltaTime;
            _crown.localPosition = new Vector3(0f, 1.75f + Mathf.Sin(_time * 1.6f) * 0.12f, 0f);
            _crown.localRotation = Quaternion.Euler(-12f, _time * 35f, 0f);
            if (_rays != null) _rays.localRotation = Quaternion.Euler(0f, 0f, _time * 10f);
        }

        /// <summary>Crown drops in with a bounce and a burst of sparkles (victory).</summary>
        public void Celebrate()
        {
            if (_celebrate != null) StopCoroutine(_celebrate);
            _celebrate = StartCoroutine(CelebrateRoutine());
        }

        private IEnumerator CelebrateRoutine()
        {
            _crown.localScale = Vector3.zero;
            yield return Tween.Scale(_crown, Vector3.zero, Vector3.one * 1.5f, 0.6f, Ease.OutBack);
            _sparkles.Emit(30);
            _celebrate = null;
        }
    }
}
