using HUSEscape.World;
using UnityEngine;

namespace HUSEscape.Quests
{
    /// <summary>Three small discovery points, sharing the existing quest facts and information modal.</summary>
    [DefaultExecutionOrder(-9100)]
    public sealed class OfficeDiscovery : MonoBehaviour
    {
        public JourneySceneEntry entry;
        public string fact, title;
        [TextArea(3,8)] public string content;
        public bool useF;
        private int wrongAttempts;
        public float radius = 1.8f;
        private bool Near => entry != null && entry.player != null && Vector3.Distance(transform.position,entry.player.transform.position) < radius;
        private bool Available => Near && entry.Session != null && !entry.Session.IsLoading && !entry.Gate.IsBlocked && !entry.player.GetComponent<InventoryUI>().IsOpen;
        private bool Selected => InteractionSelection.IsNearest(this, entry.player.transform, p => p.gameObject.scene == gameObject.scene && p.Available, false);
        private void Update()
        {
            if (!Available || !Selected || !entry.Gate.PlayerPressed(useF ? "Pickup" : "Interact")) return;
            if (SecurityRoute.Active)
            {
                if (fact == "office:computer")
                {
                    if (entry.Gadgets.SecurityFlag(1)) entry.ui.ShowInformation("KÉT ĐÃ MỞ","Chìa khóa cổng và bản điều tra đã được lấy.");
                    else if (SecurityRoute.CampusFix) GrantGateKey();
                    else entry.ui.ShowSecuritySafe(code =>
                    {
                        if (!SecurityRoute.ReadOfficeCode(code))
                        {
                            if (code.Length == 4 && ++wrongAttempts % 3 == 0)
                            {
                                var thud=Resources.Load<AudioClip>("V40Audio/Door_Locked");
                                if (thud) AudioSource.PlayClipAtPoint(thud,transform.position,.78f);
                                foreach (var guard in entry.guards)
                                    if (guard) guard.ReceiveAlarm(transform.position);
                            }
                            return false;
                        }
                        return GrantGateKey();
                    });
                    return;
                }
                entry.quests.Signal(fact);
                entry.ui.ShowInformation(title, fact == "office:notice" ? SecurityRoute.OfficeNotice : SecurityRoute.OfficeRecord);
                return;
            }
            if (fact == "office:computer" && (!entry.quests.HasObserved("office:notice") || !entry.quests.HasObserved("office:document")))
            { entry.ui.ShowInformation(title,"Hãy khảo sát bảng thông báo và đọc tài liệu hành chính trước khi xác nhận tuyến đường."); return; }
            bool first = entry.quests.Signal(fact);
            string supplemental = fact switch
            {
                "office:notice" => MidnightCase.OfficeNotice,
                "office:document" => MidnightCase.OfficeDocument,
                "office:computer" => MidnightCase.OfficeComputer,
                _ => null
            };
            entry.ui.ShowInformation(title, supplemental == null ? content : content + "\n\n" + supplemental);
            if (first && fact == "office:computer")
                entry.Session.RequestStoryShot(MidnightCase.Office, transform.position + Vector3.up * .4f);
        }
        private bool GrantGateKey()
        {
            if (SecurityRoute.Revised && !entry.inventory.HasItem(SecurityRoute.GateKey) &&
                !entry.inventory.AddItem(SecurityRoute.GateKey))
            {
                entry.ui.StoryNotice("Túi đồ đã đầy. Hãy chừa chỗ cho chìa khóa cổng.");
                return false;
            }
            entry.Gadgets.MarkSecurity(1);
            entry.ui.StoryNotice("Đã lấy chìa khóa cổng và bằng chứng về Linh.");
            if (SecurityRoute.Revised) Debug.Log("[V45.1B security] Office safe opened; gate key awarded.");
            return true;
        }

        private void OnGUI()
        {
            if (!Available || !Selected) return;
            string prompt = (useF ? "F — " : "E — ") + (SecurityRoute.Active && fact=="office:computer" ? SecurityRoute.CampusFix ? (entry.Gadgets.SecurityFlag(1) ? "Xem két sắt" : "Lấy chìa khóa cổng") : "Nhập mã két bảo mật" : title);
            if (UIInteractionPrompt.Show(this, prompt, entry.ui.Presentation, entry.player.transform)) return;
            GUI.Box(new Rect(Screen.width*.25f,Screen.height*.84f,Screen.width*.5f,60),prompt);
        }
    }
}
