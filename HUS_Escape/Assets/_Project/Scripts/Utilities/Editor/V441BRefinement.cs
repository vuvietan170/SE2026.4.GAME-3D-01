using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class V38Production
{
    public static void Refine441B()
    {
        Prepare441B();
        SaveRefinement441B("Floor01", RefineT3441B);
        SaveRefinement441B("Campus", RefineCampus441B);
        V21T3Refinement.BuildExistingScene();
    }

    public static void Finish441B()
    {
        Prepare441B();
        SaveRefinement441B("Floor01", (scene, root) => FitSignDepth441B(scene));
        SaveRefinement441B("Campus", (scene, root) =>
        {
            FitSignDepth441B(scene);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BArt + "/Models/DiningChair.fbx");
            var rearChairs = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Ghế đặt úp sau giờ đóng").ToArray();
            foreach (var seat in rearChairs)
            {
                seat.rotation = Quaternion.Euler(0, 180, 0) * asset.transform.localRotation;
                seat.position = new Vector3(seat.position.x, .176f, 42.60f);
                seat.name = "Ghế xếp gọn sau giờ đóng";
            }
        });
        SaveRefinement441B("TrainingOffice", (scene, root) => FitSignDepth441B(scene));
        V21T3Refinement.BuildExistingScene();
    }

    private static void FitSignDepth441B(Scene scene)
    {
        int count = 0;
        foreach (var label in All<TextMesh>(scene))
        {
            bool architecturalSign = label.transform.parent && label.transform.parent.name.StartsWith("Wayfinding · ");
            bool stairSign = NormalizedSign441B(label.text).Contains("AN NINH") &&
                             NormalizedSign441B(label.text).Contains("CHI");
            if ((!architecturalSign && !stairSign) || label.GetComponent<PhysicalScreenText>())
                continue;
            label.gameObject.AddComponent<PhysicalScreenText>();
            count++;
        }
        Note441B($"{scene.name} · vòng 3 gắn vật liệu chữ một mặt có depth-test cho {count} bảng.");
    }


    public static void RemoveDuplicateLegacyLabels441B()
    {
        Prepare441B();
        SaveRefinement441B("Floor01", (scene, root) => HideLegacyLabels441B(scene, t =>
            FullPath44(t.transform).Contains("Chữ • THỬA AN NINH") ||
            NormalizedSign441B(t.text).Contains("AN NINH") && NormalizedSign441B(t.text).Contains("CHI SAU LAB")));
        SaveRefinement441B("Campus", (scene, root) =>
        {
            HideLegacyLabels441B(scene, t =>
                NormalizedSign441B(t.text).StartsWith("PHONG DAO TAO", StringComparison.Ordinal));
            var seats = root.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "Ghế đặt úp sau giờ đóng").ToArray();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BArt + "/Models/DiningChair.fbx");
            foreach (var seat in seats)
            {
                seat.rotation = Quaternion.Euler(0, 180, 0) * model.transform.localRotation;
                seat.position = new Vector3(seat.position.x, .176f, 42.60f);
                seat.name = "Ghế xếp gọn sau giờ đóng";
            }
            if (seats.Length > 0)
                Note441B("Căng tin · đặt " + seats.Length + " ghế xuống sàn và đẩy vào phía khuất lối đi.");
        });
        V21T3Refinement.BuildExistingScene();
    }

    private static void HideLegacyLabels441B(Scene scene, Func<Text, bool> hide)
    {
        int count = 0;
        foreach (var label in All<Text>(scene).Where(hide))
        {
            var canvas = label.GetComponentInParent<Canvas>(true);
            if (!label.enabled || !canvas || canvas.renderMode != RenderMode.WorldSpace)
                continue;
            label.enabled = false;
            count++;
        }
        Note441B(scene.name + " · ẩn " + count + " nhãn Canvas cũ bị đè với biển 3D; giữ biển vật lý.");
    }

    public static void CompleteStairLanding441B()
    {
        Prepare441B();
        SaveRefinement441B("Floor01", (scene, root) =>
        {
            var landing = All<MeshRenderer>(scene).Single(r =>
                r.name=="stone441" && FullPath44(r.transform).Contains("Trần phòng an ninh và dải kỹ thuật tầng 3"));
            landing.sharedMaterial = Finishes43["StairGranite"];
            Note441B("Chiếu nghỉ trên T1–T2 · thay lớp gạch caro còn sót ngoài miếng ốp bậc. Giữ toàn bộ collider.");
        });
        V21T3Refinement.BuildExistingScene();
    }

    private static void SaveRefinement441B(string area, Action<Scene, Transform> apply)
    {
        var scene = Open(area);
        var original = Snapshot(scene).ToHashSet(StringComparer.Ordinal);
        var root = scene.GetRootGameObjects().Single(g => g.name == BMarker + area).transform;
        apply(scene, root);
        if (!original.SetEquals(Snapshot(scene)))
            throw new IOException("Collider or gameplay binding changed in " + area);
        ValidateScripts(scene);
        VerifyGeometry441B(root);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException(scene.path);
        AssetDatabase.SaveAssets();
    }

    private static string NormalizedSign441B(string value)
    {
        return new string(value.ToUpperInvariant().Replace('Đ', 'D').Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    private static bool IsOldExitSign441B(string value)
    {
        string sign = NormalizedSign441B(value);
        return sign.Contains("DEN CAMPUS SAU KHI") || sign.Contains("HOAN THANH 17 MUC TIEU")
            || sign.Contains("CAU VONG PHIA BAC");
    }

    private static void RefineT3441B(Scene scene, Transform root)
    {
        var canvases = All<Canvas>(scene).Where(c => c.renderMode == RenderMode.WorldSpace)
            .Where(c => c.GetComponentsInChildren<Text>(true).Any(t => IsOldExitSign441B(t.text))
                || c.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => IsOldExitSign441B(t.text))).ToArray();
        foreach (var canvas in canvases)
        {
            canvas.enabled = false;
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
                graphic.enabled = false;
        }
        int legacy = 0;
        foreach (var text in All<TextMesh>(scene).Where(t => IsOldExitSign441B(t.text)))
        {
            var renderer = text.GetComponent<MeshRenderer>();
            if (renderer && renderer.enabled)
            {
                renderer.enabled = false;
                legacy++;
            }
        }

        foreach (var chair in All<MeshRenderer>(scene).Where(r =>
                     FullPath44(r.transform).Contains("A102 • Phòng học/Ghế sinh viên/") &&
                     r.GetComponentInParent<Collider>() == null))
            chair.enabled = false;

        foreach (var panel in All<MeshRenderer>(scene).Where(r =>
                     FullPath44(r.transform).Contains("Bề mặt standby/")))
            panel.enabled = false;

        var cinematic = All<MidnightCinematic>(scene).Single();
        var crowdFurniture = All<MeshRenderer>(scene).Where(r =>
            FullPath44(r.transform).Contains("Ghế máy tính đang sử dụng/")).ToArray();
        if (crowdFurniture.Length > 0)
        {
            var visibility = root.GetComponent<V441BLabDress>();
            if (!visibility)
                visibility = root.gameObject.AddComponent<V441BLabDress>();
            visibility.cinematic = cinematic;
            visibility.furniture = crowdFurniture;
        }

        if (root.Find("Tủ cầu chì đường dây an ninh") == null)
        {
            var casing = Part441B(root, "FireCabinet", "Tủ cầu chì đường dây an ninh",
                new Vector3(-22.18f, 4.18f, 74.15f));
            foreach (var renderer in casing.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                    m.name == "SafetyRed" ? Finishes43["BluePowderCoat"] : m).ToArray();
        }

        Note441B($"Vòng hình ảnh 2 · ẩn {canvases.Length} Canvas và {legacy} biển chữ lơ lửng cũ. " +
            $"Bỏ lớp màn hình lệch, ghế A102 dư. {crowdFurniture.Length} renderer ghế cảnh ban ngày giữ riêng cho cinematic.");
    }

    private static void RefineCampus441B(Scene scene, Transform root)
    {
        var chairModel = AssetDatabase.LoadAssetAtPath<GameObject>(BArt + "/Models/DiningChair.fbx");
        var tables = root.Cast<Transform>().Where(t => t.name == "Bàn ăn mặt laminate").ToArray();
        foreach (var seat in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Ghế đặt úp sau giờ đóng"))
        {
            var table = tables.OrderBy(t => (t.position - seat.position).sqrMagnitude).First();
            float tableTop = table.GetComponentInChildren<MeshRenderer>().bounds.max.y;
            seat.rotation = Quaternion.Euler(0, 0, 180) * chairModel.transform.localRotation;
            seat.position = new Vector3(seat.position.x, tableTop + .472f, table.position.z + .195f);
        }

        foreach (var tuft in All<MeshRenderer>(scene).Where(r => r.name == "Planting tufts"
                     && r.bounds.center.x > 23.65f && r.bounds.center.x < 24.42f
                     && r.bounds.center.z > 41.57f && r.bounds.center.z < 42.41f))
            tuft.enabled = false;

        foreach (var sign in All<TextMesh>(scene).Where(t =>
                     NormalizedSign441B(t.text).Contains("QUAY COM SINH VIEN")
                     && t.transform.position.z > 40f && t.transform.position.z < 46f))
        {
            sign.transform.localScale *= .60f;
            sign.transform.position += Vector3.down * .14f;
        }

        Note441B("Vòng hình ảnh 2 · ghế úp tiếp xúc bằng mặt ngồi, lưng ghế nằm ngoài cạnh bàn. " +
            "Dọn cụm hình lạc ở lối vào và thu nhỏ chữ quầy cơm.");
    }
}




