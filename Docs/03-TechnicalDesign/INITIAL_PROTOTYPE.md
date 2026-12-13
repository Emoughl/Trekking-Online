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

## Bản chạy thử macOS Intel

Trong Unity, chọn **Trekking Online → Build Movement Prototype (macOS Intel)**. Để build bằng Terminal, đóng Unity Editor của project rồi chạy lệnh sau từ thư mục gốc của repository. [Thiết lập build macOS trong Unity 6000.6](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/apple-mac/macos-delivery/macosbuildsettings)

```bash
mkdir -p Game/Builds/macOS &&
"/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -buildTarget StandaloneOSX \
  -executeMethod TrekkingOnline.Prototype.PrototypeBuild.BuildMacIntel \
  -logFile "$PWD/Game/Builds/macOS/build-intel.log"
```

Mở `Game/Builds/macOS/MovementPrototypeIntel.app` để thử bằng checklist ở trên. Log của lệnh batch nằm tại `Game/Builds/macOS/build-intel.log`. Git bỏ qua thư mục `Game/Builds/`.

Đã xác minh executable `x86_64` khởi động trên máy phát triển và tạo cửa sổ Metal ở độ phân giải 960×540. Bài kiểm tra này xác nhận khởi động. Dùng checklist để đánh giá thao tác và hình ảnh trong bản chạy độc lập.
