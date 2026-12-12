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
- [Player Movement & Traversal](#player-movement--traversal)
  - [Product Owner Approved Decisions for Movement](#product-owner-approved-decisions-for-movement)
  - [Movement Design Overview](#movement-design-overview)
  - [Movement State Groups](#movement-state-groups)
  - [Movement Factors](#movement-factors)
  - [Terrain Surface Gameplay](#terrain-surface-gameplay)
  - [Jumping and Falling](#jumping-and-falling)
  - [Trekking Equipment](#trekking-equipment)
  - [Hybrid Control and Movement Assistance](#hybrid-control-and-movement-assistance)
  - [Integration with Approved Game Design](#integration-with-approved-game-design)
  - [Initial Prototype Scope](#initial-prototype-scope)
  - [Movement Risks and Open Questions](#movement-risks-and-open-questions)
  - [Movement Validation Criteria](#movement-validation-criteria)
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

## Player Movement & Traversal

**Trạng thái phần: Approved v0.1**

### Product Owner Approved Decisions for Movement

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

Đây là các quyết định ở cấp thiết kế sản phẩm. Phạm vi bản thương mại đầu tiên vẫn là câu hỏi mở. Phạm vi thử nghiệm đầu tiên theo [Initial Prototype Scope](#initial-prototype-scope). Xem [DEC-003](../09-Decisions/DEC-003-PLAYER-MOVEMENT-TRAVERSAL.md) để tra cứu hồ sơ quyết định.

### Movement Design Overview

**Approved Design — Realistic Traversal Simulation.** *Easy to Control, Hard to Master.*

Di chuyển là một phần cốt lõi của trekking. Người chơi dễ bắt đầu điều khiển và dần thành thạo việc đọc địa hình, chọn tư thế và đánh giá rủi ro. Chuyển động và phản hồi cần cho thấy vì sao bề mặt, thời tiết, thể trạng hoặc trang bị làm thay đổi lựa chọn. Hành động rủi ro có hệ quả phù hợp. Hỗ trợ thông minh giảm thao tác lặp và giữ quyền quyết định ở người chơi.

### Movement State Groups

**Approved Design** — Bốn nhóm mô tả hành vi ở cấp gameplay. Animation, tốc độ, input, điều kiện chuyển trạng thái và kiến trúc State Machine vẫn để ngỏ.

#### Ground Movement

| Trạng thái hoặc tư thế | Vai trò gameplay |
| --- | --- |
| Idle | Dừng di chuyển để quan sát hoặc cân nhắc hướng đi. |
| Slow Walk | Tiến chậm khi cần quan sát bước đi hoặc kiểm soát hướng. |
| Walk | Di chuyển ở nhịp thông thường trên đoạn đường phù hợp. |
| Run | Tăng nhịp di chuyển khi người chơi muốn đi nhanh hơn. |
| Sprint | Tăng tốc trong đoạn ngắn khi tình huống và thể trạng cho phép. |
| Crouch | Hạ thấp người để di chuyển qua chỗ có khoảng trống hạn chế. |
| Crawl | Bò bằng tay và gối qua chỗ cần tư thế thấp. |
| Prone hoặc Belly Crawl | Nằm sấp hoặc trườn sát mặt đất khi cần khoảng trống thấp hơn. |

#### Climbing and Obstacle Traversal

| Hành động | Vai trò gameplay |
| --- | --- |
| Step Over | Bước qua vật cản thấp. |
| Vault | Vượt qua vật cản khi có chỗ tiếp đất phù hợp. |
| Mantle | Bám mép rồi đưa người lên bề mặt cao hơn. |
| Scrambling | Dùng thêm tay để hỗ trợ di chuyển trên địa hình dốc hoặc gồ ghề. |
| Rock Climbing | Leo trên địa hình đá có thử thách cao hơn so với đi bộ. |
| Equipment-assisted Climbing | Leo địa hình cần trang bị chuyên dụng. |

Khả năng thực hiện có thể phụ thuộc địa hình, độ cao và hình dạng vật cản, thể trạng, kỹ năng, trọng lượng hành trang, trang bị và điều kiện môi trường. Rope physics, IK, animation và cơ chế đặt điểm neo thuộc các quyết định thiết kế sau.

#### Water Movement

| Trạng thái hoặc tình huống | Vai trò gameplay |
| --- | --- |
| Wading | Lội qua nước khi còn có thể di chuyển với chân chạm đáy. |
| Swimming | Di chuyển bằng cách bơi. |
| Movement Against Current | Điều chỉnh hướng và nỗ lực để ứng phó với dòng chảy. |
| Loss of Swimming Ability | Mất khả năng duy trì việc bơi khi điều kiện vượt quá khả năng hiện tại. |
| Drowning Risk | Tình huống có nguy cơ đuối nước cần phản hồi rõ ràng. |

Độ sâu, dòng chảy, thể trạng và hành trang có thể ảnh hưởng đến khả năng vượt nước. Ngưỡng độ sâu, tốc độ dòng chảy và quy tắc đuối nước vẫn để ngỏ.

#### Unstable Movement

Nhóm gồm **Loss of Balance** (mất thăng bằng), **Stumble** (loạng choạng), **Slip** (trượt chân), **Slide** (trượt dọc bề mặt), **Fall** (ngã hoặc rơi) và **Recovery** (lấy lại kiểm soát). Môi trường và tình trạng nhân vật có thể ảnh hưởng đến từng tình huống. Ragdoll, procedural animation và cách xử lý vật lý là các câu hỏi kỹ thuật.

### Movement Factors

**Approved Design** — Ảnh hưởng định tính để đánh giá trong playtest.

| Yếu tố | Ảnh hưởng tiềm năng |
| --- | --- |
| Terrain Slope | Tốc độ, thể lực và khả năng giữ thăng bằng. |
| Surface Type | Độ bám, độ ổn định và tốc độ. |
| Weather | Độ bám và điều kiện di chuyển. |
| Backpack Weight | Tốc độ, thể lực, thăng bằng và khả năng leo trèo. |
| Stamina | Khả năng duy trì hoạt động. |
| Injury | Khả năng thực hiện hành động. |
| Equipment | Hỗ trợ di chuyển và giảm rủi ro tùy địa hình, kỹ năng và cách sử dụng. |
| Player Skill | Kỹ năng thực tế của người chơi khi quan sát, chọn lộ trình và điều khiển. |
| Character Experience | Tiến trình của nhân vật có thể hỗ trợ một số hành động. Phạm vi hỗ trợ vẫn để ngỏ. |

Công thức, hệ số, xác suất và ngưỡng gameplay sẽ được xác định sau.

### Terrain Surface Gameplay

**Approved Design** — Đặc tính định tính cho các bề mặt tham chiếu. Danh sách có thể mở rộng theo địa hình cần thiết.

| Bề mặt | Đặc tính định tính |
| --- | --- |
| Dirt | Bề mặt tiêu chuẩn, có thể giảm độ bám khi ướt. |
| Rock | Độ ổn định thay đổi theo loại đá và điều kiện. |
| Grass | Có thể che khuất vật cản và trơn khi ẩm. |
| Mud | Có thể giảm tốc độ, tăng tiêu hao thể lực và nguy cơ trượt. |
| Snow | Độ sâu và độ nén có thể ảnh hưởng việc di chuyển. |
| Ice | Độ bám thấp. Trang bị phù hợp có vai trò quan trọng. |
| Sand | Độ lún và độ dốc có thể ảnh hưởng tốc độ và thể lực. |

Hệ số ma sát, tốc độ và mức tiêu hao thể lực vẫn để ngỏ.

### Jumping and Falling

**Approved Direction** — Nhảy có giới hạn thực tế, phụ thuộc địa hình và thể trạng. Mất thăng bằng và trượt ngã chịu ảnh hưởng của địa hình, thời tiết, tốc độ, trang bị và thể trạng.

**Approved Design** — Nhảy dùng để vượt địa hình. Hành trang và chấn thương có thể ảnh hưởng khả năng nhảy. Rủi ro mất thăng bằng cần có tín hiệu dễ nhận biết. Trượt hoặc ngã có thể tạo hệ quả tùy tình huống. Khi điều kiện cho phép, người chơi có thể có cơ hội lấy lại kiểm soát. Độ cao và khoảng cách nhảy, fall damage, xác suất ngã và quy tắc phục hồi vẫn để ngỏ.

### Trekking Equipment

**Approved Design** — Các nhóm dưới đây minh họa vai trò trang bị theo địa hình, kỹ năng và cách sử dụng.

| Nhóm trang bị | Vai trò gameplay |
| --- | --- |
| Trekking Poles | Hỗ trợ giữ thăng bằng và phân bổ sức lực trên địa hình phù hợp. |
| Hiking Footwear | Hỗ trợ độ bám và ổn định khi di chuyển. |
| Climbing Rope và Harness | Hỗ trợ leo trèo chuyên dụng và giảm một số rủi ro. |
| Crampons và Ice Axe | Hỗ trợ độ bám hoặc vượt địa hình băng, tuyết phù hợp. |
| Trang bị hỗ trợ khác | Cân nhắc theo môi trường và thử thách cụ thể. |

Danh sách vật phẩm chính thức, công dụng cụ thể, chỉ số, giá bán, độ bền và điều kiện mở khóa vẫn để ngỏ.

### Hybrid Control and Movement Assistance

**Approved Direction** — Kết hợp thao tác thủ công và hỗ trợ thông minh để điều khiển dễ tiếp cận và chuyển động chân thực.

**Approved Design** — Định hướng phân bổ thao tác để kiểm chứng.

| Hành động | Định hướng điều khiển |
| --- | --- |
| Walking and Running | Chủ động. |
| Small Obstacle Traversal | Có thể hỗ trợ tự động. |
| Mantling | Chủ động kết hợp hỗ trợ. |
| Technical Climbing | Chủ động. |
| Balance | Kết hợp điều khiển và hỗ trợ. |
| Rope Usage | Chủ động. |
| Stance Transition | Chủ động hoặc hỗ trợ theo ngữ cảnh. |
| Recovery | Phụ thuộc tình huống. |

Hỗ trợ tập trung vào thao tác nhỏ, lặp lại và ít giá trị quyết định. Người chơi giữ quyền kiểm soát các thử thách chính và nhận phản hồi rõ khi hành động có rủi ro. Thiết kế cần xét khả năng tiếp cận và sự nhất quán giữa First-person và Third-person. Phím điều khiển, controller mapping, touch controls, giao diện và tùy chỉnh mức hỗ trợ vẫn để ngỏ.

### Integration with Approved Game Design

- [Moment-to-Moment Loop](#moment-to-moment-loop) liên kết việc đọc địa hình với chọn hành động, nhận phản hồi và thích nghi.
- [Journey Loop](#journey-loop) đặt lựa chọn lộ trình, tư thế và trang bị trong bối cảnh chuẩn bị, sinh tồn và quyết định đi tiếp hoặc quay về.
- [Long-term Progression Loop](#long-term-progression-loop) liên kết kỹ năng thực tế của người chơi, kinh nghiệm nhân vật và trang bị với hành trình khó hơn.
- [Gameplay Principles](#gameplay-principles) định hướng các đánh đổi về an toàn và lộ trình (Survival First, Meaningful Decisions), hệ quả nhất quán và dễ hiểu (Realistic Consequences, Fair Difficulty), cùng mức hỗ trợ phù hợp cho thao tác lặp (Respect Player Time).

[Configurable Time Scale](#configurable-world-time) vẫn là **Approved Decision** và 12x vẫn là mức mặc định **Proposed** cho World Clock. Theo [Proposed Time Separation](#proposed-time-separation), tốc độ di chuyển, vật lý và animation vận hành độc lập với hệ số World Time Scale. Cách tách thời gian vận hành vẫn ở trạng thái **Proposed**.

### Initial Prototype Scope

Theo [Initial Prototype trong Project Vision](../01-Vision/PROJECT_VISION.md#c-initial-prototype), phạm vi gồm một Unity Project, một nhân vật placeholder, một camera ban đầu và một địa hình nhỏ để kiểm thử điều khiển, di chuyển cơ bản, va chạm và trọng lực trên mặt bằng và đoạn dốc.

Ngoài phạm vi prototype gồm bộ tư thế đầy đủ, nhảy và leo trèo nâng cao, hệ thống dây thừng, bơi và dòng chảy, thăng bằng và ngã nâng cao, mô phỏng trọng lượng hành trang và bề mặt, hệ thống trang bị, animation nâng cao, IK và Multiplayer.

### Movement Risks and Open Questions

#### Movement Risks

- **Sản xuất.** Khối lượng triển khai có thể quá lớn với solo developer. Animation và 3D assets có chi phí sản xuất riêng, đặc biệt với leo trèo và dây thừng.
- **Cảm giác điều khiển.** Độ chân thực có thể xung đột với phản hồi điều khiển. Chuyển trạng thái thiếu nhất quán, hỗ trợ tự động quá mức hoặc trượt ngã khó hiểu có thể làm giảm quyền kiểm soát và cảm giác công bằng.
- **Góc nhìn.** Cần kiểm chứng camera clipping, motion sickness và sự nhất quán khi cân bằng First-person với Third-person.
- **Địa hình, hiệu năng và nền tảng.** Va chạm hoặc vật lý có thể làm nhân vật mắc kẹt. Phần cứng thấp cần được kiểm tra hiệu năng. Điều khiển trên Mobile và đồng bộ Multiplayer có thêm độ phức tạp.
- **QA.** Số tổ hợp giữa trạng thái, bề mặt, thời tiết và trang bị có thể làm tăng đáng kể khối lượng kiểm thử.

#### Movement Open Questions

| Hạng mục | Câu hỏi còn mở |
| --- | --- |
| Tốc độ, tư thế và giới hạn | Mỗi trạng thái có tốc độ nào? Điều kiện chuyển tư thế là gì? Giới hạn độ dốc và giới hạn nhảy được xác định thế nào? |
| Thăng bằng và chấn thương | Cơ chế giữ thăng bằng và phục hồi hoạt động ra sao? Điều kiện nào dẫn tới trượt, ngã hoặc chấn thương? |
| Bề mặt và hành trang | Làm sao xác định loại bề mặt địa hình? Hành trang ảnh hưởng định lượng thế nào? |
| Leo trèo, vượt nước và trang bị | Cơ chế leo và dùng dây thừng hoạt động ra sao? Bơi, dòng chảy và đuối nước được xử lý thế nào? Công dụng cụ thể của từng trang bị là gì? |
| Hỗ trợ và góc nhìn | Mức hỗ trợ tự động là bao nhiêu và người chơi có thể tùy chỉnh ra sao? Input Mapping trên PC và Mobile thế nào? First-person và Third-person khác nhau ở đâu? |
| Tích hợp và phạm vi | Di chuyển tích hợp với Survival thế nào? Bản thương mại đầu tiên gồm những gì? Kiến trúc kỹ thuật và đồng bộ Multiplayer sẽ được quyết định ra sao? |

### Movement Validation Criteria

Các tiêu chí sau định hướng playtest trong tương lai.

- Người chơi hiểu cách điều khiển và nhận được phản hồi phù hợp.
- Các bề mặt cho cảm giác khác nhau, ảnh hưởng đến việc đọc địa hình và chọn lộ trình.
- Mỗi tư thế di chuyển có mục đích gameplay rõ ràng.
- Nhảy giữ cảm giác trekking chân thực và leo trèo tạo thử thách phù hợp.
- Người chơi hiểu nguyên nhân và nhận ra tín hiệu khi trượt hoặc ngã.
- Hành trang tạo sự đánh đổi dễ nhận thấy và trang bị phát huy công dụng phù hợp với tình huống.
- Hỗ trợ thông minh giảm thao tác rườm rà và người chơi vẫn kiểm soát hành động quan trọng.
- Lỗi va chạm hoặc chuyển trạng thái hiếm khi làm người chơi mắc kẹt.
- Di chuyển phù hợp với cả First-person và Third-person.
- Hiệu năng được kiểm chứng trên cấu hình mục tiêu sau khi cấu hình đó được xác định.

## Cơ chế và tiến trình

_Chờ bổ sung và phê duyệt._

## Điều khiển và giao diện

_Chờ bổ sung và phê duyệt._
