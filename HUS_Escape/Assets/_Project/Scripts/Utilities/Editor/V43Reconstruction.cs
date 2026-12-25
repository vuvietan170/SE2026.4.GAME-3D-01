using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class V38Production
{
    private const string Reconstruction43 = "V43 reconstructed university";
    private const string ReconstructionAssets43 = "Assets/_Project/Art/V43Reconstruction";
    private static readonly Dictionary<string,Material> Finishes43 = new();
    private static readonly Quaternion NoTurn43 = Quaternion.identity;

    public static void Reconstruct43()
    {
        PrepareReconstruction43();
        foreach(string area in new[]{"Campus","TrainingOffice","Floor01"})
        {
            var scene=Open(area);
            if(scene.GetRootGameObjects().Any(root=>root.name==Reconstruction43))continue;
            var before=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
            var root=new GameObject(Reconstruction43).transform;
            if(area=="Campus") BuildCampus43(scene,root);
            else if(area=="Floor01") BuildTeachingBlock43(scene,root);
            else BuildRegistry43(scene,root);
            var after=Snapshot(scene).ToHashSet(StringComparer.Ordinal);
            if(!before.IsSubsetOf(after)) throw new IOException("Existing collision, interaction, gate or patrol data changed in "+scene.name);
            ValidateScripts(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        }
        AssetDatabase.SaveAssets();
    }

    private static void PrepareReconstruction43()
    {
        V22T3Environment.LoadPrefabs();
        if(!AssetDatabase.IsValidFolder(ReconstructionAssets43))
            AssetDatabase.CreateFolder("Assets/_Project/Art","V43Reconstruction");
        AddFinish43("plaster",new Color(.72f,.695f,.60f),.29f,0,"Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        AddFinish43("terrazzo",new Color(.66f,.63f,.57f),.37f,0,"Assets/_Project/Materials/V7/Worn terrazzo tiled 1x1.mat");
        AddFinish43("charcoal",new Color(.119f,.142f,.151f),.39f,.39f);
        AddFinish43("aluminium",new Color(.40f,.45f,.44f),.45f,.68f);
        AddFinish43("concrete",new Color(.43f,.423f,.376f),.26f,0,"Assets/_Project/Materials/V18/Ivory wall plaster 1x1.mat");
        AddFinish43("brick",new Color(.49f,.295f,.24f),.25f,0);
        AddFinish43("darkgreen",new Color(.18f,.31f,.262f),.31f,0);
        AddFinish43("navy",new Color(.176f,.246f,.31f),.30f,0);
        AddFinish43("glazing",new Color(.055f,.100f,.124f),.63f,.19f);
        AddFinish43("cane",new Color(.50f,.377f,.238f),.37f,0);
        AddFinish43("paint",new Color(.73f,.72f,.63f),.29f,0);
        AddFinish43("warmLamp",new Color(.63f,.57f,.42f),.30f,0,null,new Color(1.15f,.89f,.52f));
        AddFinish43("coldLamp",new Color(.57f,.62f,.66f),.31f,0,null,new Color(.59f,.82f,1.12f));
        AddFinish43("windowglow",new Color(.29f,.24f,.16f),.42f,0,null,new Color(.21f,.147f,.076f));
        AddFinish43("leaf",new Color(.221f,.31f,.16f),.33f,0);
    }

    private static void AddFinish43(string key,Color color,float roughness,float metal,string source=null,Color emission=default)
    {
        var asset=ReconstructionAssets43+"/"+key+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(asset);
        if(!mat)
        {
            var template=source!=null?AssetDatabase.LoadAssetAtPath<Material>(source):null;
            mat=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat,asset);
        }
        mat.color=color;
        mat.SetFloat("_Smoothness",roughness);
        mat.SetFloat("_Metallic",metal);
        if(emission!=default)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",emission);
        }
        mat.enableInstancing=true;
        EditorUtility.SetDirty(mat);
        Finishes43[key]=mat;
    }

    // Local sectors keep the culling bounds small and share each finish across all of its pieces.
    private sealed class BlockMesh43
    {
        private sealed class Surface
        {
            internal readonly List<Vector3> Vertices=new();
            internal readonly List<Vector2> UV=new();
            internal readonly List<Vector3> Normals=new();
            internal readonly List<int> Index=new();

            internal void Face(Vector3 normal,params Vector3[] polygon)
            {
                var tangent=Vector3.Cross(Mathf.Abs(normal.y)>.8f?Vector3.forward:Vector3.up,normal).normalized;
                var up=Vector3.Cross(normal,tangent);
                int start=Vertices.Count;
                foreach(var vertex in polygon)
                {
                    Vertices.Add(vertex);
                    UV.Add(new Vector2(Vector3.Dot(vertex,tangent),Vector3.Dot(vertex,up)));
                    Normals.Add(normal);
                }
                bool forward=Vector3.Dot(Vector3.Cross(polygon[1]-polygon[0],polygon[2]-polygon[0]),normal)>0;
                for(int i=1;i<polygon.Length-1;i++)
                {
                    Index.Add(start);
                    Index.Add(start+(forward?i:i+1));
                    Index.Add(start+(forward?i+1:i));
                }
            }

            internal Mesh Make(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=Vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0,UV);
                mesh.SetTriangles(Index,0);
                mesh.RecalculateTangents();
                return mesh;
            }
        }

        private readonly Dictionary<string,Surface> surfaces=new();
        private readonly Transform root;
        private readonly string assetKey;
        private readonly string assetFolder;
        internal BlockMesh43(Transform parent,string name,string assetKey,string assetFolder=ReconstructionAssets43)
        {
            root=Group(parent,name);
            this.assetKey=assetKey;
            this.assetFolder=assetFolder;
        }

        internal void Panel(string finish,Vector3 center,Vector3 size,float edge=.012f)
            =>Panel(finish,center,size,NoTurn43,edge);

        internal void Panel(string finish,Vector3 center,Vector3 size,Quaternion turn,float edge=.012f)
        {
            if(size.x<=0 || size.y<=0 || size.z<=0)throw new ArgumentOutOfRangeException(nameof(size));
            if(!surfaces.TryGetValue(finish,out var buffer))
            {
                buffer=new Surface();
                surfaces.Add(finish,buffer);
            }
            Vector3 outer=size*.5f;
            float chamfer=Mathf.Min(edge,Mathf.Min(outer.x,Mathf.Min(outer.y,outer.z))*.45f);
            Vector3 inner=outer-Vector3.one*chamfer;
            Vector3 Convert(Vector3 local)=>root.InverseTransformPoint(center+turn*local);
            for(int axis=0;axis<3;axis++)
            foreach(int sign in new[]{-1,1})
            {
                int b=(axis+1)%3, c=(axis+2)%3;
                Vector3 n=Vector3.zero; n[axis]=sign;
                var a0=new Vector3(); a0[axis]=outer[axis]*sign; a0[b]=-inner[b]; a0[c]=-inner[c];
                var a1=a0; a1[b]=inner[b];
                var a2=a1; a2[c]=inner[c];
                var a3=a0; a3[c]=inner[c];
                buffer.Face(root.InverseTransformDirection(turn*n),Convert(a0),Convert(a1),Convert(a2),Convert(a3));
            }
            for(int along=0;along<3;along++)
            foreach(int s in new[]{-1,1})
            foreach(int t in new[]{-1,1})
            {
                int a=(along+1)%3,b=(along+2)%3;
                Vector3 point=Vector3.zero;
                point[along]=-inner[along]; point[a]=outer[a]*s;point[b]=inner[b]*t;
                Vector3 next=point; next[along]=inner[along];
                Vector3 change=next; change[a]=inner[a]*s;change[b]=outer[b]*t;
                Vector3 last=change;last[along]=-inner[along];
                Vector3 n=Vector3.zero;n[a]=s;n[b]=t;
                buffer.Face(root.InverseTransformDirection(turn*n.normalized),Convert(point),Convert(next),Convert(change),Convert(last));
            }
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
            {
                Vector3 n=new(x,y,z);
                buffer.Face(root.InverseTransformDirection(turn*n.normalized),
                    Convert(new Vector3(x*outer.x,y*inner.y,z*inner.z)),
                    Convert(new Vector3(x*inner.x,y*outer.y,z*inner.z)),
                    Convert(new Vector3(x*inner.x,y*inner.y,z*outer.z)));
            }
        }

        internal void Bar(string finish,Vector3 from,Vector3 to,float width,float depth)
        {
            var delta=to-from;
            Panel(finish,(from+to)*.5f,new Vector3(width,delta.magnitude,depth),
                Quaternion.FromToRotation(Vector3.up,delta.normalized),.009f);
        }

        internal void Finish()
        {
            foreach(var slot in surfaces)
            {
                string key=assetKey+"_"+slot.Key;
                string path=assetFolder+"/"+key+".asset";
                var mesh=slot.Value.Make(key);
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing)
                {
                    EditorUtility.CopySerialized(mesh,existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh=existing;
                }
                else AssetDatabase.CreateAsset(mesh,path);
                var child=Group(root,slot.Key);
                child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=child.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Finishes43[slot.Key];
                renderer.lightProbeUsage=LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,StaticEditorFlags.BatchingStatic);
            }
        }
    }

    private static void Collision43(Transform root,string name,Vector3 center,Vector3 size)
    {
        var item=Group(root,"Reconstructed collision · "+name);
        item.position=center;
        item.gameObject.AddComponent<BoxCollider>().size=size;
    }

    private static Transform Marker43(Transform root,string name,Vector3 position)
    {
        var anchor=Group(root,name);
        anchor.position=position;
        return anchor;
    }

    private static void PanelSign43(Transform root,string key,string words,Vector3 location,Quaternion turn,float width,float height,string assetFolder=ReconstructionAssets43)
    {
        var sign=Group(root,"Wayfinding · "+words.Replace("\n"," "));
        sign.SetPositionAndRotation(location,turn);
        var plate=new BlockMesh43(sign,"Enamel face",key,assetFolder);
        plate.Panel("navy",location,new Vector3(width,height,.025f),turn,.006f);
        plate.Finish();
        var text=Group(sign,"Legible street-facing text");
        text.localPosition=new Vector3(0,0,-.020f);
        var label=text.gameObject.AddComponent<TextMesh>();
        label.text=words;
        label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;
        label.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/BeVietnamPro-Regular.ttf");
        if(!label.font)label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize=94;
        label.characterSize=.10f;
        label.color=new Color(.93f,.932f,.866f);
        var renderer=text.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=label.font.material;
        var size=renderer.bounds;
        if(size.size.magnitude>.01f)
        {
            var local=(turn*Vector3.right);
            float textWidth=Mathf.Abs(local.x)*size.size.x+Mathf.Abs(local.z)*size.size.z;
            label.characterSize*=Mathf.Min(width*.91f/Mathf.Max(textWidth,.02f),height*.80f/Mathf.Max(size.size.y,.02f));
        }
        text.gameObject.AddComponent<PhysicalScreenText>();
    }

    private static void ConfirmedModel43(Transform root,string path,string name,Vector3 center,Vector3 size,Quaternion turn)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!prefab)throw new FileNotFoundException(path);
        FinishVisual(V22T3Environment.Mount(prefab,root,name,center,size,turn));
    }
}
