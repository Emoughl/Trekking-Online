# DEC-002 — Core Gameplay Loop

**Trạng thái hồ sơ: Accepted v0.1**

## Bối cảnh

[Project Vision v0.2](../01-Vision/PROJECT_VISION.md) đã được Product Owner phê duyệt, với định hướng cân bằng mô phỏng trekking và phiêu lưu, khám phá tự do kết hợp nhiệm vụ và sinh tồn khắc nghiệt. DESIGN-002.01 ghi nhận tám quyết định mới ở cấp thiết kế sản phẩm. Kết quả review là **PASS** và Product Owner đã chính thức phê duyệt [Core Gameplay Loop v0.1 trong GDD](../02-GameDesign/GAME_DESIGN.md#core-gameplay-loop).

## Quyết định đã được Product Owner xác nhận

| Hạng mục | Quyết định |
| --- | --- |
| Starting Location | Bắt đầu tại làng, thị trấn hoặc trạm trekking |
| Journey Structure | Tự do trekking hoặc nhận nhiệm vụ tùy ý |
| Time Scale | Configurable Time Scale, mặc định đề xuất 12x, cân bằng qua playtest |
| Journey Duration | Không giới hạn thời gian, có thể sống lâu dài trong thiên nhiên |
| Economy | Có hệ thống kinh tế, mua bán, kiếm tiền từ nhiệm vụ và hoạt động |
| Character Progression | Kết hợp kỹ năng người chơi, kinh nghiệm nhân vật và trang bị |
| Death Consequence | Hồi sinh, chịu tổn thất vật phẩm hoặc tiền |
| Long-term Goals | Chinh phục các đỉnh núi, khám phá thế giới và phát triển từ trekker mới thành nhà thám hiểm chuyên nghiệp |

## Lịch sử thay đổi Time Scale

Product Owner đã thay thế yêu cầu **Real-time 1:1** bằng quyết định chính thức **Configurable Time Scale**. Nhóm phát triển có thể điều chỉnh tỷ lệ trong quá trình phát triển, kiểm thử và cân bằng. **12x** là tỷ lệ mặc định đề xuất để bắt đầu playtest. Tỷ lệ của bản thương mại và quyền tự điều chỉnh của người chơi vẫn là câu hỏi mở.

Lý do thay đổi là giảm rủi ro về độ dài phiên chơi, giúp người có ít thời gian dễ tiếp cận, tạo dư địa cân bằng chu kỳ ngày đêm và sinh tồn, và cho phép kiểm chứng nhiều tỷ lệ qua playtest. Khả năng điều chỉnh cũng phù hợp với hướng mở rộng sang Mobile trong tương lai.

## Lý do và ảnh hưởng đến thiết kế

- Điểm xuất phát tạo chỗ chuẩn bị trước chuyến đi. Người chơi tự chọn mục tiêu, lên đường có hoặc không có nhiệm vụ và có thể ở lại thiên nhiên chừng nào còn duy trì được khả năng sinh tồn.
- Có thể đánh giá nhịp World Clock theo thời lượng phiên, địa hình và hành trình. Cách phối hợp World Clock với tốc độ vận hành gameplay là đề xuất cần kiểm chứng.
- Kinh tế, kỹ năng người chơi, kinh nghiệm nhân vật và trang bị hỗ trợ mục tiêu dài hạn. Hồi sinh cùng tổn thất vật phẩm hoặc tiền khiến tử vong có hệ quả nhưng người chơi vẫn có thể tiếp tục phát triển nhân vật.
- Các quyết định áp dụng ở cấp sản phẩm. Initial Prototype tập trung vào một nhân vật placeholder, một camera, địa hình nhỏ và việc kiểm thử di chuyển, va chạm, trọng lực theo Project Vision v0.2.

## Thiết kế đã được Product Owner phê duyệt

- Ba vòng lặp lồng nhau gồm Moment-to-Moment Loop, Journey Loop và Long-term Progression Loop.
- World Gameplay Structure ở cấp mô hình gameplay, gồm Settlement, Wilderness và Points of Interest.
- Tám [Gameplay Principles](../02-GameDesign/GAME_DESIGN.md#gameplay-principles).

## Đề xuất chưa được phê duyệt

- Tỷ lệ mặc định 12x, bảng phân bổ quy tắc thời gian theo hệ thống và các nguyên tắc thiết kế Configurable World Time. Xem [Configurable World Time trong GDD](../02-GameDesign/GAME_DESIGN.md#configurable-world-time).

[Validation Criteria trong GDD](../02-GameDesign/GAME_DESIGN.md#validation-criteria) tiếp tục là tiêu chí định hướng playtest tương lai.

## Rủi ro

- Ngày đêm có thể quá nhanh hoặc quá chậm so với quy mô địa hình và tốc độ di chuyển, làm giảm thời gian ngắm cảnh hoặc tăng thời gian chờ khi nghỉ và gặp thời tiết xấu.
- World Clock có thể lệch nhịp với các chỉ số sinh tồn, nhiệm vụ hoặc sự kiện. Đồng bộ với giờ thực, nếu được chọn, có thể giới hạn các điều kiện ánh sáng mà người chơi có phiên ngắn thường gặp.
- Đồng bộ trong Multiplayer và kiểm thử nhiều tỷ lệ làm tăng khối lượng phát triển, cân bằng và QA cho solo developer. Các rủi ro này cần được kiểm chứng ở cả mức 12x.

## Vấn đề còn mở

- **Cấu hình thời gian** — Tỷ lệ thương mại, giới hạn cấu hình và quyền điều chỉnh của người chơi.
- **Vận hành thời gian** — Đồng bộ với giờ ngoài đời, múi giờ, Offline, Pause trong Singleplayer, ngủ và nghỉ, chuyển hoặc bỏ qua thời gian, đồng bộ Online, cân bằng với sinh tồn và tác động đến nhiệm vụ, sự kiện, kinh tế.
- **Hồi sinh** — Địa điểm và điều kiện hồi sinh, lượng vật phẩm hoặc tiền bị mất, khả năng thu hồi hành trang, ảnh hưởng tới nhiệm vụ và tiến trình, khác biệt giữa Singleplayer và Multiplayer.
- **Thế giới và hệ thống** — Quốc gia hoặc địa điểm đầu tiên, cấu trúc bản đồ và thiết kế chi tiết cho kinh tế, tiến trình.
