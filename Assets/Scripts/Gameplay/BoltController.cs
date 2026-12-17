using System.Collections;
using NutCrown.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// One bolt on the board: round pedestal, threaded shaft, slot positions for nuts,
    /// a halo for selection / hints, and the little crown that appears when it is complete.
    /// </summary>
    public sealed class BoltController : MonoBehaviour
    {
        public const float NutGap = 0.015f;

        private MeshRenderer _halo;
        private Material _haloMaterial;
        private GameObject _crown;
        private Coroutine _haloPulse;
        private Coroutine _shake;
        private Transform _visualRoot;

        public int Index { get; private set; }
        public int Capacity { get; private set; }
        public float ShaftHeight { get; private set; }
        public float TopY => ProceduralMeshes.BoltBaseHeight + ShaftHeight;

        public static float SlotPitch => ProceduralMeshes.NutHeight + NutGap;

        public static float ShaftHeightFor(int capacity) => capacity * SlotPitch + 0.28f;

        public void Build(int index, int capacity, MaterialLibrary materials, Material shaftMat, Material baseMat)
        {
            Index = index;
            Capacity = capacity;
            ShaftHeight = ShaftHeightFor(capacity);
            name = "Bolt " + index;

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);

            var baseGo = new GameObject("Base");
            baseGo.transform.SetParent(_visualRoot, false);
            baseGo.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.BoltBase();
            baseGo.AddComponent<MeshRenderer>().sharedMaterial = baseMat;

            var shaft = new GameObject("Shaft");
            shaft.transform.SetParent(_visualRoot, false);
            shaft.transform.localPosition = new Vector3(0f, ProceduralMeshes.BoltBaseHeight, 0f);
            shaft.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.BoltShaft(ShaftHeight);
            shaft.AddComponent<MeshRenderer>().sharedMaterial = shaftMat;

            var halo = new GameObject("Halo");
            halo.transform.SetParent(transform, false);
            halo.transform.localPosition = new Vector3(0f, ProceduralMeshes.BoltBaseHeight + 0.01f, 0f);
            halo.transform.localScale = Vector3.one * 1.7f;
            halo.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Quad();
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _halo = halo.AddComponent<MeshRenderer>();
            _haloMaterial = new Material(materials.Transparent(Color.white, TextureFactory.GlowRing, "halo"));
            _halo.sharedMaterial = _haloMaterial;
            _halo.shadowCastingMode = ShadowCastingMode.Off;
            _halo.receiveShadows = false;
            _halo.enabled = false;
        }

        /// <summary>Local position (relative to the bolt) of slot index 0 = bottom.</summary>
        public Vector3 SlotLocalPosition(int slot) =>
            new Vector3(0f, ProceduralMeshes.BoltBaseHeight + 0.02f + ProceduralMeshes.NutHeight * 0.5f + slot * SlotPitch, 0f);

        /// <summary>World position of a slot.</summary>
        public Vector3 SlotWorldPosition(int slot) => transform.TransformPoint(SlotLocalPosition(slot));

        public void ShowHalo(Color color, bool pulse)
        {
            if (_halo == null) return;
            _halo.enabled = true;
            MaterialLibrary.SetColor(_haloMaterial, color);
            if (_haloPulse != null) StopCoroutine(_haloPulse);
            _haloPulse = pulse ? StartCoroutine(PulseHalo(color)) : null;
        }

        public void HideHalo()
        {
            if (_haloPulse != null) StopCoroutine(_haloPulse);
            _haloPulse = null;
            if (_halo != null) _halo.enabled = false;
        }

        private IEnumerator PulseHalo(Color color)
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float k = 0.55f + 0.45f * Mathf.Sin(t * 6f);
                MaterialLibrary.SetColor(_haloMaterial, new Color(color.r, color.g, color.b, color.a * k));
                _halo.transform.localScale = Vector3.one * (1.6f + 0.12f * Mathf.Sin(t * 6f));
                yield return null;
            }
        }

        public void Shake()
        {
            if (_shake != null) StopCoroutine(_shake);
            _visualRoot.localPosition = Vector3.zero;
            _shake = StartCoroutine(Tween.Shake(_visualRoot, 0.09f, 0.35f));
        }

        public void SetCompleted(bool completed, MaterialLibrary materials, bool animate)
        {
            if (completed)
            {
                if (_crown == null)
                {
                    _crown = CrownFactory.Create(transform, materials, false);
                    _crown.name = "BoltCrown";
                }
                _crown.SetActive(true);
                _crown.transform.localPosition = new Vector3(0f, TopY + 0.12f, 0f);
                if (animate)
                {
                    _crown.transform.localScale = Vector3.zero;
                    StartCoroutine(Tween.Scale(_crown.transform, Vector3.zero, Vector3.one * 0.42f, 0.45f, Ease.OutBack));
                    StartCoroutine(SpinCrown(_crown.transform));
                }
                else
                {
                    _crown.transform.localScale = Vector3.one * 0.42f;
                }
            }
            else if (_crown != null)
            {
                _crown.SetActive(false);
            }
        }

        private IEnumerator SpinCrown(Transform crown)
        {
            float t = 0f;
            while (t < 0.8f && crown != null)
            {
                t += Time.deltaTime;
                crown.localRotation = Quaternion.Euler(0f, Ease.OutCubic(Mathf.Clamp01(t / 0.8f)) * 360f, 0f);
                yield return null;
            }
        }
    }
}
