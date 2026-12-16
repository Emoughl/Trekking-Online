# Initial Prototype

**Trạng thái: Draft v0.1**

Kiểm chứng điều khiển và di chuyển trên địa hình với một nhân vật placeholder, một camera, va chạm và trọng lực. Phạm vi bám theo Project Vision. [Initial Prototype trong Project Vision](../01-Vision/PROJECT_VISION.md#c-initial-prototype)

Mở thư mục `Game/` bằng Unity 6000.6.10f1. Mở scene `Assets/Scenes/MovementPrototype.unity` rồi vào Play Mode. Scene tạo đường thử, nhân vật trekking low-poly và camera khi bắt đầu chạy. Giữ chuột phải và rê chuột để xoay camera. Dùng WASD hoặc phím mũi tên để đi theo hướng nhìn. Bấm **R**, **Backspace** hoặc nút **Reset** ở góc dưới trái để về điểm xuất phát.

Khởi hành từ ô trắng. Chọn dốc nâu 22° ở giữa để đi thẳng tới ô vàng, hoặc dốc xanh 16° bên phải để đi thoải hơn rồi rẽ trái ở đoạn nối trên cao. Khi tới ô vàng, HUD hiện `Lookout reached`. Đi bộ quay lại ô trắng bằng một trong hai lối để hoàn thành chuyến đi. Bấm R để bắt đầu lượt mới.

Cột biển trước chân dốc có mũi tên nâu chỉ thẳng và mũi tên xanh chỉ phải. Khi lên hết lối xanh, theo mũi tên xanh chỉ trái để vào đoạn nối dẫn tới ô vàng.

HUD chốt thời gian và quãng đường theo phương ngang của chặng đi ở ô vàng. Khi trở về ô trắng, dòng `Round trip` hiện tổng kết hai chặng. Bấm R để bắt đầu lượt mới và đưa số đo chặng đi vừa hoàn thành xuống dòng `Previous outbound` để so sánh.

## Chuẩn bị, đi và xem kết quả

Ở ô trắng, bấm **1** để dự kiến đi lối nâu hoặc **2** để dự kiến đi lối xanh. Bạn có thể khởi hành ngay với `Free choice`. HUD giữ lựa chọn lúc xuất phát làm kế hoạch và ghi lối thực tế khi nhân vật băng qua đoạn giữa mỗi dốc. Bạn có thể đổi lối trong chuyến đi. Khi qua cả hai dốc trong cùng một chặng, HUD ghi `Brown and blue`.

Khi quay về, HUD hiện lối đi, lối về và tổng kết khứ hồi. Kết quả chặng đi mới nhất của từng lối được giữ trong phiên chơi sau khi hoàn thành cả chuyến. Bấm **R** để thử chuyến mới và xem kết quả gần nhất. Đây là luồng chuyến trekking ngắn để kiểm chứng việc chọn đường.

## Cảnh quan thung lũng

Hai lối đi nằm trong một thung lũng low-poly với rặng núi ở xa, suối ở bên phải và các cụm thông. Quan sát thung lũng từ ô vàng hoặc giữ chuột phải để nhìn quanh. Núi, suối và rừng là cảnh nền tạo bằng mesh. Phần địa hình tương tác của prototype là hai lối đi, các ô đánh dấu và bãi thử va chạm.

Nhà nghỉ ở điểm xuất phát và sàn gỗ ở điểm ngắm cảnh là hai prefab 3D trong `Game/Assets/Environment/`. Mở trực tiếp prefab trong Unity để chỉnh mái, cột, sàn, ghế hoặc lan can. Cột, sàn và lan can dùng collider. Các phần trang trí dùng mesh hiển thị.

## Bản đồ định hướng

Bấm **M**, **Tab** hoặc nút **Map** ở góc dưới trái để mở hoặc đóng bản đồ. Phía trên bản đồ là hướng bắc. Mũi tên xanh lá chỉ vị trí và hướng nhìn cùng camera. Hai tuyến nâu và xanh dương nối điểm xuất phát với điểm ngắm cảnh. Lối dự kiến đã chọn bằng **1** hoặc **2** có nét đậm hơn.

Đường trắng ghi lại hướng bạn thực sự di chuyển. Bản đồ đánh dấu suối, cao độ cảnh nền và mục tiêu hiện tại. Khi tới điểm ngắm cảnh, mục tiêu đổi về ô trắng. Bấm **R** để bắt đầu hành trình mới và làm mới dấu đường.

Play Mode headless đã xác nhận phím **M** mở và đóng bản đồ, dấu đường được ghi khi đang di chuyển và **R** đặt lại dấu về điểm xuất phát.

Play Mode cũng đã xác nhận **Tab**, **Backspace** và hai nút **Map** / **Reset** hoạt động qua bàn phím, chuột ảo. Các phím bản đồ và reset được xử lý riêng với lệnh di chuyển.

| Ca kiểm tra | Kết quả mong đợi |
| --- | --- |
| Đi trên nền bằng, đổi hướng rồi nhả phím | Nhân vật quay theo hướng di chuyển, tay chân vung theo nhịp bước và trở về dáng đứng khi dừng. |
| Bấm R rồi giữ W thẳng vào dốc nâu 22°, sau đó đi ngược lại | Capsule lên tới nền cao và xuống dốc về nền bằng. |
| Bấm R, đi ngang sang phải để thẳng hàng với dốc xanh 16°, đi lên rồi rẽ trái ở đoạn nối | Nhân vật qua đoạn nối và có thể tới cùng ô vàng bằng lối thoải. |
| Tới cột biển trước chân dốc và cột biển trên lối xanh | Mũi tên chỉ thẳng, chỉ phải và chỉ trái khớp với các hướng đi trong cảnh. |
| Bước vào ô vàng trên nền cao, rời ô rồi bấm R | Thông báo tới đích giữ nguyên khi rời ô và trở về chỉ dẫn ban đầu khi reset. |
| Tới ô vàng rồi đi bộ về ô trắng | Chuyến đi hoàn thành tại ô trắng. HUD giữ số đo chặng đi và thêm tổng thời gian, quãng đường khứ hồi. |
| Bấm 2 ở ô trắng, đi lối nâu và quay về | HUD ghi kế hoạch lối xanh, lối đi thực tế là nâu và kết quả của lượt nâu. |
| Hoàn thành thêm lượt đi lối xanh rồi bấm R | HUD giữ kết quả riêng của hai lối trong phiên chơi. |
| Đứng yên lúc xuất phát, đi tới đích, rồi bấm R | Đồng hồ bắt đầu khi nhân vật di chuyển. Thời gian và quãng đường chốt ở đích. Lượt mới hiện số đo từ 0 và giữ kết quả lượt hoàn thành gần nhất bên dưới. |
| Bấm R, đi ngang sang trái để thẳng hàng với dốc tím 60° rồi giữ W | Capsule tới chân dốc và bị chặn khi cố đi lên. |
| Đi thẳng vào tường cuối đường | Tường chặn nhân vật. Animation đi bộ dừng khi nhân vật đứng yên. |
| Bước qua mép bên của nền cao | Capsule rơi xuống nền thấp và dừng khi chạm nền. |
| Xoay camera sang một bên rồi giữ W | Capsule đi theo hướng ngang của camera. |
| Xoay camera về phía có tường nằm sau capsule | Camera tiến lại gần capsule. Khi đường nhìn thông thoáng, camera trở về khoảng cách ban đầu. |
| Bấm R hoặc rơi khỏi đường thử | Capsule về điểm xuất phát. Camera trở về hướng nhìn ban đầu và tiếp tục bám theo. |

Prototype dùng Unity URP, Input System và CharacterController. Camera góc nhìn thứ ba, tốc độ đi, các góc dốc và giới hạn 45° là giá trị tạm để thử nghiệm. Script áp dụng trọng lực riêng vì CharacterController.Move chỉ xử lý chuyển động và va chạm theo độ dịch chuyển được truyền vào. [Unity Scripting API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.Move.html)

Tay và chân vung theo quãng đường CharacterController thực sự đi được. Khi đứng yên, thân trên có nhịp thở nhẹ. Hình khối của nhân vật dùng cho hiển thị, còn capsule của CharacterController xử lý va chạm.

Play Mode headless đã xác nhận một camera, di chuyển trên nền bằng, lên xuống dốc, tường chặn, rơi và tiếp đất, cùng thao tác reset bằng R. Hình ảnh và cảm giác điều khiển vẫn cần xem trực tiếp trong Game View.

Bài kiểm tra camera bằng bàn phím và chuột ảo cũng xác nhận camera xoay 90 độ, phím W đi theo hướng mới, camera tiến lại gần khi gặp tường và trở về khoảng cách cũ khi hết vật cản. Phím R đưa camera về hướng ban đầu.

Play Mode headless đã xác nhận capsule lên được dốc 22°, dừng ở chân dốc 60° khi giữ W và có thể lùi về nền bằng.

Bài kiểm tra nhân vật xác nhận tay chân trở về tư thế nghỉ khi bị tường chặn, chân đổi góc theo bước đi và thân xoay theo hướng di chuyển.

Play Mode headless đã xác nhận tới đích trên nền cao, giữ trạng thái khi rời đích và mở lại lượt thử khi reset. Vị trí ngay dưới ô vàng trên nền thấp chưa đủ để hoàn thành tuyến.

Play Mode headless đã kiểm tra cả đường nâu trực tiếp lẫn đường xanh qua đoạn nối, với cùng một điểm hoàn thành.

Trong lượt thử tự động, đường xanh ghi nhận quãng đường và thời gian lớn hơn đường nâu. Các số đo giữ nguyên sau khi tới đích và về 0 khi reset.

Play Mode headless đã xác nhận một lượt lên lối xanh, quay về bằng lối nâu và hoàn thành tại ô trắng. Tổng khứ hồi bao gồm cả hai chặng và được xóa khi reset.

Bài kiểm tra chuẩn bị và ghi nhận hành trình đã xác nhận kế hoạch khác lối đi thực tế, lối về có thể khác lối đi, và kết quả của hai lối được giữ sau hai chuyến khứ hồi hoàn thành.

## Cung trekking 3D đầu tiên (ValleyTrail)

Scene `Assets/Scenes/ValleyTrail.unity` là cung trekking 3D đầu tiên trên địa hình thung lũng thô dùng Unity Terrain. `MovementPrototype.unity` được giữ làm scene kiểm tra hồi quy cho điều khiển, giới hạn dốc và va chạm.

Mở thư mục `Game/` bằng Unity 6000.6.10f1, mở `Assets/Scenes/ValleyTrail.unity` rồi vào Play Mode. Điều khiển cơ bản giống `MovementPrototype` và bổ sung thêm nhịp đi, chuyển góc nhìn và sinh tồn cơ bản:

- **Di chuyển và nhịp đi**: `WASD` hoặc mũi tên để đi bộ, giữ **Shift** để chạy nhanh hơn, giữ **Ctrl** để đi chậm giữ sức. Độ dốc làm chậm tốc độ leo (đoạn dốc ~22° chậm rõ rệt so với đoạn thoải ~11°), đi lệch khỏi đường mòn (`Đồng cỏ` / `Sườn đá`) đi chậm hơn và tốn sức hơn.
- **Camera**: giữ chuột phải rê chuột để xoay, bấm **V** hoặc nút **Đổi góc** để đổi giữa góc nhìn thứ ba (làm mượt theo địa hình) và góc nhìn thứ nhất.
- **Hành trình và bản đồ**: bấm **1** / **2** tại trạm nghỉ để chọn kế hoạch lối nâu / xanh, **M**, **Tab** hoặc nút **Bản đồ** để bật bản đồ, **R**, **Backspace** hoặc nút **Đặt lại** để về điểm xuất phát và đặt lại cả tuyến, dấu đường lẫn chỉ số sinh tồn.
- **Sinh tồn cơ bản (Stamina / Fatigue / Hydration / Rest)**:
  - Leo dốc và chạy làm giảm **Stamina** và tích lũy **Fatigue**; Fatigue kéo trần hồi tối đa của Stamina xuống (`EffectiveMaxStamina`) để phân biệt rõ mệt tức thời và mệt tích lũy. Khi Stamina thấp, nhân vật ngừng chạy nhanh và đi chậm lại nhưng vẫn giữ quyền điều khiển.
  - Bấm **E** hoặc nút **Nghỉ** để nghỉ (tự hủy khi bấm di chuyển); nghỉ cạnh nhà nghỉ xuất phát hoặc sàn ngắm cảnh hồi nhanh hơn.
  - Nhân vật mang bình nước 3 ngụm; bấm **F** hoặc nút **Uống / Lấy nước** để uống (+32% Hydration) hoặc lấy đầy bình khi đứng gần nhà nghỉ xuất phát hoặc dòng suối phía đông. Thiếu nước làm chậm tốc độ hồi Stamina.
  - HUD gồm 3 lớp: thanh gọn ở góc dưới phải (kèm cảnh báo chữ và thông số bề mặt/độ dốc), biểu hiện nhịp thở/tư thế nghỉ trên nhân vật, và bảng chi tiết mở bằng **C** hoặc nút **Tình trạng**.
  - Đã tích hợp 13 model `.glb` qua `com.unity.cloud.gltfast` trong `ValleyTrail.unity`: nhân vật có xương `hiker_trekker.glb` (điều khiển bước đi, gập gối, đánh tay, nhịp thở và dáng nghỉ bằng thủ tục trong `PrototypeHikerVisual`), `trailhead_shelter.glb` (`ValleyTrailheadShelter.prefab`), `lookout_platform.glb` (`ValleyLookoutPlatform.prefab`), `trail_signpost.glb` (5 cột biển chỉ đường), 3 mẫu cây thông, 3 mẫu đá tảng, 1 mẫu ụ đá, balô và lớp chữ tiếng Việt trên biển. Xem chi tiết trong [ASSET_REGISTRY.md](../04-ArtDirection/ASSET_REGISTRY.md).

Khởi hành từ trạm nghỉ, đi theo đoạn đường chung tới cột biển ở ngã rẽ. Lối nâu rẽ trái lên sườn núi, dài khoảng 71 m với độ dốc địa hình tối đa khoảng 22°. Lối xanh vòng sang phải về phía suối rồi ôm vai núi, dài khoảng 116 m với độ dốc tối đa khoảng 11°. Hai lối gặp nhau ở sàn ngắm cảnh. Cột biển trên đỉnh chỉ hướng cả hai lối về. Dọc lối nâu có một cột biển, dọc lối xanh có hai cột biển ở khúc quanh ven suối và vai núi. Màu nâu và xanh dùng trên bản đồ và biển chỉ đường. Mặt đất dùng texture đất và sỏi tự nhiên. Hai ô đánh dấu cũ được giữ trong nhóm `Markers` đã tắt.

### Bản xem trước chuyển động và giao diện tiếng Việt

Giữ phím điều khiển và tốc độ của prototype. Góc thứ ba nhìn qua vai, mặc định cách nhân vật 4,36 m. Trong `PrototypeHikerVisual`, quãng đường điều khiển pha bước. Mỗi chân ước lượng độ cao nơi đặt giày theo Terrain. Thân người nghiêng theo độ dốc, tốc độ và sức lực. Khi bấm **V**, camera chuyển sang tầm mắt và ẩn cả nhân vật lẫn balô.

Kiểm tra đi chậm, đi bộ, chạy qua ngã rẽ rồi nghỉ giữa dốc. Quan sát đế giày, đầu gối và dây đeo ở cả góc sau và góc bên. Kiểm tra tiếng Việt trên biển, bản đồ, bảng tình trạng và cảnh báo. Chuyển động đang dùng rig hiện có, chưa có bộ clip mocap. Phần bám chân chỉ lấy mẫu Terrain, chưa dò riêng sàn công trình hoặc đá rời.

### Chỉnh scene trong Unity

- Chọn `Valley Terrain` để chỉnh độ cao và lớp bề mặt bằng công cụ Terrain.
- Chỉnh trực tiếp hai prefab `Trailhead Shelter` và `Lookout Platform` trong nhóm `Landmarks`, hoặc dời các cột trong nhóm `Signposts`.
- Dời các điểm trong `Waypoints` để thay đổi tuyến trên bản đồ và vùng ghi nhận lối đi. Khi vào Play Mode, các điểm được hạ xuống mặt Terrain.
- Chọn **Trekking Online → Rebuild Valley Trail Scene** để dựng lại scene, Terrain và asset cảnh quan từ script. Lệnh này ghi đè các chỉnh sửa thủ công trong scene và trong `Assets/Environment/ValleyTrail/`.

Bản đồ lấy độ cao từ Terrain để vẽ bóng địa hình, đường đồng mức và suối. Tuyến nâu, tuyến xanh và điểm ngã rẽ lấy từ `Waypoints`. Đường trắng ghi lại hướng đi thực tế và được đặt lại khi reset.

### Đồng hồ thế giới (World Clock) — nền tảng prototype

Phần này mô tả hành vi đang chạy trong ValleyTrail, bám theo [Configurable Time Scale trong DEC-002](../09-Decisions/DEC-002-CORE-GAMEPLAY-LOOP.md#lịch-sử-thay-đổi-time-scale) và [Configurable World Time trong GDD](../02-GameDesign/GAME_DESIGN.md#configurable-world-time). Đây không phải quyết định thiết kế mới.

- **Giá trị mặc định:** khi vào Play Mode, đồng hồ bắt đầu lúc **07:00**. Đây là “buổi sáng prototype”, chỉ là giá trị tạm để playtest. Tỷ lệ mặc định **12x** đúng với mức *Proposed* trong GDD: 1 giây thực bằng 12 giây trong game, 5 phút thực bằng 1 giờ.
- **Cấu hình cho nhà phát triển:** chọn đối tượng mang `ValleyTrailCourse`, nhóm **World Clock (prototype, developer config)** gồm giờ bắt đầu (0–23), phút bắt đầu (0–59) và tỷ lệ. Tỷ lệ hợp lệ phải lớn hơn 0 và không quá 1440x. Giờ bắt đầu không hợp lệ quay về 07:00, tỷ lệ không hợp lệ (kể cả NaN/vô cực) quay về 12x. Mỗi trường sai ghi một cảnh báo riêng trong Console, nên cả hai cùng sai thì có hai cảnh báo. Đây không phải cài đặt của người chơi.
- **Cách đồng hồ chạy:** lõi `WorldClock` là C# thuần và chỉ tiến khi được gọi `Advance(giây thực)`, nên cùng chuỗi đầu vào luôn cho cùng kết quả. `PrototypeWorldClock` gọi hàm này mỗi khung hình với `Time.unscaledDeltaTime`, nên `Time.timeScale` (kể cả 0) không làm đồng hồ nhanh, chậm hay dừng. Một khung hình hữu hạn dài quá 1 giây thực (giật khi tải, quay lại cửa sổ) chỉ được tính là 1 giây. Khung có thời lượng NaN, vô cực, 0 hoặc âm không được cộng gì. Đồng hồ không bao giờ chạy lùi. Qua 23:59 sẽ sang 00:00 và tăng `DaysElapsed`, đây là bộ đếm ngày chứ không phải lịch. Phút hiển thị được cắt xuống như đồng hồ thật, ví dụ 07:00:59 vẫn hiện 07:00. Mốc phút và mốc ngày được tính là đã tới khi chỉ còn thiếu dưới 1 µs, và phép cộng có bù sai số để tổng nhiều khung hình không bị trôi.
- **Giới hạn số học của prototype:** tổng thời gian trong game không vượt quá `MaxWorldDays` = 1.000.000 ngày, khoảng 2.740 năm trong game. Ở tỷ lệ tối đa 1440x, mức này vẫn tương đương khoảng 1,9 năm thực. Giới hạn chỉ để giữ độ chính xác tới từng phút và bộ đếm ngày, không phải luật gameplay. `Advance` kiểm tra trước khi đổi trạng thái. Bước nào tràn số hoặc vượt giới hạn thì bị từ chối (trả về `false`), trạng thái giữ nguyên, và các bước bình thường sau đó vẫn chạy đúng.
- **Hiển thị:** đồng hồ GPS (**G**) hiện giờ 24h `HH:mm` ở hàng tiêu đề, giữa “ĐỒNG HỒ GPS” và `[G]`. Mặt đồng hồ không thêm hàng nào và không đổi chiều cao. Chuỗi giờ chỉ được tạo lại khi phút đổi.
- **Chưa làm (vẫn là câu hỏi mở trong GDD):** chu kỳ ngày đêm, ánh sáng, thời tiết ngoài cơn mưa thử nghiệm ở ngã rẽ (xem mục dưới), nhiệt độ, Pause, ngủ hoặc bỏ qua thời gian, lưu giờ giữa các lần chơi, đồng bộ Multiplayer và tùy chỉnh của người chơi. Di chuyển, vật lý, animation, camera và sinh tồn không đọc đồng hồ này. **R** không đặt lại giờ và đồng hồ vẫn chạy tiếp, đây là hành vi hiện tại, chưa phải quyết định thiết kế. `MovementPrototype` không có đồng hồ.

### Mưa ở ngã rẽ và độ ướt áo ngoài — nền tảng thời tiết prototype

Nền tảng cho phần thời tiết của GDD v0.3 ch20 và tiêu chí ch28 trong ValleyTrail. Bản GDD v0.3 chưa có trong repo, nên phạm vi lấy theo yêu cầu giao việc. Mọi thời lượng và tốc độ dưới đây là giá trị tạm để playtest, chưa phải cân bằng.

- **Một cơn mưa mỗi chuyến, cùng một chỗ:** khi chuyến đã bắt đầu và nhân vật vào trong bán kính 14 m quanh ngã rẽ thật (điểm junction đã hạ xuống Terrain), cơn mưa duy nhất của chuyến bắt đầu. Đi chiều nào cũng vậy, không ép chọn lối. Không đọc VT-01, nên nhận việc, bỏ qua hay không có nhiệm vụ đều như nhau. **R** là chuyến mới: áo khô, cơn mưa sẵn sàng lại.
- **Thời gian theo World Clock:** mưa kéo dài 24 phút trong game, mạnh dần và nhẹ dần trong 2 phút đầu/cuối. Ở 12x là 2 phút thực. Bước đồng hồ chạy lùi hoặc lớn hơn mức một khung hình có thể tạo ra (1440 giây game) bị bỏ qua, không tính thành thời gian mưa.
- **Độ ướt áo ngoài (0–1):** đứng ngoài trời khi mưa thì ướt dần (khô → ướt đẫm sau 15 phút game mưa đủ mạnh, khoảng 75 giây thực ở 12x). Hết mưa thì khô dần với tốc độ có giới hạn: ướt đẫm → khô sau 100 phút game (khoảng 8 phút thực ở 12x). Không có khô tức thì. Độ ướt chưa ảnh hưởng thể lực, thân nhiệt hay bệnh.
- **Trú mưa:** **Đứng dưới mái lán gỗ gần trạm** hoặc **ngồi nghỉ (E) bên trong lều ở khu trại** đều được tính là có mái che. Đứng trong lều thấp 1,16 m hoặc đứng ngoài sàn lán không được tính. Khi trú, áo không ướt thêm nhưng cũng không khô ngay; trong lúc còn mưa chỉ khô bằng một nửa tốc độ thường. Lều chỉ có khi khu trại được dựng (`campMaterial` có gán và vị trí hợp lệ).
- **Hiển thị:** hàng đồng hồ dưới bản đồ nhỏ thêm thời tiết hiện tại: `HH:mm · Không mưa`, `· Mưa` hoặc `· Tạnh mưa`. Hàng này vẫn hiện khi tắt bản đồ nhỏ bằng **N** (lên sát mép trên như trước). Khi áo còn ướt, một vạch xanh mảnh ở đáy hàng cho biết độ ướt. Thông báo ngắn khi bắt đầu/tạnh mưa, khi vào/ra chỗ trú lúc mưa và khi áo đổi mức (ẩm/ướt/ướt đẫm/khô). Không có nhiệt độ, gió, dự báo hay số đo nào khác.
- **Hạt mưa (tùy chọn):** một hộp hạt mưa nhỏ quanh camera, tối đa 600 hạt, mật độ theo cường độ mưa. Tắt bằng `Rain Particles Enabled` trong nhóm **Weather (prototype, developer config)** của `ValleyTrailCourse`; logic mưa và độ ướt vẫn chạy. Vật liệu tạo lúc chạy từ shader `Universal Render Pipeline/Particles/Unlit`, nếu không có thì `Sprites/Default`; không có cả hai thì không có hạt mưa và có một cảnh báo. Hạt mưa không có va chạm với mái lán/lều; cơ chế trú mưa vẫn áp dụng.
- **Cấu trúc:** `ValleyRainModel` là C# thuần (không dùng kiểu Unity), tiến theo giây World Clock, tất định và không phụ thuộc cách chia khung hình (tích phân chính xác cường độ hình thang). `PrototypeValleyWeather` là MonoBehaviour đọc vị trí, nghỉ, chuyến đi và đồng hồ rồi gọi model.
- **Chưa lưu thời tiết:** ActiveTrip schema 2 không có trường thời tiết và bản vá này không đổi schema. **F5/F9 chưa giữ mưa hay độ ướt.** F9 chỉ dùng được ở trạm trước khi khởi hành, lúc đó thời tiết đang là "Không mưa", áo khô; chuyến mở lại có thể gặp cơn mưa khi đi qua ngã rẽ lần kế tiếp (kể cả trên đường về). Để nối sau: F5 ghi `PrototypeValleyWeather.Capture()` (phiên bản, pha, giây mưa đã qua, độ ướt) vào bản lưu; F9 gọi `TryRestore` sau khi khôi phục đồng hồ (hàm này tự `ResyncClock` để bước nhảy giờ không bị tính là mưa). Snapshot không hợp lệ bị từ chối nguyên vẹn, không sửa giá trị. Cần nâng schema ActiveTrip và kiểm thử lại F5/F9 khi làm phần này.

### Xem trước ánh sáng ngày đêm theo World Clock — chỉ dành cho nhà phát triển, mặc định TẮT

Đây là proof of concept để thử ý tưởng Day/Night theo World Clock. Ý tưởng này vẫn đang ở mức *Proposed* trong [GDD](../02-GameDesign/GAME_DESIGN.md#configurable-world-time) và DEC-002. Phần này không chốt giá trị nghệ thuật, mốc giờ hay cài đặt người chơi.

- **Mặc định TẮT:** khi tắt, scene không có thành phần mới, ánh sáng và cách chơi giữ nguyên như trước. Tệp scene không bị sửa.
- **Bật thử:** trong Edit Mode, chọn đối tượng mang `ValleyTrailCourse`, mở nhóm **Daylight preview (prototype, developer only)**, bật `Daylight Preview Enabled` rồi kéo đối tượng **Sun** của scene vào `Daylight Preview Sun`, sau đó vào Play Mode. Driver không tự tìm đèn nào. Nếu không muốn đưa thay đổi vào repo, đừng lưu scene, hoặc hoàn tác trước khi commit.
- **Phạm vi tác động:** `PrototypeDaylightPreview` chỉ đổi **rotation** và **intensity** của đúng đèn Directional được gán, dựa vào `PrototypeWorldClock` trong `LateUpdate`. Nó không đụng `RenderSettings` (ambient, skybox, fog, `sun`), màu đèn, bóng đổ, thời tiết, post-processing, save hay các scene khác.
- **Đường cong:** `DaylightPreviewCurve` là C# thuần, tất định và nội suy tuyến tính giữa các keyframe theo giây trong ngày. Đoạn 19:30 → 00:00 nối liền qua nửa đêm. Hướng mặt trời quay 15° mỗi giờ. Ban đêm dùng một nguồn sáng thấp và mờ đặt trên đường chân trời, không chiếu từ dưới lên. Mục đích là giữ cho thung lũng còn nhìn thấy được, nhưng điều này chưa được kiểm bằng mắt. Các giá trị xem trước (góc nâng, cường độ) gồm: 00:00 đêm (38°, 0,12), 04:30 (20°, 0,12), 05:30 bình minh (4°, 0,35), 07:00 sáng (18°, 0,95), 12:00 trưa (62°, 1,40), 17:00 chiều (22°, 1,00), 18:30 hoàng hôn (4°, 0,35) và 19:30 đêm (20°, 0,12). Đây chỉ là giá trị tạm.
- **Tiết kiệm ghi:** đèn chỉ được ghi khi góc đổi ít nhất 0,01° hoặc cường độ đổi ít nhất 0,001. Ở 12x và 60 fps, 120 khung hình chỉ có khoảng 10 lần ghi. Code cập nhật được viết để không tạo đối tượng mới mỗi khung hình. Kiểm thử chỉ đo chênh lệch heap nên đây là chỉ báo, chưa phải bằng chứng qua profiler.
- **Khởi tạo một lần:** `Initialize(clock, light)` chỉ được nhận một lần. Gọi lại sẽ bị từ chối (trả về `false` kèm cảnh báo) và driver vẫn giữ đồng hồ, đèn cũ, nên không có trường hợp lái đèn mới bằng điểm khôi phục của đèn cũ. Muốn gán đèn khác, hãy hủy component rồi thêm component mới.
- **Khôi phục và nhường quyền:** khi bật, driver ghi nhớ giá trị hiện tại của đèn, tức góc nhìn mà `ValleyTrailCourse` vừa đặt. Thuộc tính nào đã đúng giá trị đường cong ngay từ đầu (sai lệch dưới ngưỡng) thì không bị ghi, và vì vậy cũng không bị trả lại. Khi tắt component hoặc hủy nó, driver chỉ trả lại những thuộc tính nó đã thực sự ghi và còn sở hữu, và chỉ khi giá trị trên đèn vẫn đúng là giá trị nó đã ghi. Nếu nơi khác ghi đè rotation hoặc intensity, driver nhường hẳn thuộc tính đó, ghi một cảnh báo và không ghi đè ngược lại, kể cả khi bị tắt.
- **Gán sai:** khi không gán đèn hoặc gán đèn không phải Directional, driver ghi một cảnh báo và không làm gì. Khi đèn bị hủy hoặc đổi sang loại khác lúc đang chạy, driver dừng mà không gây lỗi. Khi World Clock bị hủy trong Play Mode, driver ghi một cảnh báo, trả lại các giá trị còn sở hữu theo đúng quy tắc trên rồi dừng. Nếu đèn cũng đã mất thì driver chỉ dừng, không gây lỗi. Bật lại khi không còn đồng hồ thì driver vẫn tắt.
- **Chưa làm:** màu và nhiệt độ màu của đèn, ambient, skybox, fog, mặt trăng thật, thời tiết, lưu trạng thái và tùy chọn người chơi. `MovementPrototype` không có driver này.

### Kết quả kiểm tra ValleyTrail

**Kiểm tra bố cục HUD khi đổi kích thước Game View**

1. Tại điểm xuất phát, thu nhỏ Game View về khoảng 691 × 343. Kiểm tra đủ sáu nút và khoảng trống giữa hàng nút với các thanh sinh tồn.
2. Bấm **Tình trạng** rồi **Bản đồ**. Bảng chỉ số nằm bên trái, bản đồ bên phải. Khi thiếu chỗ, phần tóm tắt hành trình tạm ẩn và mục tiêu vẫn hiện dưới bản đồ.
3. Bấm **Nghỉ**. Thông báo nghỉ thay dòng gợi ý phím trong bảng chi tiết. Kiểm tra cả dòng cuối và hàng nút vẫn đọc được.
4. Bấm **Đóng**, **Đứng dậy**, **Thu gọn** để trở về HUD gọn. Lặp lại khi phóng lớn Game View và kiểm tra vị trí bấm vẫn khớp với từng nút.

Play Mode headless bằng bàn phím ảo đã xác nhận:

- Đổi góc nhìn thứ ba / thứ nhất bằng **V** (ẩn mesh nhân vật khi vào 1P, đặt camera đúng tầm mắt), bật/tắt bảng chi tiết bằng **C**, bật/tắt bản đồ bằng **M** (không làm nhân vật đi ngang) và **Tab**.
- Nhịp đi hoạt động đúng: chạy (`Shift+W` đạt 5,8 m/s), đi chậm (`Ctrl+W` còn 2,2 m/s), và nhận diện đúng bề mặt khi bước lệch khỏi đường mòn (`Off-trail Meadow`).
- Chuyến 1 đi lối nâu (68,4 m, 21,8 s, độ dốc mẫu tối đa 25,1°, hệ số tốc độ giảm còn 0,59): tới đỉnh còn 38,8% Stamina, 10,1% Fatigue, 90,6% Hydration. Nghỉ bằng **E** ở đỉnh ngắm cảnh hồi Stamina 38,8% → 92,6% và Fatigue 10,1% → 0%. Uống nước bằng **F** hồi Hydration lên 100% (còn 2/3 ngụm). Về lối xanh hoàn thành khứ hồi 180,5 m / 52,2 s, lấy đầy bình nước bằng **F** ở nhà nghỉ về 3/3 ngụm, và **R** đặt lại toàn bộ tuyến, dấu đường lẫn chỉ số sinh tồn.
- Chuyến 2 đi lối xanh (110,6 m, 31,7 s): tới đỉnh còn 62,5% Stamina và 6,5% Fatigue (tiêu hao ít thể lực và mệt mỏi hơn rõ rệt so với lối nâu dốc), rồi về lối nâu hoàn thành khứ hồi 180,5 m / 49,9 s. **Backspace** đặt lại chuyến đi và dấu đường.
- Trên `MovementPrototype.unity`, không gắn `PrototypeSurvival`, `MapBounds` giữ nguyên, nhân vật vẫn khứ hồi qua dốc nâu 22°, **R** đặt lại chuyến đi và dốc 60° vẫn chặn nhân vật ở `y = 0,08 m`.

Bài kiểm tra tự động đi thẳng giữa các điểm `Waypoints` và đặt hướng camera bằng script. Cảm giác điều khiển, hình ảnh và phím trên bàn phím vật lý vẫn cần kiểm tra trực tiếp.

## Bản chạy thử macOS Intel

Trong Unity, chọn **Trekking Online → Build Valley Trail (macOS Intel)** cho `ValleyTrail.unity`, hoặc **Trekking Online → Build Movement Prototype (macOS Intel)** cho scene kiểm tra hồi quy. Để build bằng Terminal, đóng Unity Editor của project rồi chạy lệnh tương ứng từ thư mục gốc của repository. [Thiết lập build macOS trong Unity 6000.6](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/apple-mac/macos-delivery/macosbuildsettings)

```bash
mkdir -p Game/Builds/macOS &&
"/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -buildTarget StandaloneOSX \
  -executeMethod TrekkingOnline.Prototype.PrototypeBuild.BuildValleyTrailMacIntel \
  -logFile "$PWD/Game/Builds/macOS/build-valley-intel.log"
```

Mở `Game/Builds/macOS/ValleyTrailIntel.app` để thử. Lần build đầu sau khi thêm Terrain mất khoảng 6 phút trên máy phát triển vì Unity biên dịch shader Terrain của URP.

Đã xác minh `ValleyTrailIntel.app` là executable `x86_64`, khởi động trên Intel UHD Graphics 630, tạo cửa sổ Metal 960×540 và nạp scene. Bài kiểm tra chỉ chạy vài giây để xác nhận khởi động.

Lệnh build `MovementPrototypeIntel.app`:

```bash
mkdir -p Game/Builds/macOS &&
"/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -buildTarget StandaloneOSX \
  -executeMethod TrekkingOnline.Prototype.PrototypeBuild.BuildMacIntel \
  -logFile "$PWD/Game/Builds/macOS/build-intel.log"
```

Mở `Game/Builds/macOS/MovementPrototypeIntel.app` để thử bằng checklist ở trên. Log của lệnh batch nằm tại `Game/Builds/macOS/build-intel.log`. Git bỏ qua thư mục `Game/Builds/`.

Đã build lại và xác minh cả hai bản `ValleyTrailIntel.app` và `MovementPrototypeIntel.app` đều là executable `x86_64`, khởi động sạch trên Intel UHD Graphics 630 với cửa sổ Metal 960×540 và không có lỗi trong player log. Bài kiểm tra chỉ chạy vài giây để xác nhận khởi động; hình ảnh thực tế, cảm giác điều khiển và phím **M** / **R** trên bàn phím vật lý vẫn cần kiểm tra trực tiếp trong bản chạy độc lập.
