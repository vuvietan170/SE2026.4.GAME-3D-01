# HUS Escape — Midnight Curse

## V37 — Các hiện tượng và không gian

Đoạn mở đầu và mạch truyện V36 tiếp tục dẫn vào mục tiêu **Rời khỏi trường**. Nhật ký bảo trì hư cấu vẫn để ngỏ nguồn gốc lời nguyền.

- T3 thêm hai nhịp vào ID 6–7 đã dành chỗ trong save. Một bóng lướt qua chiếu nghỉ. Thực thể tầng 3 theo vị trí quan sát được trong một vùng ngắn sau cầu dao, mất dấu khi tầm nhìn bị cắt hoặc người chơi trốn và tự tan. Cảnh xuất hiện và cửa ảo có hình ảnh riêng, giữ lối đi và điều kiện nhiệm vụ.
- Ma nữ dùng model của adhamAsalah với rig biến dạng tà áo, thân và đầu. Thực thể trùm đầu dùng rig của Purple.Point, bỏ clip chạy gốc trong các cảnh siêu nhiên. Cả hai model giảm còn khoảng 25 nghìn tam giác mỗi model. [Blood Stained Spirit](https://sketchfab.com/3d-models/horror-ghost-character-blood-stained-spirit-ed1a90be19404450935720f7abaae471) · [Terrifying Hooded Horror Woman](https://sketchfab.com/3d-models/terrifying-hooded-horror-woman-f59d17be392f4494a5b85d927df48ffd) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Âm thanh sự kiện được căn trễ theo thời điểm hiện hình, lọc khi qua vật chắn và phát từ vị trí trong scene. Cảnh nhỏ giữ khoảng lặng giữa các lần kích hoạt. Phản âm chỉ đặt tại hành lang LAB. Giữ cài đặt âm lượng chung và chế độ giảm hiệu ứng kinh dị.
- Save mới ghi vào `MidnightV37`. V36 và các slot trước vẫn được đọc khi chưa có bản lưu mới; ID sự kiện đã xem được giữ.

## V36 — Cốt truyện hiện hành

Minh An ở lại LAB hoàn thiện đồ án. Cinematic bắt đầu lúc 17:30, đồng hồ chỉ 18:30 trước khi An ngủ và điện thoại hiển thị 00:00 khi An thức dậy. Linh và bảo vệ rời phòng trong phần ban chiều. An lấy balo, rồi người chơi nhận mục tiêu **Rời khỏi trường**. Chốt khẩn bên trong LAB nối đoạn mở đầu với tuyến nhiệm vụ chính.

Hệ thống điểm danh và thực thể trung tâm của các bản cũ được rút khỏi cốt truyện. Tài liệu 2018 nay là ghi chép bảo trì hư cấu và chỉ để lại dấu vết rời rạc. Nguồn gốc lời nguyền vẫn để ngỏ. Ba manh mối A102 và các điều kiện mở đường giữ nguyên mã định danh. Các mục bên dưới ghi lại lịch sử thiết kế đến V35.

- Ma nữ trôi trong hành lang, bóng đen xuất hiện quanh A102/LAB và một thực thể lao về vị trí phát hiện ở sảnh T3. Các đoạn xuất hiện dùng giá trị lưu và khoảng nghỉ chung. Chúng chỉ có hình ảnh, âm thanh và hiệu ứng cảnh trí. Đường đi vật lý và cửa nhiệm vụ dùng collider gốc.
- Bảo vệ xác minh vật chắn giữa người chơi và mắt/thân, có vùng nhận biết gần và theo đuổi khi còn thấy mục tiêu. Khi mất dấu, bảo vệ tìm vị trí cuối cùng hoặc cửa chỗ nấp đã chứng kiến. Chó phát hiện âm thanh và dấu vết ở cự ly ngắn, truyền cho bảo vệ vị trí được báo qua tiếng sủa. NavMesh dùng collider các scene T3 và Campus, còn CharacterController chịu trách nhiệm va chạm.
- Save V36 ghi vào `MidnightV36`. Continue đọc các slot cũ trong chế độ tương thích; checkpoint mở đầu từ 1 đến 4 được đặt về mốc 00:00 trong bộ nhớ. Kết thúc tự nhiên và Skip về cùng mốc số 5. Các ID sự kiện đã thấy giữ nguyên khi đọc save cũ.
- Thu âm Freesound từ [AderuMoro](https://freesound.org/people/AderuMoro/sounds/320740/), [mvVoiceActing](https://freesound.org/people/mvVoiceActing/sounds/238501/) và [qubodup](https://freesound.org/people/qubodup/sounds/194628/) theo CC0. Ba câu thoại mới dùng lại model [Piper VAIS1000](https://huggingface.co/rhasspy/piper-voices/blob/main/vi/vi_VN/vais1000/medium/MODEL_CARD) và dữ liệu CC BY 4.0 như V34–V35.

## V31 — Thiết kế lịch sử

Nguyễn Minh An ở lại LAB hoàn thành đồ án ngành Khoa học máy tính. Lúc 00:07, hệ thống ghi nhận một sinh viên còn lại và từ chối cho rời trường. Linh, người vừa nhắn về deadline, và một sinh viên mất tích trong hồ sơ hư cấu năm 2018 là hai hướng điều tra. Nhân vật, sự kiện và lời nguyền đều hư cấu.

- Mở đầu dùng cùng scene Floor01 và các mốc 17:42, 18:05, 23:54, 00:07. Đi bộ giữa bảo vệ, bàn làm việc, màn hình điểm danh và chốt thoát hiểm. P mở tin nhắn bằng modal thông tin có sẵn.
- Mốc mở đầu đi cùng dữ liệu checkpoint T3. Phục hồi đặt lại ánh sáng và nội dung tương ứng mà không phát lại âm thanh sự kiện.
- Giữ tuyến A101 → A102 → LAB → cầu thang → phòng trực và server tầng 2 → cầu dao và USB tầng 3 → Campus → Phòng Đào tạo → Cổng chính. Vị trí đấu nối camera trở thành cầu dao. Cầu bảo trì vượt khe tầng 3 trên chân; trigger rơi ngoài cầu giữ nguyên.
- Tuyến chính giữ đèn pin và pin, thẻ/chìa khóa, lon rỗng và nước tăng lực. Số 4/5 chọn hai vật phẩm, G sử dụng, P xem điện thoại. Drone, robot, laser và bẫy theo nhịp của V30 được giữ trong lịch sử phiên bản.
- Save mới mặc định nằm trong thư mục con MidnightV31 của persistentDataPath. Khi thiếu save V31, Continue có thể đọc slot V30 gốc nhưng Save ghi vào MidnightV31. Launcher dùng thư mục riêng. Trường intro thiếu trong save cũ có nghĩa là bắt đầu sau phần mở đầu.
- Hướng tiếp theo là kể chuyện qua hồ sơ năm 2018, thể hiện Kẻ Điểm Danh bằng âm thanh/không gian, mở rộng tin nhắn và dàn dựng các nhịp nghỉ. Giữ truy đuổi và ẩn nấp vật lý, không thêm siêu năng lực.

## V32 — Đêm Kinh Hoàng Trước Deadline

New Game mở đoạn phim 3D 98 giây. Góc toàn cảnh Campus dùng lại mesh và vật liệu của Campus, góc trong LAB dùng Floor01. Bộ dựng cảnh điều khiển các góc máy và âm thanh theo thời gian thực. Các vai đi lại dùng Animation Playables và clip Walk sẵn có. Minh An có chuyển động riêng cho phần ngồi làm việc, gục xuống bàn, giật mình và đứng lại, với đích bàn tay và bàn chân theo đạo cụ. Điều khiển nhân vật và HUD giữ bởi GameplayInputGate đến khi đoạn phim kết thúc. Esc hoặc Start trên tay cầm bỏ qua đến cùng checkpoint 00:07.

- V32 lưu vào MidnightV32. Continue kiểm tra slot V32 trước, sau đó đọc slot V31 hoặc cũ hơn. Save V31 ở giai đoạn ban ngày chuyển sang checkpoint 00:07 trong bộ nhớ khi tải. File nguồn được giữ nguyên.
- Sau cinematic, P xem tin nhắn, E mở chốt khẩn để tiếp tục tuyến A101. Các điều kiện tầng T3, Campus, Phòng Đào tạo và Victory dùng tuyến cũ.
- Bảo vệ nhận tiếng chạy bên cạnh nguồn âm từ cửa và vật ném. Khi một lượt bắt đã hợp lệ, cảnh vung gậy và phản ứng nhân vật chạy trước khi Journey hiển thị Game Over. Tùy chọn **Hiệu ứng kinh dị: giảm** lưu riêng, bỏ rung và vệt đỏ, đồng thời làm dịu nhấp nháy của phần mở đầu.
- Âm thoại sử dụng giọng tổng hợp mặc định tiếng Việt của eSpeak NG 1.52, xử lý loa riêng cho câu điểm danh. Chỉ các tệp WAV sinh từ thoại hư cấu được đưa vào game. Phần mềm tổng hợp, MSI và dữ liệu giọng nguồn lưu ngoài repository. Nguồn phần mềm https://github.com/espeak-ng/espeak-ng/releases/tag/1.52.0. Hai diễn viên phụ dùng VALID Casual và Util (MIT), với texture màu và normal trích từ FBX đã có. Màn hình, bàn phím và chuột dùng Computer Desk của V25. Minh An và bảo vệ giữ model, rig và clip đi bộ đã có. Phụ đề là tiếng Việt. Chuyển động miệng theo âm tiết, tiếng gậy kéo lê và lớp hiệu ứng vệt bắn riêng chưa có trong bản này.

## V33 — Khuôn viên ban chiều và dấu vết sau 00:07

- Cinematic 109 giây vẫn tự chạy từ New Game. Cảnh đầu dùng chung hình học bãi xe với Campus ban đêm. 22 diễn viên nền đi lại hoặc đứng theo nhóm ở sân, bốn diễn viên phụ vào và rời LAB, và các vai hội thoại được bố trí lại góc nhìn. Bàn phím dịch sang bên khi Minh An nghỉ; điện thoại và balo theo đích bàn tay. Chất liệu tường ban ngày được thay trong phần phim và khôi phục khi chuyển sang đêm. Skip và kết thúc tự nhiên dùng chung checkpoint.
- Campus có bãi ô tô, dãy xe máy và xe đạp dưới mái che, góc nghỉ sinh viên và cảnh quan ngoài cổng. Collider xe là thể tích che tầm nhìn riêng; AI hiện tại tiếp tục kiểm tra tầm nhìn bằng Physics và dùng waypoint. Diễn viên nền không tồn tại trong lượt chơi Campus ban đêm.
- Sự kiện môi trường dùng chỉ số ổn định trong checkpoint, khoảng nghỉ dùng chung và điều kiện khu vực. Lượt chơi mới có thể gặp bóng nữ sinh ở hành lang, tin nhắn cạnh A102 hoặc tiếng động và đèn chập chờn trong bãi xe. Tùy chọn giảm hiệu ứng bỏ chớp đèn mạnh và cụm giọt đỏ khi bị bắt.
- Save mặc định ghi vào MidnightV33. Continue ưu tiên đọc bản V33, sau đó mới đọc bản V32, V31 hoặc các bản cũ có thể khôi phục. Trường midnightEvents vắng trong save cũ có giá trị 0.

Nguồn xe, mái che CC0: [Kei Car](https://3d.freegameui.net/en/models/town-parked-kei-car), [Scooter](https://3d.freegameui.net/en/models/town-parked-scooter), [Bicycle](https://3d.freegameui.net/en/models/town-parked-bicycle-kit), [Shelter](https://3d.freegameui.net/en/models/town-covered-bicycle-shelter-kit). Chỉ trích các biến thể sử dụng, gộp mesh và giảm texture về tối đa 1K.

Hai model VALID có sẵn cùng Asian F 2 Casual dùng [Google VALID Avatar Library, MIT](https://github.com/google/valid-avatar-library). Giọng tổng hợp từ [Piper VAIS1000](https://huggingface.co/rhasspy/piper-voices/blob/main/vi/vi_VN/vais1000/medium/MODEL_CARD), dùng nguồn dữ liệu [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Bản chơi chỉ chứa WAV đã xuất, có xử lý cao độ để phân vai và thêm màu âm loa cho câu điểm danh. Các âm thanh và tài sản môi trường khác giữ attribution phiên bản trước.

## V34 — Thử nghiệm mocap và tiếp xúc đạo cụ

- Rig thử nằm trong `Assets/_Project/Scenes/Review/V34_CinematicContactReview.unity`. Các take gõ phím, cầm điện thoại, hội thoại, đi vẫy tay và vươn vai từ Anderson Rohr được import dưới `Assets/LocalLicensedMotions/V34Review` và nằm ngoài Git. Tác giả cho phép dùng trong dự án cá nhân và thương mại, với giới hạn phân phối lại gói nguồn. [Everyday Actions 2](https://andersonrohr.gumroad.com/l/mocap_pack7)
- Bản dựng `MinhAn_DeskSleep_WakeContact.blend` nằm cùng các bản `MinhAn_DeskSleep_Contact.blend` và `MinhAn_DeskSleep_Continuous.blend` trong thư mục sao lưu V34 trên ổ D. `CinematicSeatedMocap` trong Floor01 ghép các take gõ phím, ngủ, xem điện thoại và hội thoại theo thời gian cinematic. Bàn làm việc và đạo cụ được lắp riêng cho cảnh mở đầu. Bản dựng giữ rig gameplay.
- LAB dùng mesh Computer Desk cho tám vị trí bàn máy tính, theo kích thước của collider đã có. Cảnh ma nữ giữ ID sự kiện hiện tại và khôi phục điểm đứng ở sảnh. Nhóm renderer tóc và thân dùng bề mặt riêng của mẫu VALID.
- Khu nghỉ có mái dùng lại mesh từ nhà xe Campus, cùng bàn ghế Principal Evil. Bản ban ngày có cùng hình ảnh. Collider của khu nghỉ chỉ dùng ở Campus gameplay, với tuyến tuần tra kiểm tra bằng các đoạn waypoint hiện có.
- Đạo cụ gậy của Pichuliru được kiểm tra với rig bảo vệ trước khi đưa vào Playtest. [Baton, CC0](https://poly.pizza/m/8KQCnj6CCM)

### V34 Playtest

- T3 và Phòng Đào tạo có gờ mái, dầm mặt đứng, trụ biên và mái che sảnh. Chi tiết đặt theo bounds của kiến trúc hiện có. Các phần bổ sung mặt đứng dùng mesh đã có và giữ collider gốc.
- LAB có hai nguồn sáng hắt từ phía cửa sổ trong phần ban ngày. Scene Floor01 và các scene kế tiếp dùng chung vật liệu da và tóc của rig gameplay. Cinematic giữ nguyên các take tiếp xúc đã retarget.
- Gậy của Pichuliru được căn theo xương lòng bàn tay; hai clip `Sword_Attack_Standing` và `Hit_Head` trích từ Universal Animation Library của Quaternius theo CC0. Clip được retarget Humanoid, bỏ dịch chuyển root và chỉ chạy trong cảnh bị bắt.
- Bản WAV thoại Piper VAIS1000 từ V33 dùng lại theo model card của dự án. V34 chỉnh nhịp, cao độ và mức thoại cho từng vai, giữ nguyên attribution bộ dữ liệu CC BY 4.0. Đây là một model giọng tổng hợp với xử lý phân vai. [Model card](https://huggingface.co/rhasspy/piper-voices/blob/main/vi/vi_VN/vais1000/medium/MODEL_CARD) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Windows ghi vào `MidnightV34` và đọc checkpoint từ `MidnightV33` khi chưa có slot V34. Launcher Playtest dùng thư mục riêng theo checkpoint.

## V35 — Hồ sơ điểm danh năm 2018

- Cinematic dùng bàn phím Elec Kbd Kit bản full-size JIS, rộng 43,4 cm trong scene. Mesh đã gộp và căn theo cao độ mặt phím của bản diễn. Giao diện máy tính có cây file, code xuất hiện dần, con trỏ, trạng thái build và hai nhịp điểm danh. Giữ clip Everyday Actions 2 và file Blender V34.
- Campus dùng bộ Town Danchi lắp theo manifest cho dãy nhà **bên ngoài cổng**, gộp mesh và tái sử dụng bề mặt URP. Phạm vi trong trường bổ sung quầy giải khát trong khu nghỉ đã có. Quầy có collider và được kiểm tra khoảng hở tuyến tuần tra. [Elec Kbd Kit, CC0](https://3d.freegameui.net/en/models/elec-kbd-kit) · [Town Danchi, CC0](https://3d.freegameui.net/en/models/town-danchi-apartment-block)
- Sự kiện A102, LAB và lối ra T3 dùng ID 3–5 trong cùng trường `midnightEvents`. Beat A102 yêu cầu manh mối C đã được đọc. Beat LAB yêu cầu dữ liệu LAB đã ghi nhận. Cánh cửa trong cảnh thoáng hiện ở T3 chỉ có mesh, không thay cửa nhiệm vụ hay collider lối thoát. Nhịp áp dụng khoảng nghỉ chung và hỗ trợ tùy chọn giảm hiệu ứng.
- Ma nữ dùng mesh VALID đang có, với hiệu ứng hiện và tan trong không gian thay vì hiện tức thời. Cảnh bảo vệ bổ sung clip ngã `Death01` từ Universal Animation Library theo CC0. [Quaternius](https://quaternius.com/packs/universalanimationlibrary.html)
- V35 ghi vào `MidnightV35`. Continue ưu tiên V35 rồi đọc V34 và các bản cũ, giữ định dạng tương thích.
