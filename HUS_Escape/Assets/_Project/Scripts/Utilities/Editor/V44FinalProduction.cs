using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class V38Production
{
    private const string FinalArt44="Assets/_Project/Art/V44Final";

    public static void ApplyFinalPass44()
    {
        if(!AssetDatabase.IsValidFolder(FinalArt44)) AssetDatabase.CreateFolder("Assets/_Project/Art","V44Final");
        foreach(var file in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(file)]=AssetDatabase.LoadAssetAtPath<Material>(file.Replace('\\','/'));
        Finishes43["metalFinal"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Metal032.mat");
        if(!Finishes43["metalFinal"]) throw new IOException("Metal finish missing.");
        Save44("Floor01", FinalFloor44);
        Save44("Campus", FinalCampus44);
        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }

    private static void FinalFloor44(Scene scene)
    {
        var root = new GameObject("V44 Final · intérieur").transform;
        var model = All<MeshRenderer>(scene).Single(r=>r.name=="Mô hình Sơ đồ lối kỹ thuật");
        var mesh = model.GetComponent<MeshFilter>().sharedMesh;
        Debug.Log($"[V44 yellow] {FullPath44(model.transform)} | mesh={mesh.name} | mat={model.sharedMaterial.name} | frame position={model.bounds.center} | station={string.Join(',',model.GetComponentsInParent<MonoBehaviour>().Where(s=>s).Select(s=>s.GetType().Name))}");
        var b=model.bounds;
        model.enabled=false;
        var cart=AssetDatabase.LoadAssetAtPath<GameObject>(FinalArt44+"/MaintenanceCart.fbx");
        if(!cart) throw new IOException("Blender maintenance cart is absent.");
        var target=V22T3Environment.Mount(cart,root,"Xe đẩy và sơ đồ kỹ thuật",new Vector3(b.center.x,11.25f,b.center.z),
            new Vector3(.61f,.90f,.365f),Quaternion.identity);
        foreach(var render in target.GetComponentsInChildren<MeshRenderer>())
            render.sharedMaterials=render.sharedMaterials.Select(m=>m && m.name.Contains("rubber")?Finishes43["charcoal"]:
                m && m.name.Contains("galvanized")?Finishes43["aluminium"]:
                m && m.name.Contains("service tag")?Finishes43["warmLamp"]:Finishes43["metalFinal"]).ToArray();
        PanelSign43(root,"EquipmentMap","SƠ ĐỒ BẢO TRÌ",new Vector3(b.center.x,11.76f,b.center.z-.14f),
            Quaternion.identity,.51f,.16f,FinalArt44);

        var obsolete = All<Text>(scene).Where(t=>t.text!=null && t.text.Contains("WASD") &&
            t.GetComponentInParent<Canvas>() is Canvas c && c.renderMode==RenderMode.WorldSpace).ToArray();
        foreach(var label in obsolete) RetireWorldCanvas44(label);

        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AfterHours_OakVeneer.mat");
        var steel=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AfterHours_Steel.mat");
        var enamel=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/V18/Painted sage steel.mat");
        if(!wood || !steel || !enamel)throw new IOException("Classroom materials missing");
        int count=0;
        foreach(var desk in All<Transform>(scene).Where(t=>t.name is "Bàn giảng đường" or "Bàn thảo luận" or "Mặt bàn đọc tài liệu"))
        {
            var renders=desk.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            if(renders.Length==0)continue;
            float top=renders.Max(r=>r.bounds.max.y);
            foreach(var r in renders)
            {
                // Preserve the modeled desk and its UVs, use a separate finish for top and frame.
                Material finish=r.bounds.center.y>=top-.17f?wood:steel;
                if(r.bounds.size.y<.14f && r.bounds.size.x>.6f)finish=wood;
                r.sharedMaterials=r.sharedMaterials.Select(_=>finish).ToArray();
            }
            count++;
        }
        foreach(var chair in All<Transform>(scene).Where(t=>t.name=="Ghế sinh viên" && FullPath44(t).StartsWith("V44 Complete",StringComparison.Ordinal)))
        foreach(var r in chair.GetComponentsInChildren<MeshRenderer>())
            r.sharedMaterials=r.sharedMaterials.Select(_=>r.bounds.size.y<.18f || r.bounds.center.y>.61f?enamel:steel).ToArray();

        var finishes=new BlockMesh43(root,"Tầng 3 · raccords, boitiers et chemins de câbles","T3-service-finishes",FinalArt44);
        for(int bank=0;bank<4;bank++)
        {
            float z=92.02f+bank*2.12f;
            finishes.Bar("aluminium",new Vector3(-41.16f,12.88f,z),new Vector3(-40.78f,13.23f,z+.17f),.045f,.071f);
            finishes.Panel("metalFinal",new Vector3(-41.23f,12.76f,z),new Vector3(.18f,.26f,.20f),.016f);
            for(int port=0;port<3;port++)
                finishes.Panel("coldLamp",new Vector3(-41.131f,12.69f+port*.051f,z+.025f),new Vector3(.014f,.016f,.034f),.003f);
        }
        finishes.Finish();
        Debug.Log($"[V44 final art] Desk models refinished={count}; obsolete world instruction labels={obsolete.Length}.");
    }

    private static void FinalCampus44(Scene scene)
    {
        var old=All<Text>(scene).Where(t=>t.text!=null && t.text.Contains("PHÒNG ĐÀO TẠO",StringComparison.Ordinal)
            && t.text.Contains("ĐÔNG BẮC",StringComparison.Ordinal) &&
            t.GetComponentInParent<Canvas>() is Canvas canvas && canvas.renderMode==RenderMode.WorldSpace).ToArray();
        if(old.Length==0)throw new InvalidDataException("Legacy office Canvas not found.");
        foreach(var t in old)RetireWorldCanvas44(t);
        var root=new GameObject("V44 Final · biển mặt tiền").transform;
        PanelSign43(root,"OfficeFaçade","PHÒNG ĐÀO TẠO",new Vector3(16f,2.47f,52.5f),
            Quaternion.identity,1.48f,.29f,FinalArt44);
        Debug.Log($"[V44 signs] retired {old.Length} world-space office board copies; discovery and colliders preserved.");
    }

    private static void RetireWorldCanvas44(Text label)
    {
        var canvas=label.GetComponentInParent<Canvas>();
        Debug.Log("[V44 signs] "+FullPath44(canvas.transform)+" > "+label.text.Replace('\n',' '));
        canvas.enabled=false;
        foreach(var mesh in canvas.GetComponentsInChildren<MeshRenderer>(true))mesh.enabled=false;
    }

    private static string FullPath44(Transform t)=>t.parent?FullPath44(t.parent)+"/"+t.name:t.name;
}
