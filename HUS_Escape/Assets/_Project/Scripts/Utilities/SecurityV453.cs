using System;
using System.Linq;
using UnityEngine;

namespace HUSEscape.World
{
    public sealed class SecurityV453 : MonoBehaviour
    {
        internal static bool Trace => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hus-v453-verify") >= 0;
        private static readonly string[] ClockLabels = { "LAB", "Thư viện", "Phòng trực", "Kho bảo trì" };
        private static Material dark, ivory, copper, red, green;
        private JourneySceneEntry entry;
        private Camera closeup, previousCamera;
        private Renderer monitor;
        private Camera monitorCamera;
        private RenderTexture signal;
        private Material screenMaterial;
        private float nextFrame;
        private bool frozen;

        private static int[] Times(int seed)
        {
            var random = new System.Random(seed ^ 0x54A101);
            int[] ordered = new int[4];
            // Each entry belongs to a separate time interval spanning midnight.
            int used = 0;
            for (int i = 0; i < ordered.Length; i++)
            {
                int time;
                do { time = 23 * 60 + 32 + i * 14 + random.Next(12); }
                while ((used & 1 << (time % 10)) != 0);
                ordered[i] = time;
                used |= 1 << (time % 10);
            }
            return ordered;
        }

        internal static string ClockCode(int seed) =>
            string.Concat(Times(seed).Select(value => (char)('0' + value % 10)));

        internal static void BindClocks(JourneySceneEntry entry)
        {
            Materials();
            var parent = new GameObject("A101 • Bốn chiếc đồng hồ ngừng chạy").transform;
            parent.SetParent(entry.transform, false);
            Vector3[] positions = { new(8.3f,1.62f,23.85f), new(22.75f,1.62f,20.9f), new(18f,1.62f,10.15f), new(8.9f,1.62f,10.15f) };
            Vector3[] facing = { Vector3.back, Vector3.left, Vector3.forward, Vector3.forward };
            int[] order = { 2,0,3,1 };
            int[] times = Times(entry.Gadgets.Seed);
            for (int i = 0; i < positions.Length; i++)
            {
                var clock = new GameObject(ClockLabels[i]).AddComponent<SecurityV453>();
                clock.entry = entry;
                clock.transform.SetParent(parent, false);
                clock.transform.SetPositionAndRotation(positions[i], Quaternion.LookRotation(facing[i]));
                clock.BuildClock(times[order[i]]);
            }
        }

        private void BuildClock(int time)
        {
            Shape(transform, "Vỏ đồng hồ", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.48f,.019f,.48f), dark, Quaternion.Euler(90,0,0));
            Shape(transform, "Mặt đồng hồ", PrimitiveType.Cylinder, new Vector3(0,0,.02f), new Vector3(.425f,.009f,.425f), ivory, Quaternion.Euler(90,0,0));
            for (int i = 0; i < 60; i++)
            {
                var rotation = Quaternion.AngleAxis(-i * 6, Vector3.forward);
                Shape(transform, "Vạch phút", PrimitiveType.Cube, rotation * new Vector3(0,.195f,.032f),
                    i % 5 == 0 ? new Vector3(.005f,.019f,.003f) : new Vector3(.002f,.009f,.003f), dark, rotation);
                if (i % 5 == 0)
                    Label(transform, (i == 0 ? 12 : i / 5).ToString(), rotation * new Vector3(0,.159f,.035f), .030f, Color.black);
            }
            Hand("Kim giờ", (time % 720) * .5f, .11f, .010f, dark);
            Hand("Kim phút", (time % 60) * 6, .155f, .0065f, copper);
            Shape(transform, "Trục kim", PrimitiveType.Sphere, new Vector3(0,0,.045f), new Vector3(.018f,.018f,.012f), dark);
            Shape(transform, "Bảng tên", PrimitiveType.Cube, new Vector3(0,-.269f,.013f), new Vector3(.34f,.052f,.024f), dark);
            Label(transform, name, new Vector3(0,-.269f,.028f), .037f, new Color(.95f,.90f,.76f));
        }

        private void Hand(string label, float angle, float length, float width, Material material)
        {
            var rotation = Quaternion.AngleAxis(-angle, Vector3.forward);
            Shape(transform, label, PrimitiveType.Cube, rotation * new Vector3(0,length * .44f,.043f),
                new Vector3(width,length,.006f), material, rotation);
        }

        internal static Renderer MakeKeypad(Transform station, Transform door)
        {
            Materials();
            var root = new GameObject("Bàn phím tủ A101").transform;
            root.SetParent(door,false);
            root.SetPositionAndRotation(station.position + new Vector3(-.14f,.09f,0), Quaternion.LookRotation(Vector3.left));
            Shape(root, "Ốp bàn phím", PrimitiveType.Cube, Vector3.zero, new Vector3(.112f,.172f,.025f), dark);
            for (int i = 0; i < 12; i++)
            {
                var at = new Vector3((i % 3 - 1) * .030f, .039f - (i / 3) * .030f, .016f);
                Shape(root, "Nút", PrimitiveType.Cube, at, new Vector3(.024f,.024f,.012f), ivory);
                Label(root, i == 9 ? "×" : i == 10 ? "0" : i == 11 ? "↵" : (i + 1).ToString(),
                    at + Vector3.forward * .008f,.020f,Color.black);
            }
            return Shape(root, "Đèn trạng thái", PrimitiveType.Cube, new Vector3(0,.071f,.018f),new Vector3(.034f,.010f,.010f),dark);
        }

        internal static Material Status(bool unlocked, bool failed) => unlocked ? green : failed ? red : dark;

        // Also used before the V45.3 bake. Keep the baked geometry and runtime colliders identical.
        public static void PreparePassageArt(T3Expansion area, bool classroomFix = false)
        {
            if (area.transform.Find("Tường kín phía tây phòng camera")) return;
            var objects = area.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var original = objects.FirstOrDefault(item => item.name == "Tường phòng trực tây");
            var renderer = original ? original.GetComponent<Renderer>() : null;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Tường kín phía tây phòng camera";
            wall.transform.SetParent(area.transform, true);
            wall.transform.position = new Vector3(-29.9f,7.29f,70.80f);
            wall.transform.localScale = new Vector3(.23f,3.82f,1.78f);
            if (renderer) wall.GetComponent<Renderer>().sharedMaterial = renderer.sharedMaterial;

            int removed = 0;
            int stairTrim = 0;
            foreach (var item in objects)
            {
                if (!item) continue;
                string label = item.name;
                var p = item.position;
                bool abc = label is "Máy A" or "Máy B" or "Máy C" or "Biển • MÁY A" or "Biển • MÁY B" or "Biển • MÁY C"
                    or "Chữ • MÁY A" or "Chữ • MÁY B" or "Chữ • MÁY C" or "Tủ server 0" or "Tủ server 1" or "Tủ server 2";
                bool detail = p.x >= -38.5f && p.x <= -33.9f && p.y > 5.45f && p.y < 9f && p.z > 73.6f && p.z < 75.25f &&
                    (label.StartsWith("Rack ", StringComparison.OrdinalIgnoreCase) ||
                     label.StartsWith("Rack-", StringComparison.OrdinalIgnoreCase) ||
                     label.StartsWith("Patch panel", StringComparison.OrdinalIgnoreCase) ||
                     label == "Server rack • mặt máy và thông gió" || label == "Server rack • indicator bounce" ||
                     label == "Technical • localized server hum" || label == "Nền biển");
                if (abc || detail) { item.gameObject.SetActive(false); removed++; }
                // These copies of the corridor trims were placed across the entire upper stair opening.
                if (classroomFix && Mathf.Abs(p.x + 37f) < .22f && Mathf.Abs(p.z - 76.1f) < .34f &&
                    label is "Wall protection and skirting" or "Trim carried through to sill line"
                        or "Service way high lintel" or "Kẹp khung cửa an ninh")
                {
                    item.gameObject.SetActive(false);
                    stairTrim++;
                }
                if (!Application.isPlaying || !item.TryGetComponent<AfterHoursEncounter>(out var encounter) || encounter.id != 22 ||
                    !encounter.visualAnchor || encounter.visualAnchor.GetComponent<SecurityV453>()) continue;
                var screen = encounter.visualAnchor.GetComponent<Renderer>();
                var source = objects.FirstOrDefault(obj => obj.name == "Camera an ninh T2");
                if (screen && source)
                    encounter.visualAnchor.gameObject.AddComponent<SecurityV453>().BindScreen(area.entry, screen, source.position);
            }
            Physics.SyncTransforms();
            if (classroomFix) Debug.Log($"[V45.4.1] Removed {stairTrim} decorative objects crossing the T2/T3 doorway.");
            var wallCollider = wall.GetComponent<Collider>();
            int solidLevels = 0;
            foreach (float y in new[] { 5.7f, 7.2f, 9.05f })
                if (wallCollider.Raycast(new Ray(new Vector3(-28.9f,y,70.8f),Vector3.left),out _,2f)) solidLevels++;
            Debug.Log($"[V45.3 passage] Disabled {removed} ABC objects; solid from floor to ceiling={solidLevels == 3}");
        }

        private void BindScreen(JourneySceneEntry area, Renderer surface, Vector3 source)
        {
            entry = area;
            monitor = surface;
            monitor.gameObject.SetActive(true);
            monitor.enabled = true;
            signal = new RenderTexture(320,180,16,RenderTextureFormat.ARGB32);
            monitorCamera = new GameObject("CCTV hành lang tầng 2").AddComponent<Camera>();
            monitorCamera.transform.SetParent(transform, true);
            monitorCamera.transform.SetPositionAndRotation(source + Vector3.down * .14f,
                Quaternion.LookRotation(new Vector3(-24,6.35f,67.2f) - source));
            monitorCamera.enabled = false;
            monitorCamera.nearClipPlane = .12f;
            monitorCamera.farClipPlane = 28;
            monitorCamera.fieldOfView = 65;
            monitorCamera.clearFlags = CameraClearFlags.SolidColor;
            monitorCamera.backgroundColor = new Color(.016f,.023f,.030f);
            monitorCamera.targetTexture = signal;
            screenMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            screenMaterial.mainTexture = signal;
            screenMaterial.color = Color.black;
            monitor.sharedMaterial = screenMaterial;
        }

        private void Update()
        {
            if (!entry || !entry.player || !entry.Gate) return;
            if (monitor)
            {
                bool online = entry.Gadgets && !entry.Gadgets.CamerasOffline;
                bool near = (entry.player.transform.position - transform.position).sqrMagnitude < 64;
                screenMaterial.color = online && near ? new Color(.72f,.84f,.84f) : Color.black;
                if (online && near && Time.unscaledTime >= nextFrame)
                {
                    nextFrame = Time.unscaledTime + .20f;
                    monitorCamera.Render();
                }
                return;
            }
            if (closeup)
            {
                if (entry.Gate.ConsumeUi("Cancel", this) || entry.Gate.ConsumeUi("Submit", this)) EndCloseup();
                return;
            }
            float distance = (entry.player.bounds.center - transform.position).sqrMagnitude;
            if (entry.Gate.IsBlocked || distance > 1.75f) return;
            UIInteractionPrompt.Show(this, "E — Quan sát đồng hồ · " + name, entry.ui.Presentation, entry.player.transform);
            if (!entry.Gate.PlayerPressed("Interact") || !entry.Gate.Acquire(this)) return;
            previousCamera = Camera.main;
            if (!previousCamera) { entry.Gate.Release(this); return; }
            closeup = new GameObject("Góc quan sát đồng hồ").AddComponent<Camera>();
            closeup.transform.SetParent(transform,false);
            closeup.transform.localPosition = new Vector3(0,-.025f,.83f);
            closeup.transform.localRotation = Quaternion.Euler(0,180,0);
            closeup.fieldOfView = 43;
            closeup.nearClipPlane = .035f;
            closeup.farClipPlane = 2.4f;
            closeup.clearFlags = CameraClearFlags.SolidColor;
            closeup.backgroundColor = new Color(.027f,.032f,.036f);
            frozen = previousCamera.enabled;
            previousCamera.enabled = false;
        }

        private void OnGUI()
        {
            if (closeup) GUI.Box(new Rect(Screen.width * .38f, Screen.height * .9f, Screen.width * .24f, 27), "Esc / Enter — Quay lại");
        }

        private void EndCloseup()
        {
            if (previousCamera) previousCamera.enabled = frozen;
            if (closeup) { closeup.enabled = false; Destroy(closeup.gameObject); }
            closeup = null;
            previousCamera = null;
            if (entry && entry.Gate) entry.Gate.Release(this);
        }

        private void OnDisable() { if (closeup) EndCloseup(); }

        private void OnDestroy()
        {
            if (signal) { signal.Release(); Destroy(signal); }
            if (screenMaterial) Destroy(screenMaterial);
        }

        private static void Materials()
        {
            if (dark) return;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            dark = new Material(shader) { color = new Color(.13f,.15f,.16f) };
            ivory = new Material(shader) { color = new Color(.87f,.84f,.76f) };
            copper = new Material(shader) { color = new Color(.49f,.13f,.065f) };
            red = new Material(shader) { color = new Color(.98f,.085f,.045f) };
            green = new Material(shader) { color = new Color(.15f,.87f,.27f) };
        }

        private static Renderer Shape(Transform parent, string label, PrimitiveType shape, Vector3 at,
            Vector3 scale, Material material, Quaternion? rotation = null)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.name = label;
            item.transform.SetParent(parent,false);
            item.transform.SetLocalPositionAndRotation(at, rotation ?? Quaternion.identity);
            item.transform.localScale = scale;
            item.GetComponent<Collider>().enabled = false;
            var renderer = item.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Label(Transform parent,string content, Vector3 at, float height, Color color)
        {
            var text = new GameObject("Chữ").AddComponent<TextMesh>();
            text.transform.SetParent(parent,false);
            text.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,180,0));
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = content;
            text.characterSize = height;
            text.fontSize = 52;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
        }
    }
}
