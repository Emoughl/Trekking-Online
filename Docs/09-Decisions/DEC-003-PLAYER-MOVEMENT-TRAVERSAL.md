# DEC-003 — Player Movement & Traversal

**Trạng thái hồ sơ: Accepted v0.1**

## Bối cảnh

[Project Vision v0.2](../01-Vision/PROJECT_VISION.md) và [Core Gameplay Loop v0.1](../02-GameDesign/GAME_DESIGN.md#core-gameplay-loop) đã được phê duyệt. DESIGN-002.02 ghi nhận các quyết định di chuyển ở cấp sản phẩm và đưa ra thiết kế định tính để review trong [Player Movement & Traversal](../02-GameDesign/GAME_DESIGN.md#player-movement--traversal).

Kết quả review là **PASS**. Product Owner đã chính thức phê duyệt Player Movement & Traversal v0.1.

## Quyết định đã được Product Owner xác nhận

| Hạng mục | Quyết định |
| --- | --- |
| Control Style | Hybrid – dễ điều khiển nhưng chuyển động chân thực |
| Movement Stances | Đầy đủ, bao gồm cả bò và trườn khi cần thiết |
| Jumping | Nhảy có giới hạn thực tế, phụ thuộc địa hình và thể trạng |
| Climbing | Leo trèo chân thực, bao gồm leo núi bằng trang bị chuyên dụng |
| Balance and Falling | Phụ thuộc địa hình, thời tiết, tốc độ, trang bị và thể trạng |
| Backpack Weight | Ảnh hưởng tốc độ, thể lực, thăng bằng và khả năng leo trèo |
| Water Traversal | Lội suối, bơi, dòng chảy và nguy cơ đuối nước |
| Terrain Surfaces | Đặc tính riêng cho đất, đá, cỏ, bùn, tuyết, băng, cát và các bề mặt khác |
| Trekking Equipment | Có công dụng thực tế tùy địa hình, kỹ năng và cách sử dụng |
| Movement Assistance | Kết hợp thao tác thủ công và hỗ trợ thông minh, tránh thao tác rườm rà |

## Lý do và ảnh hưởng đến thiết kế

- Hybrid Control giúp người chơi dễ điều khiển trong lúc đọc địa hình, chọn tư thế và xử lý rủi ro. Các hành động thủ công và hỗ trợ cần cho phản hồi nhất quán ở cả hai góc nhìn.
- Nhảy, leo, vượt nước và lấy lại thăng bằng tạo sự đánh đổi giữa lộ trình, thể trạng và công dụng của trang bị. Địa hình, thời tiết và trọng lượng hành trang ảnh hưởng cả quyết định chuẩn bị lẫn cách di chuyển trong hành trình.
- Kỹ năng thực tế của người chơi, kinh nghiệm nhân vật và trang bị có vai trò riêng trong tiến trình. Các cơ chế chi tiết và phạm vi bản thương mại đầu tiên vẫn để ngỏ.
- Configurable Time Scale tiếp tục là quyết định đã duyệt. Tỷ lệ 12x và việc tách tốc độ di chuyển, vật lý, animation khỏi World Time Scale vẫn là đề xuất theo [DEC-002](DEC-002-CORE-GAMEPLAY-LOOP.md).

## Approved Designs

- Định hướng Realistic Traversal Simulation và triết lý Easy to Control, Hard to Master.
- Bốn nhóm trạng thái ở cấp gameplay gồm Ground Movement, Climbing and Obstacle Traversal, Water Movement và Unstable Movement.
- Ảnh hưởng định tính của các yếu tố di chuyển và đặc tính định tính của bề mặt.
- Định hướng nhảy, thăng bằng, trượt ngã và phục hồi.
- Vai trò gameplay của các nhóm trang bị trekking.
- Phân bổ giữa thao tác thủ công và hỗ trợ điều khiển thông minh.

## Đề xuất chưa được phê duyệt

Tỷ lệ mặc định 12x và Proposed Time Separation vẫn ở trạng thái **Proposed** theo [Core Gameplay Loop](../02-GameDesign/GAME_DESIGN.md#configurable-world-time).

## Validation Criteria

[Movement Validation Criteria](../02-GameDesign/GAME_DESIGN.md#movement-validation-criteria) dùng để định hướng playtest tương lai.

## Rủi ro

- Khối lượng phát triển, chi phí animation và 3D assets, đặc biệt với leo trèo và dây thừng, có thể vượt nguồn lực của solo developer.
- Phản hồi điều khiển, chuyển trạng thái, camera clipping và motion sickness cần kiểm chứng ở cả hai góc nhìn. Hỗ trợ tự động quá mức hoặc trượt ngã khó hiểu có thể ảnh hưởng đến quyền kiểm soát và cảm giác công bằng.
- Mắc kẹt do va chạm, hiệu năng trên phần cứng thấp, điều khiển Mobile và đồng bộ Multiplayer là các rủi ro riêng. Số tổ hợp trạng thái, địa hình, thời tiết và trang bị làm tăng khối lượng QA.

## Open Questions

- Tốc độ từng trạng thái, chuyển tư thế, giới hạn độ dốc và nhảy, thăng bằng, phục hồi, điều kiện trượt, ngã và chấn thương.
- Cách nhận biết bề mặt, ảnh hưởng định lượng của hành trang, leo và dây thừng, bơi, dòng chảy, đuối nước và công dụng cụ thể của trang bị.
- Mức hỗ trợ tự động, khả năng tùy chỉnh, Input Mapping PC và Mobile, khác biệt giữa First-person và Third-person.
- Tích hợp Survival, phạm vi bản thương mại đầu tiên, kiến trúc kỹ thuật và đồng bộ Multiplayer. Danh sách chi tiết được duy trì trong [Movement Open Questions](../02-GameDesign/GAME_DESIGN.md#movement-open-questions).

## Initial Prototype Scope

Phạm vi theo [Project Vision v0.2](../01-Vision/PROJECT_VISION.md#c-initial-prototype) gồm một Unity Project, một nhân vật placeholder, một camera ban đầu và một địa hình nhỏ. Kiểm thử chỉ tập trung vào điều khiển, di chuyển cơ bản trên mặt bằng và đoạn dốc, va chạm và trọng lực. Các cơ chế traversal nâng cao thuộc phạm vi thiết kế sản phẩm.
