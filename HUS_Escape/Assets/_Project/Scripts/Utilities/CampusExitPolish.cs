using System.Collections.Generic;
using System.Linq;
using HUSEscape.AI;
using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.World
{
    internal sealed class CampusExitPolish : MonoBehaviour
    {
        private bool postsAssigned;

        internal static void MattePlayer(JourneySceneEntry area)
        {
            if (!area.player) return;
            var properties = new MaterialPropertyBlock();
            foreach (var skin in area.player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.name != "H_DDS_HighRes") continue;
                skin.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", new Color(.77f,.77f,.77f));
                properties.SetColor("_EmissionColor", Color.black);
                properties.SetFloat("_Smoothness", .10f);
                skin.SetPropertyBlock(properties);
            }
        }

        internal static void Prepare(JourneySceneEntry area)
        {
            if (area.GetComponent<CampusExitPolish>()) return;
            var work = area.gameObject.AddComponent<CampusExitPolish>();
            var colliders = new GameObject("Va chạm nhà xe và căng tin").transform;
            colliders.SetParent(work.transform,false);
            // Match the existing V43 kitchen wall, return wall and steel portal footprint.
            MakeSolid(colliders, "Vách sau quầy bán", new Vector3(19.28f,1.15f,39.20f),new Vector3(6.94f,2.30f,.20f),true);
            MakeSolid(colliders, "Vách cạnh nhà ăn", new Vector3(22.72f,.615f,37.15f),new Vector3(.20f,1.23f,4f),true);
            foreach (float x in new[] { 15.85f, 19.28f, 22.72f })
                foreach (float z in new[] { 34.63f, 39.20f })
                    MakeSolid(colliders,"Trụ mái căng tin",new Vector3(x,1.42f,z),new Vector3(.17f,2.84f,.17f),false);
            foreach (var root in area.gameObject.scene.GetRootGameObjects())
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                {
                    if (light.name is "Quầy bán đã đóng" or "Đèn hắt tại quầy") light.enabled = false;
                    if (light.name is "Canteen closed task lighting" or "Đèn ô trả khay" or "Đèn vệ sinh cuối ngày")
                        light.intensity = Mathf.Min(light.intensity,.84f);
                    if (light.name == "Đèn khu bãi xe") light.intensity = Mathf.Min(light.intensity,1.35f);
                }
            Physics.SyncTransforms();
            Debug.Log("[V45.4.2 Campus] Canteen rear wall, return wall and six roof posts have colliders.");
        }

        private static void MakeSolid(Transform parent, string label, Vector3 position, Vector3 size, bool carve)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent,false);
            obj.transform.position = position;
            obj.AddComponent<BoxCollider>().size = size;
            if (!carve) return;
            var obstacle = obj.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        internal static void AssignPatrols(JourneySceneEntry area)
        {
            var state = area.GetComponent<CampusExitPolish>();
            if (!state || state.postsAssigned) return;
            var humans = area.guards.Where(guard => guard && !guard.IsDog).Take(2).ToArray();
            if (humans.Length != 2) return;
            state.postsAssigned = true;

            Vector3[][] posts =
            {
                new[] { new Vector3(-13,0,58.7f), new Vector3(-19.4f,0,54.6f), new Vector3(-11,0,51.8f), new Vector3(-7.4f,0,56.3f) },
                new[] { new Vector3(15.5f,0,49.5f), new Vector3(21,0,47.5f), new Vector3(12,0,46.2f), new Vector3(16.3f,0,51.3f) }
            };
            var dogs = area.guards.Where(guard => guard && guard.IsDog).Take(2).ToArray();
            for (int i = 0; i < humans.Length; i++)
            {
                var guard = humans[i];
                string label = i == 0 ? "Bảo vệ cổng Tây Bắc" : "Bảo vệ Phòng Đào tạo";
                guard.name = label;
                var route = BuildRoute(area.transform,guard,posts[i],label);
                guard.AssignCampusPost(route);
                if (i >= dogs.Length) continue;
                var dog = dogs[i];
                dog.AssignCampusPost(BuildRoute(area.transform,dog,
                    posts[i].Select(point => point + new Vector3(i == 0 ? -1.5f : 1.5f,0,-1.25f)).ToArray(), label + " · chó"),guard);
            }
            if (area.guards.Count(guard => guard && !guard.IsDog) > humans.Length)
            {
                foreach (var surplus in area.guards.Where(guard => guard && !guard.IsDog).Skip(humans.Length))
                    surplus.gameObject.SetActive(false);
                area.guards = area.guards.Where(guard => guard && (guard.IsDog || humans.Contains(guard))).ToArray();
            }
            Debug.Log($"[V45.4.2 Campus] Gate and office guard start positions are {Vector3.Distance(humans[0].transform.position, humans[1].transform.position):F1} m apart.");
        }

        private static Transform[] BuildRoute(Transform parent, PatrolGuard guard, Vector3[] points, string label)
        {
            var root = new GameObject(label + " · tuyến").transform;
            root.SetParent(parent,false);
            var marks = new List<Transform>();
            var motor = guard.GetComponent<CharacterController>();
            float pivot = (motor.height * .5f - motor.center.y) * Mathf.Abs(motor.transform.lossyScale.y);
            foreach (var point in points)
            {
                if (!NavMesh.SamplePosition(point,out var nav,2.2f,NavMesh.AllAreas)) continue;
                var mark = new GameObject("Điểm " + (marks.Count + 1)).transform;
                mark.SetParent(root,false);
                mark.position = nav.position + Vector3.up * (pivot + .03f);
                marks.Add(mark);
            }
            for (int i = 0; i < marks.Count && marks.Count > 1; i++)
            {
                Vector3 direction = Vector3.ProjectOnPlane(marks[(i+1)%marks.Count].position - marks[i].position,Vector3.up);
                if (direction.sqrMagnitude>.04f) marks[i].rotation = Quaternion.LookRotation(direction);
            }
            return marks.Count == 0 ? guard.waypoints : marks.ToArray();
        }
    }
}
