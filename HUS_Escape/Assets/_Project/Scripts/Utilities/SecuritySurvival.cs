using System.Linq;
using HUSEscape.AI;
using HUSEscape.Quests;
using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.World
{
    internal sealed class SecuritySurvival : MonoBehaviour
    {
        private JourneySceneEntry entry;
        private enum Station { None, Card, DeskList, CameraLog, Computer, Countdown, TeacherNote }
        private Station station;
        private GUIStyle timerStyle;
        private bool openGuide;
        private Material paperMaterial;
        private const string TeacherNoteTitle = "Mảnh giấy bị bỏ lại";
        private const string TeacherNoteBody =
            "Nếu bạn đang đọc những dòng này, có lẽ đã quá nửa đêm.\n\n" +
            "Đừng cố gọi bảo vệ. Đừng để ông ta nhìn thấy bạn.\n\n" +
            "Tôi đã tận mắt thấy ông ta đánh một sinh viên đến khi người đó không còn cử động. Sau đó, ông ta kéo cậu ấy vào cuối hành lang như chưa có chuyện gì xảy ra.\n\n" +
            "Ban ngày, ông ta vẫn là một người bình thường.\n\n" +
            "Nhưng sau 00:00, mọi thứ ở ngôi trường này đều thay đổi.\n\n" +
            "Hãy đi thật khẽ. Nếu nghe thấy tiếng bước chân, hãy tìm chỗ nấp. Nếu bị phát hiện… hãy chạy.\n\n" +
            "Tôi đã giấu chìa khóa A102 trong chiếc tủ gần cửa. Trong máy tính bên đó có những thứ mà nhà trường không muốn bất kỳ ai biết đến.\n\n" +
            "<b>Đừng tin những gì phát ra từ loa trường.</b>\n\n— Linh";
        private const string SurvivalGuideTitle = "CÁCH ĐỂ SỐNG SÓT";
        private const string SurvivalGuideBody =
            "Nếu bạn đang đọc được những dòng này, bạn vẫn còn cơ hội sống sót.\n\n" +
            "Sau nửa đêm, ngôi trường này sẽ bị phong tỏa. Những người bảo vệ sẽ tấn công bất kỳ ai họ nhìn thấy. Tuyệt đối đừng để họ phát hiện.\n\n" +
            "Muốn thoát khỏi đây, hãy làm theo những gì tôi ghi lại.\n\n" +
            "<b>Tầng 1:</b> Tránh xa bảo vệ. Đi thật khẽ và tìm chỗ nấp nếu nghe thấy tiếng bước chân.\n\n" +
            "<b>Tầng 2:</b> Vô hiệu hóa camera tại phòng trực. Vượt qua hành lang laser để lên tầng tiếp theo.\n\n" +
            "<b>Tầng 3:</b> Chìa khóa cửa ra sân nằm trong kho an ninh. Hãy chuẩn bị tinh thần trước khi lấy nó. Thứ đang ngủ ở đó sẽ thức dậy.\n\n" +
            "<b>Sân trường:</b> Cẩn thận với những con chó nghiệp vụ. Chúng có thể đánh hơi thấy bạn.\n\n" +
            "<b>Phòng Đào tạo:</b> Chìa khóa cổng trường được cất trong két sắt. Hãy tìm cách lấy nó.\n\n" +
            "Nếu nghe thấy tiếng còi báo động, đừng quay đầu lại.\n\n<b>Chạy đi.</b>";

        internal static void Bind(JourneySceneEntry area)
        {
            var objects = area.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (area.ui.Presentation) area.ui.Presentation.IncreaseObjectiveContrast(SecurityRoute.Polish);
            if (area.isCampus)
            {
                if (SecurityRoute.CampusFix) return;
                var booth = objects.FirstOrDefault(item => item.name == "Security_Booth");
                if (!booth || booth.GetComponent<SecuritySurvival>()) return;
                var point = booth.position;
                if (NavMesh.SamplePosition(point, out var approach, 4f, NavMesh.AllAreas)) point = approach.position;
                Place(area, booth, "Thẻ nhân viên", point, Station.Card);
                var marker = booth.gameObject.AddComponent<SecuritySurvival>();
                marker.entry = area;
                return;
            }
            if (area.isTrainingOffice || area.GetComponent<SecuritySurvival>()) return;
            var countdown = area.gameObject.AddComponent<SecuritySurvival>();
            countdown.entry = area;
            countdown.station = Station.Countdown;

            var cabinet = objects.Select(item => item.GetComponent<CodeLockCabinet>()).FirstOrDefault(item => item);
            if (cabinet && !SecurityRoute.Polish)
            {
                // Separate the list of dates from the desk assignments.
                Vector3 at = cabinet.transform.position + cabinet.transform.right * 1.65f;
                Place(area, cabinet.transform.parent, "Sơ đồ chỗ ngồi A101", at, Station.DeskList);
            }
            if (SecurityRoute.Polish && !SecurityRoute.NewCharacter) SecurityV453.BindClocks(area);
            if (SecurityRoute.ClassroomFix)
            {
                var desk = objects.FirstOrDefault(item => item.name == "Reconstructed collision · A101 · bục giảng, rèm và nội quy lectern");
                var top = desk && desk.TryGetComponent<BoxCollider>(out var deskCollider)
                    ? new Vector3(deskCollider.bounds.center.x, deskCollider.bounds.max.y + .008f, deskCollider.bounds.center.z + .095f)
                    : new Vector3(13f,.909f,11.435f);
                var note = Place(area, area.transform, TeacherNoteTitle, top, Station.TeacherNote);
                note.MakePaper();
            }
            var log = objects.FirstOrDefault(item => item.name == "A102_Clue_B");
            if (log) Place(area, log.parent, "Nhật ký camera A102", log.position, Station.CameraLog);
            var computer = objects.FirstOrDefault(item => item.name == "A102_Clue_C");
            if (computer) Place(area, computer.parent, "Máy tính A102", computer.position, Station.Computer);
        }

        private static SecuritySurvival Place(JourneySceneEntry area, Transform parent, string label, Vector3 position, Station purpose)
        {
            var marker = new GameObject(label).AddComponent<SecuritySurvival>();
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            marker.entry = area;
            marker.station = purpose;
            return marker;
        }

        private void MakePaper()
        {
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sheet.name = "Giấy viết tay của Linh";
            sheet.transform.SetParent(transform,false);
            sheet.transform.localRotation = Quaternion.Euler(0,12f,0);
            sheet.transform.localScale = new Vector3(.214f,.0025f,.297f);
            sheet.GetComponent<Collider>().enabled = false;
            paperMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            paperMaterial.SetColor("_BaseColor", new Color(.88f,.82f,.68f));
            paperMaterial.SetFloat("_Smoothness",.09f);
            sheet.GetComponent<Renderer>().sharedMaterial = paperMaterial;
            var writing = new GameObject("Nét chữ").AddComponent<TextMesh>();
            writing.transform.SetParent(transform,false);
            writing.transform.localPosition = new Vector3(0,.004f,.086f);
            writing.transform.localRotation = Quaternion.Euler(90f,12f,0);
            writing.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            writing.GetComponent<MeshRenderer>().sharedMaterial = writing.font.material;
            writing.anchor = TextAnchor.UpperCenter;
            writing.alignment = TextAlignment.Center;
            writing.fontStyle = FontStyle.Italic;
            writing.fontSize = 40;
            writing.characterSize = .014f;
            writing.color = new Color(.13f,.17f,.27f);
            writing.text = "Nếu bạn đang đọc\nnhững dòng này,\ncó lẽ đã quá nửa đêm.\n\nĐừng cố gọi bảo vệ.\n\n— Linh";
        }

        private void OnDestroy()
        {
            if (paperMaterial) Destroy(paperMaterial);
        }

        internal static Vector3 LabKeyPosition(JourneySceneEntry area, Transform door)
        {
            var breaker = area.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(item => item.gameObject.activeInHierarchy && item.name.Contains("Cầu dao"))
                .OrderBy(item => (item.position - door.position).sqrMagnitude).FirstOrDefault();
            Vector3 point = breaker && Vector3.Distance(breaker.position, door.position) < 12f
                ? breaker.position + breaker.right * .32f : door.position + new Vector3(.36f, 0, -.56f);
            if (Physics.Raycast(point + Vector3.up * .7f, Vector3.down, out var ground, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && ground.normal.y > .75f)
                point.y = ground.point.y + 1.4f;
            else point.y = door.position.y + .32f;
            return point;
        }

        internal static void AddPatrols(JourneySceneEntry area)
        {
            if (SecurityRoute.CampusFix)
            {
                ExpandPatrol(area, false, 2);
                ExpandPatrol(area, true, 2);
                CampusExitPolish.AssignPatrols(area);
            }
            else
            {
                ExpandPatrol(area, false, 3);
                ExpandPatrol(area, true, 2);
            }
            foreach (var guard in area.guards)
            {
                if (!guard || guard.IsDog || guard.transform.Find("Đèn tuần tra")) continue;
                var lamp = new GameObject("Đèn tuần tra").AddComponent<Light>();
                lamp.transform.SetParent(guard.transform, false);
                lamp.transform.localPosition = new Vector3(.22f, 1.28f, .35f);
                lamp.type = LightType.Spot;
                lamp.range = 11f;
                lamp.spotAngle = 33f;
                lamp.intensity = 4f;
                lamp.color = new Color(.82f,.90f,1);
            }
        }

        private static void ExpandPatrol(JourneySceneEntry area, bool dog, int count)
        {
            var group = area.guards.Where(item => item && item.IsDog == dog).ToArray();
            if (group.Length == 0 || !area.spawn) return;
            var source = group[0];
            var route = source.waypoints.Where(point => point).ToArray();
            if (route.Length < 2) return;
            for (int i = group.Length; i < count; i++)
            {
                int offset = (i * route.Length / count) % route.Length;
                var sector = route.Skip(offset).Concat(route.Take(offset)).ToArray();
                if (i % 2 != 0) sector = sector.Take(1).Concat(sector.Skip(1).Reverse()).ToArray();
                var mark = sector[0];
                var patrol = Instantiate(source, mark.position, mark.rotation, source.transform.parent);
                patrol.name = (dog ? "Chó nghiệp vụ " : "Bảo vệ Campus ") + (i + 1);
                patrol.waypoints = sector;
                area.guards = area.guards.Append(patrol).ToArray();
            }
        }

        private bool Available => entry && entry.player && entry.Gadgets && entry.ui &&
            entry.ui.Mode == QuestModal.None && !entry.Gate.IsBlocked &&
            (entry.player.transform.position - transform.position).sqrMagnitude <= 2.25f;

        private void Update()
        {
            if (station is Station.None or Station.Countdown || !Available) return;
            if (openGuide)
            {
                openGuide = false;
                entry.ui.ShowInformation(SurvivalGuideTitle, SurvivalGuideBody);
                return;
            }
            if (station == Station.Card && entry.Gadgets.SecurityFlag(SecurityRoute.OfficeCard)) return;
            bool pickup = station == Station.Card;
            string prompt = pickup ? "F — Nhặt thẻ nhân viên" :
                station == Station.TeacherNote ? "E — Đọc mảnh giấy" : "E — " + name;
            UIInteractionPrompt.Show(this, prompt, entry.ui.Presentation, entry.player.transform);
            if (!entry.Gate.PlayerPressed(pickup ? "Pickup" : "Interact")) return;

            switch (station)
            {
                case Station.Card:
                    entry.Gadgets.MarkSecurity(SecurityRoute.OfficeCard);
                    entry.Gadgets.Feedback("Đã nhặt thẻ nhân viên Phòng Đào tạo.");
                    break;
                case Station.DeskList:
                    entry.ui.ShowInformation("SƠ ĐỒ CHỖ NGỒI A101", "Duy: bàn 4\nHạnh: bàn 9\nPhúc: bàn 2\nVân: bàn 6");
                    break;
                case Station.TeacherNote:
                    entry.ui.ShowInformation(TeacherNoteTitle, TeacherNoteBody);
                    if (SecurityRoute.CampusFix && entry.ui.Mode == QuestModal.Information)
                    {
                        entry.Gadgets.MarkSecurity(SecurityRoute.WarningRead);
                        entry.quests.Signal("clue:A101");
                        entry.ui.InvalidateJournal();
                    }
                    break;
                case Station.CameraLog:
                    entry.ui.ShowInformation("NHẬT KÝ CAMERA A102",
                        "08:16 • Bắt đầu ca Mạng.\n10:42 • Bắt đầu ca Hệ điều hành.\n\nGhép số phòng ca Mạng, chữ số hàng đơn vị phút của ca Mạng, rồi lặp lại với ca Hệ điều hành.");
                    break;
                case Station.Computer:
                    if (entry.Gadgets.SecurityFlag(SecurityRoute.LaserIntel))
                        entry.ui.ShowInformation(SecurityRoute.ClassroomFix ? SurvivalGuideTitle : "HỒ SƠ JACKAL",
                            SecurityRoute.ClassroomFix ? SurvivalGuideBody : SecurityRoute.Plan);
                    else entry.ui.ShowSecuritySafe(TryUnlockComputer, "MÁY TÍNH A102 — MẬT KHẨU 4 SỐ");
                    break;
            }
        }

        private bool TryUnlockComputer(string code)
        {
            if (code != "3682") return false;
            var gadgets = entry.Gadgets;
            gadgets.MarkSecurity(SecurityRoute.LaserIntel);
            gadgets.AddBattery();
            gadgets.ReadSecurityEvidence(SecurityRoute.NewCharacter ? MidnightCase.WarehouseNote : MidnightCase.DutyLog, transform.position);
            if (SecurityRoute.ClassroomFix) openGuide = true;
            gadgets.Feedback(SecurityRoute.ClassroomFix ? "Đã lưu hướng dẫn sinh tồn. Nhận một pin và trì hoãn thiết bị truy đuổi thêm 5 giây."
                : "Đã lưu sơ đồ laser và hồ sơ Jackal. Nhận một pin và trì hoãn Jackal thêm 5 giây.");
            return true;
        }

        private void OnGUI()
        {
            if (station != Station.Countdown || !entry.Gadgets || !entry.Gadgets.Alert ||
                entry.Gate.IsBlocked || Event.current.type != EventType.Repaint) return;
            timerStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            timerStyle.fontSize = Mathf.Clamp(Screen.height / 38, 16, 38);
            timerStyle.normal.textColor = new Color(1f, .32f, .24f);
            int seconds = Mathf.CeilToInt(entry.Gadgets.EscapeRemaining);
            GUI.Label(new Rect(Screen.width * .30f, Screen.height * .035f, Screen.width * .40f, Screen.height * .06f),
                $"PHONG TỎA T3  •  {seconds / 60:00}:{seconds % 60:00}", timerStyle);
        }
    }
}
