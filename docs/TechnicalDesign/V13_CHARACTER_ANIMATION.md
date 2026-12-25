# V13 — Animation nhân vật

Graph cục bộ V13 được sao từ graph Invector V12. Nó bổ sung trạng thái cưỡi thảm toàn thân và lớp thân trên cho uống nước, ném mồi nhử. `CharacterController` tiếp tục thực hiện chuyển động. Các tương tác chưa thay clip tiếp tục dùng graph và điểm tiếp xúc đã có.

`PlayerMotionPresentation` đọc mesh đã skin sau khi Animator chạy. Mặt thảm được đặt thấp hơn điểm thấp nhất của nhân vật theo pháp tuyến mặt thảm. Quy trình này chỉ chạy khi thảm hiện, tái sử dụng mesh và buffer lấy vertex, và chỉ thay đổi phần hiển thị. Chi phí CPU của bước skin lại trong lúc bay chưa được đo.

## Nguồn chuyển động

- CMU Graphics Lab Motion Capture Database, subject 134, take 03. Dữ liệu được chuyển sang Humanoid để chạy trên Avatar HUS. Bản gốc dài hơn và có các bước rời ván. Graph dùng đoạn duy trì hai chân trên ván. [CMU Graphics Lab](https://mocap.cs.cmu.edu/) · [Danh mục các take trượt ván](https://motion-database.humanoids.kit.edu/details/motions/1001/?listpage=1).
- CMU `13_09` (drink soda) và `113_24` (throw) cấp chuyển động thân trên. Code giữ mốc chuẩn hóa theo đoạn đã cắt, chờ Animator thật sự bắt đầu phát và tiêu hao mỗi lượt qua callback có sẵn. Các chân vẫn dùng locomotion Invector. [Danh mục CMU Graphics Lab](https://mocap.cs.cmu.edu/search.php).
- KinemIQ Free Animation Pack FBX đã có sẵn trong `IntegrationBackups/v6-animation`. ZIP chứa 35 clip CC0 từ Quaternius. Crouch hiện có dùng UAL1 và nhặt trên bàn dùng KinemIQ. ZIP thiếu các clip bò và đọc giấy. [KinemIQ trên itch.io](https://kinemiq.itch.io/free-game-animations).
- Quaternius UAL2 được dùng trong MotionLab để đánh giá clip ứng viên. Clip ném có động tác bật nhảy, clip uống đã xem chưa đưa đạo cụ sát miệng trên rig HUS. Mẫu mở nắp rương không phù hợp với tay nắm cửa dọc. [Quaternius UAL2 và giấy phép CC0](https://quaternius.com/packs/universalanimationlibrary2.html).

## Chuẩn bị graph cục bộ

`HUS Escape > Animation > Prepare V13 actions` đọc `Assets/LocalLicensedMotions/V13Actions/CMU134_Skate03.anim` và tạo clip loop cùng graph `HUSV13/Locomotion`. Graph thêm lớp gadget khi có cả `Soda 13-09.anim` và `Throw 113-24.anim`. Các asset cục bộ dùng chung quy ước Git của Invector. Source mocap và bằng chứng nằm trong `D:/Game3D-01/IntegrationBackups/v13-animation`. Khi thiếu graph V13, runtime dùng graph V12.

## Xác minh trên Windows

- Unity 6000.6.5f1 tạo được build kỹ thuật. Replay input ở Campus phát cử chỉ uống và ném từ hai `AnimationClip` runtime, tiêu hao đúng một lượt mỗi lần thành công. Replay uống với thể lực phục hồi kịp lên đầy giữ nguyên số lượt. Replay sau đó bật đèn pin ở tay phải. Replay riêng tại Floor01 nhặt Key_A101 đúng một lần.
- Bằng chứng ở `D:/Game3D-01/IntegrationBackups/v13-animation/action-round2`. `runtime-gesture-player.log` lưu lần ném thành công và lần uống không tiêu hao. `drink-success/Player.log` lưu lần uống thành công. `pickup-compatibility/Player.log` lưu hồi quy nhặt chìa. `runtime-authored-gestures.jpg` ghép khung hình từ EXE.
- Lượt kiểm tra này tập trung vào uống và ném. Các chuyển tiếp crouch, bò, đọc giấy và nhặt sát sàn được xử lý trong lượt Quaternius bên dưới.

## Bộ GLB Quaternius bổ sung

Gói `DownloadedAssets/Animations/quaternius-universal-animation-library.zip` có giấy phép CC0 1.0. Hai GLB in-place có 253 tên clip khác nhau. Đã trích 16 clip để chuyển sang Unity Humanoid và xem trên rig HUS trong MotionLab. [Quaternius Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) · [Trang gói GLB](https://tyrbo.ai/free-game-assets/quaternius-universal-animation-library).

- Graph V13 gắn hai đoạn chuyển tiếp crouch và bốn clip bò. Điều kiện bò vẫn dùng vùng ống gió và kích thước capsule thực tế. Nhân vật chờ đủ khoảng trống trước khi chuyển sang đứng.
- Nhặt sát sàn chọn `PickUp_Kneeling` khi vật nằm trong 34 cm tính từ đáy capsule. Điểm lấy đồ vẫn dùng IK và quy trình cập nhật Inventory hiện có. Vật cao hơn dùng clip nhặt trên bàn.
- Đọc giấy dùng phần giữa của `Idle_Paper`. Đạo cụ bám theo vị trí hai tay. Lớp thân trên chạy trong modal bằng thời gian unscaled và trả lại trạng thái cũ khi đóng.
- Các bản sửa tiếp xúc chỉnh đường cong cao độ của thân dựa trên mẫu đã đo trên rig HUS. Không ghi đè góc quay của các khớp từ asset.

`StepUp` là động tác vượt một bậc. `GroundSit` duỗi chân về trước. `Chest_Open` dùng hai tay nâng nắp. Những clip này chưa phù hợp với cầu thang liên tục, chỗ nấp chật và cửa bản lề dọc. Nguồn bổ sung cũng chưa có chuỗi riêng cho thay pin, nhập terminal hoặc bật cầu dao.

Build kỹ thuật trên Unity 6000.6.5f1 thành công. Replay Floor01 kích hoạt xuống cúi và đứng lên, mở/đóng manh mối A101, và ghi nhận `Crawl Enter → Crawl Idle → Crawl Forward` tại vùng ống gió tầng 1. Camera bị che ở nhiều khung hình trong ống; lượt replay chưa xác nhận ra khỏi ống hoặc tiếp xúc tay chân xuyên suốt. Modal cũng che tay cầm giấy. Động tác nhặt sát sàn đã được xem trong MotionLab; chưa nhặt một vật dưới sàn bằng EXE. Bằng chứng nằm trong `D:/Game3D-01/IntegrationBackups/v13-animation/quaternius-round`.

## Final Interaction Polish

- Invector tiếp tục phát locomotion. Độ chênh hai điểm đỡ phía trước và sau kích hoạt Foot IK trên cầu thang. Mỗi bàn chân chỉ được chỉnh trong biên độ nhỏ khi ở gần một mặt đỡ.
- Vào/ra chỗ nấp dùng chuyển động bước cúi hiện có khi capsule di chuyển. Tư thế giữ và các kiểm tra va chạm của chỗ nấp được giữ. Bò dùng vận tốc đã lọc để tránh đổi trạng thái do một frame chạm vách.
- Cửa mở và cửa đóng khi tay nắm nằm trong tầm đều có thể dùng clip mở cửa hiện có và cùng bộ giải IK. Khi vị trí đóng không an toàn, cửa dùng hành vi đóng cũ. Restore và capture giải phóng quyền điều khiển tay nắm.
- Thay pin dùng đoạn chuyển động hai tay Quaternius `Bandage_Loop` đã có trong MotionLab. Đèn vẫn ở tay phải, cell hiển thị ở tay trái rồi được cất ở mốc lắp. Gameplay chỉ trừ pin dự phòng tại mốc này. Cử chỉ `Interact` phản chiếu sang tay phải dùng để kích hoạt thiết bị phá sóng và hỗ trợ thao tác bảng điều khiển T3 trong tầm tay. Khi người chơi vẫn thỏa điều kiện tương tác nhưng đứng ngoài tầm tay, bảng điều khiển dùng hành vi cũ.
- Khi bị bắt, lớp thao tác vật phẩm được hủy và đạo cụ được cất để clip phản ứng hiện có sở hữu pose. Phần hiển thị tiếp xúc thảm và bộ clip uống, ném tiếp tục dùng thiết lập V13 đã kiểm tra trước đó.

Build Windows Playtest nằm trong `D:/Game3D-01/Builds/HUS_Escape_V13_Playtest`. Log, fixture và ảnh ở `D:/Game3D-01/IntegrationBackups/v13-animation/final-polish`. Replay ghi nhận Foot IK khi lên và xuống cầu thang, bước vào/nấp/bước ra, bò vào và bò ra, một lần thay pin, một lần tiêu hao thiết bị phá sóng và một lần thao tác bảng cách ly camera. A101 mở và đóng thành công ở vị trí thử bằng hành vi dự phòng; lượt đó chưa kiểm tra được tiếp xúc tay nắm. Góc nhìn trong ống gió và góc nhìn thay pin vẫn hạn chế việc đánh giá trực quan toàn bộ tiếp xúc.
