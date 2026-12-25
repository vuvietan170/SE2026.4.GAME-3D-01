#if HUS_V7_VISUAL_REPLAY && UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HUSEscape.World
{
    internal static class V44RenderProbe
    {
        internal static void Sample(string folder, string step)
        {
            var camera = UnityEngine.Object.FindAnyObjectByType<JourneySceneEntry>()?.viewCamera;
            if (!camera || camera.transform.position.y < 10 || camera.transform.position.y > 17) return;
            var ray = camera.ViewportPointToRay(new Vector3(.657f,.642f));
            var scene = SceneManager.GetActiveScene();
            using var log = File.AppendText(Path.Combine(folder,"yellow-render-probe.txt"));
            log.WriteLine($"{step} camera={camera.transform.position:F4}, rot={camera.transform.eulerAngles:F4}, fov={camera.fieldOfView:F3}");
            foreach(var hit in Physics.RaycastAll(ray,75f, Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance))
                log.WriteLine($"Collider | {hit.distance:F3} | {PathOf(hit.transform)} | {hit.point:F3}");
            foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>()
                .Where(r=>r.enabled && r.gameObject.scene==scene && r.bounds.IntersectRay(ray,out float d) && d<65)
                .OrderBy(r=>{r.bounds.IntersectRay(ray,out float d);return d;}))
            {
                r.bounds.IntersectRay(ray,out var dist);
                var mf=r.GetComponent<MeshFilter>();
                var scripts=r.GetComponentsInParent<MonoBehaviour>(true).Where(i=>i).Select(i=>i.GetType().FullName).Distinct();
                log.WriteLine($"Renderer | {dist:F3} | {PathOf(r.transform)} | bounds={r.bounds} | mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")} | mat={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))} | scripts={string.Join(",",scripts)}");
            }
        }
        private static string PathOf(Transform node) => node.parent ? PathOf(node.parent)+"/"+node.name : node.name;
    }
}
#endif