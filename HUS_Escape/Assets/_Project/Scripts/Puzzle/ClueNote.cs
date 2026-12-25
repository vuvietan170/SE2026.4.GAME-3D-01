using UnityEngine;
namespace HUSEscape.Quests
{
    /// <summary>Readable scene clue; emits a fact without becoming an inventory item.</summary>
    public sealed class ClueNote : MonoBehaviour
    {
        [SerializeField, TextArea(3, 8)] private string content = "Mã tủ là năm thành lập của một câu lạc bộ giả định: 2018.";
        [SerializeField] private string eventId = "clue:A101";
        [SerializeField] private string title = "MANH MỐI A101";
        [SerializeField, Min(.1f)] private float interactionDistance = 1.6f;
        public string Content => HUSEscape.World.SecurityRoute.Polish && eventId == "clue:A101" ?
            "BIÊN BẢN SỰ CỐ • MẤT ĐIỆN TỪ 23:30 ĐẾN 00:30\n\nGhi chú của Linh: Đêm hôm ấy, từng khu vực lần lượt mất điện. Đồng hồ đã ngừng chạy, nhưng chúng vẫn nhớ chuyện gì xảy ra. Hãy lấy chữ số cuối của số phút, theo thứ tự từ nơi mất điện đầu tiên đến cuối cùng." :
            HUSEscape.World.SecurityRoute.Survival && eventId == "clue:A101" ?
            "Danh sách sinh viên mất tích: Duy (17/11), Vân (03/11), Hạnh (22/11), Phúc (09/11).\n\nĐọc số bàn của từng bạn theo ngày mất tích, từ sớm đến muộn." :
            HUSEscape.World.SecurityRoute.Survival && eventId == "clue:A102:A" ?
            "Thời khóa biểu: ca Mạng ở phòng 3, ca Hệ điều hành ở phòng 8.\n\nMật khẩu dùng số phòng của từng ca và phút bắt đầu theo nhật ký camera." :
            HUSEscape.World.SecurityRoute.Active ? eventId == "clue:A101" ? HUSEscape.World.SecurityRoute.Warning : HUSEscape.World.SecurityRoute.Plan : content;
        public string Title => HUSEscape.World.SecurityRoute.Polish && eventId == "clue:A101" ? "BIÊN BẢN SỰ CỐ VÀ GHI CHÚ CỦA LINH" :
            HUSEscape.World.SecurityRoute.Survival ?
            (eventId == "clue:A101" ? "DANH SÁCH SINH VIÊN MẤT TÍCH" : "THỜI KHÓA BIỂU A102") :
            HUSEscape.World.SecurityRoute.Active ? eventId == "clue:A101" ? "LỜI CẢNH BÁO CỦA LINH" : "SƠ ĐỒ AN NINH CỦA LINH" : title;
        public string EventId => eventId;
        public bool IsNear(Transform player) => isActiveAndEnabled && Vector3.Distance(player.position, transform.position) <= interactionDistance;
        /// <summary>Marks this clue read; repeated reads do not repeat quest completion.</summary>
        public void Read(QuestManager quests) => quests.Signal(eventId);
    }
}
