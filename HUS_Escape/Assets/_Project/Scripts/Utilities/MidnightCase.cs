using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HUSEscape.World
{
    internal enum MidnightEnding { None, Good, Normal, Bad }

    internal static class MidnightCase
    {
        internal const int DutyLog = 1, WarehouseNote = 2, CompleteEvidence = DutyLog | WarehouseNote;
        internal const int Lab = 1, Archive = 2, Campus = 4, Office = 8, Apparition = 16, Guard = 32, Last = 63;
        internal const string DutyText = "Sổ trực, 00:00 • Chú bảo vệ ghi đã đưa nữ sinh cuối cùng ra cổng. "
            + "Ở dòng ngay dưới, một nét chữ giống hệt ghi: “Chưa ai ra cả.” Chó nghiệp vụ dừng trước cửa LAB, không chịu bước vào.";
        internal const string WarehouseText = "Phiếu đính chính • Hồ sơ 18-07: ô xác nhận ra cổng bỏ trống. "
            + "Có lời nhắn viết vội: “So sánh bản gốc với bản trên máy. Đừng xác nhận thay mình.”";
        internal const string OfficeNotice = "Thông báo lưu trữ • Biên bản trực và danh sách sinh viên phải được đối chiếu trước khi chốt sổ. "
            + "Phiếu đính chính của hồ sơ 18-07 vẫn đang chờ xác minh.";
        internal const string OfficeDocument = "Hồ sơ 18-07 • Lời trình bày: nữ sinh trở lại LAB lấy đồ. Bản giấy không có chữ ký ra cổng. "
            + "Bản điện tử lại báo đã hoàn tất. Trang bổ sung bị rút khỏi bìa.";
        internal const string OfficeComputer = "Email nháp — Gửi bộ phận lưu trữ\n"
            + "“Đính kèm bản đối chiếu, xin để nguyên hai bản. Đừng dùng tài khoản trực để ký thay.”\n\n"
            + "Trạng thái: chưa gửi. Điện thoại báo mất sóng. Cổng Tây Bắc có sóng ngoài hàng rào.";
        internal const string GateTitle = "CỔNG TÂY BẮC";
        internal const string Credits = "HUS ESCAPE · Nhóm SE2026.4.GAME-3D-01\n"
            + "Thiết kế, lập trình, mỹ thuật và âm thanh: nhóm HUS Escape\n\n"
            + "VALID · UCF / Google (MIT)\n"
            + "Invector Basic Locomotion · Invector\n"
            + "Principal Evil Free · RetroStyle Games\n"
            + "Everyday Actions 2 · Anderson Rohr\n"
            + "Bước chân · GboxMikeFozzy (CC0)\n"
            + "Tiếng chó · kwahmah_02 (CC0)\n"
            + "Âm thanh cửa · StarNinjas, sinny (CC0)\n"
            + "Xem Credits.txt cạnh bản Windows để biết nguồn và ghi công.";

        internal static string Name(MidnightEnding ending) => ending switch
        {
            MidnightEnding.Good => "Kết thúc tốt · Hồ sơ được giữ",
            MidnightEnding.Bad => "Kết thúc xấu · Người trực thay",
            _ => "Kết thúc thường · Qua cổng"
        };

        internal static string Notebook(int evidence)
        {
            var builder = new StringBuilder();
            if ((evidence & DutyLog) != 0) builder.AppendLine(DutyText).AppendLine();
            if ((evidence & WarehouseNote) != 0) builder.AppendLine(WarehouseText).AppendLine();
            return builder.ToString();
        }

        internal static int ReadUnlocks(string root)
        {
            try
            {
                return int.TryParse(File.ReadAllText(Path.Combine(root, "midnight-endings.txt")), out int flags)
                    ? flags & 7 : 0;
            }
            catch (IOException) { return 0; }
            catch (UnauthorizedAccessException) { return 0; }
        }

        internal static void Unlock(string root, MidnightEnding ending)
        {
            try
            {
                Directory.CreateDirectory(root);
                string path = Path.Combine(root, "midnight-endings.txt");
                string temporary = path + ".writing";
                File.WriteAllText(temporary, (ReadUnlocks(root) | 1 << ((int)ending - 1)).ToString());
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            { Debug.LogWarning("[V44.7 story] Ending could not be saved: " + error.Message); }
        }

        internal static string UnlockedNames(int flags)
        {
            var names = new StringBuilder();
            for (int i = 0; i < 3; i++)
                if ((flags & (1 << i)) != 0)
                    names.Append(names.Length == 0 ? "" : " / ").Append(Name((MidnightEnding)(i + 1)).Split('·')[0].Trim());
            return names.Length == 0 ? "Chưa có" : names.ToString();
        }
    }
}
