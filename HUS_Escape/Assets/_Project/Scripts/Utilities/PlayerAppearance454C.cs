using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HUSEscape.World
{
    internal sealed class PlayerAppearance454C : MonoBehaviour
    {
        private readonly Dictionary<Material, Material> originals = new();
        private readonly Dictionary<(Material, bool), Material> matteMaterials = new();

        internal static void Apply(JourneySceneEntry area)
        {
            if (!area.player || area.TryGetComponent<PlayerAppearance454C>(out _)) return;
            var rig = area.player.GetComponentInChildren<Animator>(true);
            if (!rig || !rig.transform.Find("VALID native skeleton")) return;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader)
            {
                CampusExitPolish.MattePlayer(area);
                Debug.LogWarning("[V45.4.3 appearance] URP Unlit unavailable; retained matte-lit fallback.");
                return;
            }

            var appearance = area.gameObject.AddComponent<PlayerAppearance454C>();
            var backpack = rig.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(mesh => mesh.name == "Balo Minh An");
            if (backpack)
                backpack.transform.position += rig.transform.up * .11f + rig.transform.forward * .017f;

            int skins = 0;
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = skin.sharedMaterials;
                bool eyes = skin.name.EndsWith("_eye", System.StringComparison.OrdinalIgnoreCase);
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i]) materials[i] = appearance.Matte(materials[i], shader, eyes);
                skin.SetPropertyBlock(null);
                skin.sharedMaterials = materials;
                skins++;
            }
            Debug.Log($"[V45.4.3 appearance] {skins} native player skins use texture-only lighting; backpack raised={backpack!=null}.");
        }

        private Material Matte(Material source, Shader shader, bool eyes)
        {
            var key = (source,eyes);
            if (matteMaterials.TryGetValue(key,out var matte)) return matte;
            matte = new Material(shader) { name = source.name + " Gameplay Unlit" };
            if (source.HasProperty("_BaseMap"))
            {
                matte.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
                matte.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BaseMap"));
                matte.SetTextureScale("_BaseMap",source.GetTextureScale("_BaseMap"));
            }
            matte.SetColor("_BaseColor",eyes ? new Color(.44f,.45f,.47f) : new Color(.59f,.60f,.62f));
            originals.Add(matte,source);
            matteMaterials.Add(key,matte);
            return matte;
        }

        internal void RestoreCinematicMaterials(Animator actor)
        {
            if (!actor) return;
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = skin.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i] || !originals.TryGetValue(materials[i],out var original)) continue;
                    materials[i] = original;
                    changed = true;
                }
                if (changed) skin.sharedMaterials = materials;
            }
        }

        private void OnDestroy()
        {
            foreach (var material in originals.Keys)
                if (material) Destroy(material);
        }
}

}
