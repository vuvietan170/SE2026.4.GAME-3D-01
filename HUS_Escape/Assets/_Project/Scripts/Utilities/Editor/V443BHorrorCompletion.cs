using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Cue = HUSEscape.World.AfterHoursEncounter.Cue;
using Gaze = HUSEscape.World.AfterHoursEncounter.Gaze;

public static partial class V38Production
{
    private static void CompleteBeats443B(string area, Scene scene, Transform root, JourneySceneEntry entry,
        List<AfterHoursEncounter> built, Func<string, AudioClip> sound,
        Func<int, string, EnvironmentShot, Cue, string, float, int, Gaze, AfterHoursEncounter> add)
    {
        var t = T3Photographs;
        var c = CampusPhotographs;
        var o = OfficePhotographs;
        var meshes = All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        var valid = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/V33Campus/Female/Asian_F_2_Casual.fbx");
        if (!valid) throw new FileNotFoundException("Existing student rig");
        AnimationClip Clip(string name)
        {
            return AssetDatabase.FindAssets(name).Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path) == name)
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>()
                .FirstOrDefault(clip => clip.isHumanMotion && !clip.name.Contains("__preview__"));
        }

        var idle = Clip("HumanM@Idle01");
        var walk = Clip("HumanM@Walk01_Forward");
        var seated = Clip("24_Desk_Sleep_Continuous") ?? Clip("19_Seated_Conversation");
        var ghostBody = StudentSurface443B(false);
        var ghostHair = StudentSurface443B(true);

        AfterHoursEncounter Find(int id)
        {
            return root.GetComponentsInChildren<AfterHoursEncounter>(true).FirstOrDefault(b => b.id == id);
        }

        AfterHoursEncounter Add(int id, string name, EnvironmentShot shot, Cue cue, string audio,
            float range = 4.5f, int stage = 0, Gaze gaze = Gaze.Either)
        {
            var beat = Find(id) ?? add(id,name,shot,cue,audio,range,stage,gaze);
            beat.cue = cue;
            beat.stage = stage;
            beat.gaze = gaze;
            beat.radius = range;
            beat.sound = sound(audio);
            beat.soundDelay = .30f;
            if (!built.Contains(beat)) built.Add(beat);
            return beat;
        }

        MeshRenderer Piece(EnvironmentShot shot, Func<MeshRenderer, bool> filter)
        {
            return meshes.Where(filter).OrderBy(x => (x.bounds.center - shot.Subject).sqrMagnitude)
                .FirstOrDefault();
        }

        void Accent(AfterHoursEncounter beat, string clip, float at = .55f)
        {
            beat.afterSound = sound(clip);
            beat.useAccent = beat.afterSound;
            beat.afterAt = at;
        }

        void MovePiece(AfterHoursEncounter beat, MeshRenderer source, Vector3 travel, Vector3 size, Vector3 position)
        {
            if (beat.effect && beat.effect.IsChildOf(beat.transform)) UnityEngine.Object.DestroyImmediate(beat.effect.gameObject);
            if (!source || !source.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh)
                throw new InvalidDataException("Missing authored set mesh for " + beat.id);
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = "Set visual only";
            piece.transform.SetParent(beat.transform);
            piece.transform.SetPositionAndRotation(position, source.transform.rotation);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            piece.transform.localScale = source.transform.lossyScale;
            if (size != Vector3.zero)
            {
                Vector3 units = mesh.sharedMesh.bounds.size;
                piece.transform.localScale = new Vector3(size.x / Mathf.Max(.001f,units.x),size.y / Mathf.Max(.001f,units.y),
                    size.z / Mathf.Max(.001f,units.z));
            }
            // A visible duplicate must start hidden. Show it during the actual cue.
            beat.extraSet = piece;
            piece.SetActive(false);
            beat.effect = piece.transform;
            beat.displacement = travel;
        }

        bool Named(Renderer r, string part) => r.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;

        void Surface(AfterHoursEncounter beat, EnvironmentShot shot, bool monitor, bool reflection)
        {
            MeshRenderer support = Piece(shot, r =>
            {
                var b = r.bounds;
                if ((b.center - shot.Subject).sqrMagnitude > 95) return false;
                return monitor ? (Named(r,"Monitor") || Named(r,"Screen")) && b.size.y is > .12f and < .96f &&
                    Mathf.Min(b.size.x,b.size.z) < .38f :
                    (Named(r,"Glass") || Named(r,"Pane") || Named(r,"Glazing") || Named(r,"Window")) &&
                    b.size.y > .30f && Mathf.Min(b.size.x,b.size.z) < .28f;
            });
            Vector3 center, normal;
            Vector2 dimensions;
            if (support)
            {
                Bounds b = support.bounds;
                center = b.center;
                normal = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
                if (Vector3.Dot(shot.Eye - center,normal) < 0) normal = -normal;
                center += normal * (Mathf.Abs(Vector3.Dot(normal,b.extents)) + .008f);
                dimensions = new Vector2(Mathf.Max(.16f, normal.x != 0 ? b.size.z : b.size.x) * .88f,b.size.y * .79f);
            }
            else
            {
                if (!monitor) Debug.LogWarning($"[V44.3B] {beat.id} uses the authored pane anchor at {shot.Subject}.");
                center = shot.Subject + Vector3.up * (monitor ? .31f : .10f);
                normal = Vector3.ProjectOnPlane(shot.Eye - center,Vector3.up).normalized;
                dimensions = monitor ? new Vector2(.43f,.25f) : new Vector2(.68f,.93f);
            }
            var surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(surface.GetComponent<Collider>());
            surface.name = monitor ? "Live feed pinned to monitor" : "Apparition pinned to glass";
            surface.transform.SetParent(beat.transform);
            surface.transform.SetPositionAndRotation(center,Quaternion.LookRotation(-normal,Vector3.up));
            surface.transform.localScale = new Vector3(dimensions.x,dimensions.y,1);
            var material = Surface443B(monitor ? "Monitor signal" : "Window reflection",
                monitor ? new Color(.79f,.91f,.87f) : new Color(.67f,.77f,.91f,.63f), reflection);
            var renderer = surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            beat.visualAnchor = surface.transform;
            beat.staging.glass = renderer;
            var room = Group(beat.transform,"Signal camera");
            room.position = Vector3.up * 122f;
            var camera = room.gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = monitor ? new Color(.019f,.033f,.034f) : new Color(.028f,.045f,.065f,.2f);
            camera.fieldOfView = monitor ? 35 : 29;
            camera.nearClipPlane = .12f;
            camera.farClipPlane = 8;
            camera.allowHDR = camera.allowMSAA = false;
            camera.cullingMask = 1 << 31;
            beat.staging.roomCamera = camera;

            var fill = Group(beat.transform,"Signal studio fill");
            fill.position = room.position;
            fill.rotation = Quaternion.Euler(37,126,0);
            var lamp = fill.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 5;
            lamp.intensity = 2.25f;
            lamp.color = new Color(.69f,.81f,1f);
            lamp.cullingMask = 1 << 31;
            fill.position = beat.staging.actor.position + new Vector3(-.66f,2.30f,-1.4f);
            fill.gameObject.layer = 31;
            beat.staging.portraitLight = lamp;
        }

        void Actor(AfterHoursEncounter beat, EnvironmentShot mark, bool walks, bool sits = false, bool screen = false,
            bool mirror = false, Vector3? feet = null, Vector3? travel = null)
        {
            var existing = beat.transform.Find("Passing shadow");
            if (existing) existing.gameObject.SetActive(false);
            if (beat.staging) UnityEngine.Object.DestroyImmediate(beat.staging.gameObject);
            var performance = Group(beat.transform,"After-hours performance");
            beat.staging = performance.gameObject.AddComponent<AfterHoursStaging>();
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(valid,performance);
            var rig = actor.GetComponentInChildren<Animator>(true);
            if (!rig || !rig.avatar || !rig.avatar.isHuman)
                throw new InvalidDataException("Apparition student Humanoid missing.");
            rig.applyRootMotion = false;
            rig.enabled = false;
            var surfaces = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var renderer in surfaces)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m && m.name.Contains("Hair",StringComparison.OrdinalIgnoreCase) ?
                    ghostHair : ghostBody).ToArray();
                renderer.shadowCastingMode = screen || mirror ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.updateWhenOffscreen = false;
            }
            var hull = surfaces.First().bounds;
            foreach (var part in surfaces.Skip(1)) hull.Encapsulate(part.bounds);
            actor.transform.localScale *= 1.66f / Mathf.Max(.01f,hull.size.y);
            var fitted = surfaces.First().bounds;
            foreach (var part in surfaces.Skip(1)) fitted.Encapsulate(part.bounds);
            var foot = feet ?? new Vector3(mark.Subject.x,mark.Eye.y - .58f,mark.Subject.z);
            if (screen || mirror) foot = new Vector3(0,120,0);
            actor.transform.position += foot - new Vector3(fitted.center.x,fitted.min.y,fitted.center.z);
            Vector3 heading = screen || mirror ? Vector3.back :
                Vector3.ProjectOnPlane(walks ? mark.Subject - mark.Eye : mark.Eye - mark.Subject,Vector3.up);
            if (heading.sqrMagnitude > .03f) actor.transform.rotation = Quaternion.LookRotation(heading);
            foreach (var item in actor.GetComponentsInChildren<Transform>(true))
                if (screen || mirror) item.gameObject.layer = 31;
            beat.staging.actor = actor.transform;
            beat.staging.walking = walks;
            beat.staging.seated = sits;
            beat.staging.pose = sits ? seated : walks ? walk : idle;
            beat.staging.entrance = .32f;
            beat.staging.departure = .82f;
            beat.staging.withdrawBehindOccluder = !screen && !mirror;
            beat.staging.path = travel ?? (walks ?
                Quaternion.AngleAxis(90,Vector3.up) * heading.normalized * 1.35f : Vector3.zero);
            actor.SetActive(false);
            if (screen || mirror) Surface(beat,mark,screen,mirror);
        }

        if (area == "Floor01")
        {
            var runner = Add(7,"Nhịp chân lặp sau lưng",t[2],Cue.Runner,"Concrete03",5.4f);
            runner.duration = 6.7f;
            Actor(runner,t[2],true,travel:new Vector3(.85f,0,0));
            Accent(runner,"AfterHours",.65f);
            var doorBeat = Add(11,"Cửa phòng học tự hé",t[4],Cue.Swing,"Door_Open_Real",4f,0,Gaze.TurnedAway);
            var door = Piece(t[4],r => Named(r,"Door") && !Named(r,"Frame") &&
                r.GetComponentInParent<DoorInteraction>() == null && r.GetComponentsInChildren<Collider>().Length == 0 &&
                r.bounds.size.y is > 1.5f and < 2.6f && r.bounds.size.sqrMagnitude < 13f);
            if (door && (door.bounds.center-t[4].Subject).sqrMagnitude < 22) doorBeat.effect = door.transform;
            else
            {
                var prop = Piece(t[4],r => Named(r,"Door") && !Named(r,"Frame") && r.bounds.size.y is > 1.5f and < 2.6f);
                MovePiece(doorBeat,prop,new Vector3(0,19,0),Vector3.zero,new Vector3(10.72f,1.10f,20.42f));
            }
            doorBeat.displacement = new Vector3(0,18,0);
            doorBeat.duration = 4.4f;
            var chalk = Add(14,"Phấn cào nhẹ trên bảng",t[5],Cue.Diagram,"Paper",4.2f,0,Gaze.TurnedAway);
            Board443B(chalk,t[5],"MỘT NGƯỜI CHƯA VỀ",false);
            Accent(chalk,"Keyboard",.76f);
            var note = Add(15,"Nội dung xuất hiện sau khi đọc",t[5],Cue.Diagram,"Paper",4.3f);
            note.fact = "clue:A101";
            Board443B(note,t[5],"AI CÒN Ở LẠI?",true);
            var rear = Add(16,"Nữ sinh ở hàng ghế cuối",t[9],Cue.PassingShadow,"ChairConcrete");
            Actor(rear,t[9],false,true,feet:new Vector3(17.04f,.11f,36.82f));
            var window = Add(18,"Người phản chiếu trên ô kính",t[3],Cue.Spatial,"AfterHours",5.0f);
            Actor(window,t[3],false,mirror:true);
            var camera = Add(22,"Camera có người phía sau An",t[19],Cue.Spatial,"RadioTail",5,1);
            Actor(camera,t[19],false,screen:true);
            Accent(camera,"DemonicWhispers",.66f);
            Actor(Find(3),t[11],false,true,feet:new Vector3(18.75f,.10f,55.35f));
            Accent(Find(3),"Computer",.27f);
            Actor(Find(5),t[12],false,screen:true);
            Actor(Find(9),t[3],true);
            Actor(Find(12),t[2],false);
            Actor(Find(20),t[15],true,feet:new Vector3(-15.89f,5.72f,66.77f),travel:new Vector3(-.72f,0,.62f));
            Accent(Find(19),"Latch",.54f);
            Actor(Find(28),t[21],true,feet:new Vector3(-40.48f,11.61f,94.2f),travel:new Vector3(.65f,0,.42f));
            Accent(Find(27),"Latch");
            Actor(Find(30),t[23],false);
        }
        else if (area == "Campus")
        {
            var window = Add(31,"Nữ sinh cạnh cửa sổ tầng cao",c[1],Cue.Spatial,"AfterHours",8.3f);
            Actor(window,c[1],false,mirror:true);
            var shifting = Add(34,"Xe trong nhà xe xê dịch",c[5],Cue.Drawer,"Latch");
            var vehicle = Piece(c[5],r => (Named(r,"Scooter") || Named(r,"Motorcycle") || Named(r,"Xe")) &&
                r.bounds.size.y is > .52f and < 2.3f && r.bounds.size.sqrMagnitude < 11f);
            if (!vehicle) vehicle = Piece(c[5],r => r.bounds.size.y is > .63f and < 1.52f &&
                r.bounds.size.x is > .6f and < 2.2f && r.bounds.size.z is > .6f and < 2.2f);
            MovePiece(shifting,vehicle,new Vector3(.15f,0,.22f),Vector3.zero,c[5].Subject + new Vector3(.8f,-.45f,1.6f));
            var name = Add(36,"Tiếng gọi Minh An cuối sân",c[2],Cue.Spatial,"08_PA",7.5f);
            name.duration = 7.5f;
            Accent(name,"Courtyard",.83f);
            Actor(Find(35),c[5],true,feet:new Vector3(10.57f,.08f,37.39f),travel:new Vector3(-1.55f,0,.7f));
            Actor(Find(37),c[2],false,feet:new Vector3(14.2f,.08f,48.6f));
            Accent(Find(38),"Latch",.64f);
            Accent(Find(32),"ParkingBell",.60f);
        }
        else
        {
            var glass = Add(41,"Ma nữ sau kính quầy",o[1],Cue.Spatial,"DemonicWhispers",5.2f);
            Actor(glass,o[1],false,mirror:true);
            var empty = Add(43,"Phản chiếu phía sau An",o[2],Cue.Spatial,"HeavyBreathing",5.6f);
            Actor(empty,o[2],false,mirror:true);
            Accent(Find(42),"slide-open",.73f);
            Actor(Find(45),o[0],false);
        }

        foreach(var beat in built)
        {
            bool hasVisual = beat.staging || beat.effect || (beat.practicals?.Length ?? 0) > 0;
            if (!hasVisual && !beat.sound) throw new InvalidDataException("Empty encounter " + beat.id);
            if (beat.staging && (beat.cue == Cue.PassingShadow || beat.id == 5)) beat.effect = null;
            if (beat.staging && beat.staging.glass && !beat.visualAnchor) throw new InvalidDataException("Unbound surface " + beat.id);
            if (beat.duration < 3.9f) beat.duration = beat.staging ? 5.6f : 4.4f;
            Vector3 eye = beat.transform.position;
            Vector3 focus = beat.visualAnchor ? beat.visualAnchor.position : beat.staging && beat.staging.actor ?
                beat.staging.actor.position + Vector3.up * 1.24f : beat.effect ?
                beat.effect.position : eye + Vector3.forward;
            Debug.Log(FormattableString.Invariant($"[V443B manifest] {area};{beat.id};{eye.x:F2};{eye.y:F2};{eye.z:F2};{focus.x:F2};{focus.y:F2};{focus.z:F2};{beat.stage};{beat.fact};{beat.duration:F2}"));
        }
        Polish443B(area,scene,entry,root);
        var dogs = entry.guards.Where(g => g && g.IsDog);
        foreach (var dog in dogs)
        {
            var owner = entry.guards.Where(g => g && !g.IsDog)
                .OrderBy(g => (g.transform.position-dog.transform.position).sqrMagnitude).FirstOrDefault();
            var binding = new SerializedObject(dog);
            if (owner) { binding.FindProperty("patrolPartner").objectReferenceValue = owner; binding.ApplyModifiedPropertiesWithoutUndo(); }
        }
        foreach (var cover in All<T3Exploration>(scene))
        foreach (var spot in cover.hiding ?? Array.Empty<T3Exploration.HideSpot>())
            if (spot.door && spot.entrance && spot.shelter) FitSlit443B(spot);
    }

    private static void FitSlit443B(T3Exploration.HideSpot spot)
    {
        if (spot.viewingSlit) return;
        var door = spot.door.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled)
            .OrderByDescending(r=>r.bounds.size.sqrMagnitude).FirstOrDefault();
        Vector3 forward = Vector3.ProjectOnPlane(spot.entrance.position-spot.shelter.position,Vector3.up).normalized;
        if (!door || forward.sqrMagnitude < .1f) return;
        Vector3 span = Vector3.Cross(Vector3.up,forward);
        Bounds b = door.bounds;
        float halfWidth = Mathf.Abs(span.x)*b.extents.x + Mathf.Abs(span.z)*b.extents.z;
        float halfDepth = Mathf.Abs(forward.x)*b.extents.x + Mathf.Abs(forward.z)*b.extents.z;
        if (halfWidth < .10f || halfWidth > .85f || b.size.y < .8f || halfDepth > .16f) return;
        float slit = Mathf.Clamp(spot.shelter.position.y + 1.22f,b.min.y + .48f,b.max.y - .30f);
        void Plank(string name, float low, float high, float width, float side)
        {
            if (high-low < .012f) return;
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.name = name;
            panel.transform.SetPositionAndRotation(new Vector3(b.center.x,(low+high)*.5f,b.center.z) + span*side,
                Quaternion.LookRotation(forward,Vector3.up));
            panel.transform.localScale = new Vector3(width,high-low,Mathf.Max(.027f,halfDepth*2));
            panel.transform.SetParent(spot.door,true);
            panel.GetComponent<MeshRenderer>().sharedMaterial = door.sharedMaterial;
        }
        Plank("Cabinet vent upper panel",slit+.068f,b.max.y,halfWidth*2,0);
        Plank("Cabinet vent lower panel",b.min.y,slit-.068f,halfWidth*2,0);
        Plank("Cabinet vent left stile",slit-.068f,slit+.068f,.041f,-halfWidth+.021f);
        Plank("Cabinet vent right stile",slit-.068f,slit+.068f,.041f,halfWidth-.021f);
        Plank("Cabinet vent lower louver",slit-.043f,slit-.033f,halfWidth*2-.065f,0);
        Plank("Cabinet vent upper louver",slit+.036f,slit+.046f,halfWidth*2-.065f,0);
        spot.viewingSlit = Group(spot.shelter.parent,"Cabinet slit observer");
        spot.viewingSlit.position = new Vector3(b.center.x,slit,b.center.z)-forward*(halfDepth+.082f);
        spot.viewingSlit.rotation = Quaternion.AngleAxis(-64,Vector3.up) * Quaternion.LookRotation(forward,Vector3.up);
        door.enabled = false;
    }

    private static void Board443B(AfterHoursEncounter beat, EnvironmentShot shot, string label, bool stable)
    {
        beat.duration = stable ? 11f : 4.9f;
        var textRoot = Group(beat.transform,"Writing laid against board");
        textRoot.position = shot.Subject + new Vector3(0,.07f,.025f);
        textRoot.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(shot.Subject-shot.Eye,Vector3.up));
        var text = textRoot.gameObject.AddComponent<TextMesh>();
        text.text = label;
        text.fontSize = 74;
        text.characterSize = .014f;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(.59f,.63f,.52f);
        textRoot.gameObject.SetActive(false);
        beat.effect = textRoot;
    }

    private static Material Surface443B(string name, Color color, bool transparent)
    {
        string path = "Assets/_Project/Art/V44_3/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = color };
        if (transparent)
        {
            material.SetFloat("_Surface",1);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite",0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent + 8;
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static Material StudentSurface443B(bool hair)
    {
        const string folder = "Assets/ThirdParty/V33Campus/Female/";
        string key = hair ? "Hair" : "_Body";
        string path = "Assets/_Project/Art/V44_3/Apparition " + (hair ? "hair" : "student") + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder + key + "_albedo.png"));
        material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder + key + "_normal.png"));
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Smoothness",hair ? .12f : .20f);
        material.SetFloat("_BumpScale",.57f);
        material.SetColor("_BaseColor",hair ? new Color(.23f,.235f,.245f) : new Color(.56f,.73f,.75f));
        if (hair)
        {
            material.SetFloat("_AlphaClip",1);
            material.SetFloat("_Cutoff",.38f);
            material.SetFloat("_Cull",0);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static void Polish443B(string area, Scene scene, JourneySceneEntry entry, Transform root)
    {
        foreach (var text in All<TextMesh>(scene))
        {
            if (text.transform.IsChildOf(root)) continue;
            string original = text.text ?? "";
            string label = original.ToUpperInvariant();
            if (label.Contains("DI QUA CUA MO") || label.Contains("QUA CỬA MỞ") || label.Trim() == "RA CAMPUS" ||
                label.StartsWith("RA CAMPUS ->") || label == "KHUÔN VIÊN →")
            {
                var renderer = text.GetComponent<Renderer>();
                if (renderer) renderer.enabled = false;
            }
            else if (label.Contains("SƠ ĐỒ CAMPUS") || label.Contains("TRAINING OFFICE"))
            {
                text.text = label.Contains("SƠ ĐỒ CAMPUS") ? "SƠ ĐỒ KHUÔN VIÊN\nT3 · SÂN TRƯỜNG · PHÒNG ĐÀO TẠO" :
                    original.Replace("TRAINING OFFICE","PHÒNG ĐÀO TẠO").Replace("Training Office","Phòng Đào tạo");
                if (label.Contains("SƠ ĐỒ CAMPUS")) text.characterSize *= .66f;
            }
            else if (area == "Floor01" && text.transform.position.y > 10.8f &&
                (label.Contains("SERVER") || label.Contains("MÁY CHỦ")) && text.characterSize > .06f)
                text.characterSize = .046f;
        }
        var cover = root.Find("Route fill");
        if (!cover) cover = Group(root,"Route fill");
        var positions = area == "Campus" ? new[] {new Vector3(4.75f,3.15f,33.1f),new Vector3(10.7f,2.8f,39.8f)} :
            area == "Floor01" ? new[] {new Vector3(12.4f,2.6f,53.7f),new Vector3(19.4f,2.7f,56.1f)} : Array.Empty<Vector3>();
        for (int i=0;i<positions.Length;i++)
        {
            var mount=cover.Find(i.ToString()) ?? Group(cover,i.ToString());
            mount.position=positions[i];
            if (!mount.TryGetComponent<Light>(out var lamp)) lamp=mount.gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.intensity=area == "Campus" ? .62f : .42f;
            lamp.range=6.5f;
            lamp.color=new Color(.98f,.89f,.72f);
            lamp.shadows=LightShadows.None;
        }
    }
}
