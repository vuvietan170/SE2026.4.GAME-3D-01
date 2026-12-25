using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    public static void FinishLabAndSign44()
    {
        foreach(var file in Directory.GetFiles(ReconstructionAssets43,"*.mat"))
            Finishes43[Path.GetFileNameWithoutExtension(file)]=AssetDatabase.LoadAssetAtPath<Material>(file.Replace('\\','/'));
        Finishes43["metalFinal"]=AssetDatabase.LoadAssetAtPath<Material>(Art44+"/Metal032.mat");
        var campus=Open("Campus");
        var post=All<Transform>(campus).Single(t=>t.name=="Sign_Post" &&
            Vector3.Distance(t.position,new Vector3(18f,1.38f,48f))<.08f);
        var backing=All<MeshRenderer>(campus).Where(r=>r.name=="Porcelain enamel • sign back" &&
            Vector3.Distance(r.bounds.center,new Vector3(16f,2.28f,48.03f))<.08f).ToArray();
        if(backing.Length!=2 || post.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)
            throw new InvalidDataException("Unexpected legacy office plaque or attached behaviour.");
        var allowed=post.GetComponents<Collider>().Select(c=>c.GetEntityId()+":").ToArray();
        var inherited=Snapshot(campus).Where(row=>!allowed.Any(id=>row.StartsWith(id,StringComparison.Ordinal))).ToHashSet();
        // The two backplates are siblings of the disabled canvases, not children.
        foreach(var face in backing)
        {
            face.enabled=false;
            Debug.Log($"[V44 sign structure] removed renderer {FullPath44(face.transform)} {face.bounds.center:F3}");
        }
        post.gameObject.SetActive(false);
        foreach(var collider in post.GetComponents<Collider>())collider.enabled=false;
        if(!inherited.IsSubsetOf(Snapshot(campus))) throw new IOException("Campus gameplay binding changed.");
        ValidateScripts(campus);
        EditorSceneManager.MarkSceneDirty(campus);
        if(!EditorSceneManager.SaveScene(campus))throw new IOException(campus.path);

        Save44("Floor01", scene =>
        {
            var legacy=All<MeshRenderer>(scene).Single(r=>r.name=="Instructions_OpaqueBacking");
            legacy.enabled=false;
            RefitLab44(scene);
        });
        AssetDatabase.SaveAssets();
        V21T3Refinement.BuildExistingScene();
    }

    private static void RefitLab44(Scene scene)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WorldV25/ComputerDesk/ComputerDesk.fbx");
        if(!source)throw new FileNotFoundException("Approved workstation source");
        var root=new GameObject("V44 Final · dãy máy phòng LAB").transform;
        var style=Group(root,"Máy trạm chuẩn T3");
        V25Environment.Place(source,"ComputerDesk",r=>r.name=="Desk"||r.name.StartsWith("Drawer",StringComparison.Ordinal),
            style,"Bàn liền hộc",new Vector3(0,.385f,0),new Vector3(1.35f,.77f,.69f),Quaternion.identity);
        StationPart44(source,style,"Monitor",new Vector3(0,.973f,-.16f),new Vector3(.55f,.402f,.268f));
        StationPart44(source,style,"Keyboard",new Vector3(-.062f,.785f,.182f),new Vector3(.419f,.026f,.162f));
        StationPart44(source,style,"Mouse",new Vector3(.277f,.80f,.172f),new Vector3(.081f,.048f,.116f));
        StationPart44(source,style,"Computer",new Vector3(.52f,.25f,-.126f),new Vector3(.232f,.49f,.435f));
        StationPart44(source,style,"Chair",new Vector3(0,.475f,.728f),new Vector3(.535f,.95f,.535f));
        var tray=new BlockMesh43(style,"Cáp nguồn, mạng và bàn di chuột","lab-station-trim",FinalArt44);
        tray.Panel("charcoal",new Vector3(.305f,.774f,.172f),new Vector3(.23f,.008f,.255f),.007f);
        tray.Panel("metalFinal",new Vector3(0,.646f,-.24f),new Vector3(1.20f,.065f,.122f),.008f);
        tray.Bar("charcoal",new Vector3(.28f,.661f,-.234f),new Vector3(.51f,.485f,-.277f),.012f,.014f);
        tray.Panel("paint",new Vector3(-.48f,.655f,-.183f),new Vector3(.149f,.046f,.037f),.006f);
        tray.Finish();
        string prefabPath=FinalArt44+"/Poste informatique T3.prefab";
        var prefab=PrefabUtility.SaveAsPrefabAsset(style.gameObject,prefabPath);
        UnityEngine.Object.DestroyImmediate(style.gameObject);
        var rows=All<Transform>(scene).Where(t=>t.name=="Máy trạm" && t.gameObject.activeInHierarchy).ToArray();
        int count=0;
        foreach(var row in rows)
        {
            var screen=row.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.name=="Vỏ màn hình");
            if(!screen)continue;
            var pos=screen.bounds.center;
            if(pos.z<51.7f || pos.x<8f || pos.x>22f)continue;
            var oldCell=All<Transform>(scene).FirstOrDefault(t=>t.name.StartsWith("Gộp màn hình",StringComparison.Ordinal) &&
                t.GetComponentsInChildren<MeshRenderer>().Any(r=>(r.name=="glazing"||r.name=="charcoal") && Mathf.Abs(r.bounds.center.x-pos.x)<.2f && Mathf.Abs(r.bounds.center.z-pos.z)<.23f));
            if(!oldCell)continue;
            foreach(var r in oldCell.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            foreach(var r in row.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
            placed.name=$"Máy T3-{++count:00}";
            placed.transform.position=new Vector3(pos.x,0,pos.z);
            PanelSign43(root,"WorkstationId-"+count,$"T3-{count:00}",new Vector3(pos.x-.42f,.687f,pos.z+.341f),
                Quaternion.Euler(0,180,0),.16f,.069f,FinalArt44);
        }
        Debug.Log($"[V44 LAB] {count} stations re-authored from shared prefab. Kept desks at cinematic and quest marks and all original navigation colliders.");
    }

    private static void StationPart44(GameObject source,Transform parent,string piece,Vector3 center,Vector3 size)
        =>V25Environment.Place(source,"ComputerDesk",r=>r.name==piece,parent,piece,center,size,Quaternion.identity);
}
