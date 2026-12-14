# V27 — Nhân vật, thiết bị và môi trường

## Asset đã tích hợp

| Asset | Phạm vi dùng | Nguồn và giấy phép |
| --- | --- | --- |
| German Shepherd 3D Dog Model | Thay mesh chó Campus. Dùng các clip Idle, Walk, Run trên rig Generic. Giữ PatrolGuard, collider, báo động và logic chuyển trạng thái hiện có. | RetroStyle Games. Gói `RSG_DogsPack_GermanShepherd_FBX.zip` khoảng 18 MB, dùng được trong game cá nhân và thương mại. Điều khoản giới hạn phân phối lại file asset. [Nguồn FBX và điều khoản](https://retrostylegames.itch.io/german-shepherd-3d-dog-model-free) |
| Drink Can — Original Drink Vessel | Thay hình lon nước tại điểm nhặt và trên tay khi uống. Chuyển GLB sang OBJ, giữ thân lon, miệng, khoen và ba bề mặt. | Innerscene, CC0. GLB 165 KB. [Nguồn và hình tham chiếu](https://www.innerscene.com/tools/library/3d-parts/drink-can-original-drink-vessel-c636c4a2) |
| Concrete Road Barrier 02 | Hai đoạn rào cạnh cổng Campus, có 5 LOD từ model gốc và texture 1K. Collider của vách nấp giữ nguyên. | Amal Kumar, Poly Haven, CC0. [Nguồn và hình tham chiếu](https://polyhaven.com/a/concrete_road_barrier_02) |
| Principal Evil và Industrial Electrical Box | Bảng lịch trực, tủ hồ sơ ở Phòng Đào tạo, vỏ bệ laser xoay tầng 3. | Dùng bản đã có. [Principal Evil V22](V22_PRINCIPAL_EVIL.md) |

Chó dùng vật liệu URP Lit với alpha cutout, base color và normal gốc. Độ nhám được chuyển sang kênh smoothness của URP. Mẫu Walk kiểm tra sau khi căn chân có độ lệch khoảng −1 mm so với mặt sân ở tư thế được lấy mẫu. Trạng thái nghi ngờ dùng clip Idle và lớp nhìn hiện có. Gói FBX có ba clip được dùng trong Scene và chưa bổ sung clip sủa mới.

File chó và `.meta` trong `Assets/ThirdParty/WorldV27/Shepherd` thuộc phần asset cài cục bộ để giữ giới hạn phân phối. Giữ thư mục này và GUID của nó khi bàn giao nội bộ theo quyền sử dụng đã cấp. Nguồn gốc tải nằm tại `D:\Game3D-01\DownloadedAssets\Environments`.

## Tệp người dùng đã cung cấp cho đợt cuối

| Hạng mục | Tệp cần lấy | Giấy phép và ảnh |
| --- | --- | --- |
| Drone T3 | **Drone racing**, 3D Husky. `drone-racing.zip` 32,0 MB, có FBX chứa cả Hunter/Scout và map PBR. | CC BY-SA 4.0. [Trang tải](https://sketchfab.com/3d-models/drone-racing-0b416d03688a43239a550d9dad0a6f34) · [Ảnh](https://media.sketchfab.com/models/0b416d03688a43239a550d9dad0a6f34/thumbnails/23063732932f4297a3ec772928a8c867/88b9457359ab41569a790fec8b73f026.jpeg) |
| Bảo vệ | **Urban Security Officer**, PKO Studio. `officer_better_fbx.fbx` 19,3 MB. Cần thêm thư mục texture gốc hoặc tệp Blender có đóng gói texture từ cùng listing trước khi sửa đồng phục. | Fab Standard License, bản miễn phí do người dùng nhận. [Trang tải](https://www.fab.com/listings/4e63f4d8-eabe-45d0-91d2-a6d7a7d44494) · [Ảnh](https://media.fab.com/image_previews/gallery_images/dbb95448-507a-458f-928e-0fb5ef711e7e/4dd9fff7-99df-4434-be95-8f6f21758c82.jpg) |

- **Sinh viên:** hai FBX VALID đã có sẵn trên ổ D: `Asian_M_2_Casual.fbx` khoảng 7,1 MB và `Asian_M_2_Util.fbx` khoảng 6,7 MB. Bản Casual có diện mạo phù hợp để so sánh, nhưng chưa qua kiểm thử Avatar, balo, cầm đèn, nhặt đồ và mở cửa trên rig của game. Nhân vật đang chơi vẫn dùng rig đã duyệt. [Nguồn FBX](https://github.com/google/valid-avatar-library/tree/main/Avatars/Asian) · [MIT](https://github.com/google/valid-avatar-library/blob/main/LICENSE) · [Ảnh Casual](https://cdn.jsdelivr.net/gh/c-frame/valid-avatars-glb@c539a28/images/Asian_M_2_Casual.jpg)
- **Robot:** Corporate Patrol Droid dùng làm tham chiếu tạo hình. Nguồn công khai có gần 1,69 triệu tam giác và chưa xác minh bản LOD phù hợp. Các robot nhẹ đã xem có tạo hình hoạt hình. Ưu tiên model công nghiệp có rig hoặc khớp cơ khí rời với PBR. [Tham chiếu Corporate Patrol Droid](https://sketchfab.com/3d-models/corporate-patrol-droid-9d943813e89d433cbc68b3e8aaf114c7)

## Kiểm tra

Unity 6000.6.5f1 đã import, biên dịch và lưu ba Scene. Trong Scene thử cô lập, ba clip lần lượt làm thay đổi 10, 35 và 28 khớp khi lấy mẫu. Preview Campus render bằng URP. Đối chiếu serialized giữ nguyên collider cũ, CharacterController, Animator cũ và giá trị gameplay. Một collider mới thuộc tủ hồ sơ Phòng Đào tạo. Chưa có số FPS hay kết quả gameplay trên EXE của V27. Evidence và backup nằm ở `D:\Game3D-01\IntegrationBackups\V27`.

## Đợt tích hợp Scout và kiểm tra lại rig

- **Drone racing — Scout** của 3D Husky, [nguồn Sketchfab](https://sketchfab.com/3d-models/drone-racing-0b416d03688a43239a550d9dad0a6f34), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). HUS Escape chọn riêng Scout, lắp lại bốn pivot cánh quạt, đổi màu sơn, giảm map thân xuống 1K và decal xuống 512, ghép metallic/smoothness cho URP. Mesh và texture drone chỉnh sửa trong `Assets/ThirdParty/WorldV27/Drone` tiếp tục dùng CC BY-SA 4.0. Cảm biến, thuật toán quét, tuyến bay và bóng đèn cảnh báo dùng hệ thống gốc của game.
- **Urban Security Officer** của PKO Studio, [nguồn Fab](https://www.fab.com/listings/4e63f4d8-eabe-45d0-91d2-a6d7a7d44494), [Fab Standard License](https://www.fab.com/eula). FBX do người dùng cung cấp đã có Avatar Humanoid hợp lệ. Tệp hiện tham chiếu texture ngoài và Unity không tìm thấy map màu. Chỉ thử retarget trong Editor. Giữ bản đầy đủ của tác giả và file thử trong thư mục nội bộ.
- **Ranh giới giấy phép:** model drone là một asset độc lập, có bộ mesh, map và vật liệu riêng. ShareAlike áp dụng cho phần drone sửa đổi khi chia sẻ. Asset Fab giữ giấy phép riêng và không được phân phối dạng asset nguồn công khai. [Giải thích bộ sưu tập và bản chuyển thể của Creative Commons](https://creativecommons.org/faq/#when-is-my-use-considered-an-adaptation).
- **Hai mẫu VALID:** Unity xác nhận Avatar Humanoid và 15 xương tay phải trên cả hai mẫu. Lấy mẫu cùng clip đi khom đang dùng. Các phép thử này chưa xác nhận được điểm chạm đạo cụ, balo hay hiệu ứng áo choàng. Nhân vật chính tiếp tục dùng rig đã duyệt.

## Build và kiểm tra EXE cuối

- Unity Windows x64 hoàn tất build với 0 lỗi và 1 cảnh báo build. Dùng `Play_V27_Isolated.cmd` và chọn **Tiếp tục**. Checkpoint Scout bắt đầu ở lối ống tầng 2. Phím **3 → G** thử phá sóng. Checkpoint LAB bắt đầu ở 50 thể lực. Phím **5 → G** thử lon nước.
- Input trên EXE xác nhận chó chuyển từ Patrol sang Alert và di chuyển truy đuổi, hai Scout đổi vị trí và quay rotor, phá sóng áp dụng cho drone tầng 2 trong phạm vi, báo động bật ba đèn tầng 3, và animation uống kích hoạt hiệu ứng ở mốc tiếp xúc. Fixture Scout ban đầu nhập lỗi tên Unicode, lần chạy lại bằng đúng tên Scene đã hoàn tất trên cùng EXE.
- RTX 3050 Ti Laptop, Direct3D 12, 1920×1080. p95 trong hai đoạn chạy khi bị chó truy đuổi là **21,914 ms** và **19,743 ms**. Cả hai cao hơn ngân sách **16,67 ms** tương ứng 60 FPS. Đoạn thứ hai bỏ chụp ảnh và vẫn vượt ngân sách.
- Chưa nghiệm thu toàn bộ tiếp xúc chân chó qua mọi địa hình, retarget tương tác của sinh viên, trang phục bảo vệ mới hoặc model robot thay thế.
