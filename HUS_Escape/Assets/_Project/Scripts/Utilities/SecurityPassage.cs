using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.World
{
    /// <summary>Fits the new partition between two authored walls and uses a separate access door at the service landing.</summary>
    internal sealed class SecurityPassage : MonoBehaviour
    {
        private GameObject accessDoor;
        internal static void Bind(T3Expansion area)
        {
            if (area.TryGetComponent<SecurityPassage>(out var existing))
            { existing.SetAccess(area.Stage>=4); return; }

            Physics.SyncTransforms();
            var pieces = area.gameObject.scene.GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<BoxCollider>(true)).ToArray();
            var east=pieces.FirstOrDefault(c=>c.name=="Tường phòng trực đông");
            var west=pieces.FirstOrDefault(c=>c.name=="Tường phòng trực tây");
            var door=pieces.FirstOrDefault(c=>c.name=="Cửa terminal bàn giao");
            var floor=area.gameObject.AddComponent<SecurityPassage>();
            var wall=east ? east.GetComponent<Renderer>() : null;
            var material=wall ? wall.sharedMaterial : null;
            GameObject partition=null;
            if (east && west)
            {
                Bounds a=east.bounds,b=west.bounds;
                float span=a.min.x-b.max.x;
                if (span>.1f && span<5f && Mathf.Abs(a.center.z-b.center.z)<.25f)
                    partition=floor.Place("Vách kín phòng trực",new Vector3((a.min.x+b.max.x)*.5f,a.center.y,a.center.z),
                        new Vector3(span+.12f,a.size.y,Mathf.Max(a.size.z,.20f)),material);
            }
            if (door)
            {
                var shape=door.transform.lossyScale;
                var frame=Vector3.Scale(door.size,new Vector3(Mathf.Abs(shape.x),Mathf.Abs(shape.y),Mathf.Abs(shape.z)));
                floor.accessDoor=floor.Place("Cửa liên động lối kỹ thuật",door.transform.TransformPoint(door.center),frame,material);
                floor.accessDoor.transform.rotation=door.transform.rotation;
            }
            var lasers=area.gameObject.scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<T3Hazard>(true))
                .Where(h=>h.expansion==area && h.gameObject.activeInHierarchy && SecurityRoute.Laser(h.kind))
                .OrderByDescending(h=>h.transform.position.x).ToArray();
            if (SecurityRoute.Survival && lasers.Length == 3)
            {
                float first = lasers[0].transform.position.x;
                float last = lasers[2].transform.position.x;
                var sweep = Instantiate(lasers[1], lasers[1].transform.parent);
                var alternating = Instantiate(lasers[2], lasers[2].transform.parent);
                var stages = new[] { lasers[0], lasers[1], sweep, alternating, lasers[2] };
                for (int i = 0; i < stages.Length; i++)
                {
                    var beam = stages[i];
                    Vector3 at = beam.transform.position;
                    at.x = Mathf.Lerp(first, last, i / 4f);
                    beam.transform.position = at;
                    beam.ConfigureSurvival(i);
                }
                alternating.MakePartner();
                lasers = stages;
            }
            else
            {
                for (int i = 0; i < lasers.Length && i < 3; i++) lasers[i].SecurityIndex=i;
            }
            floor.SetAccess(area.Stage>=4);
            Debug.Log($"[V45.1B security] laser stages={lasers.Length}, access door={floor.accessDoor!=null}, partition={partition!=null}");
        }

        internal static bool InLaserHall(Vector3 point) =>
            point.y > 5.3f && point.y < 8f && point.x > -35f && point.x < -19f && Mathf.Abs(point.z - 67.23f) < 2.6f;

        private GameObject Place(string label,Vector3 at,Vector3 size,Material material)
        {
            var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name=label;
            piece.transform.SetParent(transform,true);
            piece.transform.position=at;
            piece.transform.localScale=size;
            if (material) piece.GetComponent<Renderer>().sharedMaterial=material;
            var obstacle=piece.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.size=Vector3.one;
            obstacle.carving=true;
            return piece;
        }

        internal void SetAccess(bool open)
        {
            if (accessDoor) accessDoor.SetActive(!open);
        }
    }
}
