using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace World
{
    /// <summary>
    /// Rola: obiekt sceny z jedną siatką tworzoną w kodzie. Pilnuje, żeby stara siatka znikała z pamięci.
    /// Zmienia: tylko własny obiekt. Używane przez: LabyrinthModelView.
    /// </summary>
    public class ModelPart
    {
        private readonly GameObject body;
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;

        public ModelPart(string name, Transform parent, bool castsShadows)
        {
            body = new GameObject(name);
            body.transform.SetParent(parent, false);
            filter = body.AddComponent<MeshFilter>();
            renderer = body.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = castsShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        public void Show(SolidMesh solid)
        {
            Object.Destroy(filter.sharedMesh);
            filter.sharedMesh = solid.ToMesh();
            renderer.sharedMaterials = solid.Materials.ToArray();
        }

        public void SetVisible(bool visible)
        {
            body.SetActive(visible);
        }

        public void Destroy()
        {
            Object.Destroy(filter.sharedMesh);
            Object.Destroy(body);
        }
    }
}
