using System;
using System.Linq;
using UnityEngine;

namespace HUSEscape.World
{
    public static class SecurityStairs
    {
        public readonly struct Ramp
        {
            public readonly Vector3 Low, High;
            internal Ramp(Vector3 low,Vector3 high) { Low=low; High=high; }
        }

        public static Ramp[] Find(T3Expansion area)
        {
            return area.gameObject.scene.GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<BoxCollider>())
                .Where(c=>c.name=="Collider dốc dưới mặt bậc" && c.enabled && !c.isTrigger)
                .OrderBy(c=>c.bounds.center.y)
                .Select(c=>
                {
                    var offset=new Vector3(0,c.size.y*.5f,c.size.z*.5f);
                    var a=c.transform.TransformPoint(c.center+offset);
                    offset.z=-offset.z;
                    var b=c.transform.TransformPoint(c.center+offset);
                    if (a.y>b.y) (a,b)=(b,a);
                    var dir=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;
                    return new Ramp(a-dir*.31f,b+dir*.31f);
                }).Take(2).ToArray();
        }

        internal static int Level(float y) => y>8.2f ? 2 : y>2.75f ? 1 : 0;
    }
}
