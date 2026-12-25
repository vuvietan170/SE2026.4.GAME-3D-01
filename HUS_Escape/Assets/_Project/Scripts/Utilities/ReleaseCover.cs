using System;
using System.Collections.Generic;
using UnityEngine;

namespace HUSEscape.World
{
    internal static class ReleaseCover
    {
        internal static T3Exploration Create(T3Expansion expansion)
        {
            var area = expansion.entry;
            var player = area.player;
            // Bind to the existing solid booth or counter; never introduce a new obstruction.
            string anchor = area.isCampus ? "Reconstructed collision · booth rear" : "Reception_Counter";
            Physics.SyncTransforms();
            if (SecurityRoute.CampusFix && area.isCampus) return CampusCover(expansion, player);
            foreach (var root in area.gameObject.scene.GetRootGameObjects())
                foreach (var point in root.GetComponentsInChildren<Transform>())
                {
                    if (point.name != anchor) continue;
                    foreach (var cover in point.GetComponentsInChildren<BoxCollider>())
                        if (cover.enabled && !cover.isTrigger &&
                            FindStandingCover(player, cover, out var entrance, out var shelter))
                            return Setup(expansion, new[] { (area.isCampus ? "sau chốt bảo vệ" : "sau quầy tiếp nhận", entrance, shelter) });
                }
            return null;
        }

        private static T3Exploration CampusCover(T3Expansion expansion, CharacterController player)
        {
            var spots = new List<(string label, Vector3 entrance, Vector3 shelter)>();
            var used = new HashSet<string>();
            foreach (var root in expansion.entry.gameObject.scene.GetRootGameObjects())
                foreach (var collider in root.GetComponentsInChildren<BoxCollider>())
                {
                    if (!collider.enabled || collider.isTrigger) continue;
                    string label = collider.name switch
                    {
                        "Vách sau quầy bán" or "Vách cạnh nhà ăn" => "sau vách căng tin",
                        "Bench_Back" when Vector3.Distance(collider.bounds.center,new Vector3(7,1,43.35f)) < .9f => "sau ghế cạnh nhà xe",
                        "Reconstructed collision · booth rear" => "sau chốt cổng",
                        _ when collider.name.StartsWith("Ô tô giảng viên", StringComparison.Ordinal) => "sau ô tô ở nhà xe",
                        _ => null
                    };
                    if (label == null || used.Contains(label) ||
                        !FindStandingCover(player,collider,out var entrance,out var shelter)) continue;
                    used.Add(label);
                    spots.Add((label,entrance,shelter));
                }
            return spots.Count > 0 ? Setup(expansion, spots) : null;
        }

        private static bool FindStandingCover(CharacterController player, BoxCollider cover,
            out Vector3 entrance, out Vector3 shelter)
        {
            var bounds = cover.bounds;
            entrance = shelter = default;
            if (bounds.size.y < 1.02f) return false;
            float radius = Mathf.Max(.25f, player.radius) + .07f;
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, side);
                float depth = Mathf.Abs(Vector3.Dot(bounds.extents, side));
                float width = Mathf.Abs(Vector3.Dot(bounds.extents, tangent));
                if (width < .58f) continue;
                Vector3 edge = bounds.center + side * (depth + radius + .12f);
                foreach (float turn in new[] { -1f, 1f })
                {
                    if (!FloorAt(edge + tangent * turn * (width + radius + .11f),player,out entrance) ||
                        !FloorAt(edge + tangent * turn * Mathf.Max(0,width - .67f),player,out shelter) ||
                        Mathf.Abs(entrance.y-shelter.y) > .14f) continue;
                    Vector3 hop = shelter-entrance;
                    float floor = entrance.y - (player.transform.position.y - player.bounds.min.y);
                    Vector3 low = new Vector3(entrance.x, floor + radius + .10f, entrance.z);
                    Vector3 high = low + Vector3.up * Mathf.Max(.50f,player.height - radius*2 - .10f);
                    if (Physics.CapsuleCast(low, high, radius, hop.normalized, hop.magnitude,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    // Require the existing furniture to break crouched eye contact.
                    Vector3 eye = new Vector3(shelter.x, floor + .94f, shelter.z);
                    if (cover.Raycast(new Ray(eye,-side),out _, depth*2+radius+.5f)) return true;
                }
            }
            return false;
        }

        private static bool FloorAt(Vector3 at, CharacterController player, out Vector3 pose)
        {
            pose = default;
            if (!Physics.Raycast(at + Vector3.up * .20f, Vector3.down, out var hit, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .90f) return false;
            float radius = Mathf.Max(.25f,player.radius) + .07f;
            Vector3 low = hit.point + Vector3.up * (radius + .08f);
            Vector3 high = low + Vector3.up * Mathf.Max(.50f,player.height-radius*2-.10f);
            if (Physics.CheckCapsule(low, high, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            pose = hit.point + Vector3.up * (player.transform.position.y-player.bounds.min.y+.025f);
            return true;
        }

        private static T3Exploration Setup(T3Expansion expansion, IReadOnlyList<(string label, Vector3 entrance, Vector3 shelter)> spots)
        {
            var root = new GameObject("V45 · Chỗ nấp");
            root.transform.SetParent(expansion.transform,false);
            root.SetActive(false);
            Transform Mark(string label, Vector3 point)
            {
                var mark = new GameObject(label).transform;
                mark.SetParent(root.transform,false);
                mark.position = point;
                return mark;
            }
            var cover = root.AddComponent<T3Exploration>();
            cover.expansion = expansion;
            cover.doors = Array.Empty<DoorInteraction>();
            cover.vents = Array.Empty<BoxCollider>();
            cover.caches = Array.Empty<T3Exploration.Cache>();
            cover.hiding = new T3Exploration.HideSpot[spots.Count];
            for (int i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                cover.hiding[i] = new T3Exploration.HideSpot
                {
                    label = spot.label,
                    entrance = Mark("Lối vào",spot.entrance), shelter = Mark("Chỗ nấp",spot.shelter), crouchOnly = true
                };
                Debug.Log("[V45 cover] " + spot.label);
            }
            root.SetActive(true);
            return cover;
        }
    }
}
