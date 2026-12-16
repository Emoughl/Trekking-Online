# Chiến lược kiểm thử

**Trạng thái: Draft v0.1**

## Mục lục

- [Phạm vi kiểm thử](#phạm-vi-kiểm-thử)
- [Môi trường kiểm thử](#môi-trường-kiểm-thử)
- [Kịch bản và tiêu chí đạt](#kịch-bản-và-tiêu-chí-đạt)
- [Theo dõi lỗi](#theo-dõi-lỗi)
- [Smoke check trong Editor](#smoke-check-trong-editor)

## Phạm vi kiểm thử

_Chờ bổ sung và phê duyệt._

## Môi trường kiểm thử

_Chờ bổ sung và phê duyệt._

## Kịch bản và tiêu chí đạt

_Chờ bổ sung và phê duyệt._

## Theo dõi lỗi

_Chờ bổ sung và phê duyệt._

## Smoke check trong Editor

`Game/Assets/Editor/PrototypeSmokeChecks.cs` giữ lại các kiểm tra lỗi quan trọng để chạy lại sau mỗi lần sửa, không cần harness tạm. Chỉ dùng package Unity có sẵn, không phải Unity Test Framework và không có CI.

**Kiểm tra gì (53 mục):**
- `WC-01`…`WC-12` — `WorldClock`: mặc định 12x lúc 07:00, 3.600 khung 1/60 s ra đúng 07:12, qua nửa đêm 23:59 → 00:00 ngày 1 và ngày 2, từ chối tràn số/NaN/vô cực/số âm/tốc độ sai mà không đổi trạng thái, mốc `MaxTotalWorldSeconds`, giá trị khởi tạo sai thì về mặc định.
- `RT-01`…`RT-24` — gán lối của `PrototypeRoute` (gọi đúng hàm `TrailAt` và `DescribeTrail` bằng reflection, không sửa code game): nhãn Lối dốc/Lối thoải/Cả hai lối; hai hành lang chồng nhau thì tính cho tim đường gần hơn; cách đều hoặc chênh dưới 1 m thì không tính; ngã rẽ và đài ngắm cảnh không tính cho lối nào; cổng chênh cao 3,5 m (đúng 3,5 m vẫn tính, 3,6 m thì không, kể cả hai tầng đường chồng nhau); cách phân lối bằng hình hộp cũ.

- `INV-01`…`INV-07` — `ExpeditionInventory`: bình đầy khi bắt đầu, uống trừ đúng một ngụm, dữ liệu đọc trước đó không đổi, hai chuyến độc lập, bình rỗng không uống quá số ngụm, lấy đầy không tràn, đặt lại chuyến. Không giả lập phím F hoặc vùng nước trong bộ smoke này.

- `SAVE-01`…`SAVE-10` — `ActiveTripSnapshot`: dữ liệu hợp lệ ở lượt đi/về, không đưa chuyến đã hoàn thành vào ô lưu đang chơi, kiểm tra vị trí, hướng nhìn, giới hạn đồng hồ, mốc và lượt đường nhất quán, mã tuyến, bình nước và tình trạng. Bộ smoke không ghi tệp.

**Cách chạy:**
- Trong Editor: menu **Tools › Trekking › Run Smoke Checks**, xem dòng `[TrekkingSmoke]` trong Console.
- Batch (đóng Unity Editor đang mở project trước):

```bash
/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath Game -executeMethod TrekkingOnline.Prototype.PrototypeSmokeChecks.RunBatch -logFile /tmp/trekking-smoke.log; echo "exit=$?"; grep TrekkingSmoke /tmp/trekking-smoke.log
```

**Mã thoát:** `0` đạt hết; `1` có mục `FAIL` (log ghi mã mục, giá trị mong đợi/thực tế và gợi ý chỗ cần xem); `2` không tìm thấy hàm/trường private cần reflection (đã đổi tên — cập nhật file smoke); `3` lỗi ngoài dự kiến; `4` số mục chạy khác 53 (không bao giờ báo đạt khi thiếu mục). Dòng cuối luôn là `[TrekkingSmoke] RESULT PASS|FAIL ...`. Khi Unity không biên dịch được, `-executeMethod` không chạy và không có dòng `RESULT`: coi là thất bại.

**Giới hạn:**
- Chỉ kiểm tra logic trong bộ nhớ với dữ liệu tổng hợp; không đi bộ trong scene, không kiểm tra HUD, bản đồ, nhật ký hay cách scene ValleyTrail đặt hành lang thật.
- Phụ thuộc tên private `TrailAt`, `DescribeTrail`, `destination` của `PrototypeRoute`; đổi tên thì smoke báo mã `2`, không báo đạt giả.
- Không mở hay lưu scene, không ghi PlayerPrefs, save hay nhật ký. Tuy vậy, mỗi lần mở Unity (kể cả batch) vẫn ghi EditorPrefs như đường dẫn project gần nhất.
- Thêm hoặc bớt mục thì phải sửa `ExpectedCheckCount`.
