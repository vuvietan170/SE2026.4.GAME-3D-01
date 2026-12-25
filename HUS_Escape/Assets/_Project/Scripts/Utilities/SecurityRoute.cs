using System.Linq;
using HUSEscape.AI;
using HUSEscape.Quests;
using UnityEngine;

namespace HUSEscape.World
{
    internal static class SecurityRoute
    {
        internal static bool Active =>
#if HUS_V45_1
            true;
#else
            false;
#endif
        internal static bool Revised =>
#if HUS_V45_1B
            true;
#else
            false;
#endif
        internal static bool Survival =>
#if HUS_V45_2
            true;
#else
            false;
#endif
        internal static bool Polish =>
#if HUS_V45_3
            true;
#else
            false;
#endif
        internal static bool NewCharacter =>
#if HUS_V45_4
            true;
#else
            false;
#endif
        internal static bool ClassroomFix =>
#if HUS_V45_4A
            true;
#else
            false;
#endif
        internal static bool CampusFix =>
#if HUS_V45_4B
            true;
#else
            false;
#endif
        internal static bool CharacterPolish =>
#if HUS_V45_4C
            true;
#else
            false;
#endif
        internal static bool CloseCapture =>
#if HUS_V45_4D
            true;
#else
            false;
#endif
        internal static int BeamCount => Survival ? 5 : 3;
        internal static int BeamMask => (1 << BeamCount) - 1;
        internal const int OfficeCard = 8;
        internal const int WarningRead = 32;
        internal const int LaserIntel = 16;
        internal const string GateKey = "Key_CampusGate";

        internal const string Warning = "Nếu bạn đọc được những dòng này, chắc đồng hồ đã qua 12 giờ.\n\n"
            + "Đừng tin bảo vệ. Tôi đã thử cầu cứu ông ta và suýt không thoát được.\n\n"
            + "Đừng chạy nếu chưa bị phát hiện. Ông ta nghe được tiếng bước chân.\n\n"
            + "Tôi để sơ đồ an ninh ở A102. Hãy tìm nó trước khi lên tầng hai.";
        internal const string Plan = "Sơ đồ của Linh • Tắt giám sát ở phòng trực tầng 2. "
            + "Khom dưới tia cao, nhảy qua tia sát sàn, đợi tia cuối tắt. "
            + "Chìa cửa sân ở kho tầng 3. Rút chìa sẽ đánh thức thiết bị truy đuổi.";
        internal const string OfficeNotice = "Ghi chú bàn làm việc: Két dùng ngày rồi tháng của sự cố ghi trên hồ sơ. Mỗi phần dùng hai chữ số.";
        internal const string OfficeRecord = "Hồ sơ nội bộ • Linh, báo mất liên lạc đêm 17 tháng 11 sau khi khiếu nại về thử nghiệm khóa cửa lúc nửa đêm.";
        internal static bool ReadOfficeCode(string code) => code == "1711";
        internal static bool Laser(T3Hazard.Kind kind) => kind is T3Hazard.Kind.Laser or T3Hazard.Kind.SweepingLaser
            or T3Hazard.Kind.PulseLaser;
        internal static float EscapeTime(int difficulty) => Survival ?
            (difficulty == 1 ? 90 : difficulty == 2 ? 45 : 60) : difficulty == 1 ? 180 : difficulty == 2 ? 90 : 120;

        internal static void AddCampusPatrol(JourneySceneEntry entry)
        {
            if (!Active || !entry.isCampus) return;
            if (Survival) { SecuritySurvival.AddPatrols(entry); return; }
            if (entry.guards.Count(g=>g && !g.IsDog)>=2) return;
            var original=entry.guards.FirstOrDefault(g=>g && !g.IsDog);
            if (!original || original.waypoints.Length<3) return;
            var alternate=original.waypoints.Where(point=>point).Reverse().ToArray();
            if (alternate.Length<3) return;
            var mark=alternate.OrderByDescending(point=>(point.position-entry.spawn.position).sqrMagnitude).First();
            var guard=Object.Instantiate(original,mark.position,mark.rotation,original.transform.parent);
            guard.name="Bảo vệ tuần tra vòng ngoài";
            guard.waypoints=alternate;
            entry.guards=entry.guards.Append(guard).ToArray();
            foreach (var patrol in entry.guards.Where(g=>g && !g.IsDog))
            {
                var light=new GameObject("Đèn tuần tra").AddComponent<Light>();
                light.transform.SetParent(patrol.transform,false);
                light.transform.localPosition=new Vector3(.22f,1.28f,.35f);
                light.type=LightType.Spot; light.range=11; light.spotAngle=33; light.intensity=4;
                light.color=new Color(.82f,.90f,1); light.shadows=LightShadows.None;
            }
        }

        internal static void Bind(JourneySceneEntry entry)
        {
            if (!Active) return;
            if (CharacterPolish) PlayerAppearance454C.Apply(entry);
            else if (CampusFix) CampusExitPolish.MattePlayer(entry);
            if (ClassroomFix && entry.viewCamera)
            {
                var fill = entry.viewCamera.transform.Find("V44.3 • Readable silhouette");
                if (fill) fill.gameObject.SetActive(false);
            }
            if (Revised && !entry.isCampus && !entry.isTrainingOffice) UseSecurityNavigation(entry);
            foreach (var root in entry.gameObject.scene.GetRootGameObjects())
            {
                foreach (var mark in root.GetComponentsInChildren<Transform>(true))
                    if (mark.name=="Camera an ninh T2" && !mark.GetComponent<SecurityCameraWatch>())
                        mark.gameObject.AddComponent<SecurityCameraWatch>().Bind(entry);
                foreach (var director in root.GetComponentsInChildren<HorrorDirector>(true)) director.enabled=false;
                foreach (var effect in root.GetComponentsInChildren<AfterHoursEncounter>(true))
                { effect.InterruptPresentation(true); effect.enabled=false; }
                foreach (var effect in root.GetComponentsInChildren<MidnightEvent>(true))
                { effect.InterruptPresentation(true); effect.enabled=false; }
                foreach (var item in root.GetComponentsInChildren<CodeLockCabinet>(true))
                {
                    item.enabled = Survival;
                    if (Survival) item.ConfigureSecurityLock(entry);
                }
                foreach (var item in root.GetComponentsInChildren<SequenceLockPanel>(true)) item.enabled=false;
                foreach (var item in root.GetComponentsInChildren<LabInteractable>(true)) item.enabled=false;
                foreach (var note in root.GetComponentsInChildren<ClueNote>(true))
                    {
                    note.enabled = note.EventId == "clue:A102:A" || !NewCharacter && note.EventId == "clue:A101";
                    if (NewCharacter && note.EventId == "clue:A101")
                        note.gameObject.SetActive(false);
                    if (Polish && !NewCharacter && note.EventId == "clue:A101")
                        note.transform.position = new Vector3(13.05f, 1.06f, 11.38f);
                }
                foreach (var item in root.GetComponentsInChildren<CampusDiscovery>(true)) item.enabled=false;
                foreach (var item in root.GetComponentsInChildren<T3Station>(true))
                    if (item.role is T3Station.Role.Card or T3Station.Role.ServerButton or
                        T3Station.Role.StairTerminal or T3Station.Role.Breaker or T3Station.Role.Information)
                        item.gameObject.SetActive(false);
                foreach (var hazard in root.GetComponentsInChildren<T3Hazard>(true))
                {
                    if (hazard.kind is T3Hazard.Kind.Landing or T3Hazard.Kind.Void) continue;
                    if (!Laser(hazard.kind) || hazard.transform.position.x < -35)
                    { hazard.gameObject.SetActive(false); continue; }
                    if (hazard.kind==T3Hazard.Kind.SweepingLaser)
                    {
                        hazard.kind=T3Hazard.Kind.Laser;
                        var beam=hazard.transform.position;
                        beam.y=5.96f;
                        hazard.transform.position=beam;
                    }
                    if (Revised) hazard.gameObject.SetActive(true);
                }
                if (Revised)
                    foreach (var robot in root.GetComponentsInChildren<T3SecurityRobot>(true))
                        robot.gameObject.SetActive(true);
                foreach (var station in root.GetComponentsInChildren<T3Station>(true))
                    if (station.role == T3Station.Role.Archive)
                    {
                        station.label="Lấy chìa khóa cửa sân · Kích hoạt phong tỏa";
                        SecurityKeyVisual.Apply(station.gameObject);
                        var key=station.transform.Find("V45.1 Metal key");
                        if(key) key.gameObject.SetActive(entry.Gadgets.Stage != 6);
                    }
                if (Revised)
                {
                    foreach (string name in new[] { "Tủ server 0", "Tủ server 1", "Tủ server 2" })
                        foreach (var marker in root.GetComponentsInChildren<Transform>(true))
                            if (marker.name == name) marker.gameObject.SetActive(false);
                }
                foreach (var item in root.GetComponentsInChildren<T3Exploration>(true))
                    item.closetPresence = null;
            }

            if (!entry.isCampus && !entry.isTrainingOffice && entry.Gadgets && entry.Gadgets.prologue)
            {
                var latch=entry.Gadgets.prologue.exitInside;
                foreach (var root in entry.gameObject.scene.GetRootGameObjects())
                    foreach (var pickup in root.GetComponentsInChildren<PickupItem>(true))
                    {
                        if (pickup.ItemId == "Key_Lab" && latch)
                            pickup.transform.position = Survival
                                ? SecuritySurvival.LabKeyPosition(entry, latch)
                                : latch.position + new Vector3(.36f,.05f,-.56f);
                        if (!Polish || pickup.ItemId != "Key_A102")
                            pickup.RestoreState(entry.inventory.HasItem(pickup.ItemId),true);
                        SecurityKeyVisual.Apply(pickup.gameObject);
                    }
            }
            if (Revised && !entry.isCampus && !entry.isTrainingOffice && entry.Gadgets)
            {
                if (Polish) SecurityV453.PreparePassageArt(entry.Gadgets, ClassroomFix);
                SecurityPassage.Bind(entry.Gadgets);
            }
            if (Survival) SecuritySurvival.Bind(entry);
            if (entry.isCampus)
            {
                var guard=entry.guards.FirstOrDefault(g=>g && !g.IsDog);
                if (!CampusFix && guard && entry.Gadgets && !entry.Gadgets.SecurityFlag(4))
                {
                    entry.Gadgets.MarkSecurity(4);
                    guard.ReceiveAlarm(entry.spawn.position);
                }
            }
        }

        private static void UseSecurityNavigation(JourneySceneEntry entry)
        {
            var mesh=Resources.Load<UnityEngine.AI.NavMeshData>(ClassroomFix ? "SecurityV451B/T3Navigation454A" :
                Polish ? "SecurityV451B/T3Navigation453" : "SecurityV451B/T3Navigation");
            if (!mesh) { Debug.LogError("[V45.1B security] Missing three-floor navigation data."); return; }
            var holder=entry.gameObject.scene.GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<PatrolNavigation>(true)).FirstOrDefault();
            if (holder && holder.data!=mesh)
            {
                holder.enabled=false;
                holder.data=mesh;
                holder.enabled=true;
            }
        }

        internal static string Objective(JourneySceneEntry entry)
        {
            var state=entry.Gadgets;
            if (entry.isTrainingOffice)
                return state.SecurityFlag(1) ? "Mang chìa khóa ra cổng Tây Bắc." :
                    CampusFix ? "Phòng Đào tạo · Lấy chìa khóa cổng trong két." : "Đọc hồ sơ và ghi chú, sau đó mở két bảo mật.";
            if (entry.isCampus)
                return state.SecurityFlag(1) ? "Dùng chìa khóa tại cổng Tây Bắc." :
                    Survival && !CampusFix && !state.SecurityFlag(OfficeCard) ? "Tìm thẻ nhân viên tại chốt bảo vệ cạnh nhà xe." :
                    "Đến Phòng Đào tạo lấy chìa khóa cổng.";
            if (state.Stage == 6 && Polish)
                return "Xuống tầng 1, vượt lại laser và dùng chìa khóa tại cửa ra sân.";
            if (state.Stage == 6)
                return $"PHONG TỎA · {Mathf.CeilToInt(state.EscapeRemaining)} giây\nXuống tầng 1, dùng chìa khóa tại cửa ra sân.";
            if (state.Stage == 4) return "Tầng 3 · Tìm chìa khóa cửa sân trong kho an ninh.";
            if (state.Stage == 2) return Survival ? "Tầng 2 · Vượt năm đoạn laser và đi thẳng lên tầng 3."
                : "Tầng 2 · Vượt ba đoạn laser rồi dùng cầu thang.";
            if (NewCharacter)
            {
                if (!entry.inventory.HasItem("Key_Lab")) return "LAB · Lấy chìa khóa trên tường cạnh cầu dao (F).";
                if (!entry.floorSave || !entry.floorSave.IsDoorUnlocked("Key_Lab")) return "LAB · Mở cửa bằng chìa khóa (E).";
                if (!entry.inventory.HasItem("Key_A101")) return "Tầng 1 · Tìm chìa khóa A101 tại bàn trực.";
                if (!entry.quests.HasObserved("room:A101")) return "Tầng 1 · Mở cửa và khám phá A101.";
                if (CampusFix && !entry.inventory.HasItem("Key_A102") && !state.SecurityFlag(WarningRead))
                    return "A101 · Đọc mảnh giấy cảnh báo trên bàn giáo viên (E).";
                if (!entry.inventory.HasItem("Key_A102") || (state.StoryEvidence & MidnightCase.DutyLog) == 0)
                    return "A101 · Trả lời câu hỏi trên tủ, lấy chìa A102 và hồ sơ bên trong.";
                if (!entry.quests.HasObserved("room:A102")) return "Tầng 1 · Dùng chìa khóa mở A102.";
                if (!state.SecurityFlag(LaserIntel)) return "A102 · Mở máy tính để thu thập bằng chứng thứ hai.";
                return state.Floor >= 2 ? "Tầng 2 · Tắt camera ở phòng trực."
                    : "Tầng 1 · Tránh bảo vệ và tìm cầu thang lên tầng 2.";
            }
            if (Survival)
            {
                if (!entry.inventory.HasItem("Key_Lab")) return "LAB · Tìm chìa trên móc tường cạnh cầu dao (F).";
                if (!entry.quests.HasObserved("room:LAB")) return "LAB · Dùng chìa khóa mở cửa (E).";
                return state.Floor >= 2 ? "Tầng 2 · Tắt camera ở phòng trực."
                    : "Tầng 1 · Tìm cầu thang. Có thể khám phá A101 và A102 để thu thập bằng chứng.";
            }
            return entry.inventory.HasItem("Key_Lab") ? "Mở cửa LAB, lên tầng 2 và tắt camera tại phòng trực."
                : "00:00 · Nhặt chìa khóa trên móc cạnh cửa LAB (F).";
        }
    }
}
