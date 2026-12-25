# HUS Escape — Source nộp chấm V45.4.4

Repo công khai lưu mã nguồn, scene Unity và lịch sử đóng góp của nhóm. **Bản Windows V45.4.4 để chơi được nộp riêng**, trong thư mục `HUS_Escape_V45_4D_Gameplay`. Mở `Play_V45_4D_Isolated.cmd` từ cả thư mục build.

Bản source công khai cần khôi phục dependency trước khi chạy bằng Unity. Một số asset, material, clip và script của các gói Invector, Principal Evil, European Forests, Fab và các nguồn khác được giữ cục bộ hoặc còn chờ xác minh quyền phân phối. Clone sạch chưa được xác nhận có thể tái tạo đầy đủ bản Windows.

## Tình trạng bản nộp V45.4.4

Unity 6000.6.5f1 đã import và mở 6 scene trong Build Settings ở worktree cục bộ sau khi khôi phục asset. Kiểm tra không thấy Missing Script hoặc thiếu trường player, UI, quest và spawn trên các JourneySceneEntry. Chưa kiểm thử gameplay hoặc checkout GitHub độc lập.

Bản chơi thử V45.4.4 dùng Unity 6000.6.5f1 (URP). Mở thư mục `HUS_Escape` bằng Unity Hub. Worktree chuẩn bị bản nộp giữ lịch sử từ mốc `4314c6d` trên `main` và catalog âm thanh của nhóm. Gameplay dùng cơ chế phát âm thanh của bản chơi thử.

Chưa xác nhận checkout sạch mở được đúng V45.4.4. Các gói Invector, Principal Evil, European Forests, bảo vệ Fab và các clip đã retarget cần được khôi phục hợp pháp với đúng đường dẫn, GUID và cấu hình import. Xem [nguồn tài nguyên và hướng dẫn](docs/Development/V37_ASSET_RESTORE.md). Hướng dẫn đó bao phủ mốc V37.

Nếu đã có một bản source V45.4.4 hợp lệ với đầy đủ tài nguyên được phép sử dụng, có thể sao chép phần dependency bị Git ignore vào checkout hiện tại bằng PowerShell:

```powershell
python tools/Validation/restore_v37_assets.py --manifest tools/Validation/v45-local-assets.json --source 'D:/Game3D-01/HUS_V37_Integration'
```

Thay đường dẫn `--source` bằng workspace được cấp quyền truy cập. Manifest kiểm tra hash của file và `.meta`. Công cụ bỏ qua tệp đúng hash và dừng khi phát hiện tệp hiện có khác nội dung. Việc tải pack gốc có thể chưa đủ để tái tạo các clip, vật liệu và prefab đã hiệu chỉnh.

Manifest bao phủ các asset được giữ local. Các asset V38–V45 chưa được đưa vào Git vẫn cần rà soát nguồn và quyền phân phối riêng. Việc biên dịch với thư viện Unity đã cache không xác nhận bản clone đủ tài nguyên để chơi.


## Mở project và chơi

1. Cài Unity Editor **6000.6.5f1** qua Unity Hub. Project dùng URP. [ProjectVersion.txt](HUS_Escape/ProjectSettings/ProjectVersion.txt)
2. Chuẩn bị các dependency cục bộ trong bảng bên dưới. Giữ đúng thư mục và tệp `.meta` có GUID mà scene tham chiếu. Bản clone hiện thiếu các asset này. Việc tải lại một bản cùng tên có thể cần gắn lại tham chiếu hoặc tái tạo asset đã xử lý.
3. Trong Unity Hub, chọn **Add project from disk** và mở thư mục `HUS_Escape/` có `Assets`, `Packages` và `ProjectSettings`. Sau khi import, mở `Assets/_Project/Scenes/Bootstrap/Bootstrap.unity`, nhấn **Play** rồi chọn **Bắt đầu**. [Danh sách scene trong Build Profiles](HUS_Escape/ProjectSettings/EditorBuildSettings.asset)

| Thao tác | Điều khiển mặc định |
| --- | --- |
| Di chuyển, xoay camera | WASD, chuột |
| Chạy, nhảy, đi khom | Shift, Space, Ctrl |
| Tương tác, nhặt đồ hoặc đọc manh mối | E, F |
| Chỗ nấp, đèn pin, thay pin, điện thoại | H, T, R, P |
| Mồi nhử hoặc nước tăng lực | 4/5 để chọn, G để sử dụng |
| Túi đồ, nhật ký, lưu/tải | Tab, J, F5 |
| Đóng cửa sổ, tạm dừng hoặc bỏ qua cinematic | Esc |

Tuyến chính đi qua **ba tầng T3 → Campus → Phòng Đào tạo → Campus → cổng Tây Bắc**. Save thủ công bằng F5 và tiếp tục bằng Continue. Các slot V37 dùng `MidnightV37` trong `Application.persistentDataPath`; mã đọc slot phiên bản trước khi chưa có slot mới. Launcher `Play_V37_Isolated.cmd` đi kèm bản Windows Playtest và dùng save riêng.

## Dependency cục bộ

| Tài nguyên | Chuẩn bị |
| --- | --- |
| Principal Evil FREE — Abandoned Horror School Classroom | Nhập `HorrorSchool_Classroom_Free.unitypackage` vào `Assets/RetroStyleGames/` theo thiết lập URP. Cần cả các asset dự án đã xử lý trong `Assets/_Project/Materials/V22`, `V23` và `V24`. Tải gói gốc chỉ cung cấp phần của nhà phát hành. [Gói gốc](https://retrostylegames.itch.io/principal-evil-free-abandoned-horror-school-classroom) · [Chi tiết tích hợp](docs/TechnicalDesign/V22_PRINCIPAL_EVIL.md) |
| Everyday Actions 2 | Scene mở đầu tham chiếu các take đi vẫy tay, gõ phím, xem điện thoại, hội thoại và clip ngủ/tỉnh do dự án hiệu chỉnh trong `Assets/LocalLicensedMotions/V34Review/`. Cần bản đã retarget với đúng GUID để khớp V37. [Gói mocap của Anderson Rohr](https://andersonrohr.gumroad.com/l/mocap_pack7) · [Nguồn và clip V34](docs/TechnicalDesign/MIDNIGHT_CURSE.md#v34--thử-nghiệm-mocap-và-tiếp-xúc-đạo-cụ) |
| Invector 2.1 | Bản V37 dùng controller đã hiệu chỉnh trong `Assets/LocalLicensedMotions/`, ưu tiên resource `HUSV16/Locomotion`. Thiếu dependency này sẽ dùng đường dự phòng trong code, nên chuyển động có thể khác bản playtest. [Basic Locomotion FREE](https://assetstore.unity.com/packages/tools/game-toolkits/third-person-controller-basic-locomotion-free-82048) |
| European Forests – Realistic Trees | Lấy qua Asset Store và nhập bản URP. Scene dùng prefab, mesh và vật liệu trong `Assets/Realistic Tree/`. [Trang asset](https://assetstore.unity.com/packages/3d/vegetation/trees/european-forests-realistic-trees-229716) |
| Đạo cụ V25 | Bản đã xử lý và GUID đi cùng source, trong `Assets/ThirdParty/WorldV25/`. Computer Desk của CR1STALLL và Industrial Electrical Box của Krystofeles dùng CC BY 4.0. Dự án đã chuyển mesh sang FBX, chuyển texture và tạo material URP. Modular Airduct dùng CC0 với texture được đóng gói lại cho URP. [Computer Desk](https://sketchfab.com/3d-models/computer-desk-ff0674f66e11462e8b3417dee2b58ac9) · [Industrial Electrical Box](https://sketchfab.com/3d-models/industrial-electrical-box-de13c96dad014bf098df03030f314fee) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · [Modular Airduct](https://polyhaven.com/a/modular_airduct_rectangular_01) |
| Bảo vệ và chó Campus | `Assets/ThirdParty/WorldV27/Officer/` và `Shepherd/` cần mesh, rig, clip hoặc material đã chuẩn bị cho dự án với đúng GUID. [Urban Security Officer](https://www.fab.com/listings/4e63f4d8-eabe-45d0-91d2-a6d7a7d44494) · [German Shepherd](https://retrostylegames.itch.io/german-shepherd-3d-dog-model-free) · [Ghi chú giấy phép](docs/TechnicalDesign/V27_PRESENTATION_ASSETS.md) |

## Trạng thái V37

Trước khi mở Unity, chạy `python tools/Validation/restore_v37_assets.py` từ repository root để kiểm tra các dependency cục bộ theo SHA-256. Nếu bạn có một workspace V37 đã thiết lập và có quyền sử dụng các asset, chạy `python tools/Validation/restore_v37_assets.py --source "D:/duong-dan/workspace-V37"`. Script chỉ sao chép mục có trong manifest, gồm cả `.meta`, và giữ nguyên tệp đích đang có. [Manifest V37](tools/Validation/v37-local-assets.json) ? [Quy tr?nh kh?i ph?c v? ??i chi?u g?i g?c](docs/Development/V37_ASSET_RESTORE.md)

Các link tải phía trên giúp lấy gói gốc. Việc tái tạo một số dữ liệu đã qua retarget hoặc tạo trong Unity, gồm clip ngủ V34 và material V22–V24, vẫn cần bản cục bộ tương ứng hoặc quy trình tạo lại có kiểm chứng.

- Cinematic tự phát theo mốc **17:30 → 18:30 → 00:00**, có Skip. Tuyến đi bộ qua T3 gồm câu đố A101/A102/LAB, khu kỹ thuật, checkpoint và lối ra Campus. Game có AI bảo vệ tuần tra, truy đuổi, tìm kiếm, chó, ẩn nấp và đánh lạc hướng bằng tiếng động.
- Có hai model ma mới, sự kiện chiếu nghỉ, thực thể truy đuổi giới hạn ở tầng 3, đèn xe Campus và âm thanh theo vị trí. [Ghi công asset V37](tools/Validation/V37_ASSET_CREDITS.md)
- Đã thử Skip, Save/Continue A102, chó truy đuổi, Game Over/Retry và tuyến checkpoint tầng 2 đến Victory trên Windows. Còn thiếu kiểm thử liền mạch New Game đến Victory, phối hợp chó–bảo vệ khi ẩn nấp, đại tu toàn bộ Campus/LAB, thay model Minh An và làm mới cảnh tấn công. Hai lần đo Chase cuối ở 1080p trên RTX 3050 Ti Laptop cho p95 **19,17–27,01 ms** khi máy còn chạy ứng dụng 3D khác. Mục tiêu 16,67 ms khi game chạy riêng vẫn chưa được xác nhận.

## Công cụ kiểm thử và build

Các lệnh dưới đây là công cụ kiểm thử của repository. Chuẩn bị dependency cục bộ ở trên trước khi dùng. Cần Python 3, Unity đúng phiên bản đã kích hoạt license và build support của target. Chạy từ repository root; output phải **ngoài repository**. Runner tạo bản sao project, không chạy probe trên project/save thật:

```bash
python3 tools/Validation/validate.py --unity /path/to/6000.6.5f1/Editor/Unity --output /tmp/hus-validation
```

Mặc định: audit source → compile/native audit → Edit Mode → Play Mode → gameplay probes → Linux/Windows development build → chạy player smoke **Bootstrap → menu → Start → Floor01 → menu → phiên mới**. Trên Windows:

```powershell
py -3 tools/Validation/validate.py --unity "C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe" --output "C:\Temp\hus-validation" --target StandaloneWindows64
```

Chạy từng phần, hoặc dùng lại đúng project tạm do runner tạo:

```bash
python3 tools/Validation/validate.py --unity /path/to/Unity --output /tmp/hus-checks --steps compile edit play
python3 tools/Validation/validate.py --unity /path/to/Unity --output /tmp/hus-checks --reuse --steps build smoke
python3 tools/Validation/audit_repository.py --output /tmp/hus-assets.json
```

Log, NUnit XML, native audit, build report và `validation-summary.json` nằm trong output. `--reuse` đồng bộ lại ba thư mục source của **bản sao** và giữ Library; không dùng output để soạn game. Timeout/thiếu report/lỗi license không phải test pass. Cross-build Windows trên Linux không được tính là đã chạy player Windows. Chi tiết và cấu hình CI còn thiếu: [VALIDATION.md](docs/Development/VALIDATION.md).

Trong Editor: Window → General → Test Runner → EditMode/PlayMode → Run All. Build thủ công: File → Build Profiles, cài support cho target, kiểm tra sáu scene enabled theo thứ tự trong [EditorBuildSettings.asset](HUS_Escape/ProjectSettings/EditorBuildSettings.asset), Bootstrap đứng đầu, rồi Build. Runner smoke có instrumentation chỉ nằm trong bản sao test; build phát hành bằng Assets game gốc không chứa probe này.

## Save và cấu trúc

- Game: `Floor01SaveSystem` và `JourneySession` quản lý các slot `floor01-v10.json`, `campus-v10.json` và `trainingoffice-v10.json`. Lưu bằng F5, ghi đè cần xác nhận. Launcher dùng thư mục riêng qua `-hus-playtest-storage`.
- `assignments/VT105/`: SaveSlotService bài tập .NET độc lập, không được Unity import, không phải backend save của game. Chạy `bash tools/VT105/run.sh`; [hướng dẫn assignment](assignments/VT105/README.md).
- `tools/`: authoring, harness và validation; `docs/`: thiết kế, evidence và checklist. [Cấu trúc repository](docs/Architecture/PROJECT_STRUCTURE.md).

[Kết quả chuẩn hóa thực tế](docs/Development/REPOSITORY_STANDARDIZATION_RESULTS.md) · [Audit asset và đề xuất LFS](docs/Development/ASSET_HYGIENE.md) · [Mô tả PR dev → main đã chuẩn bị](docs/Development/DEV_TO_MAIN_PR.md).
