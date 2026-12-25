using System;
using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Places a compact copy of the existing backpack at the desk or at the actor's hand.</summary>
    internal sealed class CinematicBackpack : IDisposable
    {
        private readonly List<(Renderer renderer,Material[] worn,Material[] off)> clothing=new();
        private readonly Transform prop;
        private readonly Vector3 center,floor;
        private bool isWorn;
        public bool Available => prop && clothing.Count>0;
        public Vector3 Pickup => floor + Vector3.up*.24f;

        public CinematicBackpack(Animator actor,Transform parent,Vector3 floor,Mesh mesh,Material[] bagMaterials,Material hidden)
        {
            this.floor=floor;
            if (!mesh || !hidden || bagMaterials==null || bagMaterials.Length!=mesh.subMeshCount) return;
            foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true))
            {
                var worn=renderer.sharedMaterials;
                var off=(Material[])worn.Clone();
                int matches=0;
                for (int i=0;i<off.Length;i++)
                    if (MidnightCinematic.IsBackpackMaterial(off[i]))
                    { off[i]=hidden; matches++; }
                if (matches==0) continue;
                renderer.sharedMaterials=off;
                clothing.Add((renderer,worn,off));
            }
            if (clothing.Count==0) return;
            center=mesh.bounds.center;
            var bag=new GameObject("Balo bên ghế");
            prop=bag.transform;
            prop.SetParent(parent,false);
            bag.AddComponent<MeshFilter>().sharedMesh=mesh;
            bag.AddComponent<MeshRenderer>().sharedMaterials=bagMaterials;
            prop.localScale=Vector3.one*(.43f/Mathf.Max(.01f,mesh.bounds.size.y));
            Place(null,0,false);
        }

        public void Place(Transform hand,float carry,bool worn)
        {
            if (!Available) return;
            if (worn!=isWorn)
            {
                isWorn=worn;
                foreach (var coat in clothing)
                    if (coat.renderer) coat.renderer.sharedMaterials=worn?coat.worn:coat.off;
                prop.gameObject.SetActive(!worn);
            }
            if (worn) return;
            Vector3 point=hand ? Vector3.Lerp(Pickup,hand.position-Vector3.up*.18f,carry) : Pickup;
            Quaternion rotation=hand ? Quaternion.Slerp(Quaternion.Euler(7,-32,0),hand.rotation,carry*.7f) : Quaternion.Euler(7,-32,0);
            prop.SetPositionAndRotation(point-rotation*Vector3.Scale(center,prop.lossyScale),rotation);
        }

        public void Dispose()
        {
            foreach (var coat in clothing) if (coat.renderer) coat.renderer.sharedMaterials=coat.worn;
            if (prop) UnityEngine.Object.Destroy(prop.gameObject);
        }
    }
}
