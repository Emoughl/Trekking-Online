# Changelog

**Trạng thái: Draft v0.1**

## Mục lục

- [Thay đổi chưa phát hành](#thay-đổi-chưa-phát-hành)
- [Lịch sử phát hành](#lịch-sử-phát-hành)

## Thay đổi chưa phát hành

### 2026-12-15 — Ghi chú kiểm thử & bàn giao cho Codex (ValleyTrail third-person foot contact)

- **Phạm vi**: Chỉ sửa visual gait trong `Game/Assets/Scripts/PrototypeHikerVisual.cs`; không đổi map, scene gốc `ValleyTrail.unity`, collider, HUD hay gameplay.
- **Lỗi đo được ở baseline (`0c2bac5`, Unity `6000.6.10f1`, Play Mode trên bản copy tạm)**: Khi `|grade| < 0.14` hoặc `walkBlend < 1` (chuyển tiếp phẳng-sang-dốc, dốc-sang-phẳng, dốc nhẹ, mặt phẳng, dừng trên dốc), `PrototypeHikerVisual` pha về `PoseLeg`, làm đế giày trong pha stance chìm tới `-4.53` đến `-4.82 cm` và hở tới `+2.89` đến `+5.62 cm` (dừng trên dốc `23.4°` hở `+3.01 cm`). Rock step không áp dụng vì `ValleyTrail` hiện có `0` collider trên boulder/rock/cairn.
- **Sửa tối thiểu**: Giữ world-space terrain IK (`FootTarget` + `RequiredDrop` + `PlaceLeg`) luôn hoạt động khi có `ground` và đủ xương chân; chỉ giữ `PoseLeg` làm fallback khi thiếu `ground`/xương; trừ `restBlend * 0.08f` trong `FootTarget` để bàn chân giữ nguyên vị trí khi nghỉ.
- **Kết quả kiểm thử lại**: Chuyển tiếp phẳng-sang-dốc & dốc-sang-phẳng giảm xuống còn `-0.06` đến `-0.17 cm` sink, `0.00 cm` stance hover (`meanAbsStance` `0.01–0.02 cm`); dừng trên dốc `23.4°` còn `-0.19 cm` sink / `0.00 cm` hover; uphill (`16.6°–25.3°`) giữ `-0.14 cm` / `0.00 cm` và downhill (`15.2°–24.1°`) giữ `-0.15 cm` / `0.00 cm`.
- **Gợi ý cho Codex khi tiếp nối**: Huy đã xem ảnh Play Mode và duyệt bản sửa này. Khi nối tiếp trong Codex, kiểm tra HEAD và Git status của repo chính trước khi sửa tiếp. Nếu sau này thêm collider cho boulder/rock step hoặc cần tiếp đất lên sàn gỗ `Deck Floor` của Shelter/Lookout, cần mở rộng `FootTarget` từ `Terrain.SampleHeight` sang truy vấn bề mặt collider (raycast/layer filter) thay vì chỉ đọc heightmap.

_Đã được Product Owner duyệt._

## Lịch sử phát hành

_Chờ bổ sung và phê duyệt._
