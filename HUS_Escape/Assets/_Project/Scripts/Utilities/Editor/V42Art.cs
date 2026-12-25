using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void AuthorV42()
    {
        const string marker = "V42 architectural bays and practical lighting";
        V22T3Environment.LoadPrefabs();
        foreach (string area in Areas)
        {
            var scene = Open(area);
            if (scene.GetRootGameObjects().Any(g => g.name == marker))
                throw new InvalidOperationException("V42 already authored " + scene.name);
            var snapshot = Snapshot(scene);
            var root = new GameObject(marker).transform;
            if (area == "Floor01") DressT342(scene, root);
            else if (area == "Campus") DressCampus42(scene, root);
            else DressOffice42(scene, root);
            Check38_1(scene,snapshot);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V42 art] Authored {scene.name}, {root.GetComponentsInChildren<Renderer>().Length} renderers; protected {snapshot.Length} bindings.");
        }
        AssetDatabase.SaveAssets();
    }

    private static void DressT342(Scene scene, Transform root)
    {
        var neutral = Finish40Material("V42 warm ceiling plaster", new Color(.68f,.62f,.49f), .23f, 0f);
        var enamel = Finish40Material("V42 desaturated service enamel", new Color(.25f,.34f,.37f), .34f, .06f);
        var plaster = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        foreach (var material in new[]{neutral,enamel})
        {
            material.SetTexture("_BaseMap",plaster.GetTexture("_BaseMap"));
            material.SetTexture("_BumpMap",plaster.GetTexture("_BumpMap"));
            material.SetFloat("_BumpScale",.30f);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }
        var upper = All<BoxCollider>(scene).Where(c => c.enabled && !c.isTrigger &&
            c.gameObject.activeInHierarchy && c.bounds.min.y > 5.31f && c.bounds.min.y < 12.05f &&
            c.bounds.size.y is > 2.7f and < 5.55f &&
            (c.bounds.size.x < .39f && c.bounds.size.z is > 4.2f and < 24f ||
             c.bounds.size.z < .39f && c.bounds.size.x is > 4.2f and < 24f) &&
            c.name.Contains("Wall", StringComparison.OrdinalIgnoreCase) &&
            !c.name.Contains("Stair", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c=>c.bounds.center.z).ThenBy(c=>c.bounds.center.x).Take(18).ToArray();
        foreach (var piece in upper)
        {
            var b = piece.bounds;
            bool alongZ = b.size.x < b.size.z;
            var normal = alongZ ? Vector3.right : Vector3.forward;
            var tangent = alongZ ? Vector3.forward : Vector3.right;
            var facing = alongZ ? Side : Quaternion.identity;
            float length = alongZ ? b.size.z : b.size.x;
            float depth = alongZ ? b.extents.x : b.extents.z;
            float top = b.min.y + Mathf.Min(b.size.y - .22f,3.05f);
            foreach (int sign in new[]{-1,1})
            {
                var mid = new Vector3(b.center.x,top,b.center.z) + normal * sign * (depth+.069f);
                Coat40(Mount("WallHalfPanel",root,"Upper T3 beam soffit",mid,new Vector3(length-.17f,.31f,.14f),facing),
                    b.min.y > 9f ? enamel : neutral);
                for(int i=0;i<2;i++)
                {
                    var p = mid + tangent * ((i*2-1)*length*.25f) + Vector3.down*1.36f;
                    Coat40(Mount("Pilaster",root,"Wall column head and return",p,
                        new Vector3(.21f,2.62f,.15f),facing),b.min.y > 9f ? enamel : neutral);
                }
            }
        }
        foreach (float z in new[]{26f,38.5f,50.0f,61.5f})
        {
            Coat40(Mount("WallHalfPanel",root,"Ground floor ceiling crossbeam",
                new Vector3(0f,4.56f,z),new Vector3(12.64f,.30f,.38f),Quaternion.identity),neutral);
        }
        foreach (string room in new[]{"A101","A102","LAB"})
        {
            var floor = All<BoxCollider>(scene).Where(c => c.name == room+"_Floor" && c.enabled)
                .OrderByDescending(c=>c.bounds.size.x).FirstOrDefault();
            if (!floor) continue;
            var b = floor.bounds;
            for(int i=-1;i<=1;i++)
            {
                var p = new Vector3(b.center.x+i*b.size.x*.28f,b.max.y+4.34f,b.center.z);
                Mount("CeilingLightSeal",root,"Classroom linear luminaire",p,new Vector3(.17f,.10f,2.21f),Quaternion.identity);
            }
        }
        Light[] t3 = All<Light>(scene).Where(l => l.enabled && l.gameObject.activeInHierarchy &&
            l.type != LightType.Directional && l.shadows != LightShadows.None).ToArray();
        foreach (var light in t3.OrderByDescending(l=>l.range).Skip(6))
            light.shadows = LightShadows.None;
        const float corridorLuminance=.58f;
        foreach (var light in All<Light>(scene))
        {
            if (!light.enabled || !light.gameObject.activeInHierarchy || light.type == LightType.Directional) continue;
            Vector3 p=light.transform.position;
            if (p.y < 2.35f || p.z < 12 || p.z > 94) continue;
            bool hallway = Mathf.Abs(p.x)<6.9f || p.y>=6.0f;
            float factor = hallway ? corridorLuminance : .51f;
            light.intensity *= factor;
            light.color = Color.Lerp(light.color, hallway ? new Color(.99f,.87f,.71f) : new Color(.86f,.92f,1f),.16f);
        }
        var hall = All<MidnightEvent>(scene).Single(e=>e.eventIndex==0);
        if (hall.apparition)
        {
            hall.apparition.SetActive(false);
            hall.apparition = null;
        }
        var sound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/V40Audio/Door_Close_Real.wav");
        if (sound) hall.sound=sound;
        var hallConfig = new SerializedObject(hall);
        hallConfig.FindProperty("cameraSightline").boolValue = false;
        hallConfig.FindProperty("minimumDuration").floatValue = 1.30f;
        hallConfig.FindProperty("revealDelay").floatValue = .15f;
        hallConfig.ApplyModifiedPropertiesWithoutUndo();
        hall.cueDelay = .46f;
        hall.audioVolume = .25f;
        var glass = All<MidnightEvent>(scene).SingleOrDefault(e=>e.eventIndex==8);
        if (glass)
        {
            var config = new SerializedObject(glass);
            config.FindProperty("apparitionHold").floatValue = .23f;
            config.FindProperty("fadeIn").floatValue = .065f;
            config.FindProperty("fadeOut").floatValue = .15f;
            config.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach(var arrow in All<MeshRenderer>(scene).Where(r=>r.enabled && r.name.StartsWith("ExitRoute_Arrow",StringComparison.Ordinal)
            && r.bounds.center.z is > 24 and < 59 && r.bounds.center.y < .23f))
            arrow.enabled=false;
    }

    private static void DressCampus42(Scene scene, Transform root)
    {
        var stone = Finish40Material("V42 exterior balcony concrete",new Color(.59f,.55f,.47f),.18f,0f);
        foreach (var block in All<MeshRenderer>(scene).Where(r=>r.enabled && r.name is "T3_Building" or "Office_Exterior").ToArray())
        {
            var b=block.bounds;
            bool t3=block.name=="T3_Building";
            int courses=t3?3:2;
            float front=t3?b.max.z:b.min.z;
            float side=t3?1f:-1f;
            for(int i=1;i<=courses;i++)
            {
                float y=b.min.y + (b.size.y/courses)*i - .27f;
                Coat40(Mount("WallHalfPanel",root,"Facade balcony slab",
                    new Vector3(b.center.x,y,front+side*.57f),
                    new Vector3(b.size.x-.48f,.19f,1.11f),Quaternion.identity),stone);
                if (i==courses) continue;
                for(int bay=0;bay<5;bay++)
                {
                    float x=b.min.x+(bay+.5f)*b.size.x/5f;
                    Coat40(Mount("Pilaster",root,"Balcony return and support",
                        new Vector3(x,y-.53f,front+side*.37f),
                        new Vector3(.21f,.94f,.75f),Quaternion.identity),stone);
                }
            }
        }
    }

    private static void DressOffice42(Scene scene, Transform root)
    {
        var counter=All<MeshRenderer>(scene).Single(r=>r.name=="Reception_Counter").bounds;
        for(int i=-1;i<=1;i++)
        {
            float x=counter.center.x + i*counter.size.x*.32f;
            Mount("Pilaster",root,"Reception service bay upright",
                new Vector3(x,2.62f,counter.max.z+.060f),new Vector3(.12f,2.89f,.16f),Quaternion.identity);
        }
        Mount("WallHalfPanel",root,"Reception bay lintel",
            new Vector3(counter.center.x,3.08f,counter.max.z+.060f),new Vector3(counter.size.x,.32f,.17f),Quaternion.identity);
    }
}
