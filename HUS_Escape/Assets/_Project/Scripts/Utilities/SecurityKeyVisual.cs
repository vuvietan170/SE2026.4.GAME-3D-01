using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.World
{
    internal static class SecurityKeyVisual
    {
        private static Mesh mesh;
        private static Material metal;
        internal static void Apply(GameObject item)
        {
            if (item.transform.Find("V45.1 Metal key")) return;
            foreach(var old in item.GetComponentsInChildren<Renderer>(true)) old.enabled=false;
            var visual=new GameObject("V45.1 Metal key");
            visual.transform.SetParent(item.transform,false);
            visual.transform.localScale = new Vector3(.28f,.28f,.28f);
            if (!mesh) Build();
            visual.AddComponent<MeshFilter>().sharedMesh=mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterial=metal;
        }
        private static void Build()
        {
            var vertices=new List<Vector3>(); var indices=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int i=vertices.Count; vertices.AddRange(new[]{a,b,c,d});
                indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            Vector3 Ring(float angle,float radius,float z) =>
                new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius+.31f,z);
            for(int i=0;i<28;i++)
            {
                float a=i*Mathf.PI*2/28,b=(i+1)*Mathf.PI*2/28;
                Quad(Ring(a,.24f,-.034f),Ring(b,.24f,-.034f),Ring(b,.13f,-.034f),Ring(a,.13f,-.034f));
                Quad(Ring(a,.13f,.034f),Ring(b,.13f,.034f),Ring(b,.24f,.034f),Ring(a,.24f,.034f));
                Quad(Ring(a,.24f,.034f),Ring(b,.24f,.034f),Ring(b,.24f,-.034f),Ring(a,.24f,-.034f));
            }
            void Tooth(float left,float right,float low,float high)
            {
                Vector3 A(float x,float y,float z)=>new Vector3(x,y,z);
                Quad(A(left,low,.033f),A(right,low,.033f),A(right,high,.033f),A(left,high,.033f));
                Quad(A(right,low,-.033f),A(left,low,-.033f),A(left,high,-.033f),A(right,high,-.033f));
                Quad(A(right,low,.033f),A(right,low,-.033f),A(right,high,-.033f),A(right,high,.033f));
            }
            Tooth(-.075f,.075f,-.51f,.16f);
            Tooth(.075f,.19f,-.48f,-.38f); Tooth(.075f,.155f,-.33f,-.22f);
            mesh=new Mesh {name="Cut steel key"}; mesh.SetVertices(vertices); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            metal=new Material(Shader.Find("Universal Render Pipeline/Lit")) {color=new Color(.66f,.67f,.63f)};
            metal.SetFloat("_Metallic",.74f); metal.SetFloat("_Smoothness",.54f);
        }
    }
}
