using System;
using System.Collections.Generic;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class V24Stairwell
{
    private const string ScenePath = "Assets/_Project/Scenes/Floor01_Prototype.unity";
    private static readonly Vector3 LowerStart = new(-5f,.09f,67f);
    private static readonly Vector3 LowerEnd = new(-15.8f,5.49f,67f);
    private static readonly Vector3 UpperStart = new(-37f,5.49f,76f);
    private static readonly Vector3 UpperEnd = new(-37f,10.89f,86.8f);
    private const float LowerSide = 65.69f;

    public static void RefineAndBuild()
    {
        V22T3Environment.LoadPrefabs();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var v24 = Find(scene,"V24 • T3");
        var stairs = v24.Find("Cầu thang và an ninh");
        var lower = stairs.Find("Tầng 1–2");
        var upper = stairs.Find("Tầng 2–3");
        var landing = v24.Find("Sảnh chân thang và khe kỹ thuật");
        var expansion = All<T3Expansion>(scene).Single();
        if (!stairs.Find("Hoàn thiện cầu thang"))
        {
            var bindings = All<MonoBehaviour>(scene).Where(m => m).ToDictionary(m => m,
                m => EditorJsonUtility.ToJson(m) + m.transform.localToWorldMatrix.ToString("F6"));
            RetireFlatCeilings(scene,expansion);
            var finish = Group(stairs,"Hoàn thiện cầu thang");
            EncloseServiceSide(lower,landing,finish,expansion.transform);
            PlaceShaftLights(lower,LowerStart,LowerEnd,.85f);
            PlaceShaftLights(upper,UpperStart,UpperEnd,.85f);
            DressLab(v24.Find("LAB • Phòng máy"));
            Physics.SyncTransforms();
            if (bindings.Any(p => p.Value != EditorJsonUtility.ToJson(p.Key) + p.Key.transform.localToWorldMatrix.ToString("F6")))
                throw new InvalidOperationException("A serialized gameplay binding changed in the stairwell pass.");
            if (All<Transform>(scene).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0))
                throw new InvalidOperationException("The floor contains a missing script.");
            CheckFlight(lower,LowerStart,LowerEnd,new[] { -.95f,0,.95f });
            CheckFlight(upper,UpperStart,UpperEnd,new[] { -1.45f,0,1.45f });
            CheckLowLanding(landing);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the stairwell refinement.");
        }
        V21T3Refinement.BuildExistingScene();
    }

    private static void RetireFlatCeilings(Scene scene, T3Expansion expansion)
    {
        var former = Find(scene,"V23 World Art").Find("Tầng 2 và 3");
        var flat = former.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled &&
            (r.name.StartsWith("An ninh Trần 0 ",StringComparison.Ordinal) ||
             r.name.StartsWith("An ninh Trần 3 ",StringComparison.Ordinal))).ToArray();
        if (flat.Length < 4) throw new InvalidOperationException("Expected the tile and framework of each legacy flat ceiling.");
        foreach (var tile in flat)
        {
            var b = tile.bounds;
            if (!IntersectsWalkSpace(b, LowerStart, LowerEnd) && !IntersectsWalkSpace(b, UpperStart, UpperEnd) &&
                !(Mathf.Abs(b.center.y - 9.14f) < .06f && b.center.z is > 85f and < 88f))
                throw new InvalidOperationException("Unexpected ceiling bounds: " + tile.name);
            if (tile.GetComponent<Collider>()) throw new InvalidOperationException(tile.name + " owns a collider.");
            tile.enabled = false;
            Debug.Log($"[Stair] Retired {tile.name} at {b.center:F2}.");
        }
        var fixtures = expansion.transform.Find("V7 T3 environment");
        foreach (var part in fixtures.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled &&
                     r.name.StartsWith("Practical ",StringComparison.Ordinal) &&
                     (IntersectsWalkSpace(r.bounds,LowerStart,LowerEnd) || IntersectsWalkSpace(r.bounds,UpperStart,UpperEnd))))
            part.enabled = false;
    }

    private static void EncloseServiceSide(Transform flight, Transform landing, Transform finish, Transform expansion)
    {
        // Keep the service room and its colliders. Move the stair lining in front of the room's projecting wall.
        var material = flight.Find("Trần dốc kín").GetComponent<MeshRenderer>().sharedMaterial;
        var side = flight.Find("Vách dọc cầu thang 2");
        V24T3Redesign.Slab(flight,side.name,new Vector3(-5,-.10f,64.62f),new Vector3(-15.80f,5.30f,64.62f),
            new Vector3(-15.80f,8.43f,64.62f),new Vector3(-5,3.03f,64.62f),Vector3.back*.18f,material,true,side);
        V24T3Redesign.Slab(flight,"Vách dọc cầu thang • phía phòng kỹ thuật",new Vector3(-5,-.10f,LowerSide),new Vector3(-15.80f,5.30f,LowerSide),
            new Vector3(-15.80f,8.43f,LowerSide),new Vector3(-5,3.03f,LowerSide),Vector3.back*.18f,material,true,side);
        var foot = landing.Find("Vách sảnh thấp 1");
        V24T3Redesign.Slab(landing,foot.name,new Vector3(-5,-.17f,64.62f),new Vector3(-3.05f,-.17f,64.62f),
            new Vector3(-3.05f,3.05f,64.62f),new Vector3(-5,3.05f,64.62f),Vector3.back*.18f,material,true,foot);
        V24T3Redesign.Slab(landing,"Vách sảnh thấp • phía phòng kỹ thuật",new Vector3(-5,-.17f,LowerSide),new Vector3(-3.05f,-.17f,LowerSide),
            new Vector3(-3.05f,3.05f,LowerSide),new Vector3(-5,3.05f,LowerSide),Vector3.back*.18f,material,true,foot);
        AddReturn("Mép sảnh thấp", -3.05f, -.08f,3.03f);
        AddReturn("Mép chiếu nghỉ tầng 2", -15.8f,5.38f,8.43f);
        var posts = expansion.Cast<Transform>().Where(t => t.name == "Trụ lan can thang");
        var rail = expansion.Find("V3 • Chi tiết khu an ninh").Cast<Transform>()
            .Where(t => t.name == "Ống tay vịn sơn tĩnh điện");
        foreach (var part in posts.Concat(rail))
        {
            var p = part.position;
            if (p.x is > -15.9f and < -4.9f && Mathf.Abs(p.z-64.84f)<.02f)
            {
                p.z = LowerSide+.19f;
                part.position = p;
            }
        }
        void AddReturn(string name,float x,float baseY,float top)
        {
            V24T3Redesign.Slab(finish,name,new Vector3(x,baseY,64.60f),new Vector3(x,baseY,LowerSide),
                new Vector3(x,top,LowerSide),new Vector3(x,top,64.60f),Vector3.left*.16f,material,true);
        }
    }

    private static void PlaceShaftLights(Transform parent, Vector3 start, Vector3 end, float lateral)
    {
        var axis = (end-start);
        axis.y = 0f;
        axis.Normalize();
        var across = Vector3.Cross(axis,Vector3.up);
        var turn = Mathf.Abs(axis.x) > .5f ? Quaternion.identity : Quaternion.Euler(0f,90f,0f);
        var normal = Vector3.Cross(across,(end-start).normalized);
        var pitch = Quaternion.FromToRotation(Vector3.up,normal);
        foreach (float t in new[] {.29f,.68f})
        {
            var center = Vector3.Lerp(start,end,t)+Vector3.up*2.94f+across*lateral-normal*.068f;
            V22T3Environment.Mount("CeilingLightDim",parent,"Đèn áp trần buồng thang",center,
                new Vector3(.61f,.13f,.37f),pitch*turn);
        }
    }

    private static void DressLab(Transform lab)
    {
        var details = Group(lab,"Phụ kiện phòng máy");
        V22T3Environment.Mount("CorkBoard",details,"Bảng lịch thực hành",new Vector3(12.17f,1.99f,46.21f),
            new Vector3(1.48f,.91f,.06f),Quaternion.Euler(0,180,0));
        V22T3Environment.Mount("Binder",details,"Sổ bàn giao phòng máy",new Vector3(19.68f,.818f,47.49f),
            new Vector3(.247f,.036f,.223f),Quaternion.Euler(0,12f,0));
        V22T3Environment.Mount("Telephone",details,"Điện thoại kỹ thuật",new Vector3(13.20f,.810f,49.49f),
            new Vector3(.195f,.104f,.206f),Quaternion.Euler(0,17f,0));
    }

    private static void CheckFlight(Transform flight, Vector3 start, Vector3 end, float[] lanes)
    {
        var along = end-start;
        along.y = 0f;
        var transverse = Vector3.Cross(along.normalized,Vector3.up);
        for (int sample=1; sample<19; sample++)
        {
            var origin = Vector3.Lerp(start,end,sample/19f);
            foreach (float lane in lanes)
            {
                var point = origin + transverse*lane;
                if (!Physics.Raycast(point+Vector3.up*.6f,Vector3.down,1.02f,~0,QueryTriggerInteraction.Ignore) ||
                    Physics.CheckCapsule(point+Vector3.up*.48f,point+Vector3.up*1.78f,.3f,~0,QueryTriggerInteraction.Ignore) ||
                    !Physics.RaycastAll(point+Vector3.up*2.19f,Vector3.up,1.02f,~0,QueryTriggerInteraction.Ignore)
                        .Any(h => h.collider.transform.parent == flight))
                    throw new InvalidOperationException($"{flight.name}: floor, headroom or ceiling coverage failed at {point}.");
            }
            foreach (int direction in new[] {-1,1})
                if (!Physics.RaycastAll(origin+Vector3.up*1.62f,transverse*direction,3f,~0,QueryTriggerInteraction.Ignore)
                    .Any(h => h.collider.transform.parent == flight && h.collider.name.StartsWith("Vách dọc",StringComparison.Ordinal)))
                    throw new InvalidOperationException($"{flight.name}: open wall at {origin}.");
        }
        Debug.Log($"[Stair] {flight.name}: 54 foot/headroom/roof samples and 36 side checks passed.");
    }

    private static void CheckLowLanding(Transform landing)
    {
        var pos = new Vector3(-4.07f,1.6f,67);
        foreach (var direction in new[] {Vector3.up,Vector3.forward,Vector3.back})
            if (!Physics.RaycastAll(pos,direction,3f,~0,QueryTriggerInteraction.Ignore)
                .Any(h => h.collider.transform.parent == landing))
                throw new InvalidOperationException("Low landing lining is open.");
    }

    public static void Audit()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var renderer in All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy))
        {
            if (renderer.name.StartsWith("Bậc ", StringComparison.Ordinal) ||
                renderer.name.StartsWith("Mép bậc", StringComparison.Ordinal)) continue;
            var b = renderer.bounds;
            if (IntersectsWalkSpace(b,LowerStart,LowerEnd) || IntersectsWalkSpace(b,UpperStart,UpperEnd))
                Debug.Log($"[Stair audit] {renderer.transform.root.name}/{renderer.transform.parent?.name}/{renderer.name} pos {b.center:F3} size {b.size:F3} {renderer.shadowCastingMode}");
        }
    }

    private static bool IntersectsWalkSpace(Bounds box, Vector3 start, Vector3 end)
    {
        var axis = new Vector3(end.x-start.x,0,end.z-start.z).normalized;
        var across = Vector3.Cross(axis,Vector3.up);
        if (Mathf.Abs(Vector3.Dot(box.center-start,across)) - Mathf.Abs(Vector3.Dot(box.extents,across)) > 1.95f) return false;
        float along = Vector3.Dot(box.center-start,axis);
        float width = Mathf.Abs(Vector3.Dot(box.extents,axis));
        if (along+width < 0 || along-width > 10.8f) return false;
        float firstHeight = start.y + Mathf.Clamp(along-width,0,10.8f)*.5f;
        float lastHeight = start.y + Mathf.Clamp(along+width,0,10.8f)*.5f;
        return box.max.y > firstHeight+.08f && box.min.y < lastHeight+2.65f;
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static Transform Find(Scene scene,string name) => All<Transform>(scene).Single(t => t.name == name);

    private static Transform Group(Transform parent, string name)
    {
        var result = new GameObject(name).transform;
        result.SetParent(parent,false);
        return result;
    }
}
