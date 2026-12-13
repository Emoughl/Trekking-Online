# Initial Prototype

**Trạng thái: Draft v0.1**

Kiểm chứng điều khiển và di chuyển trên địa hình với một nhân vật placeholder, một camera, va chạm và trọng lực. Phạm vi bám theo Project Vision. [Initial Prototype trong Project Vision](../01-Vision/PROJECT_VISION.md#c-initial-prototype)

Mở thư mục `Game/` bằng Unity 6000.6.10f1. Mở scene `Assets/Scenes/MovementPrototype.unity` rồi vào Play Mode. Scene tạo đường thử, capsule và camera khi bắt đầu chạy. Giữ chuột phải và rê chuột để xoay camera. Dùng WASD hoặc phím mũi tên để đi theo hướng nhìn. Bấm R để đưa capsule và góc nhìn về vị trí ban đầu.

| Ca kiểm tra | Kết quả mong đợi |
| --- | --- |
| Đi trên nền bằng và nhả phím | Capsule di chuyển theo hướng nhập rồi dừng. |
| Bấm R rồi giữ W thẳng vào dốc nâu 22°, sau đó đi ngược lại | Capsule lên tới nền cao và xuống dốc về nền bằng. |
| Bấm R, đi ngang sang trái để thẳng hàng với dốc tím 60° rồi giữ W | Capsule tới chân dốc và bị chặn khi cố đi lên. |
| Đi thẳng vào tường cuối đường | Tường chặn capsule. |
| Bước qua mép bên của nền cao | Capsule rơi xuống nền thấp và dừng khi chạm nền. |
| Xoay camera sang một bên rồi giữ W | Capsule đi theo hướng ngang của camera. |
| Xoay camera về phía có tường nằm sau capsule | Camera tiến lại gần capsule. Khi đường nhìn thông thoáng, camera trở về khoảng cách ban đầu. |
| Bấm R hoặc rơi khỏi đường thử | Capsule về điểm xuất phát. Camera trở về hướng nhìn ban đầu và tiếp tục bám theo. |

Prototype dùng Unity URP, Input System và CharacterController. Camera góc nhìn thứ ba, tốc độ đi, hai góc dốc và giới hạn 45° là giá trị tạm để thử nghiệm. Script áp dụng trọng lực riêng vì CharacterController.Move chỉ xử lý chuyển động và va chạm theo độ dịch chuyển được truyền vào. [Unity Scripting API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.Move.html)

Play Mode headless đã xác nhận một camera, di chuyển trên nền bằng, lên xuống dốc, tường chặn, rơi và tiếp đất, cùng thao tác reset bằng R. Hình ảnh và cảm giác điều khiển vẫn cần xem trực tiếp trong Game View.

Bài kiểm tra camera bằng bàn phím và chuột ảo cũng xác nhận camera xoay 90 độ, phím W đi theo hướng mới, camera tiến lại gần khi gặp tường và trở về khoảng cách cũ khi hết vật cản. Phím R đưa camera về hướng ban đầu.

Play Mode headless đã xác nhận capsule lên được dốc 22°, dừng ở chân dốc 60° khi giữ W và có thể lùi về nền bằng.
