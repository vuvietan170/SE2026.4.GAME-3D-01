
using UnityEngine;

namespace HUSEscape.World
{
    [DisallowMultipleComponent]
    public sealed class PhysicalScreenText : MonoBehaviour
    {
        private TextMesh label;
        private MeshRenderer surface;
        private Material material;
        private Material original;

        internal static void Apply(TextMesh text)
        {
            if (text && !text.TryGetComponent<PhysicalScreenText>(out _))
                text.gameObject.AddComponent<PhysicalScreenText>();
        }

        internal static void ApplyChildren(Transform root)
        {
            if (!root) return;
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true)) Apply(text);
        }

        private void Awake()
        {
            label=GetComponent<TextMesh>();
            surface=GetComponent<MeshRenderer>();
            var template=Resources.Load<Material>("PhysicalScreenText");
            if (!label || !surface || !template) return;
            original=surface.sharedMaterial;
            material=new Material(template);
            surface.sharedMaterial=material;
            Refresh(label.font);
            Font.textureRebuilt+=Refresh;
        }

        private void Refresh(Font changed)
        {
            if (material && changed && changed==label.font)
                material.mainTexture=changed.material.mainTexture;
        }

        private void OnDestroy()
        {
            Font.textureRebuilt-=Refresh;
            if (surface && material && surface.sharedMaterial==material) surface.sharedMaterial=original;
            if (material) Destroy(material);
        }
    }
}
