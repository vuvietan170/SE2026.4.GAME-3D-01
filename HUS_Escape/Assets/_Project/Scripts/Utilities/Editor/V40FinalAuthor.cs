
using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Expressive40 = "Assets/_Project/Art/V40/MinhAn_Hybrid_Expression.fbx";
    private const string FinalMarker40 = "V40 final lighting and architectural detail";

    public static void AuthorFinalV40()
    {
        V22T3Environment.LoadPrefabs();
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/V40/PhysicalScreenText.shader");
        if(!shader)throw new InvalidDataException("Physical text shader not imported.");
        const string labelMaterial="Assets/_Project/Resources/PhysicalScreenText.mat";
        if(!AssetDatabase.LoadAssetAtPath<Material>(labelMaterial))
            AssetDatabase.CreateAsset(new Material(shader),labelMaterial);
        var oldModel=AssetDatabase.LoadAssetAtPath<GameObject>(Hybrid40);
        var basePalette=oldModel.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials;
        foreach(var area in Areas)
        {
            var scene=Open(area);
            if(scene.GetRootGameObjects().Any(item=>item.name==FinalMarker40))
                throw new InvalidDataException("Already finalized "+scene.name);
            var before=Snapshot(scene);
            var entry=All<JourneySceneEntry>(scene).Single();
            var actor=entry.player.GetComponentInChildren<Animator>(true);
            var skin=entry.player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(m=>m.name=="Asian_University_Student");
            var priorHand=actor.GetBoneTransform(HumanBodyBones.RightHand);
            BindHybridSkin40(skin,basePalette,Expressive40);
            if(skin.sharedMesh.GetBlendShapeIndex("An_Alert")<0 || skin.sharedMesh.GetBlendShapeIndex("An_Round")<0 ||
                actor.GetBoneTransform(HumanBodyBones.RightHand)!=priorHand)
                throw new InvalidOperationException("Face export lost its morphs or the existing hand binding.");
            var root=new GameObject(FinalMarker40).transform;
            var plaster=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
            if(!plaster)throw new InvalidDataException("Installed plaster missing.");
            var colors=area=="Floor01" ? new[]{new Color(.68f,.66f,.55f),new Color(.54f,.60f,.56f),new Color(.53f,.55f,.57f)}
                : new[]{area=="Campus"?new Color(.56f,.58f,.59f):new Color(.71f,.68f,.60f)};
            var finishes=colors.Select((c,i)=>{
                var mat = Finish40Material(area+" PBR detail "+i,c,.27f,0f);
                mat.SetTexture("_BaseMap",plaster.GetTexture("_BaseMap"));
                mat.SetTexture("_BumpMap",plaster.GetTexture("_BumpMap"));
                mat.SetTextureScale("_BaseMap",new Vector2(2,1));
                mat.SetFloat("_BumpScale",.31f);
                mat.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(mat);
                return mat;
            }).ToArray();
            foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray())
            {
                var parent=r.transform.parent;
                if(!parent || !(parent.name.StartsWith("Fitted lower wall panel",StringComparison.Ordinal) ||
                    parent.name is "Wall protection and skirting" or "Recess band at facade edge" or "Fitted filing room wainscot" or "Side wall protective tile"))continue;
                int level=area=="Floor01"?(r.bounds.center.y>10.8f?2:r.bounds.center.y>5.4f?1:0):0;
                r.sharedMaterials=r.sharedMaterials.Select(_=>finishes[level]).ToArray();
            }
            if(area=="Floor01")
            {
                foreach(float z in new[]{22.3f,37.8f,53.55f})
                    Mount("WallHalfPanel",root,"Shallow corridor cornice",new Vector3(-6.84f,4.88f,z),
                        new Vector3(3.1f,.19f,.14f),Side);
                var track=All<CinematicSeatedMocap>(scene).Single();
                var film=All<MidnightCinematic>(scene).Single();
                var coordinate=new SerializedObject(track);
                var furniture=(GameObject)coordinate.FindProperty("furniture").objectReferenceValue;
                Transform cue=film.work;
                var fill=new GameObject("Neutral LAB spill").AddComponent<Light>();
                fill.transform.SetParent(root);
                fill.transform.position=cue.position+new Vector3(-.70f,2.03f,.63f);
                fill.transform.rotation=Quaternion.LookRotation(cue.position+Vector3.up*1.18f-fill.transform.position,Vector3.up);
                fill.type=LightType.Spot; fill.spotAngle=89f; fill.innerSpotAngle=50f;
                fill.range=4.15f;fill.color=new Color(1f,.94f,.85f); fill.intensity=1.28f; fill.shadows=LightShadows.None;
                var guardLight=All<Light>(scene).Where(l=>l.type==LightType.Point && !l.transform.IsChildOf(furniture.transform) &&
                    Vector3.Distance(l.transform.position,cue.position)<6f && l.shadows==LightShadows.None &&
                    l.color.g>l.color.r*1.08f).ToArray();
                foreach(var light in guardLight) light.color=Color.Lerp(light.color,new Color(1f,.965f,.89f),.60f);
            }
            else if(area=="Campus")
            {
                foreach(float x in new[]{-4.35f,4.35f})
                    Mount("WallHalfPanel",root,"Entrance soffit below rain canopy",new Vector3(x,3.12f,.62f),
                        new Vector3(2.9f,.14f,1.05f),Quaternion.identity);
            }
            else
            {
                var counter=All<MeshRenderer>(scene).Single(r=>r.name=="Reception_Counter");
                var p=counter.bounds;
                Coat40(Mount("WallHalfPanel",root,"Finished administrative counter plinth",
                    new Vector3(p.center.x,.24f,p.min.z-.039f),new Vector3(p.size.x-.08f,.25f,.065f),Quaternion.identity),finishes[0]);
            }
            Check38_1(scene,before);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
            Debug.Log("[V40 final] "+area+" finished; present skin blend shapes "+skin.sharedMesh.blendShapeCount);
        }
        AssetDatabase.SaveAssets();
    }
}
