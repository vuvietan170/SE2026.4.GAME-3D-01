using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HUSEscape.World
{
    /// <summary>Animated cloth and ghost appearance driven by the existing invisibility timer.</summary>
    internal sealed class T3CloakPresentation : IDisposable
    {
        private readonly struct Skin
        {
            public readonly SkinnedMeshRenderer renderer;
            public readonly Material[] original, faded;
            public readonly ShadowCastingMode shadow;

            public Skin(SkinnedMeshRenderer renderer, Shader shader)
            {
                this.renderer = renderer;
                original = renderer.sharedMaterials;
                shadow = renderer.shadowCastingMode;
                faded = new Material[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    Material visible = original[i];
                    if (!visible) continue;
                    var ghost = new Material(shader) { name = visible.name + " (invisibility)", renderQueue = 2995 };
                    string map = visible.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                    if (visible.HasProperty(map))
                    {
                        ghost.SetTexture("_BaseMap", visible.GetTexture(map));
                        ghost.SetTextureScale("_BaseMap", visible.GetTextureScale(map));
                        ghost.SetTextureOffset("_BaseMap", visible.GetTextureOffset(map));
                    }
                    Color color = visible.HasProperty("_BaseColor") ? visible.GetColor("_BaseColor") :
                        visible.HasProperty("_Color") ? visible.GetColor("_Color") : Color.white;
                    ghost.SetColor("_BaseColor", color);
                    faded[i] = ghost;
                }
            }

            public void Show(bool active)
            {
                if (!renderer) return;
                renderer.sharedMaterials = active ? faded : original;
                renderer.shadowCastingMode = active ? ShadowCastingMode.Off : shadow;
            }
        }

        // Height from the head, half-width and depth of a single continuous drape.
        private static readonly Vector3[] Profile =
        {
            new(.255f, .006f, .006f), new(.239f, .106f, .111f), new(.200f, .169f, .159f),
            new(.146f, .193f, .182f), new(.063f, .209f, .203f), new(-.028f, .244f, .224f),
            new(-.123f, .301f, .255f), new(-.215f, .385f, .275f), new(-.335f, .421f, .291f),
            new(-.469f, .438f, .298f), new(-.607f, .450f, .302f), new(-.725f, .455f, .312f)
        };
        private const int Segments = 48;
        private const int Stride = Segments + 1;
        private static readonly bool Trace = Array.IndexOf(Environment.GetCommandLineArgs(), "-hus-v17-cloak-trace") >= 0;
        private static readonly int Amount = Shader.PropertyToID("_Amount");
        private readonly Transform actor, head, leftShoulder, rightShoulder;
        private readonly GameObject cloth;
        private readonly Material fabric;
        private readonly Mesh mesh;
        private readonly Vector3[] rest = new Vector3[Profile.Length * Stride];
        private readonly Vector3[] deformed = new Vector3[Profile.Length * Stride];
        private readonly List<Skin> skins = new();
        private Vector3 lastPosition;
        private Vector3 drift;
        private float amount, age, unfurl;
        private bool applied;

        public static T3CloakPresentation Create(CharacterController owner)
        {
            var rig = owner ? owner.GetComponentInChildren<Animator>() : null;
            var shader = Resources.Load<Shader>("T3InvisibilityCloth");
            return rig && rig.avatar && rig.isHuman && rig.GetBoneTransform(HumanBodyBones.Head) && shader
                ? new T3CloakPresentation(owner.transform, rig, shader) : null;
        }

        private T3CloakPresentation(Transform actor, Animator rig, Shader shader)
        {
            this.actor = actor;
            head = rig.GetBoneTransform(HumanBodyBones.Head);
            leftShoulder = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightShoulder = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skins.Add(new Skin(skin, shader));

            fabric = new Material(shader) { name = "Fine translucent invisibility fabric", renderQueue = 3015 };
            fabric.SetColor("_BaseColor", new Color(.47f, .53f, .50f, .26f));
            fabric.SetFloat("_Cloth", 1f);

            cloth = new GameObject("Invisibility cloth");
            cloth.transform.SetParent(actor, false);
            Vector3 scale = actor.lossyScale;
            cloth.transform.localScale = new Vector3(1f / Mathf.Abs(scale.x), 1f / Mathf.Abs(scale.y), 1f / Mathf.Abs(scale.z));
            cloth.SetActive(false);
            mesh = Sew();
            cloth.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = cloth.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = fabric;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private Mesh Sew()
        {
            var uv = new Vector2[rest.Length];
            var triangles = new int[(Profile.Length - 1) * Segments * 6];
            int index = 0;
            for (int row = 0; row < Profile.Length; row++)
            {
                Vector3 profile = Profile[row];
                float drop = row / (Profile.Length - 1f);
                for (int stitch = 0; stitch <= Segments; stitch++)
                {
                    float across = stitch / (float)Segments;
                    float angle = across * 2f * Mathf.PI;
                    float x = Mathf.Sin(angle);
                    float z = Mathf.Cos(angle);
                    float folds = (Mathf.Sin(angle * 7f + drop * 1.6f) * .015f + Mathf.Sin(angle * 12f) * .004f) * drop;
                    float hem = Mathf.Pow(drop, 4);
                    int vertex = row * Stride + stitch;
                    rest[vertex] = new Vector3(x * (profile.y + folds),
                        profile.x - hem * (.108f * (1f - Mathf.Max(0f, z)) + .029f * Mathf.Sin(angle * 3f)),
                        z * (profile.z + folds + Mathf.Max(0f, -z) * drop * .050f));
                    uv[vertex] = new Vector2(across, drop);
                    if (row == 0 || stitch == Segments) continue;
                    int a = vertex - Stride;
                    triangles[index++] = a; triangles[index++] = vertex; triangles[index++] = a + 1;
                    triangles[index++] = a + 1; triangles[index++] = vertex; triangles[index++] = vertex + 1;
                }
            }
            var result = new Mesh { name = "Continuous draped cloth" };
            result.MarkDynamic();
            result.vertices = rest;
            result.uv = uv;
            result.triangles = triangles;
            result.bounds = new Bounds(Vector3.down * .32f, new Vector3(1.3f, 1.45f, 1.25f));
            return result;
        }

        public void Tick(bool visible, float dt)
        {
            if (!visible && !applied || !head) return;
            if (!applied)
            {
                lastPosition = actor.position;
                age = unfurl = 0f;
                drift = Vector3.zero;
                Apply(true);
            }

            amount = Mathf.MoveTowards(amount, visible ? 1f : 0f, dt / (visible ? .29f : .38f));
            if (!visible && amount <= 0f)
            {
                Reset();
                return;
            }
            float opacity = Mathf.SmoothStep(0f, 1f, amount);
            fabric.SetFloat(Amount, opacity);
            foreach (var skin in skins)
                foreach (var material in skin.faded)
                    if (material) material.SetFloat(Amount, opacity);
            age += dt;
            unfurl = Mathf.MoveTowards(unfurl, 1f, dt / .31f);
            Follow(dt);
        }

        private void Follow(float dt)
        {
            Vector3 shoulders = leftShoulder && rightShoulder ?
                (leftShoulder.position + rightShoulder.position) * .5f : head.position - actor.up * .20f;
            Vector3 up = (head.position - shoulders).normalized;
            up = Vector3.Lerp(actor.up, up, .60f).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(actor.forward, up).normalized;
            if (forward.sqrMagnitude < .5f) forward = actor.forward;
            var rotation = Quaternion.LookRotation(forward, up);
            cloth.transform.SetPositionAndRotation(head.position + rotation * Vector3.forward * .026f, rotation);

            Vector3 travel = actor.position - lastPosition;
            lastPosition = actor.position;
            Vector3 wind = travel.sqrMagnitude < 1f && dt > .0001f
                ? Quaternion.Inverse(rotation) * Vector3.ProjectOnPlane(travel / dt, actor.up) : Vector3.zero;
            drift = Vector3.Lerp(drift, Vector3.ClampMagnitude(wind * -.025f, .105f), 1f - Mathf.Exp(-9f * dt));
            float spread = Mathf.SmoothStep(0f, 1f, unfurl);
            for (int i = 0; i < deformed.Length; i++)
            {
                float drop = (i / Stride) / (Profile.Length - 1f);
                float angle = i % Stride / (float)Segments * 2f * Mathf.PI;
                float ripple = Mathf.Sin(angle * 5f + age * 3.8f - drop * 5f) *
                    (.006f + .018f * drift.magnitude / .105f) * drop * drop;
                Vector3 point = rest[i];
                point.y = .22f + (point.y - .22f) * Mathf.Lerp(.30f, 1f, spread);
                point.x *= Mathf.Lerp(1f - .40f * drop, 1f, spread);
                point += drift * (drop * drop) + new Vector3(Mathf.Sin(angle) * ripple, ripple * .45f, Mathf.Cos(angle) * ripple);
                deformed[i] = point;
            }
            mesh.vertices = deformed;
            mesh.RecalculateNormals();
        }

        public void Reset()
        {
            amount = 0f;
            Apply(false);
        }

        private void Apply(bool visible)
        {
            if (visible == applied) return;
            applied = visible;
            foreach (var skin in skins) skin.Show(visible);
            cloth.SetActive(visible);
            if (Trace) Debug.Log($"[HUS V17 cloak] {(visible ? "Applied" : "Restored")} skins={skins.Count} cloth={cloth.activeInHierarchy}");
        }

        public void Dispose()
        {
            Reset();
            foreach (var skin in skins)
                foreach (var material in skin.faded)
                    if (material) UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(fabric);
            if (cloth) UnityEngine.Object.Destroy(cloth);
        }
    }
}
