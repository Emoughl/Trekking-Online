# Project Vision v0.2

**Trạng thái: Approved v0.2**

Trekking Online là game indie thương mại mô phỏng trekking, phiêu lưu, khám phá và sinh tồn trong thế giới mở. Tài liệu này diễn giải các quyết định đã xác nhận trong [DEC-001](../09-Decisions/DEC-001-PRODUCT-VISION.md), dựa trên [bối cảnh dự án](PROJECT_CONTEXT.md).

## Mục lục

- [Quyết định đã được Product Owner xác nhận](#quyết-định-đã-được-product-owner-xác-nhận)
- [Định hướng thiết kế đề xuất](#định-hướng-thiết-kế-đề-xuất)
- [Đối tượng người chơi](#đối-tượng-người-chơi)
- [Điểm khác biệt](#điểm-khác-biệt)
- [Tầm nhìn tương lai](#tầm-nhìn-tương-lai)
- [Phạm vi phát triển](#phạm-vi-phát-triển)
- [Vấn đề còn mở](#vấn-đề-còn-mở)

## Quyết định đã được Product Owner xác nhận

| Hạng mục | Quyết định |
| --- | --- |
| Tên dự án | Trekking Online |
| Mục tiêu sản phẩm | Game indie thương mại hoàn chỉnh |
| Gameplay cốt lõi | Cân bằng mô phỏng trekking và phiêu lưu |
| Góc nhìn | Cho phép chuyển đổi First-person và Third-person |
| Bối cảnh | Nhiều quốc gia trên thế giới |
| Phong cách mỹ thuật | Realistic 3D tối ưu hiệu năng |
| Sự kiện hành trình | Kết hợp sự kiện cố định và ngẫu nhiên |
| Sinh tồn | Chân thực và khắc nghiệt |
| Cấu trúc gameplay | Khám phá tự do kết hợp nhiệm vụ và hành trình |
| Tầm nhìn Multiplayer | Thế giới Online nhiều người chơi trong tương lai |
| Mô hình phát triển | Solo Developer part-time với hỗ trợ từ AI |
| Nền tảng ưu tiên | PC |
| Nền tảng tương lai | Mobile |
| Triết lý phát triển | Think Big, Start Small, Build to Last |

Các quyết định trên mô tả tầm nhìn sản phẩm. Phạm vi từng giai đoạn được xác định trong mục [Phạm vi phát triển](#phạm-vi-phát-triển).

## Định hướng thiết kế đề xuất

### Bản sắc và lời hứa

- **Định vị (Proposed)** — Open World Trekking Survival Adventure.
- **Tagline (Proposed)** — *Every trail tells a different story.* Mỗi cung đường là một câu chuyện khác nhau.

**Lời hứa với người chơi** là những hành trình trekking đáng nhớ, nơi địa hình, thiên nhiên, sự chuẩn bị, các sự kiện và quyết định của người chơi định hình câu chuyện của mỗi chuyến đi. Giá trị của hành trình nằm ở cách người chơi tự chọn lối đi, tìm nhịp bước, thích nghi và trở về an toàn. Những khoảnh khắc thư giãn giữa thiên nhiên đi cùng cảm giác nỗ lực khi vượt qua một đoạn khó.

### Bảy trụ cột gameplay dài hạn

Các diễn giải và cơ chế dưới đây là **Proposed** ở cấp thiết kế chi tiết. Các quyết định đã xác nhận về góc nhìn, sinh tồn, sự kiện và Online được áp dụng theo bảng ở trên.

| Trụ cột | Định hướng dài hạn |
| --- | --- |
| World Exploration | Khám phá nhiều vùng địa lý và quốc gia, tự chọn lối đi và tìm địa điểm, cảnh quan hoặc bí mật. Người chơi đọc địa hình để quyết định cách di chuyển. |
| Realistic Trekking | Di chuyển trên nhiều loại địa hình. Độ dốc, thể lực và trọng lượng hành trang ảnh hưởng tới cách đi. Phản hồi di chuyển chân thực, nhất quán ở First-person và Third-person. |
| Hardcore Survival | Quản lý thể lực và tài nguyên, thích nghi với thời tiết và môi trường. Đói, khát, nhiệt độ cơ thể, kiệt sức và chấn thương là các cơ chế dài hạn cần thiết kế. Người chơi cân nhắc đi tiếp, nghỉ, đổi đường hoặc quay về. |
| Dynamic Journey | Kết hợp sự kiện cố định và ngẫu nhiên, điều kiện môi trường thay đổi và tình huống bất ngờ. Lựa chọn có hệ quả dễ nhận biết, tạo lý do quay lại cùng một hành trình. |
| Trekker Life | Chuẩn bị hành trang, chọn trang bị, nghỉ ngơi và cắm trại. Tích lũy kinh nghiệm và lưu dấu chuyến đi qua nhật ký và thành tựu hành trình. |
| Immersive Nature | Realistic 3D và âm thanh môi trường tạo cảm giác hiện diện. Khám phá, săn mây và chụp ảnh đem lại những khoảng lặng trong hành trình. |
| Connected World | Trong thế giới Online tương lai, trekker có thể gặp gỡ, tương tác, cùng khám phá, hỗ trợ nhau và chia sẻ trải nghiệm hành trình. |

### Vòng lặp gameplay mục tiêu

**Proposed** — Chuẩn bị → Lên đường → Khám phá → Đối mặt tình huống → Thích nghi và sinh tồn → Hoàn thành hoặc trở về an toàn → Tích lũy kinh nghiệm → Hành trình tiếp theo.

Người chơi chọn hướng đi dựa trên địa hình và điều chỉnh khi có thông tin mới. Ở một ngã rẽ, lối dốc có thể ngắn hơn và cho tầm nhìn thoáng, còn lối vòng thoải hơn có thể tốn thêm thời gian nhưng dễ bám dấu. Phản hồi nhất quán giúp người chơi dự đoán và nhận ra hệ quả của lựa chọn. Đổi kế hoạch hoặc chủ động quay về an toàn có thể là kết quả tích cực.

Độ chân thực nên tập trung vào những gì người chơi cảm nhận và dùng để quyết định, như độ dốc, bề mặt và tầm nhìn. Có thể thử rút gọn các đoạn đi lặp khi vẫn giữ được cảm giác vượt địa hình và các đánh đổi sinh tồn.

### Khả năng tiếp cận và sinh tồn

Sinh tồn chân thực và khắc nghiệt là yêu cầu sản phẩm. Mục tiêu tiếp cận là giúp người chơi hiểu thông tin, làm quen với điều khiển và đọc được hệ quả của lựa chọn trong khi vẫn giữ chiều sâu sinh tồn.

- **Proposed — Hướng dẫn và tín hiệu.** Dùng mục tiêu dễ hiểu, hướng dẫn ngắn trong chuyến đầu, chữ dễ đọc và thông tin quan trọng có cả màu sắc lẫn biểu tượng hoặc nhãn.
- **Proposed — Tùy chỉnh.** Nghiên cứu mức hỗ trợ, đổi phím, tùy chỉnh camera và độ nhạy, giảm hiệu ứng gây chóng mặt, hỗ trợ đa ngôn ngữ và Graphics Quality Profiles.
- **To Be Validated — Chế độ chơi.** Explorer Mode, Simulation Mode và Hardcore Mode là phương án nghiên cứu. Cần playtest để đánh giá tác động đến khả năng tiếp cận, bản sắc sinh tồn và khối lượng QA.

## Đối tượng người chơi

**To Be Validated** qua nghiên cứu thị trường và playtest.

- Người yêu thích trekking và hiking, kể cả người có kinh nghiệm ngoài đời.
- Người chơi PC thích khám phá thế giới mở, tự chọn đường và quan sát thiên nhiên theo nhịp riêng.
- Người yêu thích game sinh tồn hoặc mô phỏng chân thực, quan tâm tới chuẩn bị và đánh đổi trong hành trình.
- Người thích ngắm cảnh, chụp ảnh và tìm những khoảng lặng giữa các đoạn thử thách. Người mới chơi game 3D cũng thuộc nhóm cần kiểm chứng khả năng tiếp cận.
- Người chơi muốn khám phá cùng bạn bè khi thế giới Online được phát triển.

## Điểm khác biệt

Các giả thuyết định vị cần kiểm chứng là sự kết hợp mô phỏng trekking và sinh tồn trong một chuyến đi, cách sự kiện và môi trường làm thay đổi lần đi sau, trải nghiệm nhiều quốc gia và hệ sinh thái, giá trị của việc thích nghi và trở về an toàn, cùng tầm nhìn về cộng đồng trekking Online.

Các tham chiếu sau dựa trên mô tả công khai.

- **A Short Hike** kết hợp tự chọn đường lên đỉnh với leo, lượn và khám phá thư thái. Trekking Online tập trung vào hệ quả của việc chọn lối đi bộ, chuẩn bị và đổi kế hoạch trong chuyến trek. [A Short Hike trên Steam](https://store.steampowered.com/app/1055540/A_Short_Hike/)
- **Wandering Trails: A Hiking Game** tập trung vào đi dạo tự do, ngắm thiên nhiên và chụp ảnh. Trekking Online đặt những khoảnh khắc này trong hành trình có đích đến tự chọn và áp lực sinh tồn. [Wandering Trails trên Steam](https://store.steampowered.com/app/1611900/Wandering_Trails_A_Hiking_Game/)
- **Cairn** đặt việc chọn đường trong bối cảnh leo vách và quản lý tài nguyên sinh tồn. Trekking Online lấy hành trình đi bộ qua nhiều dạng địa hình làm trọng tâm của bài toán thích nghi và trở về. [Cairn trên Steam](https://store.steampowered.com/app/1588550/Cairn/)
- **World Trails: Hiking Simulator** được giới thiệu với các tuyến lấy cảm hứng từ cung đường có thật, cùng thời tiết và sinh tồn. Phần giao nhau cho thấy giả thuyết của Trekking Online cần được kiểm chứng qua cách người chơi đổi kế hoạch và muốn quay lại một khu vực khi điều kiện thay đổi. [World Trails trên Steam](https://store.steampowered.com/app/5590280/)

## Tầm nhìn tương lai

### Thế giới và nội dung

Tầm nhìn bao gồm nhiều quốc gia và hệ sinh thái. **World Regions (Proposed)** là cách tổ chức nội dung để nghiên cứu. Mỗi vùng có thể có địa hình, khí hậu, cảnh quan, hệ sinh thái, nhiệm vụ, hành trình và điều kiện sinh tồn riêng.

### Tầm nhìn thương mại và Online

Trekking Online hướng tới một game thương mại hoàn chỉnh có khả năng tiếp cận người dùng quốc tế. PC là nền tảng ưu tiên và Mobile là hướng mở rộng. Chất lượng trải nghiệm, khả năng tiếp cận, hiệu năng và giấy phép sử dụng asset thương mại là tiêu chí khi mở rộng sản phẩm. Playtest giúp kiểm chứng chất lượng trải nghiệm và mức quan tâm đến các hành trình khác.

Connected World và Persistent Online World thuộc tầm nhìn dài hạn. Người chơi có thể gặp những trekker khác trong thế giới Online, khám phá, hỗ trợ và chia sẻ trải nghiệm. Phạm vi dịch vụ, kiến trúc, chi phí vận hành và khả năng duy trì cần được đánh giá trước khi lập kế hoạch triển khai. Doanh thu và quy mô người chơi sẽ được đánh giá qua dữ liệu kiểm chứng.

## Phạm vi phát triển

### A. Product Vision

Tầm nhìn của trò chơi thương mại hoàn chỉnh bao gồm bảy trụ cột dài hạn, thế giới nhiều quốc gia, sinh tồn khắc nghiệt và quyền chuyển đổi hai góc nhìn. Mobile và Connected World là các hướng phát triển tương lai.

### B. Commercial Release

Phạm vi bản thương mại đầu tiên sẽ được xác định trong [GAME_DESIGN.md](../02-GameDesign/GAME_DESIGN.md) và [ROADMAP.md](../06-Production/ROADMAP.md) sau khi kiểm chứng gameplay. Một demo PC về một chuyến trek trọn vẹn là phương án **Proposed** cho bước kiểm chứng sau prototype di chuyển. Có thể dùng playtest để quan sát người mới tự tìm đường, nhận ra hệ quả của lựa chọn và muốn thử lối khác.

### C. Initial Prototype

Mục tiêu đầu tiên là kiểm chứng khả năng di chuyển trên địa hình với khối lượng phù hợp cho một Solo Developer part-time.

- Một Unity Project, một nhân vật placeholder và một camera ban đầu.
- Một địa hình nhỏ để thử chuyển động cơ bản, va chạm và trọng lực.
- Kiểm thử khả năng điều khiển và di chuyển trên địa hình, gồm bề mặt bằng và đoạn dốc.

Một góc nhìn là đủ cho prototype đầu tiên. Các hạng mục ngoài phạm vi prototype gồm chuyển đổi hai góc nhìn, Multiplayer, backend, database server, Open World quy mô lớn, nhiều quốc gia, hệ thống sinh tồn chuyên sâu, hệ thống nhiệm vụ phức tạp và đồ họa thương mại hoàn chỉnh. Việc mở rộng dựa trên kết quả kiểm thử và công sức solo developer có thể duy trì.

## Vấn đề còn mở

- Quốc gia hoặc khu vực đầu tiên, lựa chọn địa danh thực tế hay hư cấu lấy cảm hứng từ thực tế, diện tích bản đồ, số quốc gia và số hành trình.
- Camera dùng cho prototype, phạm vi mô phỏng sinh tồn chi tiết và cách cân bằng sự kiện ngẫu nhiên để hệ quả dễ hiểu.
- Phân khúc người dùng ưu tiên, mức hỗ trợ, chế độ chơi, ngôn ngữ, cấu hình mục tiêu và mục tiêu hiệu năng.
- Phạm vi bản thương mại đầu tiên, mô hình kinh doanh, giá bán, kênh phân phối và thời điểm phát hành. Các đề xuất thương mại sẽ được xem xét trong [COMMERCIAL_STRATEGY.md](../07-Commercial/COMMERCIAL_STRATEGY.md).
- Kiến trúc nội dung World Regions, phạm vi thế giới Online và điều kiện mở rộng sang Mobile.
