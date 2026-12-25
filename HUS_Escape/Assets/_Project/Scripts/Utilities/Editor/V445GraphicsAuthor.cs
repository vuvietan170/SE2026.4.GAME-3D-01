using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Graphics445 = "Assets/_Project/Art/V44_5/";
    private const string GraphicsRoot445 = "V44.5 · Midnight lighting";
    private static readonly Color Moon445 = new(.61f,.74f,.92f);
    private static readonly Color Tube445 = new(.80f,.90f,.91f);
    private static readonly Color Sodium445 = new(1,.78f,.54f);
    private static readonly List<Renderer> cards445 = new();
    private static Shader accentShader445;
    private static Texture2D panorama445;
    private static Mesh stencil445;

    public static void InstallGraphics445()
    {
        accentShader445 = Shader.Find("HUS Escape/Night Surface");
        panorama445 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/WorldV19/qwantani_moon_noon_puresky/Night.exr");
        if (!accentShader445 || !panorama445) throw new IOException("Night atmosphere assets missing.");
        stencil445 = AssetDatabase.LoadAssetAtPath<Mesh>(Graphics445+"Surface card.asset");
        if (!stencil445)
        {
            stencil445 = new Mesh { name="Surface card", vertices=new[] {new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)},
                uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up}, triangles=new[]{0,1,2,0,2,3} };
            stencil445.RecalculateNormals();
            AssetDatabase.CreateAsset(stencil445,Graphics445+"Surface card.asset");
        }
        ImportCookie445("Torch beam.png");
        ImportCookie445("Window and leaves.png");
        foreach (string area in Areas.Append("MainMenu"))
        {
            var scene = area=="MainMenu" ? EditorSceneManager.OpenScene(Scenes+"MainMenu/MainMenu.unity") : Open(area);
            if (scene.GetRootGameObjects().Any(go=>go.name==GraphicsRoot445)) continue;
            var savedBindings = Snapshot(scene);
            var savedBeats = HorrorBinding445(scene);
            var root = new GameObject(GraphicsRoot445).transform;
            cards445.Clear();
            var look = root.gameObject.AddComponent<V445Atmosphere>();
            look.entry = All<JourneySceneEntry>(scene).SingleOrDefault();
            look.film = All<MidnightCinematic>(scene).SingleOrDefault();
            var worn = new List<Light>();
            look.flashlightCookie=Texture445("Torch beam.png");
            look.dust=Accent445("Dust", "Dust.png",new Color(.6f,.71f,.8f,1),3);
            look.grading=Look445(root,area,false);
            if (look.film) look.cinematicLook=Look445(root,area,true);
            if (area=="MainMenu")
            {
                var camera=All<Camera>(scene).FirstOrDefault(c=>c.name=="MenuBackdropCamera");
                if (camera) camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            }
            BalancePracticals445(scene,area,look.film);
            Environment445(scene,root,area,worn);
            if (look.entry)
                FitCharacters445(scene,look.entry,look.film);
            look.wornFixtures=worn.ToArray();
            look.atmosphericCards=cards445.ToArray();
            RequireSame445(scene,savedBindings,savedBeats);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44.5] {area}; fixtures={worn.Count}; atmospheric cards={cards445.Count}; cameras/colliders/quest and horror bindings preserved.");
        }
        ConfigureQuality445();
        AssetDatabase.SaveAssets();
    }

    private static string[] HorrorBinding445(Scene scene) => All<Component>(scene)
        .Where(c=>c is AfterHoursEncounter or MidnightEvent or HUSEscape.Player.ThirdPersonCameraFollow)
        .Select(c=>$"{c.GetEntityId()}:{c.transform.position:R}:{c.transform.rotation:R}:{EditorJsonUtility.ToJson(c)}")
        .OrderBy(s=>s,StringComparer.Ordinal).ToArray();

    private static void RequireSame445(Scene scene, string[] before, string[] beats)
    {
        if (!before.SequenceEqual(Snapshot(scene)) || !beats.SequenceEqual(HorrorBinding445(scene)))
            throw new InvalidDataException("Protected scene references changed in "+scene.name);
    }

    private static Texture2D Texture445(string name)
    {
        var map=AssetDatabase.LoadAssetAtPath<Texture2D>(Graphics445+name);
        if(!map)throw new FileNotFoundException(name);
        return map;
    }

    private static void ImportCookie445(string name)
    {
        if (AssetImporter.GetAtPath(Graphics445+name) is not TextureImporter import) throw new IOException(name);
        if (import.textureType == TextureImporterType.Cookie) return;
        import.textureType=TextureImporterType.Cookie;
        import.sRGBTexture=false;
        import.wrapMode=TextureWrapMode.Clamp;
        import.mipmapEnabled=true;
        import.SaveAndReimport();
    }

    private static Material Accent445(string name,string mask,Color tint,float mode)
    {
        string path=Graphics445+name+".mat";
        var finish=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(finish)return finish;
        finish=new Material(accentShader445){name=name};
        finish.SetTexture("_BaseMap",Texture445(mask));
        finish.SetTexture("_Sky",panorama445);
        finish.SetColor("_Color",tint);
        finish.SetFloat("_Mode",mode);
        AssetDatabase.CreateAsset(finish,path);
        return finish;
    }

    private static Volume Look445(Transform root,string area,bool opening)
    {
        string path=Graphics445+area+(opening ? " opening" : " grade")+".asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(!profile)
        {
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,path);
            void Save(VolumeComponent effect) => AssetDatabase.AddObjectToAsset(effect,profile);
            var color=profile.Add<ColorAdjustments>();
            color.postExposure.Override(opening ? .10f : area=="Campus" ? -.17f : .06f);
            color.contrast.Override(opening ? 3 : 11);
            color.saturation.Override(opening ? -3 : area=="Campus" ? -11 : -8);
            color.colorFilter.Override(opening ? new Color(1,.98f,.95f) : new Color(.94f,.98f,1));
            Save(color);
            var tonemap=profile.Add<Tonemapping>(); tonemap.mode.Override(TonemappingMode.ACES); Save(tonemap);
            var bloom=profile.Add<Bloom>();
            bloom.intensity.Override(opening ? .075f : .12f);
            bloom.threshold.Override(opening ? 1.23f : 1.16f);
            bloom.scatter.Override(.42f);
            Save(bloom);
            var lens=profile.Add<Vignette>(); lens.intensity.Override(opening ? .12f : .16f);lens.smoothness.Override(.48f); Save(lens);
            if (!opening)
            {
                var grain=profile.Add<FilmGrain>();
                grain.type.Override(FilmGrainLookup.Thin1);
                grain.intensity.Override(.063f);
                grain.response.Override(.74f);
                Save(grain);
            }
            EditorUtility.SetDirty(profile);
        }
        var node=Group(root,opening ? "Opening grade" : "Grading and optical finish");
        var volume=node.gameObject.AddComponent<Volume>();
        volume.sharedProfile=profile;
        volume.isGlobal=true;
        // Existing local LAB and Campus grades keep priority over the scene-wide baseline.
        volume.priority=opening ? 18 : 9;
        volume.weight=opening ? 0 : 1;
        return volume;
    }

    private static void BalancePracticals445(Scene scene,string area,MidnightCinematic opening)
    {
        int modified=0;
        var active=All<Light>(scene).Where(l=>l.enabled && l.gameObject.activeInHierarchy && l.lightmapBakeType!=LightmapBakeType.Baked)
            .Where(l=>l.transform.parent==null || !l.transform.parent.GetComponentInParent<Animator>());
        foreach(var lamp in active)
        {
            string name=lamp.name;
            if (name.Contains("flash",StringComparison.OrdinalIgnoreCase) || name.Contains("alert",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("emergency",StringComparison.OrdinalIgnoreCase) || name.Contains("horror",StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Báo động",StringComparison.OrdinalIgnoreCase) || lamp.GetComponentInParent<AfterHoursStaging>() ||
                lamp.GetComponentInParent<MidnightEvent>() ||
                (opening && (lamp==opening.sun || lamp==opening.labFill || lamp==opening.labKey ||
                    lamp==opening.story.daylight || lamp==opening.story.monitorLight || Array.IndexOf(opening.windowLight ?? Array.Empty<Light>(),lamp)>=0))) continue;
            if(lamp.type==LightType.Directional)
            {
                if(area=="Campus")
                {
                    lamp.color=Color.Lerp(lamp.color,Moon445,.47f);
                    lamp.intensity=Mathf.Clamp(lamp.intensity,.20f,.53f);
                }
                continue;
            }
            if(lamp.type!=LightType.Spot && lamp.type!=LightType.Point)continue;
            Vector3 at=lamp.transform.position;
            if(area=="Floor01" && (at.y>.7f && at.y<3.15f) && at.x>7.1f && at.x<22.9f && at.z>46.3f && at.z<60)continue;
            if(lamp.color.r>lamp.color.b*1.8f || lamp.color.b>lamp.color.g*1.8f)continue;
            bool warm=area=="Campus" && (name.Contains("đèn",StringComparison.OrdinalIgnoreCase) || name.Contains("lamp",StringComparison.OrdinalIgnoreCase) || name.Contains("street",StringComparison.OrdinalIgnoreCase));
            lamp.color=Color.Lerp(lamp.color,warm ? Sodium445 : Tube445,area=="Campus" ? .43f : .35f);
            if(area!="Campus" && lamp.type==LightType.Point && lamp.range>5.8f)
                lamp.range=5.8f;
            lamp.intensity=Mathf.Min(lamp.intensity,area=="Campus" ? 4.8f : 3.7f);
            modified++;
        }
        Debug.Log($"[V44.5] {area} balanced {modified} existing practicals.");
    }

    private static void Palette445(Transform root,string name,Vector3 origin,Vector3 target,Color color,
        float power,float range,float angle,Texture cookie=null)
    {
        var source=Pool441B(root,name,origin,target,color,power,range,angle,false);
        source.cookie=cookie;
        source.innerSpotAngle=angle*.62f;
    }

    private static Light FinishFixture445(Transform root,string name,Vector3 p,Vector3 look,Color color,float power,float range)
    {
        var light=Pool441B(root,name,p,look,color,power,range,60f,false);
        return light;
    }

    private static Transform Card445(Transform root,string name,Vector3 p,Quaternion rotation,Vector2 size,Material surface,bool atmosphere=false)
    {
        var node=Group(root,name);
        node.SetPositionAndRotation(p,rotation);
        node.localScale=new Vector3(size.x,size.y,1);
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=stencil445;
        var renderer=node.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=surface;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        if(atmosphere)cards445.Add(renderer);
        return node;
    }

    private static void GroundMarks445(Transform root,Vector3 hint,Material surface,Vector2 size,float turn)
    {
        if (!Physics.Raycast(hint+Vector3.up*.65f,Vector3.down,out var hit,2.0f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || Vector3.Dot(hit.normal,Vector3.up)<.945f || hit.collider.GetComponentInParent<Animator>())return;
        if (Mathf.Abs(hit.point.y-hint.y)>.35f)return;
        var rotation=Quaternion.AngleAxis(turn,hit.normal)*Quaternion.LookRotation(hit.normal,Vector3.forward);
        Card445(root,surface.name,hit.point+hit.normal*.033f,rotation,size,surface);
    }

    private static void Environment445(Scene scene,Transform root,string area,List<Light> worn)
    {
        var haze=Accent445("Thin air lit from behind","Mist.png",new Color(.31f,.425f,.55f,.114f),2);
        var floorStains=Accent445("Dirt from outside","Footprints.png",new Color(.12f,.087f,.056f,.47f),0);
        var damp=Accent445("Damp plaster","Damp.png",new Color(.13f,.19f,.16f,.35f),0);
        var window=Texture445("Window and leaves.png");
        if(area=="Floor01")
        {
            Palette445(root,"Moon through corridor glazing",new Vector3(-6.62f,2.57f,22.20f),new Vector3(-3.5f,.12f,24.8f),Moon445,1.73f,6.10f,52,window);
            Palette445(root,"Cold fluorescent spill near stairs",new Vector3(-4.55f,3.72f,58.20f),new Vector3(-4.82f,.10f,59.9f),Tube445,1.5f,5.15f,59);
            Palette445(root,"Warm A101 blackboard pool",new Vector3(17.4f,4.05f,13.35f),new Vector3(17.20f,1.5f,11.3f),Sodium445,1.42f,5.4f,70);
            Palette445(root,"A102 workshop window spill",new Vector3(22.38f,3.1f,36.7f),new Vector3(19.95f,.21f,37.98f),Moon445,1.28f,5.6f,59,window);
            Palette445(root,"LAB from the curtain edge",new Vector3(22.29f,2.65f,54.12f),new Vector3(20.43f,.19f,55.2f),Moon445,1.10f,4.78f,52,window);
            Palette445(root,"Security desk fluorescent",new Vector3(-25.58f,8.30f,74.35f),new Vector3(-25.86f,6.13f,75.92f),Tube445,1.20f,4.10f,62);
            worn.Add(FinishFixture445(root,"Worn ballast on floor two",new Vector3(-26.3f,8.21f,77.7f),new Vector3(-27.2f,5.6f,77.6f),Tube445,1.25f,4.5f));
            worn.Add(FinishFixture445(root,"Worn ballast in the server aisle",new Vector3(-38.85f,13.16f,94.1f),new Vector3(-39.31f,11.1f,94.25f),Moon445,1.28f,4.55f));
            Palette445(root,"Last rack room tungsten",new Vector3(-31.48f,13.27f,102.75f),new Vector3(-32.1f,11.05f,101.3f),Sodium445,1.17f,4.7f,59);
            foreach (var (point,size,angle) in new (Vector3,Vector2,float)[]
            {
                (new(-3.5f,.1f,9.8f),new(.73f,1.26f),-18), (new(-4.5f,.1f,27.8f),new(.58f,1.19f),64),
                (new(8.85f,.1f,16.52f),new(.65f,1.45f),-43), (new(9.46f,.1f,34.0f),new(.58f,1.23f),21),
                (new(10.75f,.1f,49.4f),new(.54f,1.21f),101),(new(-25.4f,5.58f,72.2f),new(.65f,1.36f),12),
                (new(-37.18f,11.05f,92.77f),new(.62f,1.29f),38)
            }) GroundMarks445(root,point,floorStains,size,angle);
            Card445(root,"Rain stain below hallway window",new Vector3(-6.76f,.44f,22.23f),Quaternion.Euler(0,90,0),new(1.82f,.92f),damp);
            Card445(root,"Moisture behind corridor baseboard",new Vector3(-6.76f,.53f,28.43f),Quaternion.Euler(0,90,0),new(2.64f,1.03f),damp);
            Card445(root,"Thin air in stair approach",new Vector3(-3.83f,1.31f,60f),Quaternion.Euler(0,16,0),new(4.7f,2.17f),haze,true);
            Card445(root,"Thin air at server end",new Vector3(-39.31f,12.2f,94.78f),Quaternion.Euler(0,28,0),new(3.1f,2.34f),haze,true);
            Notice445(root,"T3 practical schedule","LỊCH THỰC HÀNH\nMẠNG MÁY TÍNH · CA CHIỀU\nVUI LÒNG TẮT MÁY SAU BUỔI HỌC",new(-6.73f,1.60f,29.1f),Quaternion.Euler(0,-90,0));
            Resurface445(scene,area);
        }
        else if(area=="Campus")
        {
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.151f,.179f,.234f);
            var skyPath=Graphics445+"Midnight panorama.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky)
            {
                sky=new Material(Shader.Find("Skybox/Panoramic")){name="Midnight panorama"};
                sky.SetTexture("_MainTex",panorama445);
                sky.SetFloat("_Rotation",27);
                sky.SetFloat("_Exposure",.27f);
                sky.SetColor("_Tint",new Color(.77f,.84f,.96f));
                AssetDatabase.CreateAsset(sky,skyPath);
            }
            RenderSettings.skybox=sky;
            foreach(var camera in All<JourneySceneEntry>(scene).Select(e=>e.viewCamera).Where(c=>c))
                camera.clearFlags=CameraClearFlags.Skybox;
            Palette445(root,"Part of the gate bathed in leaf shadows",new Vector3(-11.8f,4.1f,60.4f),new Vector3(-9.25f,0,57.2f),Sodium445,2.17f,8,60,window);
            Palette445(root,"Night match from the office entrance",new Vector3(17.35f,3.34f,51.96f),new Vector3(15.38f,.18f,49.7f),Moon445,1.86f,7.35f,74);
            Palette445(root,"Warm pool at the pedestrian approach",new Vector3(-1.9f,2.98f,1.57f),new Vector3(-1.07f,.10f,4.39f),Sodium445,1.42f,7.8f,68);
            var wet=Accent445("Rain puddle","Water edge.png",new Color(.035f,.061f,.082f,.73f),1);
            var litter=Accent445("Leaves against the curb","Leaves.png",new Color(.32f,.19f,.08f,.66f),0);
            foreach (var (point,size,angle) in new (Vector3,Vector2,float)[]
            {
                (new(-.8f,.08f,5.34f),new(1.71f,.74f),30),(new(1.75f,.08f,17.42f),new(1.15f,.67f),100),
                (new(15.4f,.08f,49.72f),new(1.82f,.70f),65),(new(-11.8f,.08f,58.6f),new(1.54f,.83f),-25),
                (new(24.45f,.08f,41.65f),new(1.08f,.63f),25)
            }) GroundMarks445(root,point,wet,size,angle);
            foreach (var p in new Vector3[]{new(-2.3f,.1f,4.7f),new(-12.12f,.1f,57.6f),new(18.45f,.1f,50.11f),new(22.45f,.1f,42.5f)})
                GroundMarks445(root,p,litter,new(1.41f,.85f),22);
            Card445(root,"Low mist across the street",new Vector3(-9.4f,.91f,62.8f),Quaternion.Euler(0,10,0),new(13.8f,2.15f),haze,true);
            Card445(root,"Low mist beyond the training office",new Vector3(24.35f,.94f,54.28f),Quaternion.Euler(0,-15,0),new(9.9f,2.02f),haze,true);
            Resurface445(scene,area);
        }
        else if(area=="TrainingOffice")
        {
            Palette445(root,"Reception service counter warmth",new Vector3(-4.22f,3.75f,11.14f),new Vector3(-4.15f,1.08f,11.83f),Sodium445,1.17f,4.25f,60);
            Palette445(root,"Waiting benches window stripes",new Vector3(6.56f,2.76f,16.7f),new Vector3(4.27f,.17f,17.89f),Moon445,1.5f,5.1f,57,window);
            worn.Add(FinishFixture445(root,"Fading lamp by registry waiting area",new Vector3(5.92f,3.61f,16.68f),new Vector3(4.89f,.76f,16.90f),Tube445,1.00f,4.8f));
            GroundMarks445(root,new Vector3(-1.25f,.10f,8.48f),floorStains,new(.69f,1.31f),23);
            GroundMarks445(root,new Vector3(3.48f,.10f,15.71f),floorStains,new(.66f,1.42f),-26);
            Resurface445(scene,area);
        }
        else
        {
            Palette445(root,"Cool fluorescent backlight for menu",new Vector3(-3.48f,3.51f,24.5f),new Vector3(-2.56f,.15f,26.5f),Tube445,1.3f,5.25f,64);
        }
    }

    private static void Notice445(Transform root,string id,string words,Vector3 p,Quaternion orientation)
    {
        var rect=Group(root,id);
        rect.SetPositionAndRotation(p,orientation);
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        if(!font)return;
        var substrate=Accent445("Muted laminated notice","Paper.png",new Color(.71f,.74f,.65f,.96f),0);
        Card445(rect,"Notice paper",p,orientation,new(.88f,.55f),substrate);
        var text=Group(rect,"Vietnamese notice text");
        text.localPosition=Vector3.back*.006f;
        var textMesh=text.gameObject.AddComponent<TextMesh>();
        textMesh.font=font;textMesh.fontSize=88;textMesh.characterSize=.046f;
        textMesh.anchor=TextAnchor.MiddleCenter;textMesh.alignment=TextAlignment.Center;
        textMesh.text=words;textMesh.color=new Color(.086f,.12f,.12f);
        textMesh.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        textMesh.gameObject.AddComponent<PhysicalScreenText>();
    }

    private static bool OrdinaryLit445(Material mat) => mat && mat.shader && mat.shader.name=="Universal Render Pipeline/Lit" &&
        mat.GetFloat("_Surface")<.5f && !mat.IsKeywordEnabled("_EMISSION");

    private static Material CloneFinish445(Material source,string key,float smooth,float bump,Color tint,Texture noiseNormal=null)
    {
        if(!source || !source.HasProperty("_Smoothness"))return source;
        if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long subId))return source;
        const string folder=Graphics445+"Finishes";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(Graphics445.TrimEnd('/'),"Finishes");
        string asset=$"{folder}/{key}_{guid}_{subId}.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(asset);
        if(material)return material;
        material=new Material(source){name=source.name+" · "+key};
        material.SetFloat("_Smoothness",smooth);
        if(material.HasProperty("_BumpScale"))material.SetFloat("_BumpScale",bump);
        if(noiseNormal && material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap"))
            material.SetTexture("_BumpMap",noiseNormal);
        if(material.HasProperty("_BaseColor"))
        {
            var input=material.GetColor("_BaseColor");
            material.SetColor("_BaseColor",new Color(input.r*tint.r,input.g*tint.g,input.b*tint.b,input.a));
        }
        AssetDatabase.CreateAsset(material,asset);
        return material;
    }

    private static void Resurface445(Scene scene,string area)
    {
        int count=0;
        foreach(var renderer in All<MeshRenderer>(scene).Where(r=>r.enabled && r.gameObject.activeInHierarchy))
        {
            var b=renderer.bounds;
            if(b.size.magnitude<1.1f || renderer.GetComponent<TextMesh>() || renderer.GetComponentInParent<Animator>() ||
                renderer.GetComponentInParent<AfterHoursStaging>() || renderer.GetComponentInParent<MidnightEvent>())continue;
            var mats=renderer.sharedMaterials;
            bool changed=false;
            for(int i=0;i<mats.Length;i++)
            {
                Material material=mats[i];
                if(!OrdinaryLit445(material) || !material.GetTexture("_BaseMap"))continue;
                string name=material.name.ToLowerInvariant();
                Material next=material;
                if(name.Contains("plaster"))next=CloneFinish445(material,"Soft mineral plaster",.19f,1.16f,new(.94f,.969f,.97f));
                else if(name.Contains("asphalt"))next=CloneFinish445(material,"Weathered tarmac",.22f,1.02f,new(.92f,.96f,1));
                else if(name.Contains("ceramic") || name.Contains("terrazzo"))
                    next=CloneFinish445(material,area=="TrainingOffice" ? "Registry tiles" : "School flooring",
                        b.center.y>6f?.32f:.44f,.86f,b.center.y>6f ? new(.91f,.96f,1) : new(.98f,1,1.01f));
                else if(name.Contains("powder") || name.Contains("metal032"))next=CloneFinish445(material,"Worn enamel and hardware",.36f,1.1f,new(.93f,.98f,1));
                if(next==material)continue;
                mats[i]=next; changed=true;
            }
            if(changed){renderer.sharedMaterials=mats;count++;}
        }
        Debug.Log($"[V44.5] {scene.name} resurfaced {count} renderers with existing PBR maps.");
    }

    private static void FitCharacters445(Scene scene,JourneySceneEntry entry,MidnightCinematic film)
    {
        if(!entry.player)return;
        var player=entry.player.GetComponentsInChildren<Renderer>(true).ToHashSet();
        var targeted=All<Renderer>(scene).Where(r=>player.Contains(r) ||
            (r is SkinnedMeshRenderer && r.transform.GetComponentsInParent<Transform>(true).Any(t=>
                t.name.Contains("Uniform student rig") || t.name.Contains("Bảo vệ") || t.name.Contains("German Shepherd"))));
        Material Curve(Material mat)
        {
            if(!mat)return mat;
            return mat.name switch
            {
                "VALID Body" => CloneFinish445(mat,"Soft skin",.34f,.78f,new(1.025f,1,.982f)),
                "VALID Hair" => CloneFinish445(mat,"Matte hair cards",.29f,.84f,new(.91f,.92f,.95f)),
                "VALID Eyes" => CloneFinish445(mat,"Cornea",.59f,.74f,Color.white),
                "VALID Navy Tee" => CloneFinish445(mat,"Cotton twill",.16f,.98f,new(.94f,.95f,.97f)),
                "VALID Denim" => CloneFinish445(mat,"Washed denim",.21f,1.07f,new(.93f,.96f,.985f)),
                "Pale skin and worn shirt" => CloneFinish445(mat,"Ashen complexion",.30f,1.0f,new(.93f,.98f,1.015f)),
                "Long dark hair" => CloneFinish445(mat,"Wet strands",.38f,1.06f,new(.91f,.95f,1)),
                "Worn ivory uniform" => CloneFinish445(mat,"Damp cotton",.18f,1.0f,new(.95f,.98f,1)),
                _ when mat.name.Contains("fur",StringComparison.OrdinalIgnoreCase) => CloneFinish445(mat,"Natural fur",.22f,.98f,new(.99f,.97f,.93f)),
                _ when mat.name.Contains("officer",StringComparison.OrdinalIgnoreCase) => CloneFinish445(mat,"Guard fabric",.22f,1,new(.94f,.97f,1)),
                _ when player.Any(r=>r.sharedMaterial==mat) && mat.name.Contains("backpack",StringComparison.OrdinalIgnoreCase) => CloneFinish445(mat,"Backpack nylon",.25f,.90f,new(.92f,.94f,.98f)),
                _ => mat
            };
        }
        foreach(var renderer in targeted)
        {
            var before=renderer.sharedMaterials;
            var next=before.Select(Curve).ToArray();
            if(!before.SequenceEqual(next))renderer.sharedMaterials=next;
        }
        if(film)
        {
            film.studentSurface=Curve(film.studentSurface);
            film.femaleHairSurface=Curve(film.femaleHairSurface);
        }
    }

    private static void ConfigureQuality445()
    {
        const string settings="ProjectSettings/QualitySettings.asset";
        var text=File.ReadAllText(settings);
        if(text.Contains("    name: Ultra"))return;
        var pc=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if(!pc)throw new IOException("PC URP asset missing.");
        string Pipeline(string name,float scale,float distance,int mainAtlas,int additionalAtlas)
        {
            string path=Graphics445+"URP "+name+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!asset){asset=UnityEngine.Object.Instantiate(pc);asset.name="URP "+name;AssetDatabase.CreateAsset(asset,path);}
            var data=new SerializedObject(asset);
            data.FindProperty("m_RenderScale").floatValue=scale;
            data.FindProperty("m_ShadowDistance").floatValue=distance;
            data.FindProperty("m_MainLightShadowmapResolution").intValue=mainAtlas;
            data.FindProperty("m_AdditionalLightsShadowmapResolution").intValue=additionalAtlas;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return AssetDatabase.AssetPathToGUID(path);
        }
        string low=Pipeline("Low",.75f,26f,1024,1024);
        string mid=Pipeline("Medium",.88f,34f,1024,2048);
        string high=AssetDatabase.GetAssetPath(pc);
        string ultra=Pipeline("Ultra",1f,57f,4096,4096);
        var matches=Regex.Matches(text,@"(?ms)^  - serializedVersion: 5\r?\n    name: (?:Mobile|PC)\r?\n.*?(?=^  - serializedVersion:|^  m_TextureMipmapLimitGroupNames)");
        if(matches.Count!=2)throw new InvalidDataException("Unexpected Unity quality settings layout.");
        string Set(string basis,string name,string guid,float lod,int mip)
        {
            basis=Regex.Replace(basis,@"(?m)^    name: .*","    name: "+name);
            basis=Regex.Replace(basis,@"(?m)^    customRenderPipeline: .*",$"    customRenderPipeline: {{fileID: 11400000, guid: {guid}, type: 2}}");
            basis=Regex.Replace(basis,@"(?m)^    lodBias: .*","    lodBias: "+lod.ToString(System.Globalization.CultureInfo.InvariantCulture));
            basis=Regex.Replace(basis,@"(?m)^    globalTextureMipmapLimit: .*","    globalTextureMipmapLimit: "+mip);
            return basis;
        }
        string lowBlock=Regex.Replace(Set(matches[0].Value,"Low",low,.8f,1),
            @"(?m)^    excludedTargetPlatforms:\r?\n    - Standalone\r?\n","    excludedTargetPlatforms: []\n");
        string pcBlock=matches[1].Value;
        string seq=lowBlock+Set(pcBlock,"Medium",mid,1.0f,0)+Set(pcBlock,"High",AssetDatabase.AssetPathToGUID(high),1.25f,0)+Set(pcBlock,"Ultra",ultra,1.60f,0);
        text=text.Substring(0,matches[0].Index)+seq+text.Substring(matches[1].Index+matches[1].Length);
        text=Regex.Replace(text,@"(?m)^(  m_CurrentQuality|    Standalone): \d+","$1: 2");
        File.WriteAllText(settings,text);
        Debug.Log("[V44.5] Low 75%, Medium 88%, High 100%, Ultra 100% with distinct shadow and LOD budgets.");
    }
}
