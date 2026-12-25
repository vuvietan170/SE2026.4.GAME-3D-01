using System;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class V32CinematicAuthor
{
    private const string Path = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private const string Campus = "Assets/_Project/Scenes/Campus_Prototype.unity";
    private const string Audio = "Assets/_Project/Audio/";
    private static readonly string[] Exterior =
    {
        "Campus_Architecture", "V18 Environment Art", "V19 World Models", "V23 World Art",
        "V25 • Môi trường", "V28 • Chi tiết mặt tiền Phòng Đào tạo", "V29 • Environment",
        "V7 facade details", "MainGate_Prototype", "TrainingOffice_CampusEntrance"
    };

    public static void Apply()
    {
        var scene=EditorSceneManager.OpenScene(Path);
        var story=UnityEngine.Object.FindAnyObjectByType<MidnightPrologue>();
        if (!story || story.cinematic) throw new InvalidOperationException("Expected the V31 LAB without V32 bindings.");
        V22T3Environment.LoadPrefabs();
        var stage=new GameObject("V32 • Ca phim 00:07");
        stage.transform.SetParent(story.transform,false);
        var film=stage.AddComponent<MidnightCinematic>();
        story.cinematic=film;
        film.story=story;
        var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Player/Asian_University_Student.fbx");
        film.studentModel=template.GetComponentInChildren<Animator>();
        if (!film.studentModel || !film.studentModel.avatar || !film.studentModel.avatar.isHuman)
            throw new InvalidOperationException("Cinematic cast needs a Humanoid student Avatar.");
        film.walk=AssetDatabase.LoadAllAssetsAtPath("Assets/Player/Animations/Walking.fbx")
            .OfType<AnimationClip>().First(clip=>!clip.name.StartsWith("__"));
        film.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        film.work=Mark(stage.transform,"Trục camera LAB", new Vector3(17.15f,0,47.08f));
        film.exitPath=Mark(stage.transform,"Cửa LAB",story.exitInside.position);
        film.shadowStart=Mark(stage.transform,"Bóng người • Bắt đầu",new Vector3(8.2f,.02f,54.45f));
        film.shadowEnd=Mark(stage.transform,"Bóng người • Khuất sau cửa",new Vector3(8.2f,.02f,56.6f));
        story.seat.SetPositionAndRotation(new Vector3(17.15f,1.08f,47.75f),Quaternion.identity);

        film.chair=Mark(stage.transform,"Ghế diễn viên",Vector3.zero);
        V22T3Environment.Mount("OfficeChair",film.chair,"Ghế xoay tại bàn đồ án",
            new Vector3(17.15f,.48f,47.36f),new Vector3(.56f,.96f,.64f),Quaternion.Euler(0,180,0));
        var black=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/T3Metal.mat");
        if (!black) black=story.screen.GetComponent<Renderer>().sharedMaterial;
        Box(stage.transform,"Vỏ bàn phím",new Vector3(17.15f,.914f,46.63f),new Vector3(.36f,.028f,.14f),black);
        var keyMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Models/Floor01_KeyboardKeys.asset");
        if (keyMesh)
        {
            var keys=Mark(stage.transform,"Phím nổi",new Vector3(17.15f,.934f,46.63f));
            keys.gameObject.AddComponent<MeshFilter>().sharedMesh=keyMesh;
            keys.gameObject.AddComponent<MeshRenderer>().sharedMaterial=black;
            Vector3 size=keyMesh.bounds.size;
            keys.localScale=new Vector3(.345f/Mathf.Max(.001f,size.x),.011f/Mathf.Max(.001f,size.y),.12f/Mathf.Max(.001f,size.z));
            keys.position-=Vector3.Scale(keyMesh.bounds.center,keys.localScale);
        }
        Box(stage.transform,"Điện thoại để bàn",new Vector3(17.37f,.915f,46.57f),new Vector3(.075f,.014f,.145f),black);
        film.phone=Plate(stage.transform,"Điện thoại",new Vector3(17.37f,.934f,46.57f),Quaternion.Euler(90,0,0),film.font,.0028f);
        film.clock=Plate(stage.transform,"Đồng hồ bàn",new Vector3(16.91f,1.006f,46.51f),Quaternion.Euler(0,180,0),film.font,.017f);
        film.labKey=Key(stage.transform,"Ánh chiều qua cửa sổ",new Vector3(19.25f,3.48f,47.5f),new Color(1,.89f,.72f),35,15);
        film.labFill=Key(stage.transform,"Ánh trời phản chiếu",new Vector3(13.5f,3.77f,49f),new Color(.71f,.83f,1),40,16);
        film.dialogue=new[]{"01_Linh","02_An","03_BaoVe","04_An","05_Loa"}
            .Select(name=>Clip("Cinematic/"+name+".wav")).ToArray();
        if (film.dialogue.Any(clip=>!clip)) throw new InvalidOperationException("A Vietnamese dialogue clip did not import.");
        film.keys=Clip("Cinematic/Keyboard.wav");
        film.roomTone=Clip("Ambient/Office.wav");
        film.stepSound=Clip("SFX/Real/Concrete04.ogg") ?? Clip("SFX/Step.wav");
        SetExterior(scene,film);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save Floor01 cinematic bindings.");
        Debug.Log("[V32 author] Scene bindings and five Vietnamese voice lines saved.");
    }

    public static void Polish()
    {
        var scene=EditorSceneManager.OpenScene(Path);
        var film=UnityEngine.Object.FindAnyObjectByType<MidnightCinematic>();
        if (!film || !film.story) throw new InvalidOperationException("V32 first authoring not present.");
        const string avatars="Assets/ThirdParty/WorldV27/AvatarReview/";
        film.studentModel=CheckedActor(avatars+"Asian_M_2_Casual.fbx",film.studentModel);
        film.secondStudentModel=CheckedActor(avatars+"Asian_M_2_Util.fbx",film.studentModel);
        film.idle=AssetDatabase.LoadAllAssetsAtPath("Assets/Player/Animations/Asian_University_Student@Idle.fbx")
            .OfType<AnimationClip>().FirstOrDefault(clip=>!clip.name.StartsWith("__"));
        film.campusWalker.position=new Vector3(-4.5f,180.1f,43.8f);
        film.campusLook.position=new Vector3(-1.8f,181.5f,52f);
        const string materialPath="Assets/_Project/Materials/V32_DeskControls.mat";
        var surface=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!surface)
        {
            surface=new Material(Shader.Find("Universal Render Pipeline/Lit")) { color=new Color(.055f,.073f,.078f) };
            surface.SetFloat("_Smoothness",.22f);
            AssetDatabase.CreateAsset(surface,materialPath);
        }
        foreach (string name in new[]{"Vỏ bàn phím","Phím nổi","Điện thoại để bàn"})
            film.transform.Find(name).GetComponent<Renderer>().sharedMaterial=surface;
        var keyboardBody=film.transform.Find("Vỏ bàn phím");
        keyboardBody.localScale=new Vector3(.38f,.024f,.164f);
        keyboardBody.position=new Vector3(17.15f,.922f,46.63f);
        film.transform.Find("Phím nổi").position+=Vector3.up*.011f;
        film.clock.transform.position=new Vector3(16.92f,.976f,46.607f);
        film.clock.characterSize=.0042f;
        Box(film.transform,"Vỏ đồng hồ",new Vector3(16.92f,.958f,46.56f),new Vector3(.165f,.09f,.085f),surface);
        film.phone.characterSize=.00127f;
        var display=film.story.screen;
        display.transform.position=new Vector3(17.146f,1.288f,46.521f);
        display.font=film.font;
        display.fontSize=42;
        display.characterSize=.00362f;
        display.color=new Color(.75f,1,.88f);
        display.GetComponent<Renderer>().sharedMaterial=film.font.material;
        Box(film.transform,"Mặt màn hình",new Vector3(17.146f,1.286f,46.511f),new Vector3(.295f,.181f,.014f),surface);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("V32 polish could not be saved.");
        Debug.Log($"[V32 author] Desk props fitted, NPC variants: {film.studentModel.name}, {film.secondStudentModel.name}.");
    }

    public static void FinishArt()
    {
        var scene=EditorSceneManager.OpenScene(Path);
        var film=UnityEngine.Object.FindAnyObjectByType<MidnightCinematic>();
        const string folder="Assets/ThirdParty/WorldV27/AvatarReview/V32Textures/";
        film.studentSurface=AvatarSurface(folder,"A_M_Casual_2");
        film.secondStudentSurface=AvatarSurface(folder,"A_M_Util_2");
        var shadowPath="Assets/_Project/Materials/V32_HallwaySilhouette.mat";
        film.shadowSurface=AssetDatabase.LoadAssetAtPath<Material>(shadowPath);
        if (!film.shadowSurface)
        {
            film.shadowSurface=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.025f,.031f,.034f)};
            film.shadowSurface.SetFloat("_Smoothness",.10f);
            AssetDatabase.CreateAsset(film.shadowSurface,shadowPath);
        }
        var old=film.story.transform.Find("Thiết bị xem màn hình");
        if (old) old.gameObject.SetActive(false);
        foreach(var name in new[]{"Vỏ bàn phím","Phím nổi"}) film.transform.Find(name).gameObject.SetActive(false);
        MountDeskPart(film.transform,"Monitor",new Vector3(17.15f,1.155f,46.46f),new Vector3(.49f,.49f,.16f));
        MountDeskPart(film.transform,"Keyboard",new Vector3(17.15f,.933f,46.65f),new Vector3(.39f,.042f,.144f));
        MountDeskPart(film.transform,"Mouse",new Vector3(17.46f,.922f,46.64f),new Vector3(.066f,.025f,.092f));
        film.transform.Find("Mặt màn hình").position=new Vector3(17.148f,1.268f,46.544f);
        film.transform.Find("Mặt màn hình").localScale=new Vector3(.418f,.242f,.006f);
        film.story.screen.transform.position=new Vector3(17.148f,1.268f,46.551f);
        film.story.screen.characterSize=.00535f;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cinematic art could not be saved.");
        Debug.Log("[V32 author] Confirmed two URP base maps and linked assets for monitor, keyboard and mouse.");
    }

    private static Material AvatarSurface(string folder,string name)
    {
        string normalPath=folder+name+"_high_nm.jpg";
        var importer=AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (!importer) throw new InvalidOperationException("VALID normal missing: "+normalPath);
        if (importer.textureType!=TextureImporterType.NormalMap)
        {
            importer.textureType=TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var baseMap=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+name+"_color.jpg");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (!baseMap || !normal) throw new InvalidOperationException("VALID material has missing maps.");
        string path=folder+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap",baseMap);
        material.SetTexture("_BumpMap",normal);
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Smoothness",.23f);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static void MountDeskPart(Transform parent,string name,Vector3 center,Vector3 size)
    {
        const string folder="Assets/ThirdParty/WorldV25/ComputerDesk/";
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"ComputerDesk.fbx");
        var source=model.GetComponentsInChildren<MeshRenderer>().First(renderer=>renderer.name==name);
        var holder=Mark(parent,"V32 • "+name,Vector3.zero);
        holder.SetPositionAndRotation(source.transform.position,source.transform.rotation);
        holder.gameObject.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
        var renderer=holder.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(folder+name+".mat");
        var bounds=renderer.bounds;
        holder.localScale=Vector3.Scale(source.transform.lossyScale,
            new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z));
        holder.position+=center-renderer.bounds.center;
    }

    private static Animator CheckedActor(string path, Animator fallback)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var actor=model ? model.GetComponentInChildren<Animator>() : null;
        return actor && actor.avatar && actor.avatar.isValid && actor.avatar.isHuman ? actor : fallback;
    }

    private static void SetExterior(Scene destination,MidnightCinematic film)
    {
        var realCampus=EditorSceneManager.OpenScene(Campus,OpenSceneMode.Additive);
        try
        {
            var block=new GameObject("V32 • Campus nhìn từ ngoài");
            SceneManager.MoveGameObjectToScene(block,destination);
            block.transform.SetParent(film.transform,false);
            block.transform.position=new Vector3(0,180,0);
            block.SetActive(false);
            foreach (var root in realCampus.GetRootGameObjects().Where(root=>Exterior.Contains(root.name)))
            {
                var visual=UnityEngine.Object.Instantiate(root);
                SceneManager.MoveGameObjectToScene(visual,destination);
                visual.transform.SetParent(block.transform,false);
                CopyRenderingOnly(visual);
            }
            Debug.Log($"[V32 author] Campus renderers: {block.GetComponentsInChildren<Renderer>(true).Length}.");
            film.campusSet=block.transform;
            film.campusCamera=Mark(film.transform,"Toàn cảnh • Camera",new Vector3(-13,186.9f,29));
            film.campusLook=Mark(film.transform,"Toàn cảnh • Trục nhìn",new Vector3(-2,182.6f,53));
            film.campusWalker=Mark(film.transform,"Lối đi sinh viên",new Vector3(-6,180.08f,37));
            film.sun=Mark(film.transform,"Nắng chiều",new Vector3(0,185,0)).gameObject.AddComponent<Light>();
            film.sun.type=LightType.Directional;
            film.sun.transform.rotation=Quaternion.Euler(34,-38,0);
            film.sun.color=new Color(1,.88f,.712f);
            film.sun.intensity=1.8f;
            film.sun.shadows=LightShadows.Soft;
            film.sun.enabled=false;
        }
        finally { EditorSceneManager.CloseScene(realCampus,true); }
    }

    private static void CopyRenderingOnly(GameObject visual)
    {
        var components=visual.GetComponentsInChildren<Component>(true);
        foreach (var c in components)
        {
            if (!c || c is Transform or MeshFilter or Renderer or LODGroup) continue;
            UnityEngine.Object.DestroyImmediate(c);
        }
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            renderer.lightmapIndex=-1;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }

    private static Transform Mark(Transform parent,string name,Vector3 center)
    {
        var marker=new GameObject(name).transform;
        marker.SetParent(parent,false);
        marker.position=center;
        return marker;
    }

    private static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio+file);
    private static Light Key(Transform parent,string name,Vector3 point,Color color,float intensity,float range)
    {
        var light=Mark(parent,name,point).gameObject.AddComponent<Light>();
        light.color=color; light.range=range; light.intensity=0; light.shadows=LightShadows.None;
        return light;
    }

    private static TextMesh Plate(Transform parent,string name,Vector3 point,Quaternion orientation,Font font,float size)
    {
        var at=Mark(parent,name,point);
        at.rotation=orientation;
        var text=at.gameObject.AddComponent<TextMesh>();
        text.font=font; text.fontSize=64; text.characterSize=size; text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center; text.color=new Color(.53f,.9f,.74f);
        at.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        return text;
    }

    private static void Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name=name; part.transform.SetParent(parent,false); part.transform.position=position; part.transform.localScale=scale;
        part.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
