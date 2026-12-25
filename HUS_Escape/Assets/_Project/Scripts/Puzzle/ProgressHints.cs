using HUSEscape.World;

namespace HUSEscape.Quests
{
    internal static class ProgressHints
    {
        internal static (string nudge,string location) For(QuestManager quests,T3Expansion t3,JourneySession journey)
        {
            if (t3 && t3.InPrologue)
                return ("Nghe thông báo và để ý các thiết bị vừa tự bật trong phòng.",
                    "Kiểm tra thiết bị đang có dấu hiệu bất thường trước khi tìm lối ra hành lang.");
            if (journey && journey.IsTrainingOffice)
                return quests.OfficeIndex switch
                {
                    0 => ("Văn phòng có bảng thông báo dành cho sinh viên.","Kiểm tra bảng thông báo trong sảnh tiếp nhận."),
                    1 => ("Quầy tiếp nhận còn giữ giấy tờ của ca trực.","Tìm tài liệu trên quầy và nhấn F để đọc."),
                    2 => ("Thông tin đường ra nằm trong hệ thống của Phòng Đào tạo.","Đến máy tính của nhân viên sau khi đã đọc giấy tờ và bảng thông báo."),
                    _ => ("Hồ sơ đã đủ. Cổng nằm ở phía Tây Bắc Campus.","Ra qua cửa sảnh, vòng về Campus rồi chờ ca tuần đi qua trước khi tiếp cận cổng.")
                };
            if (journey && journey.IsCampus)
            {
                if (quests.OfficeIndex>=3) return ("Cổng chính mở khi đã xác nhận đường thoát.","Cổng nằm phía Tây Bắc. Hãy khuất tầm nhìn nếu đang bị phát hiện.");
                return quests.CampusIndex switch
                {
                    0 => ("Đừng đi vòng ra rìa sân khi chưa có thông tin.","Kiểm tra khu gần biển sơ đồ phía trước T3."),
                    1 => ("Biển sơ đồ cho biết vị trí các tòa nhà.","Đứng trước biển sơ đồ Campus và nhấn E."),
                    2 => ("Tìm chỉ dẫn hành chính thay vì đoán cửa.","Đọc biển chỉ hướng Phòng Đào tạo phía Đông Bắc."),
                    _ => ("Đã biết đường đến Phòng Đào tạo.","Tiếp cận cửa tòa hành chính phía Đông Bắc và nhấn E.")
                };
            }
            if (t3 && quests.IsComplete)
                return t3.Stage switch
                {
                    0 => ("Tấm thẻ mở lối lên tầng 2 nằm trước khi ra sảnh.","Tìm thẻ ở sảnh thoát T3, rồi đến cửa thang bộ."),
                    1 => ("Camera dùng nguồn riêng với hành lang.","Tìm hộp nguồn trong phòng trực tầng 2. Đọc nhãn thiết bị trước khi thao tác."),
                    2 => ("Phiếu bảo trì mô tả thứ tự khởi động các máy.","Đối chiếu tên trên phiếu với nhãn từng máy trong phòng server, rồi thao tác theo thứ tự."),
                    3 => ("Đồng bộ server mới chỉ hoàn tất phần xác thực.","Đến terminal bàn giao để cấp quyền cho cửa thang tầng 3."),
                    4 => ("Kho dữ liệu nằm sau lối kỹ thuật chưa có điện.","Tìm cầu dao kỹ thuật trước kho, tránh đứng ở giữa lối bảo trì."),
                    5 => ("Nguồn kho đã hoạt động, cần xác nhận bản sao.","Đến bàn thiết bị trong kho sau hành lang kỹ thuật."),
                    _ => ("Đã có bản sao. Điểm ra nằm ở tầng trệt.","Theo biển lối kỹ thuật xuống thang bộ rồi đến cửa sảnh T3.")
                };
            if (quests.CurrentIndex >= quests.Definitions.Count) return default;
            return quests.Definitions[quests.CurrentIndex].CompletionEvent switch
            {
                "item:Key_A101" => ("Tìm chìa quanh tuyến cửa lớp và bàn trực.","Quan sát mặt bàn hoặc bệ sát hành lang gần A101; nhấn F khi có prompt."),
                "room:A101" => ("Hãy tìm biển phòng A101.","Dùng chìa ở cửa A101 rồi bước hẳn qua ngưỡng cửa."),
                "clue:A101" => ("Trong lớp có ghi chú liên quan đến mật mã.","Tìm giấy ghi chú cạnh bàn hoặc tủ và dùng F để đọc."),
                "cabinet:A101" => ("Mật mã nằm trong ghi chú đã đọc.","Mở Nhật ký bằng J, xem manh mối A101 và tìm đủ bốn chữ số trước khi nhập."),
                "item:Key_A102" => ("Giải tủ khóa chỉ mở ra phần thưởng.","Nhặt chìa A102 trong hoặc cạnh tủ vừa mở bằng F."),
                "room:A102" => ("Mang chìa tới lớp A102.","Mở cửa rồi bước vào lớp để ghi nhận khám phá."),
                "clue:A102:A" or "clue:A102:B" or "clue:A102:C" => ("Các phiếu trong phòng ghi những sự kiện khác nhau.","Xem các điểm ghi dấu A/B/C trong lớp, đọc đủ phiếu và kiểm tra Nhật ký."),
                "sequence:A102" => ("Thứ tự trong nhật ký được suy ra từ mốc thời gian.","So các năm trên ba phiếu theo yêu cầu của bảng điều khiển, rồi chọn các ký hiệu tương ứng."),
                "item:Key_Lab" => ("Chìa dự phòng xuất hiện sau khi bảng điều khiển chấp nhận trình tự.","Kiểm tra hộc hoặc giá bên bảng điều khiển vừa mở."),
                "room:LAB" => ("Chìa vừa nhặt mở phòng máy.","Theo biển phòng máy và đi vào sau khi mở khóa."),
                "lab:inspect" => ("Máy trung tâm trong LAB lưu tình trạng thiết bị.","Đọc trạng thái trước khi bật nguồn hoặc thao tác các trạm."),
                "lab:power" => ("Các trạm cần nguồn dự phòng trước.","Tìm cầu dao hoặc bảng nguồn trong LAB và kiểm tra trạng thái bật."),
                "lab:connected" => ("Các trạm cần được kết nối theo hướng dẫn tại chỗ.","Đối chiếu ký hiệu trên bảng hướng dẫn của LAB với các trạm, rồi thao tác từng trạm."),
                "lab:data" => ("Máy chủ chỉ xác nhận dữ liệu khi kết nối đã thiết lập.","Quay lại điểm lấy dữ liệu sau khi hoàn thành chỉ dẫn kết nối."),
                "lab:complete" => ("Trạng thái LAB vẫn cần người chơi xác nhận.","Mở lại bảng trạng thái LAB và xác nhận khi nguồn, kết nối và dữ liệu đều sẵn sàng."),
                _ => default
            };
        }
    }
}
