# DEC-004 — Survival & Character Condition

**Trạng thái hồ sơ: Draft v0.1 – Pending Product Owner Review**

## Bối cảnh

[Project Vision v0.2](../01-Vision/PROJECT_VISION.md) đã xác định sinh tồn chân thực và khắc nghiệt. [Core Gameplay Loop](DEC-002-CORE-GAMEPLAY-LOOP.md) và [Player Movement & Traversal](DEC-003-PLAYER-MOVEMENT-TRAVERSAL.md) đã được phê duyệt. DESIGN-002.03 ghi nhận các quyết định về tình trạng nhân vật và trình các đề xuất trong [Survival & Character Condition](../02-GameDesign/GAME_DESIGN.md#survival--character-condition).

## Quyết định đã được Product Owner xác nhận

| Hạng mục | Quyết định |
| --- | --- |
| Survival Simulation | Chân thực và khắc nghiệt – các hệ thống tương tác với nhau |
| Stamina and Fatigue | Stamina, Fatigue và khả năng hồi phục phụ thuộc tình trạng cơ thể |
| Hunger and Nutrition | Đói, năng lượng, dinh dưỡng, chất lượng và tình trạng thực phẩm |
| Hydration | Mất nước, chất lượng nguồn nước, lọc và xử lý nước |
| Thermoregulation | Ảnh hưởng bởi nhiệt độ, gió, mưa, độ ướt, trang bị và hoạt động |
| Health and Injury | Sức khỏe tổng thể kết hợp chấn thương từng bộ phận và ảnh hưởng chức năng |
| Illness and Disease | Bệnh tật, nhiễm trùng, ngộ độc và các vấn đề do môi trường |
| Sleep and Recovery | Chất lượng ngủ phụ thuộc nơi nghỉ, trang bị, môi trường và tình trạng cơ thể |
| Altitude and Acclimatization | Mô phỏng thích nghi độ cao, thiếu oxy và nguy cơ bệnh độ cao |
| Mental Condition | Có trạng thái tinh thần ảnh hưởng gameplay nhưng không tước quyền điều khiển |
| First Aid and Treatment | Điều trị theo loại chấn thương, bệnh tật, trang bị và thời gian hồi phục |
| Character Condition UI | Kết hợp HUD tùy chỉnh, biểu hiện nhân vật và bảng tình trạng chi tiết |
| Danger Feedback | Kết hợp tín hiệu cơ thể, âm thanh, hình ảnh và cảnh báo theo mức nguy hiểm |
| Survival Difficulty | Cho phép tùy chỉnh độ khắc nghiệt, giữ nguyên nguyên tắc sinh tồn cốt lõi |

## Lý do và ảnh hưởng đến thiết kế

- Tình trạng cơ thể và môi trường tác động đến chuẩn bị, nhịp di chuyển, lộ trình, thời điểm nghỉ và lựa chọn quay về. Tương tác cần dễ hiểu để người chơi cân nhắc hệ quả mà vẫn giữ được chiều sâu sinh tồn.
- Chấn thương bộ phận và bệnh tật có thể ảnh hưởng đến chức năng. Hồi phục, điều trị và thích nghi cần phù hợp với tình trạng và điều kiện của hành trình. Mental Condition giữ quyền điều khiển ở người chơi.
- HUD tùy chỉnh và cảnh báo đa phương thức giúp nhận biết rủi ro. Tùy chỉnh độ khó giữ nguyên nguyên tắc sinh tồn cốt lõi.
- Giữ quyết định hồi sinh với tổn thất vật phẩm hoặc tiền và Configurable Time Scale theo DEC-002. Mức 12x và Proposed Time Separation vẫn là đề xuất.

## Proposed Designs

- Interconnected Survival Simulation và năm nhóm chức năng ở cấp gameplay. Các ảnh hưởng định tính từ tài nguyên cơ thể, môi trường, chấn thương, bệnh, tinh thần, hồi phục và thích nghi cần được review.
- Chuỗi tương tác minh họa giữa thể lực, nước, hành trang, thăng bằng và chấn thương. Prevent Unfair Death Spiral là nguyên tắc đề xuất để dấu hiệu và cơ hội phản ứng tương xứng với rủi ro.
- Ba lớp Minimal HUD, Character Feedback và Detailed Condition Panel. Các nhóm tùy chỉnh độ khó và tiêu chí playtest được ghi trong GDD.

## Rủi ro

- Phạm vi đối với solo developer, chi phí animation và phản hồi nghe nhìn, hiệu năng và khối lượng QA giữa nhiều tổ hợp trạng thái.
- Quá tải chỉ số và cảnh báo, mô phỏng dinh dưỡng quá sâu, xung đột giữa độ khó và khả năng tiếp cận.
- Suy kiệt thiếu công bằng, chấn thương hoặc bệnh kéo dài, khai thác hồi phục và nhịp Survival lệch với World Time Scale.
- UI Mobile, đồng bộ Multiplayer và nguy cơ mô hình bị hiểu nhầm là hướng dẫn sinh tồn hoặc y khoa ngoài đời. Xem [Survival Risks](../02-GameDesign/GAME_DESIGN.md#survival-risks).

## Open Questions

- Chỉ số, đơn vị, giới hạn, công thức, dinh dưỡng, thực phẩm, nước, thân nhiệt và độ ướt.
- Bộ phận cơ thể, chấn thương, bệnh, nhiễm trùng, ngộ độc, vật phẩm y tế và điều trị, nghỉ, ngủ, thích nghi độ cao và tinh thần.
- Tương tác hệ thống, cảnh báo, HUD, cấu hình độ khó, tử vong và hồi sinh, World Time Scale, Offline Progression và Pause.
- Phạm vi bản thương mại đầu tiên, kiến trúc, hiệu năng và đồng bộ Multiplayer. Xem [Survival Open Questions](../02-GameDesign/GAME_DESIGN.md#survival-open-questions).

## Initial Prototype Scope

Phạm vi theo [Project Vision v0.2](../01-Vision/PROJECT_VISION.md#c-initial-prototype) gồm một Unity Project, một nhân vật placeholder, một camera và địa hình nhỏ để thử điều khiển, di chuyển, va chạm và trọng lực trên mặt bằng và đoạn dốc. Các hệ thống Survival & Character Condition nằm ngoài phạm vi Initial Prototype.
