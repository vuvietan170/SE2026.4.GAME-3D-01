using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class V33CampusAuthor
{
    private const string Scenes="Assets/_Project/Scenes/";
    private const string Art="Assets/ThirdParty/V33Campus/";
    private const string FilmArt="Assets/_Project/Art/V33/";
    private const string PlayerPath="Assets/Player/Asian_University_Student.fbx";
    [Serializable] private sealed class SurfaceList { public Surface[] items; }
    [Serializable] private sealed class Surface
    { public string name,baseMap,normalMap; public float[] color; public float metal,smooth; }

    public static void Apply()
    {
        Directory.CreateDirectory(FilmArt);
        AssetDatabase.Refresh();
        var vehicleMaterials=new[] {"Kei","ParkedScooter","ParkedBicycles","Shelter"}.ToDictionary(n=>n, LoadSurfaces);
        var campus=EditorSceneManager.OpenScene(Scenes+"Campus_Prototype.unity");
        var entry=Object.FindAnyObjectByType<JourneySceneEntry>();
        var parking=Group(null,"V33 • Bãi xe và khu nghỉ");
        if (!entry || !entry.isCampus) throw new InvalidOperationException("Campus entry not found.");
        var paving=Load<Material>("Assets/_Project/Materials/V33_DeskControls.mat",false) ??
            Load<Material>("Assets/_Project/Materials/V32_DeskControls.mat");
        var stripes=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.74f,.67f,.42f)};
        AssetDatabase.CreateAsset(stripes,FilmArt+"ParkingMarkings.mat");
        Box(parking,"Sân bãi xe bên hông",new Vector3(-17,.024f,40.5f),new Vector3(14,.018f,11),paving,false);
        for (int i=0;i<6;i++) Box(parking,"Vạch sơn bãi xe",new Vector3(-22.7f+i*2.28f,.037f,42.25f),
            new Vector3(.075f,.007f,4.3f),stripes,false);
        for (int i=0;i<3;i++)
            Fit(parking,"Ô tô giảng viên "+(i+1),i==1?"KeiB":"Kei",vehicleMaterials["Kei"],
                new Vector3(-22.0f+i*3.05f,.04f,42.05f),new Vector3(1.73f,1.57f,3.65f),0,
                new Vector3(1.58f,1.52f,3.36f));
        Fit(parking,"Nhà xe sinh viên","Shelter",vehicleMaterials["Shelter"],
            new Vector3(8.1f,.035f,37.6f),new Vector3(10.6f,2.62f,3.55f),0,Vector3.zero);
        for (int i=0;i<5;i++)
            Fit(parking,"Xe đạp "+(i+1),"ParkedBicycles",vehicleMaterials["ParkedBicycles"],
                new Vector3(3.75f+i*.76f,.06f,37.38f),new Vector3(.61f,1.06f,1.84f),0,
                new Vector3(.5f,.77f,1.60f));
        for (int i=0;i<5;i++)
            Fit(parking,"Xe máy "+(i+1),i%2==0?"ParkedScooter":"ParkedScooterB",vehicleMaterials["ParkedScooter"],
                new Vector3(7.67f+i*.88f,.06f,37.36f),new Vector3(.72f,1.15f,1.96f),0,
                new Vector3(.60f,.90f,1.72f));
        V22T3Environment.LoadPrefabs();
        var rest=Group(parking,"Góc nghỉ sinh viên");
        Box(rest,"Sân khu nghỉ",new Vector3(18,.018f,36),new Vector3(6,.015f,5),paving,false);
        V22T3Environment.Mount("TeacherDesk",rest,"Bàn khu nghỉ",new Vector3(17.85f,.412f,35.9f),new Vector3(1.5f,.82f,.57f),Quaternion.identity);
        for (int i=0;i<3;i++)
            V22T3Environment.Mount("StudentChair",rest,"Ghế khu nghỉ "+i,new Vector3(17.2f+i*.69f,.43f,36.7f),
                new Vector3(.44f,.86f,.48f),Quaternion.Euler(0,180,0));
        var typeface=Load<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        Sign(rest,"KHU NGHỈ SINH VIÊN",new Vector3(18.1f,1.88f,37.6f),0,typeface);
        Sign(parking,"NHÀ XE SINH VIÊN",new Vector3(8.2f,2.55f,35.75f),0,typeface);
        Sign(parking,"BÃI XE GIẢNG VIÊN",new Vector3(-17.8f,1.54f,38.12f),0,typeface);
        Fit(parking,"Xe đỗ bên ngoài cổng","Kei",vehicleMaterials["Kei"],
            new Vector3(-12.7f,.03f,70.5f),new Vector3(1.7f,1.56f,3.54f),90,Vector3.zero);
        Box(parking,"Mặt đường ngoài cổng",new Vector3(-9.5f,-.08f,71),new Vector3(30,.12f,6.6f),paving,false);
        var outside=Group(parking,"Dãy nhà xa bên ngoài cổng");
        var stone=FindSceneMaterial(campus,"Campus",paving);
        for (int i=0;i<5;i++)
        {
            float x=-25+i*7;
            float top=6.6f+(i%3)*1.3f;
            Box(outside,"Khối nhà phố phía xa",new Vector3(x,top*.5f,78.5f),new Vector3(6.7f,top,4.1f),stone,false);
            for (int f=0;f<2;f++) for (int w=0;w<3;w++)
                Box(outside,"Cửa sổ phố xa",new Vector3(x+(w-1)*1.8f,2.65f+f*2.1f,76.39f),
                    new Vector3(1.20f,1.08f,.055f),paving,false);
        }
        var lamp=Group(parking,"Đèn ám trong bãi xe");
        lamp.position=new Vector3(-16.7f,2.4f,42.6f);
        var light=lamp.gameObject.AddComponent<Light>();
        light.range=5.3f; light.intensity=2.9f; light.color=new Color(.80f,.88f,1); light.shadows=LightShadows.None;
        var campusHaunt=Group(null,"V33 • Tiếng động bãi xe").gameObject.AddComponent<MidnightEvent>();
        campusHaunt.transform.position=new Vector3(-14.8f,1.08f,40.0f);
        campusHaunt.entry=entry; campusHaunt.eventIndex=2; campusHaunt.radius=4.3f;
        campusHaunt.fixture=light;
        campusHaunt.sound=ReadCue("Assets/_Project/Audio/SFX/Alert.wav");
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException("Campus save failed.");

        var floor=EditorSceneManager.OpenScene(Scenes+"Floor01_Prototype.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(floor);
        var film=floor.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MidnightCinematic>(true)).Single();
        var night=floor.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<JourneySceneEntry>(true)).Single();
        if (film.transform.Find("V33 • LAB đang hoạt động")) throw new InvalidOperationException("V33 already authored.");
        CloneParking(parking,film.campusSet,floor);
        film.campusCamera.position=new Vector3(-13.0f,185.1f,29.6f);
        film.campusLook.position=new Vector3(-2.45f,181.65f,43.4f);
        BindFilm(film);
        BindBackpack(film, night);

        var eventAnchor=Group(null,"V33 • Nữ sinh cuối hành lang");
        eventAnchor.position=new Vector3(4.0f,1.08f,54.66f);
        var ghost=CloneGhost(film,eventAnchor,new Vector3(1.9f,.07f,58.23f));
        var shadowEnd=Group(eventAnchor,"Điểm khuất cuối hành lang");
        shadowEnd.position=new Vector3(3.8f,.07f,58.23f);
        var horror=eventAnchor.gameObject.AddComponent<MidnightEvent>();
        horror.entry=night; horror.eventIndex=0; horror.radius=2.8f;
        horror.apparition=ghost; horror.shadowEnd=shadowEnd; horror.motion=film.walk;
        horror.sound=ReadCue("Assets/_Project/Audio/SFX/Step.wav");
        var ghostLight=Group(eventAnchor,"Ánh sáng chập chờn");
        ghostLight.position=new Vector3(2.1f,2.53f,58);
        horror.fixture=ghostLight.gameObject.AddComponent<Light>();
        horror.fixture.range=4.1f;
        horror.fixture.intensity=1.8f;
        horror.fixture.color=new Color(.64f,.76f,1f);
        var intercom=Group(null,"V33 • Loa điểm danh A102").gameObject.AddComponent<MidnightEvent>();
        intercom.transform.position=new Vector3(6.35f,1.08f,34.45f);
        intercom.entry=night; intercom.eventIndex=1; intercom.radius=2.3f;
        intercom.sound=film.dialogue.LastOrDefault();
        intercom.title="TIN NHẮN KHÔNG CÓ NGƯỜI GỬI";
        intercom.message="23:56 — Tớ vẫn đang chờ ở đúng chỗ cũ.\n\nKhông thấy tên người gửi trong danh bạ.";
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Floor save failed.");
        AssetDatabase.SaveAssets();
        Debug.Log("[V33 author] Vehicle coverage, cinematic staging and three one-shot events saved.");
    }

    public static void BindAndBuild()
    {
        var campus=EditorSceneManager.OpenScene(Scenes+"Campus_Prototype.unity");
        var cover=campus.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true))
            .Where(c=>c.name.EndsWith("vật che tầm nhìn",StringComparison.Ordinal)).ToArray();
        var marks=campus.GetRootGameObjects().Where(r=>r.name.StartsWith("Patrol_Waypoint_",StringComparison.Ordinal)).ToArray();
        if (cover.Length!=13 || marks.Length!=4) throw new InvalidDataException("Parking layout did not match authored cover/waypoints.");
        Physics.SyncTransforms();
        for (int i=0;i<marks.Length;i++)
        {
            var start=marks[i].transform.position;
            var next=marks[(i+1)%marks.Length].transform.position;
            for (int point=0;point<=10;point++)
                if(cover.Any(c=>c.bounds.SqrDistance(Vector3.Lerp(start,next,point*.1f))<.52f*.52f))
                    throw new InvalidOperationException("Vehicle cover intersects patrol approach near "+marks[i].name);
        }
        Debug.Log("[V33 author] Four patrol waypoints and sampled connecting corridors clear of 13 vehicle colliders.");
        var floor=EditorSceneManager.OpenScene(Scenes+"Floor01_Prototype.unity");
        var film=Object.FindAnyObjectByType<MidnightCinematic>();
        var walls=floor.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
            .Single(r=>r.name=="LAB" && r.parent && r.parent.name=="V23 World Art");
        film.cleanedWalls=walls.GetComponentsInChildren<MeshRenderer>(true).Where(renderer=>renderer.enabled &&
            renderer.name=="SM_RSG_WallPanel").Cast<Renderer>().ToArray();
        if (film.cleanedWalls.Length<3) throw new InvalidDataException("No authored wall panels were found in the V23 LAB.");
        Debug.Log("[V33 author] Day paint bindings: "+film.cleanedWalls.Length);
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Save of LAB bindings failed.");
        V21T3Refinement.BuildExistingScene();
    }

    private static void BindFilm(MidnightCinematic film)
    {
        var folder=Art+"Female/";
        var model=Load<GameObject>(folder+"Asian_F_2_Casual.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(folder+"Asian_F_2_Casual.fbx");
        if (importer.animationType!=ModelImporterAnimationType.Human)
        {
            importer.animationType=ModelImporterAnimationType.Human;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            model=Load<GameObject>(folder+"Asian_F_2_Casual.fbx");
        }
        film.femaleModel=model.GetComponentInChildren<Animator>();
        if (!film.femaleModel || !film.femaleModel.isHuman || !film.femaleModel.avatar.isValid)
            throw new InvalidDataException("VALID female Humanoid Avatar failed.");
        BindFemaleTextures(film);
        film.daytimeWall=new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {color=new Color(.76f,.75f,.69f)};
        film.daytimeWall.SetFloat("_Smoothness",.19f);
        AssetDatabase.CreateAsset(film.daytimeWall,FilmArt+"DayLabPaint.mat");
        film.cleanedWalls=film.gameObject.scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MeshRenderer>())
            .Where(renderer=>{
                var box=renderer.bounds;
                return box.center.x>=7 && box.center.x<=23.3f && box.center.z>=42 && box.center.z<=58 &&
                    box.size.y>2.2f && box.size.y<5 &&
                    ((box.size.x>3 && box.size.z<.33f)||(box.size.z>3 && box.size.x<.33f));
            }).Cast<Renderer>().ToArray();
        Debug.Log($"[V33 author] Day paint swaps {film.cleanedWalls.Length} LAB wall panels.");
        film.courtyardTone=ReadCue("Assets/_Project/Audio/Ambient/Courtyard.wav");
        film.keyboard=film.transform.Find("V32 • Keyboard");
        film.handset=film.transform.Find("Điện thoại để bàn");
        if (film.phone && film.handset) film.phone.transform.SetParent(film.handset,true);
        film.dialogue=new[]{"01_Linh","02_An","03_BaoVe","04_An","05_Tired","06_Wake","07_Empty","08_PA"}
            .Select(n=>ReadCue("Assets/_Project/Audio/Cinematic/V33/"+n+".wav")).ToArray();
        if (film.dialogue.Any(c=>!c)) throw new InvalidDataException("V33 dialogue missing.");
        var lab=Group(film.transform,"V33 • LAB đang hoạt động");
        for(int i=0;i<2;i++)
        {
            Vector3 at=film.work.position+new Vector3(-1.58f-i*.97f,0,2.8f+(i%2)*2.77f);
            V22T3Environment.Mount("OfficeChair",lab,"Ghế máy tính đang sử dụng",at+new Vector3(0,.45f,.15f),
                new Vector3(.54f,.9f,.56f),Quaternion.Euler(0,180,0));
        }
    }

    public static void Refine()
    {
        var campus=EditorSceneManager.OpenScene(Scenes+"Campus_Prototype.unity");
        foreach (var box in campus.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true))
            .Where(c=>c.name.StartsWith("Ô tô giảng viên",StringComparison.Ordinal) && c.name.EndsWith("vật che tầm nhìn",StringComparison.Ordinal)))
        {
            box.transform.position+=Vector3.up*((1.52f-box.size.y)*.5f);
            box.size=new Vector3(box.size.x,1.52f,box.size.z);
        }
        if (!EditorSceneManager.SaveScene(campus)) throw new IOException("Could not save corrected vehicle cover.");
        var floor=EditorSceneManager.OpenScene(Scenes+"Floor01_Prototype.unity");
        var film=Object.FindAnyObjectByType<MidnightCinematic>();
        var entry=Object.FindAnyObjectByType<JourneySceneEntry>();
        BindFemaleTextures(film);
        BindBackpack(film,entry);
        if (!EditorSceneManager.SaveScene(floor)) throw new IOException("Could not save corrected cinematic materials.");
        AssetDatabase.SaveAssets();
        Debug.Log("[V33 author] Corrected apparel surfaces, compact backpack and full-height vehicle cover.");
    }

    private static void BindFemaleTextures(MidnightCinematic film)
    {
        var folder=Art+"Female/";
        film.femaleSurface=FemaleMaterial(folder,FilmArt+"CasualFemale.mat","_Body",false);
        film.femaleHairSurface=FemaleMaterial(folder,FilmArt+"CasualFemaleHair.mat","Hair",true);
    }

    private static Material FemaleMaterial(string folder,string assetPath,string prefix,bool cutout)
    {
        var mat=Load<Material>(assetPath,false);
        bool fresh=!mat;
        if (fresh) mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetTexture("_BaseMap",Load<Texture2D>(folder+prefix+"_albedo.png"));
        string normalPath=folder+prefix+"_normal.png";
        var normal=(TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (normal.textureType!=TextureImporterType.NormalMap)
        { normal.textureType=TextureImporterType.NormalMap; normal.SaveAndReimport(); }
        mat.SetTexture("_BumpMap",Load<Texture2D>(normalPath));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness",.25f);
        if (cutout)
        {
            mat.SetFloat("_AlphaClip",1); mat.SetFloat("_Cutoff",.40f);
            mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue=(int)RenderQueue.AlphaTest;
        }
        if (fresh) AssetDatabase.CreateAsset(mat,assetPath); else EditorUtility.SetDirty(mat);
        return mat;
    }

    public static void RefineAndBuild()
    {
        Refine();
        BindAndBuild();
    }

    private static void BindBackpack(MidnightCinematic film,JourneySceneEntry entry)
    {
        var importer=(ModelImporter)AssetImporter.GetAtPath(PlayerPath);
        bool readable=importer.isReadable;
        var originalMeta=readable ? null : File.ReadAllBytes(PlayerPath+".meta");
        try
        {
            if (!readable) { importer.isReadable=true; importer.SaveAndReimport(); }
            var renderer=entry.player.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(r=>r.sharedMaterials.Any(MidnightCinematic.IsBackpackMaterial));
            var source=renderer.sharedMesh;
            var mats=renderer.sharedMaterials;
            var map=new System.Collections.Generic.Dictionary<int,int>();
            var vertices=new System.Collections.Generic.List<Vector3>();
            var normals=new System.Collections.Generic.List<Vector3>();
            var uv=new System.Collections.Generic.List<Vector2>();
            var groups=new System.Collections.Generic.List<int[]>();
            var surfaces=new System.Collections.Generic.List<Material>();
            var p=source.vertices;
            var n=source.normals;
            var t=source.uv;
            for(int i=0;i<source.subMeshCount;i++)
            {
                var material=i<mats.Length?mats[i]:null;
                if (!MidnightCinematic.IsBackpackMaterial(material)) continue;
                var faces=source.GetTriangles(i);
                if (faces.Length==0) continue;
                for(int j=0;j<faces.Length;j++)
                {
                    int vertex=faces[j];
                    if (!map.TryGetValue(vertex,out int compact))
                    {
                        compact=vertices.Count; map[vertex]=compact;
                        vertices.Add(p[vertex]); normals.Add(n[vertex]); uv.Add(t[vertex]);
                    }
                    faces[j]=compact;
                }
                groups.Add(faces); surfaces.Add(material);
            }
            if (groups.Count<3) throw new InvalidDataException("Expected the backpack shell, straps and buckles.");
            var result=new Mesh {name="Balo cinematic",indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            result.SetVertices(vertices); result.SetNormals(normals); result.SetUVs(0,uv); result.subMeshCount=groups.Count;
            for(int i=0;i<groups.Count;i++) result.SetTriangles(groups[i],i,false);
            result.RecalculateBounds(); result.RecalculateTangents();
            var existing=Load<Mesh>(FilmArt+"CompactBackpack.asset",false);
            if (existing)
            {
                EditorUtility.CopySerialized(result,existing);
                Object.DestroyImmediate(result);
                result=existing;
            }
            else AssetDatabase.CreateAsset(result,FilmArt+"CompactBackpack.asset");
            var shader=Load<Shader>(FilmArt+"HiddenCostume.shader");
            var invisible=Load<Material>(FilmArt+"InvisibleCostume.mat",false);
            if (!invisible)
            { invisible=new Material(shader); AssetDatabase.CreateAsset(invisible,FilmArt+"InvisibleCostume.mat"); }
            else if (invisible.shader!=shader)
            { invisible.shader=shader; EditorUtility.SetDirty(invisible); }
            film.backpackMesh=result; film.backpackSurfaces=surfaces.ToArray(); film.hiddenCostume=invisible;
            Debug.Log($"[V33 author] Compact backpack {result.vertexCount} vertices, {groups.Count} surfaces.");
        }
        finally
        {
            if (originalMeta!=null)
            {
                File.WriteAllBytes(PlayerPath+".meta",originalMeta);
                AssetDatabase.ImportAsset(PlayerPath,ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
        }
    }

    private static GameObject CloneGhost(MidnightCinematic film,Transform parent,Vector3 position)
    {
        var actor=Object.Instantiate(film.femaleModel.gameObject,parent);
        actor.name="Nữ sinh trong hồ sơ";
        actor.transform.SetPositionAndRotation(position,Quaternion.Euler(0,90,0));
        var animator=actor.GetComponent<Animator>();
        animator.enabled=false;
        foreach(var mesh in actor.GetComponentsInChildren<Renderer>(true))
        {
            mesh.sharedMaterials=Array.ConvertAll(mesh.sharedMaterials,_=>film.shadowSurface);
            mesh.shadowCastingMode=ShadowCastingMode.Off;
        }
        if (film.idle && animator)
        {
            // Sample the approved idle into this fleeting visual without starting a runtime agent.
            film.idle.SampleAnimation(actor,.2f);
        }
        actor.SetActive(false);
        return actor;
    }

    private static Material[] LoadSurfaces(string id)
    {
        string path=Art+id+"/";
        var records=JsonUtility.FromJson<SurfaceList>(File.ReadAllText(path+"Materials.json")).items;
        return records.Select(spec=>{
            string assetPath=path+spec.name+".mat";
            var material=Load<Material>(assetPath,false);
            if (material) return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=spec.name};
            material.SetColor("_BaseColor",new Color(spec.color[0],spec.color[1],spec.color[2]));
            material.SetFloat("_Metallic",Mathf.Min(spec.metal,.85f));
            material.SetFloat("_Smoothness",Mathf.Clamp(spec.smooth,.15f,.78f));
            if(!string.IsNullOrEmpty(spec.baseMap)) material.SetTexture("_BaseMap",Load<Texture2D>(path+spec.baseMap));
            if(!string.IsNullOrEmpty(spec.normalMap))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path+spec.normalMap);
                if (importer.textureType!=TextureImporterType.NormalMap)
                { importer.textureType=TextureImporterType.NormalMap; importer.SaveAndReimport(); }
                material.SetTexture("_BumpMap",Load<Texture2D>(path+spec.normalMap));material.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(material,assetPath);
            return material;
        }).ToArray();
    }

    private static void Fit(Transform parent,string name,string model,Material[] materials,Vector3 ground,Vector3 size,
        float yaw, Vector3 collision)
    {
        var item=Group(parent,name);
        string folder=model.EndsWith("B",StringComparison.Ordinal)? model[..^1]:model;
        var asset=Load<GameObject>(Art+folder+"/"+model+".fbx");
        var art=Object.Instantiate(asset,item);
        var renderer=art.GetComponentInChildren<MeshRenderer>();
        renderer.sharedMaterials=Array.ConvertAll(renderer.sharedMaterials,m=>
            materials.FirstOrDefault(s=>m && s.name==m.name) ?? materials[0]);
        var bounds=renderer.bounds;
        item.localScale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
        item.rotation=Quaternion.Euler(0,yaw,0);
        bounds=renderer.bounds;
        item.position+=ground-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        var lod=item.gameObject.AddComponent<LODGroup>();
        // The joined source renders as one mesh with shared surfaces, culled only at long distance.
        lod.SetLODs(new[]{new LOD(.021f,new Renderer[]{renderer})}); lod.RecalculateBounds();
        if (collision.sqrMagnitude==0) return;
        var cover=Group(parent,name+" • vật che tầm nhìn");
        cover.SetPositionAndRotation(ground+Vector3.up*(collision.y*.5f),item.rotation);
        cover.gameObject.AddComponent<BoxCollider>().size=collision;
    }

    private static void CloneParking(Transform origin,Transform filmSet,Scene floor)
    {
        var clone=Object.Instantiate(origin.gameObject);
        SceneManager.MoveGameObjectToScene(clone,floor);
        clone.transform.SetParent(filmSet,false);
        foreach(var collider in clone.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        foreach(var light in clone.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
    }

    private static T Load<T>(string path,bool required=true) where T:Object
    {
        var asset=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!asset&&required) throw new FileNotFoundException(path);
        return asset;
    }
    private static AudioClip ReadCue(string path)=>AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    private static Transform Group(Transform parent,string name)
    {
        var group=new GameObject(name).transform;
        group.SetParent(parent,false);
        return group;
    }
    private static Material FindSceneMaterial(Scene scene,string term,Material fallback)
    {
        var found=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Renderer>(true))
            .FirstOrDefault(r=>r.sharedMaterial&&r.sharedMaterial.name.Contains(term,StringComparison.Ordinal));
        return found?found.sharedMaterial:fallback;
    }
    private static void Box(Transform parent,string name,Vector3 center,Vector3 scale,Material material,bool collider)
    {
        var item=GameObject.CreatePrimitive(PrimitiveType.Cube); item.name=name;
        item.transform.SetParent(parent,false); item.transform.position=center; item.transform.localScale=scale;
        item.GetComponent<MeshRenderer>().sharedMaterial=material;
        if(!collider) Object.DestroyImmediate(item.GetComponent<BoxCollider>());
    }
    private static void Sign(Transform parent,string content,Vector3 position,float yaw,Font font)
    {
        var marker=Group(parent,content); marker.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
        var text=marker.gameObject.AddComponent<TextMesh>();
        text.font=font;text.fontSize=58;text.characterSize=.021f;text.anchor=TextAnchor.MiddleCenter;text.text=content;
        text.color=new Color(.88f,.86f,.71f);
        marker.GetComponent<Renderer>().sharedMaterial=font.material;
    }
}

