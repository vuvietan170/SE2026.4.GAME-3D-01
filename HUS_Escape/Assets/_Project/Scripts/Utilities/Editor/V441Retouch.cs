using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void Retouch441()
    {
        string folder = Environment.GetEnvironmentVariable("HUS_V441_EVIDENCE");
        var campus=Open("Campus");
        CorrectModuleBasis441(campus);
        var blockers=All<Transform>(campus).Where(t=>t.name is "Planter" or "Tree_Trunk" or "Stone coping" or
            "Tree soil inset" or "V19 planter_box_01" or "Dẻ tán rộng 9").Where(t=>
            t.name=="Dẻ tán rộng 9" || IsAtDiningTree441(t.position) ||
            t.TryGetComponent<Renderer>(out var renderer) && IsAtDiningTree441(renderer.bounds.center)).ToArray();
        Debug.Log("[V44.1 geometry] Relocating: "+string.Join(", ",blockers.Select(FullPath44)));
        if (blockers.Length != 6) throw new InvalidDataException("Expected a coherent six-part planter relocation, found "+blockers.Length);
        var edits=blockers.SelectMany(t=>t.GetComponentsInChildren<Collider>(true)).Select(c=>c.GetEntityId()+":").ToArray();
        var snap=Snapshot(campus).Where(s=>!edits.Any(id=>s.StartsWith(id,StringComparison.Ordinal))).ToHashSet();
        foreach(var piece in blockers) piece.position+=Vector3.forward*5.8f;
        var hatch=All<Transform>(campus).Single(t=>t.name=="Quầy cửa cuốn · trả khay");
        var mesh=hatch.GetComponentInChildren<MeshRenderer>();
        if(!mesh) throw new IOException("No imported shutter mesh");
        var bounds=mesh.bounds;
        Debug.Log($"[V44.1 geometry] Service shutter world bounds before fit: {bounds.center:F3}, {bounds.size:F3}");
        if(bounds.size.y<1.8f || bounds.size.y>2.5f || bounds.size.x<2.6f || bounds.size.x>3.1f)
            throw new IOException("The shutter axes or scale failed the room fit.");
        hatch.position+=Vector3.back*.55f;
        var cant=All<Transform>(campus).Single(t=>t.name=="Căng tin · quầy đóng và khu ăn");
        var ticket=All<Transform>(campus).Single(t=>t.name.StartsWith("Wayfinding · QUẦY CƠM SINH VIÊN",StringComparison.Ordinal));
        ticket.position+=Vector3.back*.53f;
        Collision43(cant,"Thân quầy trả khay",new Vector3(22.03f,.69f,42.88f),new Vector3(2.73f,1.06f,.68f));
        var oldPost=All<MeshRenderer>(campus).Single(r=>r.name=="charcoal" &&
            FullPath44(r.transform).Contains("/Bicycle and scooter shelter/Steel portal frames"));
        oldPost.enabled=false;
        var parking=All<Transform>(campus).Single(t=>t.name=="Nhà xe sinh viên · khung thép và mái tôn");
        foreach(float x in new[]{1.90f,4.92f,7.94f,10.96f,13.98f})
        {
            Collision43(parking,"Cột mái trước",new Vector3(x,1.57f,34.74f),new Vector3(.13f,3.14f,.13f));
            Collision43(parking,"Cột mái sau",new Vector3(x,1.57f,40.48f),new Vector3(.13f,3.14f,.13f));
        }
        if(!snap.IsSubsetOf(Snapshot(campus)))throw new InvalidDataException("Unexpected Campus binding change while clearing the canteen.");
        SaveRetouch441(campus);
        Record441("Kiểm tra EXE phát hiện bồn cây xuyên khu ăn. Đã dời cây, bồn, đất và collider cùng nhau ra sân. Quầy và cột mới có collider bám hình học.");

        var floor=Open("Floor01");
        CorrectModuleBasis441(floor);
        var before=Snapshot(floor);
        var terrazzo=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/school-terrazzo.mat");
        if(!terrazzo) throw new FileNotFoundException("V44 school-terrazzo");
        foreach(var part in All<MeshRenderer>(floor).Where(r=>FullPath44(r.transform).StartsWith("V44.1 · Floor01/",StringComparison.Ordinal)))
        {
            var path=FullPath44(part.transform);
            if (part.name=="stone441" && (path.Contains("/Trần kỹ thuật, chân chống ẩm") || path.Contains("/Sàn phòng, trần phẳng")))
                part.sharedMaterial=terrazzo;
        }
        foreach(var part in All<MeshRenderer>(floor).Where(r=>r.name=="SM_RSG_Whiteboard" &&
            FullPath44(r.transform).Contains("/LAB • Phòng máy/Bảng phòng máy/")))
            part.enabled=false;
        if(!before.SequenceEqual(Snapshot(floor)))throw new InvalidDataException("Unexpected Floor01 binding change while cleaning material overlaps.");
        SaveRetouch441(floor);
        Record441("LAB · bỏ bảng trắng cũ đang che bảng giảng. Dùng terrazzo trường học V44 ở sàn A101/LAB.");

        var office=Open("TrainingOffice");
        var intact=Snapshot(office);
        CorrectModuleBasis441(office);
        if(!intact.SequenceEqual(Snapshot(office)))throw new InvalidDataException("Office gameplay binding changed.");
        SaveRetouch441(office);
        V21T3Refinement.BuildExistingScene();
    }

    private static void CorrectModuleBasis441(Scene scene)
    {
        foreach(var t in All<Transform>(scene))
        {
            var original=PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject);
            if(!original || original.transform.parent) continue;
            var path=AssetDatabase.GetAssetPath(original);
            if(!path.StartsWith(Art441+"/Modules/",StringComparison.Ordinal) || !path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase))continue;
            var authoredRotation=original.transform.localRotation;
            var authoredScale=original.transform.localScale;
            t.localRotation*=authoredRotation;
            t.localScale=Vector3.Scale(t.localScale,authoredScale);
            if(t.name=="Quầy cửa cuốn · trả khay")
                Debug.Log($"[V44.1 basis] {path} source rotation {authoredRotation.eulerAngles:F1}, scale {authoredScale:F2}");
        }
    }
    private static bool IsAtDiningTree441(Vector3 p) => Mathf.Abs(p.x-24f)<.14f && Mathf.Abs(p.z-42f)<.14f;

    private static void SaveRetouch441(Scene scene)
    {
        ValidateScripts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
    }
}
