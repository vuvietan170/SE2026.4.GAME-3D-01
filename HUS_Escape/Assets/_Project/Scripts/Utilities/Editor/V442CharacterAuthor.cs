using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class V38Production
{
    private const string CharacterArt442 = "Assets/_Project/Art/V44_2";
    private const string Original442 = "Assets/_Project/Art/V40/MinhAn_Hybrid_Expression.fbx";

    public static void InstallCharacter442()
    {
        var original = LoadVisual442(Original442);
        var revision = LoadVisual442(CharacterArt442 + "/MinhAn_Expression442.fbx");
        var mesh = revision.sharedMesh;
        var materialOrder = revision.sharedMaterials.Select(material =>
            Array.FindIndex(original.sharedMaterials, old => old.name == material.name)).ToArray();
        if (materialOrder.Any(i => i < 0) || mesh.GetBlendShapeIndex("AnBlinkL") < 0 ||
            mesh.GetBlendShapeIndex("AnJaw") < 0 || !ComparableBindPose442(original,revision))
            throw new InvalidDataException("The candidate does not retain the accepted skin bindings.");

        foreach (var area in Areas)
        {
            var scene = Open(area);
            var before = Snapshot(scene).ToHashSet(StringComparer.Ordinal);
            var entry = All<JourneySceneEntry>(scene).Single();
            var skin = entry.player.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r => r.name == "Asian_University_Student");
            var palette = skin.sharedMaterials;
            var mapping = skin.bones.Where(b => b).ToDictionary(b => b.name);
            var mapped = revision.bones.Select(b => mapping.TryGetValue(b.name,out var bone) ? bone :
                throw new InvalidDataException("Cannot preserve bone " + b.name)).ToArray();
            skin.sharedMaterials = materialOrder.Select((index, slot) =>
                PolishSurface442(palette[index],revision.sharedMaterials[slot].name)).ToArray();
            skin.sharedMesh = mesh;
            skin.bones = mapped;
            var bounds = skin.localBounds;
            bounds.Encapsulate(revision.localBounds);
            skin.localBounds = bounds;
            EditorUtility.SetDirty(skin);

            if (area == "Floor01")
            {
                FitCinematicHandset442(All<CinematicSeatedMocap>(scene).Single());
                var animation=entry.player.GetComponentsInChildren<Animator>(true).First(a=>a.isHuman && a.runtimeAnimatorController);
                var motion=animation.GetComponent<HUSEscape.Player.PlayerMotionPresentation>();
                if(!motion) motion=animation.gameObject.AddComponent<HUSEscape.Player.PlayerMotionPresentation>();
                var treads=All<MeshRenderer>(scene).Where(r => r.name.StartsWith("Bậc ",StringComparison.Ordinal) &&
                    r.sharedMaterial && r.sharedMaterial.name=="T3V3_TreadPlate").Select(r => r.bounds).ToArray();
                if(!motion || treads.Length < 35) throw new InvalidDataException("Stair support source missing. Renderer count "+treads.Length);
                var serialized=new SerializedObject(motion);
                var surfaces=serialized.FindProperty("authoredStairTreads");
                surfaces.arraySize=treads.Length;
                for(int i=0;i<treads.Length;i++) surfaces.GetArrayElementAtIndex(i).boundsValue=treads[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[V44.2] Foot IK uses {treads.Length} visual tread bounds; collision remains unchanged.");
            }

            if (!before.SetEquals(Snapshot(scene)))
                throw new IOException("Original gameplay scene bindings changed in " + scene.name);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException(scene.path);
            Debug.Log($"[V44.2] {scene.name}: {mesh.vertexCount} vertices, {mapped.Length} mapped bones, {mesh.blendShapeCount} shape keys.");
        }

        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }

    private static SkinnedMeshRenderer LoadVisual442(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) throw new FileNotFoundException(path);
        return asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
    }

    private static bool ComparableBindPose442(SkinnedMeshRenderer first,SkinnedMeshRenderer second)
    {
        var formerPoses = first.sharedMesh.bindposes;
        var newPoses = second.sharedMesh.bindposes;
        var map = first.bones.Select((bone,index) => (bone.name,index)).ToDictionary(pair => pair.name,pair => pair.index);
        for (int i = 0; i < second.bones.Length; i++)
        {
            if (!map.TryGetValue(second.bones[i].name,out int prior)) return false;
            for (int k = 0; k < 16; k++)
                if (Mathf.Abs(formerPoses[prior][k]-newPoses[i][k]) > .025f)
                    return false;
        }
        return first.bones.Length == second.bones.Length;
    }

    private static Material PolishSurface442(Material source,string slot)
    {
        string use = slot switch
        {
            "V40 Mint head" => "Face",
            "V40 Mint hair" => "Hair",
            "V40 Neck Transition" => "Neck",
            "Resort shirt" => "Overshirt",
            "Backpack" => "Backpack",
            "Sneaker outsole" => "Sole",
            _ => null
        };
        if (use == null || !source) return source;

        string path = CharacterArt442 + "/Mint " + use + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(source) { name = "Mint " + use };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetFloat("_Metallic",0);
        material.SetFloat("_Smoothness",use switch
        {
            "Face" => .236f, "Neck" => .231f, "Hair" => .265f,
            "Overshirt" => .16f, "Backpack" => .11f, _ => .14f
        });
        if (use is "Face" or "Neck" or "Hair")
        {
            material.SetFloat("_EnvironmentReflections",0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }
        if (material.GetTexture("_BumpMap"))
        {
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale",use is "Face" or "Neck" ? .27f : .40f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void FitCinematicHandset442(CinematicSeatedMocap track)
    {
        var settings = new SerializedObject(track);
        var root = (Transform)settings.FindProperty("deskHandset").objectReferenceValue;
        var text = (TextMesh)settings.FindProperty("phoneDisplay").objectReferenceValue;
        if (!root || !text) throw new InvalidDataException("Cinematic handset binding missing");
        if (root.Find("V44.2 Handset"))
        {
            text.characterSize = .00156f;
            if (settings.FindProperty("phoneSpill").objectReferenceValue is Light existing)
            {
                existing.transform.localPosition = new Vector3(0,.084f,0);
                existing.intensity = .008f;
            }
            return;
        }
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            if (renderer.transform != text.transform) renderer.enabled = false;

        var shell = new GameObject("V44.2 Handset").transform;
        shell.SetParent(root,false);
        var scale = root.lossyScale;
        shell.localScale = new Vector3(1 / Mathf.Abs(scale.x),1 / Mathf.Abs(scale.y),1 / Mathf.Abs(scale.z));
        var frame = PhoneMaterial442("Graphite edge",new Color(.063f,.073f,.082f),.51f,.62f);
        var backing = PhoneMaterial442("Soft back",new Color(.021f,.024f,.032f),.29f,.08f);
        var glass = PhoneMaterial442("Dark lock glass",new Color(.037f,.058f,.084f),.58f,.1f);
        glass.EnableKeyword("_EMISSION");
        glass.SetColor("_EmissionColor",new Color(.018f,.033f,.062f));
        var lens = PhoneMaterial442("Optical inset",new Color(.018f,.036f,.060f),.76f,.3f);

        PhonePart442(shell,"Milled frame",Vector3.zero,.071f,.146f,.0090f,.008f,frame);
        PhonePart442(shell,"Lower backing",new Vector3(0,-.0050f,0),.068f,.143f,.0030f,.007f,backing);
        PhonePart442(shell,"Flush lock screen",new Vector3(0,.00485f,0),.063f,.135f,.0010f,.006f,glass);
        PhonePart442(shell,"Power button",new Vector3(.0355f,0,.031f),.0016f,.016f,.0025f,.0007f,backing);
        PhonePart442(shell,"Camera island",new Vector3(-.021f,-.0071f,.052f),.019f,.027f,.0022f,.0038f,frame);
        PhonePart442(shell,"Rear lens wide",new Vector3(-.022f,-.0085f,.0587f),.0093f,.0093f,.0015f,.004f,lens);
        PhonePart442(shell,"Rear lens portrait",new Vector3(-.022f,-.0085f,.0464f),.0082f,.0082f,.0015f,.0037f,lens);

        text.transform.SetParent(shell,false);
        text.transform.localPosition = new Vector3(0,.0060f,.025f);
        text.transform.localRotation = Quaternion.Euler(90,0,0);
        text.transform.localScale = Vector3.one;
        text.fontSize = 52;
        text.characterSize = .00156f;
        text.alignment = TextAlignment.Center;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(.84f,.91f,.98f);
        text.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var spill = new GameObject("Lock screen bounce").AddComponent<Light>();
        spill.transform.SetParent(shell,false);
        spill.transform.localPosition = new Vector3(0,.084f,0);
        spill.type = LightType.Point;
        spill.range = .56f;
        spill.color = new Color(.72f,.84f,1f);
        spill.intensity = .008f;
        spill.shadows = LightShadows.None;
        spill.enabled = false;
        settings.FindProperty("phoneSpill").objectReferenceValue = spill;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material PhoneMaterial442(string name,Color color,float smoothness,float metal)
    {
        string path = CharacterArt442 + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        material.SetFloat("_Smoothness",smoothness);
        material.SetFloat("_Metallic",metal);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void PhonePart442(Transform parent,string name,Vector3 center,float width,float length,
        float depth,float radius,Material material)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        for (int height = 0; height <= 1; height++)
        for (int corner = 0; corner < 4; corner++)
        for (int segment = 0; segment <= 5; segment++)
        {
            float angle = (corner + segment / 5f) * Mathf.PI * .5f;
            float x = (width*.5f-radius) * (corner is 0 or 3 ? 1 : -1) + radius*Mathf.Cos(angle);
            float z = (length*.5f-radius) * (corner < 2 ? 1 : -1) + radius*Mathf.Sin(angle);
            vertices.Add(new Vector3(x,(height-.5f)*depth,z));
            uv.Add(new Vector2(x/width+.5f,z/length+.5f));
        }
        const int ring = 24;
        var indices = new List<int>();
        for (int i = 1; i < ring-1; i++)
        {
            indices.AddRange(new[] {0,i,i+1});
            indices.AddRange(new[] {ring,ring+i+1,ring+i});
        }
        for (int i = 0; i < ring; i++)
        {
            int next = (i+1)%ring;
            indices.AddRange(new[] {i,ring+i,ring+next,i,ring+next,next});
        }
        string path = CharacterArt442 + "/Phone " + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh,path);
        }
        var model = new GameObject(name);
        model.transform.SetParent(parent,false);
        model.transform.localPosition = center;
        model.AddComponent<MeshFilter>().sharedMesh = mesh;
        model.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
}

