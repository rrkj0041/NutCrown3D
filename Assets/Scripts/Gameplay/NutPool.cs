using System.Collections.Generic;
using UnityEngine;

namespace NutCrown.Gameplay
{
    /// <summary>Object pool for nuts: levels are rebuilt without Instantiate/Destroy churn.</summary>
    public sealed class NutPool : MonoBehaviour
    {
        private readonly Stack<NutController> _free = new Stack<NutController>();
        private Mesh _mesh;

        public void Initialize(Mesh mesh, int prewarm)
        {
            _mesh = mesh;
            for (int i = 0; i < prewarm; i++)
            {
                NutController n = CreateNut();
                n.gameObject.SetActive(false);
                _free.Push(n);
            }
        }

        private NutController CreateNut()
        {
            var go = new GameObject("Nut");
            go.transform.SetParent(transform, false);
            return go.AddComponent<NutController>();
        }

        public NutController Get(Transform parent, Material material, int colorIndex)
        {
            NutController n = _free.Count > 0 ? _free.Pop() : CreateNut();
            n.transform.SetParent(parent, false);
            n.gameObject.SetActive(true);
            n.Setup(_mesh, material, colorIndex);
            return n;
        }

        public void Release(NutController nut)
        {
            if (nut == null) return;
            nut.StopMotion();
            nut.gameObject.SetActive(false);
            nut.transform.SetParent(transform, false);
            _free.Push(nut);
        }
    }
}
