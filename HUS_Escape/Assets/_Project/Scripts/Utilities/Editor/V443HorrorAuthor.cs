using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.Audio;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Cue443 = HUSEscape.World.AfterHoursEncounter.Cue;
using Gaze443 = HUSEscape.World.AfterHoursEncounter.Gaze;

public static partial class V38Production
{
    private const string Install443Root = "V44.3 • After-hours encounters";
    private const string AfterHoursMix443 = "Assets/_Project/Art/V44_3/AfterHours.mixer";

    public static void InstallHorror443()
    {
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AfterHoursMix443);
        if (!mixer || mixer.FindMatchingGroups("Horror").Length != 1 || mixer.FindMatchingGroups("Dog").Length != 1)
            throw new InvalidDataException("The scene mixer buses did not import.");
        var clips = AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/_Project"})
            .Select(AssetDatabase.GUIDToAssetPath).ToLookup(Path.GetFileNameWithoutExtension,StringComparer.OrdinalIgnoreCase);
        foreach (string area in Areas)
        {
            var scene = Open(area);
            var before = Snapshot(scene);
            var entry = All<JourneySceneEntry>(scene).Single();
            var director = All<HorrorDirector>(scene).FirstOrDefault();
            var root = scene.GetRootGameObjects().FirstOrDefault(o => o.name == Install443Root);
            if (!root) root = new GameObject(Install443Root);
            if (!director) director = root.AddComponent<HorrorDirector>();
            FitMinhAn443(entry,root.transform);

            foreach (var audio in All<NightSoundscape>(scene))
            {
                var mixSetup = new SerializedObject(audio);
                mixSetup.FindProperty("nightMix").objectReferenceValue = mixer;
                mixSetup.ApplyModifiedPropertiesWithoutUndo();
            }

            AudioClip Sound(string name)
            {
                string path = clips[name].FirstOrDefault();
                return path == null ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }

            var built = new List<AfterHoursEncounter>();
            var old = All<MidnightEvent>(scene).Where(b => b && b.isActiveAndEnabled).ToArray();
            var lighting = All<Light>(scene).Where(l => l.enabled && l.gameObject.activeInHierarchy &&
                l.type != LightType.Directional && !l.transform.IsChildOf(entry.player.transform)).ToArray();
            var visual = All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            var data = new SerializedObject(director);
            var oldSlots = data.FindProperty("encounters");
            oldSlots.arraySize = old.Length;
            for (int i = 0; i < old.Length; i++) oldSlots.GetArrayElementAtIndex(i).objectReferenceValue = old[i];

            AfterHoursEncounter Beat(int id, string name, EnvironmentShot mark, Cue443 cue, string sound,
                float radius = 4, int stage = 0, Gaze443 gaze = Gaze443.Either)
            {
                string label = id.ToString("00") + " " + name;
                var target = root.GetComponentsInChildren<AfterHoursEncounter>(true).FirstOrDefault(existing => existing.id == id)?.transform;
                if (!target) target = Group(root.transform,label);
                target.position = mark.Eye;
                var floor = target.position;
                floor.y -= .56f;
                target.position = floor;
                if (!target.TryGetComponent<AfterHoursEncounter>(out var beat))
                    beat = target.gameObject.AddComponent<AfterHoursEncounter>();
                beat.id = id;
                beat.entry = entry;
                beat.bus = mixer.FindMatchingGroups("Horror")[0];
                beat.cue = cue;
                beat.gaze = gaze;
                beat.stage = stage;
                beat.radius = radius;
                beat.sound = Sound(sound);
                beat.soundDelay = id == 10 ? 0f : .20f;
                beat.duration = cue == Cue443.Spatial ? 2.4f : 3.6f;
                beat.weight = stage >= 5 ? 3.4f : 1f;
                if (cue is Cue443.Flicker or Cue443.Sequential)
                    beat.practicals = lighting.Where(l => Vector3.Distance(l.transform.position,mark.Subject) <= 13 &&
                        l.transform.position.y > floor.y && l.transform.position.y < floor.y + 4.7f)
                        .OrderBy(l => Vector3.SqrMagnitude(l.transform.position - mark.Subject)).Take(cue == Cue443.Sequential ? 4 : 2).ToArray();
                if (cue is Cue443.Chair or Cue443.Drawer)
                {
                    string[] names = cue == Cue443.Chair ? new[] {"Chair","Gháº¿"} : new[] {"Drawer","NgÄƒn"};
                    var mover = visual.Where(r => names.Any(n=>r.name.Contains(n,StringComparison.OrdinalIgnoreCase)) &&
                        Vector3.Distance(r.bounds.center,mark.Subject) < 4.2f &&
                        r.transform.GetComponentsInChildren<Collider>().Length == 0 &&
                        r.bounds.size.y < 1.35f && r.bounds.size.x < 1.4f)
                        .OrderBy(r=>Vector3.SqrMagnitude(r.bounds.center - mark.Subject)).FirstOrDefault();
                    if (mover) beat.effect = mover.transform;
                    beat.displacement = cue == Cue443.Chair ? new Vector3(.04f,38f,.15f) : new Vector3(0,0,-.11f);
                }
                if (cue == Cue443.Display)
                {
                    var plane = target.Find("Signal");
                    if (!plane) plane = Group(target,"Signal");
                    if (!plane.TryGetComponent<TextMesh>(out var text)) text = plane.gameObject.AddComponent<TextMesh>();
                    plane.position = mark.Subject + Vector3.up * .27f;
                    plane.rotation = Quaternion.LookRotation((mark.Subject - mark.Eye).normalized,Vector3.up);
                    text.text = id switch
                    {
                        1 => "LAB // 00:00\n01 sinh viÃªn Ä‘ang káº¿t ná»‘i",
                        5 => "TÃN HIá»†U KHÃ”NG XÃC Äá»ŠNH\n  _  _  _  _",
                        _ => "CAM 02\nMáº¤T TÃN HIá»†U"
                    };
                    text.fontSize = 54; text.characterSize = .016f; text.alignment = TextAlignment.Center;
                    text.anchor = TextAnchor.MiddleCenter; text.color = new Color(.54f,.76f,.69f);
                    beat.effect = plane;
                }
                if (cue == Cue443.PassingShadow)
                {
                    var actor = old.FirstOrDefault(b => b.apparition);
                    if (actor)
                    {
                        var existing = target.Find("Passing shadow");
                        if (!existing)
                        {
                            existing = UnityEngine.Object.Instantiate(actor.apparition,target).transform;
                            existing.name = "Passing shadow";
                            foreach (var collider in existing.GetComponentsInChildren<Collider>(true))
                                UnityEngine.Object.DestroyImmediate(collider);
                            foreach (var source in existing.GetComponentsInChildren<AudioSource>(true))
                                UnityEngine.Object.DestroyImmediate(source);
                        }
                        existing.position = mark.Subject - Vector3.up * .52f;
                        existing.rotation = Quaternion.LookRotation(mark.Eye - mark.Subject,Vector3.up);
                        existing.gameObject.SetActive(false);
                        beat.effect = existing;
                        beat.displacement = id == 20 ? new Vector3(-.58f,0,.44f) : new Vector3(.92f,0,0);
                    }
                }
                bool effective = cue == Cue443.Spatial ? beat.sound :
                    cue is Cue443.Flicker or Cue443.Sequential ? beat.practicals is {Length: >0} : beat.effect;
                if (effective) built.Add(beat);
                else Debug.LogWarning($"[V44.3 missing beat prop] {id} {name}");
                return beat;
            }

            if (area == "Floor01")
            {
                var t = T3Photographs;
                Beat(1,"LAB tự thức",t[12],Cue443.Display,"Computer",4.4f,0,Gaze443.TurnedAway);
                var keyboard = Beat(2,"Phím gõ nhà trống",t[11],Cue443.Spatial,"Keyboard",4.1f);
                keyboard.fallsSilentNearby = true; keyboard.duration = 4.8f;
                Beat(3,"Bóng người trước máy LAB",t[11],Cue443.PassingShadow,"Keyboard",4.5f,0,Gaze443.Looking);
                Beat(4,"Ghế cuối LAB xoay",t[13],Cue443.Chair,"ChairConcrete",4.4f,0,Gaze443.Looking);
                Beat(5,"Màn hình LAB nhiễu",t[12],Cue443.Display,"RadioTail",4.1f,0,Gaze443.Looking);
                var breathing = Beat(6,"Hơi thở sau gáy",t[10],Cue443.Spatial,"HeavyBreathing",3.8f);
                breathing.nearEar = true;
                Beat(8,"Hành lang tắt dần",t[2],Cue443.Sequential,"LabHum",5);
                Beat(9,"Bóng ngang qua cửa",t[3],Cue443.PassingShadow,"Step",4.1f,0,Gaze443.Looking);
                Beat(10,"Ba tiếng gõ",t[1],Cue443.Spatial,"PuzzleKnock",4.3f);
                Beat(12,"Nữ sinh cuối hành lang",t[2],Cue443.PassingShadow,"DemonicWhispers",5.2f,0,Gaze443.Looking);
                Beat(13,"Ghế bị kéo ở A101",t[6],Cue443.Chair,"ChairConcrete",4.2f,0,Gaze443.TurnedAway);
                Beat(17,"Giấy ở A102",t[8],Cue443.Spatial,"Paper",4.7f);
                Beat(19,"Bước chân ở tầng trên",t[14],Cue443.Spatial,"Run",5.1f,1);
                Beat(20,"BÃ³ng lÃ¹i vá» chiáº¿u nghá»‰",t[15],Cue443.PassingShadow,"DemonicWhispers",5.2f,1,Gaze443.Looking);
                Beat(21,"Lan can rung nhẹ",t[16],Cue443.Spatial,"Latch",4.4f,3);
                Beat(23,"Màn hình an ninh mất tín hiệu",t[19],Cue443.Display,"RadioTail",3.9f,1,Gaze443.Looking);
                Beat(24,"Bá»™ Ä‘Ã m gá»i Ä‘á»©t quÃ£ng",t[20],Cue443.Spatial,"RadioTail",4.7f,1);
                Beat(25,"Äiá»‡n sau cáº§u dao",t[23],Cue443.Flicker,"T3Power",7.8f,5);
                Beat(26,"Tiếng kẹt trong tủ điện",t[22],Cue443.Spatial,"PuzzleKnock",4.2f,4);
                Beat(27,"Dãy máy chủ lần lượt tắt",t[21],Cue443.Sequential,"LabHum",5f,4);
                Beat(28,"Bóng giữa tủ mạng",t[21],Cue443.PassingShadow,"DemonicWhispers",5.4f,4,Gaze443.Looking);
                Beat(29,"Bước chạy trên cầu kỹ thuật",t[22],Cue443.Spatial,"Run",5.2f,4);
                Beat(30,"Kho dữ liệu sau khi lấy USB",t[23],Cue443.Sequential,"WallShriek",14f,6);
            }
            else if (area == "Campus")
            {
                var c = CampusPhotographs;
                Beat(32,"ÄÃ¨n sÃ¢n tá»‘i khi Ä‘i qua",c[0],Cue443.Sequential,"Courtyard",7f);
                Beat(33,"Chuông xe đạp trong nhà xe",c[4],Cue443.Spatial,"ParkingBell",5.3f);
                Beat(35,"Bóng lướt sau hàng xe",c[5],Cue443.PassingShadow,"Step",5.2f,0,Gaze443.Looking);
                Beat(37,"Nữ sinh thoáng qua bên kia sân",c[2],Cue443.PassingShadow,"AfterHours",5.8f,0,Gaze443.Looking);
                Beat(38,"Ghế kéo ở căng tin",c[7],Cue443.Chair,"ChairConcrete",5.1f);
            }
            else
            {
                var o = OfficePhotographs;
                Beat(39,"Ngăn hồ sơ mở nhẹ",o[4],Cue443.Drawer,"slide-open",4.5f,0,Gaze443.Looking);
                Beat(40,"Giấy lật sau quầy",o[1],Cue443.Spatial,"Paper",4.4f);
                Beat(41,"Bóng sau kính quầy",o[1],Cue443.PassingShadow,"DemonicWhispers",4.6f,0,Gaze443.Looking);
                Beat(42,"Điện thoại bàn đổ chuông",o[3],Cue443.Spatial,"OfficePhone",4.5f).duration = 5.3f;
                Beat(44,"ÄÃ¨n há»“ sÆ¡ táº¯t",o[4],Cue443.Sequential,"LabHum",5.1f).fact = "office:computer";
                Beat(45,"PhÃ²ng trá»‘ng trÆ°á»›c khi rá»i Ä‘i",o[0],Cue443.Flicker,"AfterHours",4.4f).fact = "office:computer";
            }
            CompleteBeats443B(area,scene,root.transform,entry,built,Sound,Beat);
            int required = area == "Floor01" ? 30 : area == "Campus" ? 8 : 7;
            if (built.Select(b => b.id).Distinct().Count() != required)
                throw new InvalidDataException($"Unexpected V44.3B count in {area}: {built.Count}");
            var list = data.FindProperty("variations");
            list.arraySize = built.Count;
            for (int i = 0; i < built.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = built[i];
            data.ApplyModifiedPropertiesWithoutUndo();

            if (!before.SequenceEqual(Snapshot(scene)))
                throw new InvalidDataException("Quest, navigation or collider bindings changed in " + scene.name);
            ValidateScripts(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[V44.3 author] {scene.name}: legacy {old.Length}; new {string.Join(",",built.Select(b => b.id))}");
        }
        AssetDatabase.SaveAssets();
        if (Environment.GetCommandLineArgs().Contains("-hus-v19-build-only")) V21T3Refinement.BuildExistingScene();
    }

    private static void FixSigns443(Scene scene,string area)
    {
        if (area != "Floor01") return;
        foreach (var sign in All<TextMesh>(scene))
        {
            string words = sign.text;
            if (string.IsNullOrWhiteSpace(words)) continue;
            string translated = words.Trim() switch
            {
                "DI QUA CUA MO - CAMPUS THANG PHIA TRUOC" => "QUA CỬA MỞ → KHUÔN VIÊN",
                "LOI RA CAMPUS" => "LỐI RA KHUÔN VIÊN",
                "RA CAMPUS ->" => "KHUÔN VIÊN →",
                "PHIA CUOI HANH LANG" => "CUỐI HÀNH LANG",
                _ => null
            };
            if (translated == null) continue;
            sign.text = translated;
            sign.characterSize *= .87f;
            EditorUtility.SetDirty(sign);
        }
    }

    private static void FitMinhAn443(JourneySceneEntry entry, Transform staging)
    {
        var actor = entry.player.GetComponentsInChildren<Animator>(true)
            .FirstOrDefault(a => a && a.avatar && a.avatar.isHuman && a.runtimeAnimatorController);
        var skin = actor ? actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(s => s.sharedMesh && s.sharedMesh.GetBlendShapeIndex("h_expressions.LeyeClose_h") >= 0) : null;
        if (!skin) throw new InvalidDataException("VALID V44.2B skin is missing for " + entry.name);
        if (!staging.Find("VALID uniform scale 1.74m"))
        {
            Vector3 before = actor.transform.localScale;
            actor.transform.localScale = before * (1.74f / 1.556f);
            Group(staging,"VALID uniform scale 1.74m");
        }
        var material = skin.sharedMaterials.FirstOrDefault(m => m && m.name == "VALID Hair");
        if (material)
        {
            material.SetFloat("_Smoothness",.22f);
            material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.SetFloat("_BumpScale",.63f);
            EditorUtility.SetDirty(material);
        }
        var body = skin.sharedMaterials.FirstOrDefault(m => m && m.name == "VALID Body");
        if (body)
        {
            body.SetFloat("_Smoothness",.18f);
            EditorUtility.SetDirty(body);
        }
        if (!entry.viewCamera) return;
        var fill = entry.viewCamera.transform.Find("V44.3 • Readable silhouette");
        if (!fill)
        {
            fill = new GameObject("V44.3 • Readable silhouette").transform;
            fill.SetParent(entry.viewCamera.transform,false);
            fill.localPosition = new Vector3(0,.38f,.50f);
            var light = fill.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.25f;
            light.intensity = .12f;
            light.color = new Color(.77f,.84f,.96f);
            light.shadows = LightShadows.None;
        }
    }
}

