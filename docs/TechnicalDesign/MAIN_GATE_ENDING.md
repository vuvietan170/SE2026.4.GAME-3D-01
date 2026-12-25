# Phase16 Main Gate — historical implementation record

Phase17 candidate preserves geometry, collider zones and GUID below; the Information-modal ending is superseded by dev JourneyOutcome.Won with authoritative threat checks in JourneySession.TryEscape. Closing Victory no longer resumes ordinary play. Old 8-check evidence is historical, not a Phase17 PASS. See MVP_ESCAPE_LOOP.md and Phase17Evidence for current validation.

# Main Gate & prototype ending

Main Gate nằm trong Campus, phía Tây Bắc: tâm cổng X=-12, Z=62.05.
Đường đi bộ phía Tây được nối tới cổng; vùng thoát ngoài cổng tại X=-12,
Z=63.5..66.5. Hàng rào Bắc được chia đúng lối mở 6 m và nối tới trụ cổng;
vùng ngoài có nền và ranh giới riêng đến Z=68. Chốt bảo vệ, thanh chắn nâng
sẵn, bồn cây và vật che là prototype có Collider cần thiết.

Tái sử dụng bảo vệ và bốn waypoint cũ, chuyển tới vòng X=-10..-6,
Z=48..56; không thêm NPC hay sửa logic AI. Vật che ở (-8,52), trong lòng
vòng tuần tra. Chó và các điểm khám phá Campus giữ nguyên.

Sau xác nhận máy tính Office, dùng E tại cửa sảnh trở lại Campus như cũ.
Quest HUD chỉ hướng tới cổng. E trong vùng thoát chỉ mở màn hoàn thành khi:
- Snapshot LAB/Floor 01 và 17 mục tiêu đã hoàn thành.
- Ba khám phá Campus và ba thông tin Office, gồm office:computer, đã ghi nhận.
- Không tải Scene, mở Inventory hoặc modal khác.
- Không NPC Alert trong vùng kiểm soát cổng; NPC đang thấy Player cũng chặn.

Mất dấu và hết Alert cho phép thử lại. Màn hoàn thành dùng ShowInformation
và input gate hiện có; Esc/Đóng trở lại chơi. Không Application.Quit, Game Over,
thưởng, tự chuyển Scene hoặc autosave. Đây là màn trình bày có thể mở lại,
không phải một trạng thái hoàn thành mới lưu riêng.

F5 lưu Campus thủ công như cũ; chỉ mở rộng giới hạn vị trí Campus tới Z=68
để Continue được vùng ngoài cổng. Schema/version/ba tên slot không đổi.
Continue không tự bật màn kết thúc; tiến độ Office còn nguyên, có thể nhấn E lại.

Kiểm thử Unity 6000.6.5f1: tám kiểm tra nhỏ qua Play Mode trên bản D cùng Assets
bàn giao; không chạy lại suite cũ. Log tại
`D:/Game3D-01/TempTests/MainGate_20261113/FinalFocusedTests/`.
Bao gồm quay về từ Office bằng E, chặn thiếu tiến độ, WASD qua lối cổng,
Alert thật, vật che làm mất dấu, E/Esc kết thúc, Save/Continue tại ngoài cổng
và không ghi tự động/nhân đôi actor/lỗi runtime mới. Probe tạo vật che tạm
chỉ trong Play Mode, không lưu vào Scene. Nghiệm thu hình ảnh, độ khó stealth
và cảm giác camera do người dùng thực hiện. Lỗi Editor Search cũ không sửa.
