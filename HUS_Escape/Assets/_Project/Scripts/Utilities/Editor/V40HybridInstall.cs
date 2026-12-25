
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    public static void InstallPolishedHybrid40()
    {
        var original = AssetDatabase.LoadAssetAtPath<GameObject>(OldStudent40);
        var originalMaterials = original.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials;
        foreach (string area in Areas)
        {
            var scene = Open(area);
            var snapshot = Snapshot(scene);
            var actor = All<JourneySceneEntry>(scene).Single().player;
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Asian_University_Student");
            if (skin.sharedMaterials.Any(m => m && m.name == "Minh An skin transition"))
                continue;
            var animator = actor.GetComponentInChildren<Animator>(true);
            var avatar = animator.avatar;
            var controller = animator.runtimeAnimatorController;
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var backpack = skin.sharedMaterials.Where(MidnightCinematic.IsBackpackMaterial).ToArray();
            BindHybridSkin40(skin,originalMaterials);
            if (animator.avatar != avatar || animator.runtimeAnimatorController != controller ||
                animator.GetBoneTransform(HumanBodyBones.RightHand) != hand ||
                animator.GetBoneTransform(HumanBodyBones.LeftFoot) != foot ||
                backpack.Any(m => !skin.sharedMaterials.Contains(m)))
                throw new InvalidDataException("Hybrid failed to preserve the existing interaction rig or backpack.");
            Check38_1(scene,snapshot);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V40 hybrid] {area} uses the polished hybrid; existing Avatar, controller, contact bones and gameplay bindings preserved.");
        }
        AssetDatabase.SaveAssets();
    }
}
