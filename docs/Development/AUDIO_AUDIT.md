# Audio Catalog Offline Audit

Kiểm tra tĩnh hệ thống Audio sau PR #16 (`dev` tại `7bbe68d`, ngày 2026-12-21) bằng script Python offline (không yêu cầu Unity).

## Công cụ bổ sung

- `tools/Validation/audit_audio.py`: chỉ dùng Python standard library, kiểm tra:
  - `AudioCueId` enum khớp 1-1 với `HUS_Escape/Assets/_Project/Resources/AudioCatalog.asset` (không thiếu, trùng hoặc dư cue ID).
  - `m_Script` GUID của `AudioCatalog.asset` khớp `AudioCatalog.cs.meta`.
  - Biên giá trị số (`volume` và `spatialBlend` trong `[0, 1]`, `minPitch`/`maxPitch` tối thiểu `0.01` và `minPitch <= maxPitch`, `noiseRadius >= 0`, `channel` thuộc `{0, 1, 2}`).
  - GUID clip trỏ tới file âm thanh tồn tại (không null, không trùng, đúng định dạng `.wav`/`.ogg`/`.mp3`/`.aiff`/`.aif`/`.flac`).
  - Mọi tham chiếu `AudioCueId.<Name>` trong `HUS_Escape/Assets/_Project/Scripts/` đều tồn tại.
- `tools/Validation/test_audit_audio.py`: 7 unit test (`unittest`) phủ các trường hợp hợp lệ, thiếu/trùng/lạ cue, thiếu/null clip, sai định dạng file, sai biên số, lệch `m_Script` GUID và sai tên `AudioCueId` trong C#.

## Cách chạy

```bash
python -m unittest discover -s tools/Validation -p "test_*.py" -v
python tools/Validation/audit_audio.py
python tools/Validation/audit_audio.py --output /tmp/hus-audio-audit.json
```

## Kết quả trên `origin/dev` (`7bbe68d`)

Môi trường chạy: Python `3.15.2` trên Windows (Git Bash). Máy hiện không có Unity `6000.6.5f1`, nên báo cáo này **chỉ** xác nhận kiểm tra tĩnh và unit test Python — không thay cho compile/EditMode/PlayMode runtime trong Unity.

- **Unit test:** `Ran 7 tests in 0.050s` — `OK`.
- **`audit_audio.py`:** `passed: true`, `errors: []`.
  - `enum_cue_count`: `16`
  - `catalog_cue_count`: `16`
  - `unique_clip_count`: `18`
  - `referenced_cues`: đủ `16/16` (`unreferenced_cues: []`).
  - **4 warning dự kiến (chưa gán clip):** `BGM_Menu (11)`, `BGM_Gameplay (12)`, `Ambience_Lab (13)`, `Ambience_Campus (14)`. Hiện cả 4 cue này cũng đang có `volume: 0` trong `AudioCatalog.asset`; khi bổ sung clip thật cần nâng `volume` lớn hơn `0`.

## Ghi chú ngoài phạm vi PR (cần xử lý riêng)

### 1. Rà soát mã nguồn `Core/Audio/` (chờ kiểm chứng và sửa khi có Unity `6000.6.5f1`)

- `AudioManager.cs` (`CreateSource` / `FadeLoop`): `AudioSource` mới tạo chưa gán `volume = 0f` (mặc định của Unity là `1f`), nên lần phát nhạc/nền đầu tiên `FadeLoop` fade `1 → 0` trong `loopFadeSeconds` (mặc định `0.8s`) trên source đang im lặng trước khi thực sự phát clip.
- `AudioManager.cs` (`PlayLoop`): khi `StopLoop()` đang fade-out dở, `source.isPlaying` vẫn `true` và `source.clip` vẫn bằng clip cũ; gọi lại `PlayLoop()` với cùng clip sẽ `return` sớm mà không hủy coroutine fade-out cũ, khiến âm thanh vẫn bị tắt.
- `AudioEventListener.cs` (`SetActiveListener`): gọi `FindObjectsByType<AudioListener>(FindObjectsInactive.Include)` nhưng không lọc `activeInHierarchy`. Nếu scene có GameObject đang tắt chứa `AudioListener` đứng trước trong danh sách, hàm có thể tắt hết các listener đang hoạt động và chỉ bật component trên object đang tắt.

### 2. Lỗi tương thích Windows trong `tools/Validation/audit_repository.py`

Khi chạy `audit_repository.py` trên Windows, 6 build scene đều báo `Invalid build scene` vì `guid_paths` lưu `str(path.relative_to(ROOT))` (dấu `\`) rồi so sánh với `'HUS_Escape/' + path + '.meta'` (dấu `/`). Lỗi này đã có sẵn trên `dev` và nằm ngoài phạm vi PR Audio audit.
