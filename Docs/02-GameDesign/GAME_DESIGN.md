# Thiết kế game

**Trạng thái: Draft v0.1**

## Mục lục

- [Trải nghiệm người chơi](#trải-nghiệm-người-chơi)
- [Core Gameplay Loop](#core-gameplay-loop)
  - [Product Owner Approved Decisions](#product-owner-approved-decisions)
  - [Gameplay Overview](#gameplay-overview)
  - [Moment-to-Moment Loop](#moment-to-moment-loop)
  - [Journey Loop](#journey-loop)
  - [Long-term Progression Loop](#long-term-progression-loop)
  - [Configurable World Time](#configurable-world-time)
  - [World Gameplay Structure](#world-gameplay-structure)
  - [Death and Recovery](#death-and-recovery)
  - [Gameplay Principles](#gameplay-principles)
  - [Prototype Scope](#prototype-scope)
  - [Risks and Open Questions](#risks-and-open-questions)
  - [Validation Criteria](#validation-criteria)
- [Cơ chế và tiến trình](#cơ-chế-và-tiến-trình)
- [Điều khiển và giao diện](#điều-khiển-và-giao-diện)

## Trải nghiệm người chơi

_Chờ bổ sung và phê duyệt._

## Core Gameplay Loop

**Trạng thái phần: Approved v0.1**

### Product Owner Approved Decisions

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

Các quyết định trên áp dụng ở cấp thiết kế sản phẩm. Phạm vi bản thương mại đầu tiên sẽ được xác định sau khi kiểm chứng gameplay. Phạm vi prototype theo [Project Vision v0.2](../01-Vision/PROJECT_VISION.md#c-initial-prototype). Hồ sơ quyết định được lưu tại [DEC-002](../09-Decisions/DEC-002-CORE-GAMEPLAY-LOOP.md).

### Gameplay Overview

**Approved Design — Ba vòng lặp lồng nhau.**

Người chơi bắt đầu ở một khu dân cư hoặc trạm trekking và có thể tự đặt mục tiêu hoặc chọn nhận nhiệm vụ. Trong chuyến đi, mỗi lần đọc địa hình, chọn hướng và thích nghi là một vòng lặp ngắn. Chuỗi quyết định đó tạo thành hành trình. Kinh nghiệm và tài nguyên tích lũy qua nhiều hành trình hỗ trợ mục tiêu dài hạn, từ học cách đi tuyến khó hơn đến phát triển thành nhà thám hiểm chuyên nghiệp.

### Moment-to-Moment Loop

**Approved Design** — Quan sát → Quyết định → Hành động → Nhận phản hồi → Thích nghi.

Người chơi quan sát địa hình và môi trường, cân nhắc hướng đi rồi di chuyển hoặc tương tác. Họ nhận phản hồi từ nhân vật và môi trường để điều chỉnh theo tình trạng hiện tại. Ví dụ, ở ngã rẽ, người chơi cân nhắc lối dốc ngắn và lối vòng dễ bám dấu. Những gì họ quan sát được khi thử đi giúp họ quyết định tiếp tục hay đổi lối. Nhờ đó, bản thân việc di chuyển tạo ra quyết định có ý nghĩa.

### Journey Loop

**Approved Design** — Chuẩn bị → Lên đường → Khám phá → Đối mặt thử thách → Thích nghi và sinh tồn → Nghỉ ngơi → Tiếp tục hoặc trở về.

Người chơi tự chọn hành trình và có thể lên đường trước khi nhận bất kỳ nhiệm vụ nào. Hành trình không có giới hạn thời lượng cố định và có thể kéo dài qua nhiều phiên chơi. Người chơi có thể sống lâu dài trong thiên nhiên nếu duy trì được khả năng sinh tồn và có thể tiếp tục khám phá sau khi nghỉ mà không cần ghé khu dân cư. Chủ động đổi kế hoạch hoặc trở về an toàn đều có thể là kết quả tích cực.

### Long-term Progression Loop

**Approved Design** — Khám phá và hoạt động → Tích lũy kinh nghiệm và tài nguyên → Phát triển nhân vật và trang bị → Tiếp cận thử thách mới → Tiếp tục khám phá.

Tiến trình dài hạn kết hợp kỹ năng thực tế của người chơi, kinh nghiệm nhân vật và trang bị. Kinh tế hỗ trợ mua bán và kiếm tiền qua nhiệm vụ hoặc hoạt động. Thành tựu khám phá ghi nhận những nơi và thử thách đã trải qua. Các mục tiêu dài hạn gồm chinh phục đỉnh núi, khám phá thế giới và thử sức với địa hình, hành trình khó hơn. Công thức XP, level, skill tree, giá vật phẩm và cơ chế mở khóa để ngỏ cho thiết kế sau.

### Configurable World Time

#### Approved Direction

**Approved Decision — Configurable Time Scale.** Tỷ lệ thời gian thế giới cần có thể cấu hình trong quá trình phát triển, kiểm thử và cân bằng gameplay. Product Owner đã thay thế yêu cầu Real-time 1:1. Lý do và lịch sử thay đổi được ghi trong [DEC-002](../09-Decisions/DEC-002-CORE-GAMEPLAY-LOOP.md#lịch-sử-thay-đổi-time-scale).

#### Proposed Default Configuration

**Proposed — 12x** là tỷ lệ mặc định để bắt đầu playtest. Có thể thử các tỷ lệ khác. Giới hạn cấu hình và tỷ lệ của bản thương mại vẫn để ngỏ.

| Thời gian thực tế | Thời gian thế giới ở 12x |
| --- | --- |
| 1 giây | 12 giây |
| 1 phút | 12 phút |
| 5 phút | 1 giờ |
| 30 phút | 6 giờ |
| 60 phút | 12 giờ |
| 120 phút | 24 giờ |

#### Proposed Time Separation

**Proposed Design** — World Time Scale điều chỉnh nhịp World Clock. Mỗi hệ thống gameplay có quy tắc thời gian riêng theo bảng dưới đây. `Unity Time.timeScale` là khái niệm riêng. Chi tiết triển khai thuộc [Technical Design](../03-TechnicalDesign/TECHNICAL_DESIGN.md).

| Hệ thống | Định hướng đề xuất |
| --- | --- |
| World Clock | Theo Configurable Time Scale |
| Day/Night Cycle | Theo World Clock |
| Character Movement | Giữ tốc độ di chuyển độc lập với World Clock |
| Physics | Giữ nhịp vật lý độc lập với World Clock |
| Animation | Giữ tốc độ animation độc lập với World Clock |
| Camera | Giữ nhịp cập nhật camera độc lập với World Clock |
| Stamina | Cân bằng theo hoạt động nhân vật |
| Hunger and Thirst | Cân bằng riêng |
| Body Temperature | Theo điều kiện môi trường và quy tắc cân bằng |
| Injury and Recovery | Cân bằng riêng |
| Weather | Kết hợp World Clock và quy tắc môi trường |
| Dynamic Events | Theo điều kiện và quy tắc của từng sự kiện |

#### Design Principles

Các nguyên tắc dưới đây ở trạng thái **Proposed**.

- Giữ cảm giác tự nhiên về thời gian và để chu kỳ ngày đêm tác động có ý nghĩa đến quyết định trong hành trình.
- Dành đủ thời gian quan sát, tận hưởng cảnh quan và hạn chế thời gian chờ ít giá trị.
- Cân bằng tốc độ thay đổi các chỉ số sinh tồn theo hoạt động và điều kiện thích hợp, đồng thời giữ tính chân thực và khắc nghiệt của sinh tồn.
- Hỗ trợ các hành trình kéo dài qua nhiều phiên chơi.

#### World Time Open Questions

- Tỷ lệ của bản thương mại và giới hạn cấu hình là bao nhiêu? Người chơi có được tự điều chỉnh Time Scale không?
- Đồng hồ game có đồng bộ với giờ ngoài đời không? Múi giờ được xử lý thế nào giữa các quốc gia và khu vực?
- Thời gian có tiếp tục khi Offline không? Singleplayer xử lý Pause thế nào?
- Ngủ và nghỉ hoạt động ra sao? Có trường hợp nào cho phép chuyển hoặc bỏ qua thời gian?
- Cân bằng World Clock với hệ thống sinh tồn thế nào? Time Scale ảnh hưởng ra sao đến nhiệm vụ, sự kiện và kinh tế?
- Thế giới Online tương lai đồng bộ thời gian thế nào?

### World Gameplay Structure

**Approved Design — Mô hình tổ chức hoạt động gameplay.** Cấu trúc bản đồ, kiến trúc kỹ thuật và địa điểm đầu tiên vẫn để ngỏ.

| Khu vực | Vai trò gameplay |
| --- | --- |
| Settlement | Làng, thị trấn hoặc trạm trekking làm điểm xuất phát. Người chơi có thể chuẩn bị hành trang, mua bán và nhận nhiệm vụ. |
| Wilderness | Tự do khám phá, di chuyển trên nhiều loại địa hình, sinh tồn, gặp sự kiện cố định và ngẫu nhiên, nghỉ ngơi hoặc cắm trại. Người chơi có thể tiếp tục hành trình mà không có thời lượng cố định. |
| Points of Interest | Đỉnh núi, cảnh quan thiên nhiên, điểm khám phá và địa điểm đặc biệt cho người chơi tự chọn làm mục tiêu. |

### Death and Recovery

**Approved Decision.** Nhân vật có thể tử vong. Người chơi được hồi sinh và chịu tổn thất vật phẩm hoặc tiền. Điều kiện và hệ quả cụ thể được ghi trong [Open Questions](#open-questions).

### Gameplay Principles

Các nguyên tắc sau ở trạng thái **Approved Design**.

| Nguyên tắc | Ý nghĩa trong Trekking Online |
| --- | --- |
| Player Freedom | Người chơi tự chọn mục tiêu, lộ trình và thời điểm đổi kế hoạch. |
| Meaningful Decisions | Mỗi lựa chọn quan trọng có sự đánh đổi mà người chơi có thể cân nhắc và nhận thấy qua phản hồi. |
| Realistic Consequences | Hệ quả phản ánh nhất quán tác động của địa hình, môi trường, sự chuẩn bị và hành động. |
| Fair Difficulty | Thử thách sinh tồn vẫn khắc nghiệt. Tín hiệu đủ rõ để người chơi cân nhắc rủi ro và hiểu hệ quả. |
| Emergent Gameplay | Địa hình, môi trường, sự kiện và lựa chọn có thể kết hợp thành các tình huống khác nhau giữa những chuyến đi. |
| Continuous Progression | Mỗi chuyến đi có thể giúp người chơi rèn kỹ năng, tích lũy kinh nghiệm hoặc chuẩn bị tốt hơn cho thử thách sau. |
| Respect Player Time | Thời gian dành cho hành trình nên tạo cơ hội quan sát, quyết định hoặc học hỏi. Đánh giá trải nghiệm qua cả phiên ngắn và nhiều phiên liên tiếp. |
| Survival First | Ưu tiên sống sót khi mục tiêu trở nên quá rủi ro. Nghỉ ngơi, đổi đường hoặc trở về an toàn đều là lựa chọn có giá trị. |

### Prototype Scope

Initial Prototype theo [Project Vision v0.2](../01-Vision/PROJECT_VISION.md#c-initial-prototype) dùng một Unity Project, một nhân vật placeholder, một camera ban đầu và một địa hình nhỏ. Phạm vi kiểm thử gồm điều khiển và di chuyển cơ bản trên mặt bằng và đoạn dốc, va chạm và trọng lực.

Configurable World Time, Day/Night Cycle, Economy, Survival, Inventory, Progression, Dynamic Events, Multiplayer và Core Gameplay Loop đầy đủ nằm ngoài phạm vi Initial Prototype. Các hệ thống này sẽ được xem xét khi xác định phạm vi phát triển phù hợp.

### Risks and Open Questions

**Rủi ro cần kiểm chứng qua playtest, kể cả ở 12x.**

- Chu kỳ ngày đêm quá nhanh hoặc quá chậm so với quy mô địa hình và tốc độ di chuyển. Người chơi có thể thiếu thời gian quan sát cảnh quan hoặc phải chờ lâu khi nghỉ hay gặp thời tiết xấu.
- Nhịp World Clock có thể lệch với tốc độ thay đổi chỉ số sinh tồn. Nhiệm vụ và sự kiện có thể xung đột về thời điểm hoặc thời lượng.
- Nếu đồng bộ với giờ thực, người chỉ rảnh ban đêm có thể thường gặp cùng điều kiện ánh sáng. Phiên ngắn có thể bỏ lỡ các thời điểm quan trọng trong ngày.
- Đồng bộ thời gian trong Multiplayer làm tăng độ phức tạp triển khai. Kiểm thử nhiều tỷ lệ và tương tác giữa các hệ thống làm tăng khối lượng phát triển và QA cho solo developer.

#### Open Questions

| Hạng mục | Câu hỏi còn mở |
| --- | --- |
| Configurable World Time | Xem [World Time Open Questions](#world-time-open-questions). |
| Death and Recovery | Hồi sinh ở đâu và với điều kiện nào? Mất bao nhiêu vật phẩm hoặc tiền? Có thể thu hồi hành trang không? Tử vong ảnh hưởng thế nào đến nhiệm vụ và tiến trình? Singleplayer và Multiplayer khác nhau thế nào? |
| World Gameplay Structure | Quốc gia và địa điểm đầu tiên là đâu? Bản đồ sẽ được tổ chức như thế nào? |

### Validation Criteria

Các tiêu chí dưới đây dùng để định hướng playtest trong tương lai.

- Người chơi nêu được các lựa chọn khả dụng và lý do chọn một phương án.
- Địa hình và môi trường tạo ra quyết định có ý nghĩa. Người chơi chỉ ra được điều gì khiến họ giữ hoặc đổi lộ trình.
- Người chơi tự đặt được mục tiêu và lên đường mà không cần nhận nhiệm vụ.
- Sinh tồn tạo thử thách và người chơi thấy hệ quả công bằng vì họ hiểu được dấu hiệu và nguyên nhân, kể cả khi phải đổi kế hoạch.
- Người chơi nêu được lý do muốn tiếp tục khám phá sau một hành trình.
- Chu kỳ ngày đêm phù hợp với nhịp chơi. Người chơi có đủ thời gian quan sát, tận hưởng thiên nhiên và đưa ra quyết định với lượng chờ ít giá trị ở mức chấp nhận được.
- Các chỉ số sinh tồn thay đổi với nhịp phù hợp với hoạt động và điều kiện môi trường.
- Người chơi có thể tiếp tục hành trình qua nhiều phiên chơi.
- Có thể điều chỉnh tỷ lệ thời gian trong quá trình phát triển và playtest. Trải nghiệm thực tế ở 12x được dùng để đánh giá mức mặc định đề xuất và cân nhắc các tỷ lệ khác.

## Cơ chế và tiến trình

_Chờ bổ sung và phê duyệt._

## Điều khiển và giao diện

_Chờ bổ sung và phê duyệt._
