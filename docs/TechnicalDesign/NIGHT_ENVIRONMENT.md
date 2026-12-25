# T3, Campus và Phòng Đào tạo về đêm

Các Scene lưu trực tiếp hình học trang trí. Nhóm **Night art** chứa các cửa sổ mặt đứng, biển, đèn và vật dụng mới. Các mesh trang trí dùng primitive Unity với collider đã được bỏ. Hai mô hình nhân viên bảo vệ và chó nằm dưới gameplay root riêng của từng NPC. Script `PatrolVisualPose` chỉ xoay các khớp con, dùng tốc độ dịch chuyển thực tế, trạng thái tìm kiếm/cảnh giác và tín hiệu sủa từ `PatrolGuard`.

| Tài nguyên | Nguồn và quyền sử dụng |
|---|---|
| Các texture `Night_*.png` (128×128) và material URP Lit | Tạo riêng cho dự án bằng hàm tạo hạt, vân, mạch gạch và đường ron trong `T3NightArt.cs`. Không nhập texture từ bên thứ ba. |
| `T3Night.shader` và `Night_Sky.mat` | Shader bầu trời gradient và đĩa trăng viết cho dự án, sử dụng thư viện URP hiện có. |
| Bảo vệ, chó, khung cửa sổ và đạo cụ | Hình khối primitive có sẵn trong Unity, phối hình và màu riêng cho dự án. Chuyển động NPC là hoạt ảnh thủ tục, mỗi chi có một khớp. |
| `Floor01_Menu.png` | Render từ camera trong chính Scene Floor01 đã chỉnh sáng, dùng lại asset và GUID nền menu. |

Không có gói tải về hoặc yêu cầu attribution bên ngoài mới. Bản quyền của model Player và các tài nguyên có từ trước tiếp tục theo nguồn gốc của chúng. Công cụ authoring là công cụ một lần cho các Scene trước nâng cấp. Bản đã dựng có thể chỉnh trực tiếp trong Unity Editor.

Ảnh môi trường được render offscreen trong Editor. Nghiệm thu trực tiếp cần kiểm tra biển từ hai phía, độ dễ thấy của chìa khóa, chu kỳ bước chân, tầm nhìn khi theo đuổi và độ sáng trên màn hình mục tiêu.
