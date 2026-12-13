# Initial Prototype

**Trạng thái: Draft v0.1**

Kiểm chứng điều khiển và di chuyển trên địa hình với một nhân vật placeholder, một camera, va chạm và trọng lực. Phạm vi bám theo Project Vision. [Initial Prototype trong Project Vision](../01-Vision/PROJECT_VISION.md#c-initial-prototype)

Mở thư mục `Game/` bằng Unity 6000.6.10f1. Mở scene `Assets/Scenes/MovementPrototype.unity` rồi vào Play Mode. Scene tạo đường thử, capsule và camera khi bắt đầu chạy. Dùng WASD hoặc phím mũi tên để đi. Bấm R để về điểm xuất phát.

| Ca kiểm tra | Kết quả mong đợi |
| --- | --- |
| Đi trên nền bằng và nhả phím | Capsule di chuyển theo hướng nhập rồi dừng. |
| Giữ W từ điểm xuất phát, sau đó đi ngược lại | Capsule lên dốc tới nền cao và xuống dốc về nền bằng. |
| Đi thẳng vào tường cuối đường | Tường chặn capsule. |
| Bước qua mép bên của nền cao | Capsule rơi xuống nền thấp và dừng khi chạm nền. |
| Bấm R hoặc rơi khỏi đường thử | Capsule về điểm xuất phát. Camera tiếp tục bám theo. |

Prototype dùng Unity URP, Input System và CharacterController. Camera góc nhìn thứ ba, tốc độ đi và góc dốc là lựa chọn tạm để thử nghiệm. Script áp dụng trọng lực riêng vì CharacterController.Move chỉ xử lý chuyển động và va chạm theo độ dịch chuyển được truyền vào. [Unity Scripting API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.Move.html)

Play Mode headless đã xác nhận một camera, di chuyển trên nền bằng, lên xuống dốc, tường chặn, rơi và tiếp đất, cùng thao tác reset bằng R. Hình ảnh và cảm giác điều khiển vẫn cần xem trực tiếp trong Game View.
