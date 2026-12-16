# Changelog

**Trạng thái: Draft v0.1**

## Mục lục

- [Thay đổi chưa phát hành](#thay-đổi-chưa-phát-hành)
- [Lịch sử phát hành](#lịch-sử-phát-hành)

## Thay đổi chưa phát hành

### 2026-12-16 — Soạn bữa tại ghế trại ValleyTrail

- Khi năng lượng đường dài còn 40% trở xuống, dừng trên nền khô cạnh ghế ở khu trại và bấm B. Soạn khoảng 3,5 giây, dùng đúng một phần lương khô và một ngụm nước để hồi tối đa 70 điểm dự trữ; nếu hủy thì giữ cả hai. Ăn nhanh bằng Y và chọn lượng nước bằng B tại trạm vẫn như trước.
- Dùng trạng thái và dữ liệu lưu hiện có. Không đổi độ khát, không thêm bếp, món đồ hay thao tác tự lưu.
- **Kiểm thử:** 113/113 trong Unity Play Mode trên Mac Intel. Đi thật từ trạm, lấy nước, qua hai cầu đến khu trại, thử hủy sát lúc xong, chi đồ đúng một lần, F5/R/F9 và Y. Dự trữ thấp được thiết lập trong bản lưu thử; đây không phải lượt chơi đủ 3/3.

### 2026-12-16 — Mẫu đèn đội đầu trên nhân vật hiện tại

- Thêm quai, vỏ đèn và mắt kính lên nhân vật gốc ở góc nhìn thứ ba. Mẫu đèn đi cùng đầu khi cúi và ẩn khi vào góc nhìn thứ nhất hoặc xem đồng hồ. Không thay mẫu nhân vật, vị trí chùm chiếu hay thao tác Q.
- **Kiểm thử:** 48/48 trong Unity Play Mode trên Mac Intel. Đối chiếu trước, ngang, sau; xác nhận bóng tiếp xúc chỉ trên trán, không đổi cảnh nền; kiểm tra cúi, góc nhìn, đồng hồ và trường hợp mẫu không tương thích.

### 2026-12-16 — Đèn đội đầu chiếu sáng đường tại ValleyTrail

- Bấm Q để bật/tắt đèn trong lúc đi ngoài đường. Đèn mặc định tắt, tự tắt khi bắt đầu chuyến mới hoặc tải chuyến thành công. Đèn chiếu vào địa hình gần và bị vật cản che; mở bản đồ, GPS, đồng hồ cổ tay hoặc đóng/mở khung chụp ảnh không làm đổi trạng thái đèn.
- Chưa thêm mẫu đèn gắn vào mũ, pin hay mục trang bị. Không thay đổi nhân vật, ánh sáng chung, giao diện hoặc dữ liệu lưu.
- **Kiểm thử:** 86/86 trong Unity Play Mode trên Mac Intel. Đối chiếu tắt/bật/tắt ở cùng góc camera, kiểm tra giới hạn chùm chiếu và bóng do tảng đá chắn, thao tác Q, hai góc nhìn, cúi, cổ tay, ảnh và F5/R/F9. Không có đo FPS của bản phát hành.

### 2026-12-16 — Tiếng gió nền quanh đài ngắm cảnh ValleyTrail

- Tiếng gió nền tăng nhẹ khi người chơi đến gần đài từ một trong hai tuyến và tắt khi rời vùng; không phụ thuộc góc camera. Không thay đổi lộ trình, thời tiết, thể lực, mốc chuyến hay lưu trữ.
- **Kiểm thử:** 53/53 trong Unity Play Mode trên Mac Intel, gồm đường tiếp cận từ hai phía, mức âm lượng theo vị trí, ngắt khi quay về trạm và mẫu âm thanh trong Unity. Chạy tắt đầu ra âm thanh, chưa nghe thử qua loa hoặc tai nghe.

### 2026-12-16 — Tăng nhẹ độ mệt khi trượt đá ướt ở ValleyTrail

- Một cú trượt thật trên đá ướt khi lao xuống dốc cộng một lần 5 điểm mệt. Đi chậm hoặc nhả Shift kịp thì không chịu mức cộng này; không áp dụng trên cầu gỗ hay đá khô.
- Dùng mức mệt hiện có, không thêm chấn thương, thanh HUD thường trực hoặc trường lưu. Sau cú trượt có gợi ý «Trượt đá ướt · Mệt hơn»; nghỉ E vẫn giảm mức mệt và F5/F9 giữ trạng thái bình thường.
- **Kiểm thử:** 31/31 trong Unity Play Mode trên Mac Intel, gồm một cú trượt thật, đối chứng đi chậm/nhả Shift/đá khô/cầu gỗ và nghỉ, lưu, tải bằng dữ liệu tạm.

### 2026-12-16 — Theo dấu đường đã đi để về trạm

- Sau mốc đầu tiên, dừng ngoài trạm và mở M, chọn «Theo dấu về trạm» để hiện mũi tên ngược trên đường đã đi. Nếu đã đi qua hai cầu, chỉ dẫn giữ đúng thứ tự ngược. Có thể tắt trong bản đồ; về trạm hoặc đến đài cũng tự tắt.
- Chỉ hướng dẫn trên bản đồ, không tự dẫn nhân vật, không đổi mục tiêu hay tính là hoàn thành chuyến. Nếu không đủ dấu đường từ trạm, chẳng hạn sau khi tải F9, bản đồ báo thiếu dấu thay vì vẽ một lối mới.
- **Kiểm thử:** 79/79 kiểm tra bản đồ, chuột và đi qua hai cầu trong Unity Game View 720p; 18/18 kiểm tra F5/R/F9 bằng dữ liệu tạm riêng. Không thay định dạng lưu chuyến.

### 2026-12-16 — Gợn nước nhẹ khi lội ở bờ tây nam hồ ValleyTrail

- Bước thật trong vùng nông ở bờ tây nam tạo một vệt gợn ngắn và nhẹ cạnh chân. Dừng, lên bờ hoặc về trạm không sinh thêm vệt; hiệu ứng không lan sang suối hoặc mặt cầu.
- Chỉ đổi hình ảnh mặt nước tại hồ, không thay tốc độ lội, va chạm, địa hình, tuyến đường hay dữ liệu lưu.
- **Kiểm thử:** 58/58 trong Unity Play Mode trên Mac Intel sau khi tích hợp năng lượng đường dài. Hai khung cùng thời điểm có và không có hiệu ứng chỉ khác ở vùng nước sát chân; đối chiếu cảnh suối không đổi.

### 2026-12-16 — Năng lượng đường dài từ khẩu phần

- ValleyTrail có dự trữ năng lượng riêng với thể lực và mệt mỏi. Chỉ quãng đường thật sự di chuyển có điều khiển mới làm giảm dự trữ; đứng, nghỉ hoặc ghì phím vào vật cản không tính. Khi dự trữ thấp, trần thể lực giảm nhẹ. Bảng C hiện dòng «Năng lượng đường dài», không thêm thanh thường trực.
- Nghỉ E giúp hồi thể lực, nhưng không bù phần năng lượng này. Khẩu phần Y hồi năng lượng và vẫn hồi thể lực như trước; hủy giữa chừng không mất khẩu phần. Bản lưu cũ chưa có trường này tiếp tục với dự trữ đầy, không tự ghi lại khi tải.
- **Kiểm thử:** 111/111 kiểm tra di chuyển, nghỉ, khẩu phần và lưu/tải; 29/29 kiểm tra hình ảnh Unity 720p/1080p, gồm dòng trạng thái, cảnh báo và ưu tiên khi khát. Chưa mô phỏng dinh dưỡng hoặc đói dài hạn.

### 2026-12-16 — Lối phụ dưới thân thông đổ bên đường dốc ValleyTrail

- Thêm một thân thông vắt qua hai tảng đá lệch bên đường dốc. Dừng lại rồi bấm Z để cúi đi qua từ cả hai đầu. Có thể đi thẳng theo đường chính hoặc vòng phía tây mà không cần cúi. Không thêm mốc, nhiệm vụ, chỉ dẫn hay thay đổi địa hình.
- Bản lưu cũ có vị trí trùng vật cản sẽ dùng cơ chế tìm chỗ đứng an toàn gần đó khi tải, giữ nguyên tiến độ. Bản lưu bình thường vẫn tải đúng vị trí.
- **Kiểm thử:** 57/57 di chuyển và 28/28 lưu/tải trong Unity Play Mode trên Mac Intel, gồm hình và va chạm khớp nhau, cúi qua hai chiều, đường vòng, góc nhìn qua vai, đoạn đường dốc gần đó và hai bản lưu cũ giả lập.

### 2026-12-16 — Tư thế cúi đi trên ValleyTrail

- Đứng yên rồi bấm Z để cúi; bấm lại để đứng. Nhân vật đi chậm hơn ở tư thế thấp, hạ góc nhìn thứ nhất và gập gối ở góc nhìn thứ ba. Không chạy nhanh hoặc chống gậy trong lúc cúi.
- Nếu phía trên còn vật cản, Z không dựng nhân vật lên. Đứng trước khi lưu hoặc tải; R vẫn đưa nhân vật về trạm với tư thế đứng. Không thêm trường lưu hay thay đổi bản đồ.
- **Kiểm thử:** 96/96 Unity Play Mode trên Mac Intel, gồm đi thật dưới một mái thấp trong bản sao kiểm thử, không xuyên đầu, áo hay ba lô, cả hai góc nhìn, chặn đứng dưới mái, đứng lại ở khoảng trống, R và an toàn dữ liệu F5/F9.

### 2026-12-16 — Nhắc tìm chỗ trú khi ở ngoài trời lạnh và ướt lâu

- ValleyTrail hiện nhắc «Lạnh và ướt lâu. Nên tìm chỗ trú.» nếu quần áo đủ ướt và người chơi tiếp tục ở ngoài trời lạnh. Đây là tín hiệu để cân nhắc tìm mái trú, chưa mô phỏng thân nhiệt hoặc thay đổi thể lực.
- Dưới mái trú, lời nhắc ẩn và mức phơi lạnh giảm. Khát, kiệt sức và các cảnh báo đường đi vẫn được ưu tiên. Không thêm phím, đồng hồ hay trường lưu; bắt đầu chuyến mới hoặc tải chuyến đặt lại cảnh báo của phiên trước.
- **Kiểm thử:** 39/39 công thức, 40/40 trong Unity Play Mode trên Mac Intel, gồm cảnh báo theo thời gian, ưu tiên khát, F5/F9, trú dưới mái bạt và bắt đầu chuyến mới.

### 2026-12-16 — Cụm đá mốc phía tây trên đường lên đài ngắm cảnh

- Thêm hai tảng đá tự nhiên nằm lệch hẳn khỏi hai lối trekking, nhìn được từ lúc lên và xuống. Dùng lại hình và vật liệu đá của ValleyTrail; mỗi tảng có va chạm nằm trong hình đá, không tạo tường vô hình trên đường.
- Không đổi tuyến, điểm nhiệm vụ, hồ hay địa hình. Góc nhìn ra hồ từ đài giữ nguyên.
- **Kiểm thử:** 49/49 trong Unity Play Mode trên Mac Intel, gồm đi thật tới từng tảng, đối chiếu hai hướng đi và góc hồ, mở/thoát ảnh xem trước bằng P/Esc trong môi trường kiểm thử riêng.

### 2026-12-16 — Nhiệt độ ngoài trời trên HUD ValleyTrail

- Hàng đồng hồ góc trên bên phải thêm ước tính nhiệt độ không khí theo giờ trong game và độ cao tương đối so với trạm. Giữ nguyên nhãn thời tiết và vạch độ ướt, kể cả khi tắt bản đồ nhỏ bằng N; bản đồ lớn và đồng hồ đeo tay vẫn dùng cách hiển thị cũ.
- Các con số dùng để thử nghiệm, chưa mô phỏng thân nhiệt, gió hay tác động sinh tồn. Không đổi dữ liệu lưu, bản đồ nhỏ hoặc cách tính độ ướt.
- **Kiểm thử:** 15/15 kiểm tra công thức và 41/41 trong Unity Game View trên Mac Intel ở 720p/1080p, gồm nhãn dài, vạch độ ướt và các lớp giao diện.

### 2026-12-16 — Áo mưa mặc ngoài trên ValleyTrail

- Khi đứng yên trên nền hợp lệ, bấm L để mặc hoặc cất áo mưa. Áo có cổ, hai tay và đường may riêng, hiện trên nhân vật ở góc nhìn thứ ba. Không thể đổi áo trong lúc di chuyển, nghỉ hay khi giao diện khác đang giữ phím.
- Ngoài trời, mặc áo giảm 45% tốc độ bị ướt do mưa; khi trời tạnh mà vẫn mặc, lớp áo bên trong khô chậm hơn 35%. Trong lúc trú dưới mái khi trời đang mưa, cách tính cũ giữ nguyên. Đổi áo không làm khô tức thì.
- R và F9 thành công cất áo về trạng thái ban đầu. F5/F9 vẫn lưu và khôi phục độ ướt như trước, không thêm trường lưu cho áo.
- **Kiểm thử:** 91/91 chức năng, 23/23 lắp áo và khung hình native, 16/16 tư thế ngồi trong lều cố định trên Unity Mac Intel. Không tạo bản .app mới.

### 2026-12-16 — Chỉ đường tới bờ suối lọc nước

- Ghim nước trên bản đồ lớn trỏ tới chỗ đứng khô trên bờ tây thay vì giữa dòng. Có biển gỗ giọt nước và mũi tên ở lối rẽ; đây là đoạn ghé tùy chọn, không đổi mục tiêu hay đường chính.
- Giữ nguyên điểm lấy nước ở trạm, cách lọc, các bờ hợp lệ khác và hai cầu. Ghim gần cầu dùng đường dẫn nhỏ để không che biểu tượng cầu.
- **Kiểm thử:** 72/72 Play Mode trên Mac Intel, gồm đi thật từ lối rẽ tới đúng ghim, lọc nước rồi quay lại. Đã kiểm bố cục ghim ở 720p/1080p và xem biển từ góc nhìn thứ nhất ở khoảng 6 m trên khung hình Unity offscreen.

### 2026-12-16 — Một khẩu phần cho mỗi chuyến ValleyTrail mới

- Bắt đầu một chuyến mới với một khẩu phần. Đứng yên trên đất khô rồi bấm Y để ăn; sau khoảng 1,2 giây, hồi tối đa 18 điểm thể lực, không vượt mức tối đa hiện tại do mệt mỏi. Đi tiếp hoặc hủy khi đang ăn không mất phần ăn. Nếu thể lực đã hồi gần đầy thì không dùng khẩu phần.
- Ăn không làm thay đổi nước, mức mệt hoặc quy tắc phải nhả và nhấn lại Shift sau khi hụt sức. Lưu và tải lại giữ đúng số phần còn lại; chuyến cũ không tự được phát khẩu phần. Đây chưa phải cơ chế đói hay dinh dưỡng.
- **Kiểm thử:** 92/92 Play Mode trên Mac Intel, gồm ăn một lần, chặn ăn khi đã đủ sức, hủy, giới hạn thể lực và lưu/tải trước và sau khi ăn.

### 2026-12-16 — Mái bạt trú mưa có thể dựng và thu

- Đứng yên trên nền khô, bằng và đủ khoảng trống ngoài lối chính, bấm X để dựng một mái bạt cao, có thể đi qua hai đầu. Muốn thu, bước ra ngoài mái, đứng gần rồi bấm X lần nữa.
- Mái bạt che mưa khi đứng hoặc nghỉ bên dưới. Khi áo đang sũng, nghỉ dưới mái bỏ phần giảm hồi sức do đứng ngoài trời, không làm áo khô ngay. Giữ nguyên trại cố định; mái bạt không được lưu vào chuyến đi.
- **Kiểm thử:** 93/93 Play Mode trên Mac Intel, gồm dựng, đi qua, thu, đặt lại chuyến, từ chối nền dốc/cầu, che mưa và hồi sức khi nghỉ E (19 so với 15,2 điểm/giây khi áo sũng). Đã rà hai khung hình Unity offscreen để kiểm chân cột và lối đi.

### 2026-12-16 — Lọc nước suối trước khi thêm vào bình

- Đứng yên ở bờ suối ValleyTrail và bấm F hoặc nhấp ô nước để bắt đầu lọc. Sau khoảng 1,4 giây, bình được thêm nước đến đầy một lần. Nếu hủy hoặc rời bờ trước khi lọc xong, lượng nước cũ giữ nguyên.
- Nguồn nước ở trạm vẫn nạp ngay; cách uống nước và điểm đánh dấu trên bản đồ giữ nguyên. Không thêm nước thô, bệnh hay trường mới vào bản lưu.
- **Kiểm thử:** 104/104 Play Mode trên Mac Intel. Đi thật từ cầu đến bờ, thử bình còn một ngụm và bình rỗng, lệnh trùng, di chuyển/mở giao diện để hủy, rồi kiểm tra lưu và tiếp tục bằng định dạng cũ.

### 2026-12-16 — Lội nước nông ở mép hồ ValleyTrail

- Tốc độ ngang giảm dần khi nước sâu hơn và chân vẫn chạm đáy hồ. Ở khoảng 20 cm nước, tốc độ còn 72% so với cùng bề mặt không có lực cản nước. Lên lại bờ khô thì đi bình thường.
- Cơ chế chỉ áp dụng trong hồ này, không tác động khi ở trên cầu, ở suối hoặc đang rơi. Không đổi địa hình, bản lưu hay công thức sinh tồn; chưa có bơi hoặc dòng chảy.
- **Kiểm thử:** 60/60 Play Mode trên Mac Intel, gồm đi vào và ra khỏi mép nước bằng phím W, đối chiếu đúng cùng đoạn địa hình ở 30/60/120 khung hình/giây, xác nhận đứng trên cầu, đi ở lòng suối và trên không không bị chậm do hồ.

### 2026-12-16 — Tiếng bước trên đất, đá và cầu gỗ

- Ở ValleyTrail, tiếng bước bám nhịp chân và đổi theo bề mặt thật dưới chân. Đất, đá và mặt ván của hai cầu có âm riêng; khi mưa xối vào đá, tiếng bước trên đá trầm hơn. Có hiệu lực ở cả góc nhìn thứ nhất và thứ ba.
- Không phát thêm bước khi đứng yên, đang nghỉ, đang rơi hoặc bị chặn. Tiếng trượt đá ướt được ưu tiên, không phát chồng tiếng bước. Không đổi chuyển động, chỉ số sinh tồn hoặc bản lưu.
- **Kiểm thử:** 83/83 Play Mode trên Mac Intel ở chế độ tắt tiếng, xác minh các tín hiệu phát âm và dữ liệu âm gốc, hai cầu, đá khô/ướt, nhịp ở 30/60/120 khung hình/giây, trượt, nghỉ, R và F9. Chưa nghe thử cân âm qua loa.

### 2026-12-16 — Sương sớm quanh đỉnh ValleyTrail

- Sương xuất hiện dần quanh đỉnh vào buổi sáng, làm các sườn núi xa mờ hơn nhưng vẫn giữ rõ biển chỉ đường gần. Hết khung giờ hoặc xuống thấp, tầm nhìn trở lại như cũ.
- Hiệu ứng dùng giờ trong game và vị trí nhân vật; độc lập với mưa. Không đổi địa hình, GPS, chuyển động hay định dạng bản lưu.
- **Kiểm thử:** 60/60 Play Mode trên Mac Intel, gồm hai ảnh cùng vị trí và ánh sáng, kiểm biển gần, độ tương phản địa hình xa, giới hạn theo thời gian/độ cao và khôi phục chính xác tầm nhìn cũ sau mỗi lần vẽ.

### 2026-12-16 — Gậy chống khi leo dốc chậm

- Bấm K khi đứng yên ở góc nhìn thứ ba để trang bị hoặc cất gậy. Khi đi chậm lên dốc bằng W + Ctrl và đầu gậy chạm được địa hình, nhân vật chống gậy bằng tay phải. Trên đoạn bằng, trên cầu, ở góc nhìn thứ nhất hoặc khi mở GPS cổ tay, gậy không hỗ trợ.
- Khi chống được gậy, phần hao thể lực do độ dốc giảm 15%; đó không phải giảm 15% tổng hao thể lực. Không đổi tốc độ, độ bám, trượt đá ướt, mức mệt, nước uống hoặc bản lưu. Trang bị chỉ giữ trong lượt chơi.
- **Kiểm thử:** 90/90 Play Mode trên Mac Intel, đi cùng một đoạn với và không có gậy: cùng tốc độ, thể lực hao 3,49 xuống 3,35. Đã kiểm ảnh Unity offscreen của tay cầm và đầu gậy trên địa hình thật.

### 2026-12-16 — Lưu lối về đã chọn ở đỉnh

- Sau khi chọn lối về ở điểm ngắm cảnh, bấm F5 để lưu chuyến. Khi mở lại bằng F9, bản đồ và GPS vẫn dùng lối đã chọn. Bản lưu cũ không có lựa chọn này vẫn mở được.
- Lựa chọn là chỉ đường, không phải đường đã đi. Người chơi vẫn có thể đổi hướng; nếu đi lệch, GPS hiện khoảng cách đường chim bay, còn nhật ký ghi đường thực tế. Vẫn dùng định dạng bản lưu v3.
- **Kiểm thử:** 49/49 Play Mode qua hai tiến trình: tải bản v3 cũ, đi lối thoải lên đỉnh, chọn và lưu lối dốc, tải lại rồi đi thật lối thoải qua cả hai cầu. Nhật ký ghi đúng lối đã đi, về trạm đủ 3/3 và nhận thưởng khảo sát một lần.

### 2026-12-16 — Không tự chạy lại ngay khi hồi thể lực

- Chạy nhanh vẫn dừng khi thể lực còn 12 hoặc thấp hơn. Sau khi hụt sức, cần hồi lên ít nhất 25, nhả cả hai phím Shift nếu đang giữ, rồi nhấn lại Shift khi di chuyển. Giữ Shift hoặc đổi sang phím Shift bên kia trong lúc hồi không tự chuyển sang chạy.
- Giữ nguyên tốc độ chạy, hồi sức, hiệu ứng đá ướt và định dạng bản lưu. Khi tải lại lúc thể lực thấp, phím đang giữ cũng không bị tính là lệnh chạy mới.
- **Kiểm thử:** 39/39 Play Mode ở 30, 60 và 120 khung hình/giây, gồm leo dốc, đặt lại vị trí và trượt đá ướt. Thêm 29/29 trong hai tiến trình thật để lưu và tiếp tục với thể lực thấp.

### 2026-12-16 — Giữ ảnh chụp ở điểm ngắm cảnh

- Bấm Enter khi đang xem thử để lưu đúng ảnh đó thành PNG trong thư mục dữ liệu game, mục Photos/VT-VIEW. Không tự lưu, không ghi đè ảnh cũ và không gửi ảnh đi. Bấm Enter nhiều lần trong cùng lượt xem không tạo bản trùng.
- Nếu chưa ghi được, ảnh xem thử vẫn giữ nguyên để người chơi thử lại. Không đổi bản lưu chuyến đi, cài đặt hoặc nhật ký.
- **Kiểm thử:** 67/67 Play Mode với camera Metal và thư mục tách riêng: hủy không ghi ảnh, lỗi khi điểm đến bị chặn, thử lại thành công, PNG giải mã khớp mẫu điểm ảnh xem thử và không dựng lại camera.

### 2026-12-16 — Chụp và xem thử ảnh ở điểm ngắm cảnh

- Đứng yên tại điểm ngắm cảnh ValleyTrail, bấm P để ngắm không có HUD. Dùng chuột phải để chỉnh góc máy, bấm P lần nữa để xem ảnh. Esc hoặc di chuyển để thoát về chuyến đi.
- Ảnh chỉ được xem trong game, chưa lưu thành tệp hay gắn vào nhật ký. Không cần nhận nhiệm vụ khảo sát; chụp ảnh không đổi thời gian, mốc đường, lựa chọn đường về hay tiền thưởng.
- **Kiểm thử:** 63/63 Play Mode với camera thật trên Metal, gồm kiểm điểm ảnh trong bộ nhớ, thoát bằng Esc/di chuyển, mô phỏng sự kiện mất focus và kiểm điều khiển sau khi thoát. Đã kiểm riêng đường đi bộ thực tế lên đỉnh; lượt kiểm camera dùng điểm đứng thử gần đỉnh, không dùng cửa sổ foreground.

### 2026-12-16 — Tiếng đế giày khi trượt trên đá ướt

- Phát một tiếng sượt ngắn tại đúng chỗ chân trượt trên đá ướt ở lối dốc. Không lặp theo từng khung hình và không phát khi chạy trên đá khô, đi bộ bình thường trong mưa hoặc chạy trên cầu gỗ.
- Âm thanh tự tạo trong game, không đổi độ bám, thể lực, điều khiển hoặc bản lưu.
- **Kiểm thử:** 62/62 Play Mode cho hai lần trượt thật và các trường hợp đối chứng; 29/29 khi kiểm tra Unity gọi phát đúng một lần tại vị trí tiếp xúc. Cả hai lượt chạy tắt tiếng, chưa đánh giá âm thanh qua loa.

### 2026-12-16 — Chọn lối về tại đỉnh ValleyTrail

- Đứng yên ở điểm ngắm cảnh sau mốc 2/3, bấm 1 để về lối dốc hoặc 2 để về lối thoải. Bản đồ, bản đồ nhỏ, biểu đồ cao độ và GPS dùng lối đã chọn để dẫn về trạm.
- Chọn lối không cộng mốc hay thưởng; nhật ký vẫn ghi đường thực tế. Xem mục lưu lối về bên trên để tiếp tục với lựa chọn này sau khi mở lại game.
- **Kiểm thử:** 48/48 Play Mode: tải chuyến đã lưu, đi thật lối thoải lên đỉnh, đổi sang lối dốc, đi thật về trạm, hoàn thành 3/3 và nhận thưởng khảo sát đúng một lần. Kiểm tra độ rộng nhãn ngoại tuyến 30/30 ở 720p, 1080p và 1440p.

### 2026-12-16 — Tư thế ngồi trú mưa 3D

- Ở khoảng giữa lều ValleyTrail đủ chỗ, bấm E để nhân vật hạ người, gập chân và đặt ba lô xuống cạnh mình về mặt hình ảnh. Bấm E hoặc di chuyển để đứng lên. Các vị trí sát mép giữ hình ảnh nghỉ cũ vì mái thấp.
- Không đổi điều khiển, góc nhìn, ghế ngoài trời, hành lý, tốc độ hồi thể lực, thời lượng nghỉ hay bản lưu.
- **Kiểm thử:** 44/44 Play Mode, dùng bản lưu thử từ lần đi thật. Đo mô hình người và ba lô lúc đã ngồi: không cắt mái, sàn hay vách trong tại vị trí đã thử. Không đánh giá va chạm vải khi đứng hoặc từng khung chuyển động; chưa có ảnh Game View.

### 2026-12-16 — Chọn lượng nước trước khi xuất phát

- Bấm B khi đứng yên ở trạm trước khi xuất phát để chọn mang 1 hoặc 3 ngụm. Bình nhẹ giảm 2% chi phí thể lực khi di chuyển so với bình đầy; thao tác không làm đổi lượng nước trong cơ thể hoặc tốc độ di chuyển.
- F vẫn uống hoặc lấy nước như trước và được ưu tiên nếu bấm cùng B. Chỉ lưu số ngụm đang mang như trước; không đổi định dạng bản lưu.
- **Kiểm thử:** 72/72 Play Mode qua hai tiến trình, gồm đo tiêu hao trên cùng đoạn đường, lưu/tải nguội, uống và lấy nước ở bờ suối. Kiểm tra kích thước nhãn ngoại tuyến 12/12 ở 720p và 1080p.

### 2026-12-16 — Nghỉ trú mưa trong lều ValleyTrail

- Bấm E khi đứng đúng bên trong lều để ngồi trú và hồi thể lực theo mức nghỉ tại trại. Bảng C ghi mức hồi thực tế của phút đầu trong game và tình trạng áo. Bấm E hoặc di chuyển để dừng sớm. Hết phút, người chơi vẫn ngồi trú cho đến khi tự đứng lên.
- Áo vẫn khô dần, không làm khô tức thì. F9 giữ tư thế, thời tiết và thể lực, không chạy lại đồng hồ nghỉ. Ghế ngoài trời và định dạng lưu không đổi.
- **Kiểm thử:** 51/51 Play Mode qua hai tiến trình, gồm đo tốc độ hồi có/không trú, dừng sớm, hoàn thành một phút, lưu giữa lần nghỉ và tải nguội.

### 2026-12-16 — Ba biển mũi tên cho lối qua cầu

- Thêm mũi tên trên lối rẽ và các đầu cầu để người chơi đi theo lối số 2 mà không cần mở bản đồ hay GPS. Biển đặt lệch khỏi đường đi, không có va chạm và không thêm lời nhắc, điểm đánh dấu hay tương tác.
- **Kiểm thử:** 51/51 Play Mode: đi bộ trong mưa ở góc nhìn thứ nhất, kiểm hướng, góc nhìn và vật cản; khi thiếu cầu thì cả ba biển đều không hiện. Chưa kiểm bằng ảnh hiển thị.

### 2026-12-16 — Lối số 2 dẫn qua hai cầu ValleyTrail

- Khi cả hai cầu đã được dựng, lối số 2 dẫn qua hai cầu, nối lại lối tới trại. Bản đồ M, GPS G và biểu đồ cao độ dùng cùng một tuyến; GPS tính theo mặt cầu thay vì lòng suối. Nếu thiếu cầu, lối số 2 giữ tuyến ven bờ cũ.
- Vẫn đi được lối ven bờ cũ; giữ nguyên vị trí mốc hành trình và điểm lấy nước. Việc sang cầu không tự cộng mốc hay phần thưởng.
- **Kiểm thử:** 143/143 Play Mode, gồm đi bộ qua hai cầu trong mưa, xác nhận GPS/bản đồ/cao độ và thử tuyến dự phòng khi tắt cầu thứ hai. Bài kiểm thử trọn chuyến sau tích hợp thực hiện riêng.

### 2026-12-16 — Áo ướt làm chậm hồi thể lực ngoài trời

- Áo ngoài ướt đẫm làm chậm hồi thể lực tối đa 20% khi nghỉ, đứng yên hoặc đi chậm ở địa hình phù hợp. Hết mưa vẫn hồi chậm nếu áo còn ướt. Dưới mái trú, tốc độ hồi trở lại mức bình thường, nhưng áo khô dần.
- Bảng C giải thích nguyên nhân. Lời nhắc F lấy nước giữ ưu tiên; không đổi nước uống, tốc độ di chuyển hoặc định dạng bản lưu.
- **Kiểm thử:** Unity xác nhận mức hồi ngoài trời, trong chỗ trú và sau mưa thật. Lượt kiểm tra tập trung trên nền sửa F9 mới đạt 36/36, gồm phục hồi áo ướt từ bản lưu thật trong tiến trình mới, kiểm mức hồi ngay lần đầu và F lấy đủ nước.

### 2026-12-16 — Không khôi phục chuyến xuống lòng suối

- F9 không chọn nền chìm dưới dải nước. Nếu không còn mặt cầu ở vị trí đã lưu, chỉ chuyển sang nền thật sự nằm trên mực nước trong vùng tìm kiếm hiện có. Không tìm được chỗ an toàn thì giữ nhân vật ở trạm và không sửa bản lưu.
- **Kiểm thử:** 90/90 Play Mode qua bốn lượt tải nguội với bản lưu thật của bài test: hai cầu đang bật, cầu thứ hai bị tắt và nền khô tại trại. Không đổi định dạng lưu hoặc vị trí lấy nước.

### 2026-12-16 — Vòng khám phá hai cầu ở ValleyTrail

- Thêm cầu gỗ thứ hai để băng sang bờ bên kia rồi quay về lối thoải trước trại. Giữ nguyên cầu cũ, địa hình, tuyến chọn, bản đồ, GPS và các mốc hành trình. Đây vẫn là nhánh khám phá tùy chọn.
- **Kiểm thử:** 66/66 Play Mode: đi cả vòng theo hai chiều trong ca khô và ca mưa, kiểm tra mặt cầu và lối lên xuống, không lấy thêm nước trên hai cầu, bờ suối cũ vẫn lấy được. Chưa kiểm tải lại từ bản lưu giữa cầu mới.

### 2026-12-16 — Trượt nhẹ khi chạy xuống dốc đá ướt

- Đoạn đá ướt ở lối dốc ValleyTrail cảnh báo khi chạy xuống dốc trong mưa đủ mạnh. Nếu tiếp tục giữ Shift, người chơi có thể trượt nhẹ thoáng qua; nhả phím hoặc hướng lên dốc để lấy lại kiểm soát. Đi bộ, đường khô và cầu gỗ không có hiệu ứng trượt.
- F5 từ chối trong lúc đang trượt. Không thêm trường lưu, chấn thương hay thay đổi địa hình và mốc hành trình.
- **Kiểm thử:** 97/97 Play Mode, dùng phím thật trên đoạn dốc và cầu, so sánh khô/mưa, kiểm hủy trượt và F5/R/F9 với ô lưu trống. Chưa kiểm tải nguội từ một bản lưu sau khi trượt.

### 2026-12-16 — Cảnh báo đá ướt tại ngã rẽ ValleyTrail

- Khi dừng ở ngã rẽ lượt đi và đang mưa, thẻ chọn lối nhắc đi chậm trên đá ướt ở lối dốc. Vẫn chọn được cả hai lối bằng 1/2; cảnh báo biến mất khi hết mưa, đang di chuyển hoặc mở bảng khác.
- **Kiểm thử:** 40/40 Play Mode với hành trình và mưa thật trong game; đo độ vừa chữ ở 720p và 1080p, chưa kiểm ảnh hiển thị.

### 2026-12-16 — Đánh dấu cầu qua suối trên bản đồ lớn

- Bản đồ **M** hiện “Cầu qua suối” nếu cầu gỗ thực sự được dựng. Không thêm điểm chỉ đường, không đổi GPS/minimap/đồng hồ cổ tay hoặc mốc hành trình.
- **Kiểm thử:** 39/39 Play Mode với cầu bật và tắt, thao tác M/G/T thật. Đã tính vị trí nhãn trên khung bản đồ ở 720p, 1080p và 1440p; chưa kiểm hình ảnh hiển thị.

### 2026-12-16 — Cầu gỗ qua suối trên nhánh phụ ValleyTrail

- Thêm một cầu gỗ đi được hai chiều, trên nhánh phụ từ lối thoải. Không đổi đường chính, địa hình, mốc hành trình hay điểm lấy nước ở bờ. F không lấy nước khi đang đứng trên mặt cầu; uống từ bình vẫn theo điều kiện cũ.
- **Kiểm thử:** 83/83 Play Mode kiểm nền và va chạm, đi cả hai chiều (khô và mưa), các mốc không đổi, F trên cầu và ở bờ. Thêm 25/25 kiểm tra lưu F5 giữa cầu và 30/30 kiểm tra F9 qua một tiến trình Unity mới: đúng vị trí, có mặt cầu thật dưới chân và còn lấy nước được khi quay lại bờ.
- Cầu là điểm khám phá tùy chọn, chưa phải tuyến vòng qua suối bắt buộc hay nghiệm thu toàn bộ GDD. Chưa kiểm hình ảnh trong bản build.

### 2026-12-16 — Đoạn đá ngắn trên lối dốc ValleyTrail

- Thêm một dải đá khoảng 4,5 m vào lối dốc hiện hữu. Chỉ đổi lớp phủ bề mặt tại vị trí đó; không đổi địa hình cao thấp, va chạm, các mốc đường, thứ tự chặng hay đường ven suối. Khi mưa mạnh, đoạn đá này làm giảm tốc; đất hai bên và sỏi giữ nguyên.
- Kiểm 20 texel được sơn trong Unity Editor, toàn bộ bề mặt ngoài vùng đó và độ cao giữ nguyên. **35/35** Play Mode tại đoạn thử: đi thật lên/xuống, tốc độ 80% khi mưa mạnh, vẫn được phân loại lối dốc. Chưa thêm trượt ngã hay đường qua suối. Giữ quy tắc sơn khi tạo lại địa hình; đã biên dịch phần Editor, chưa chạy lại toàn bộ trình tạo cảnh.

### 2026-12-16 — Giữ thời tiết ValleyTrail khi tắt và mở lại

- **F5** ghi trạng thái mưa và độ ướt cùng chuyến đi. **F9** ở trạm khôi phục đúng đồng hồ và cơn đang dở, không tính thời gian đã đóng game hay phát lại thông báo mưa bắt đầu. Chuyến đã báo hoặc kết thúc không lấy lại thời tiết khi chỉ khôi phục VT-01 còn dở.
- Bản lưu v1/v2 tiếp tục đọc mà không tự ghi; F5 mới nâng lên v3, giữ nguyên bản sao lưu hợp lệ. Dữ liệu thời tiết sai bị từ chối hoặc dùng bản sao hợp lệ theo luật cũ; phiên bản mới hơn được giữ nguyên, không tải bản sao để thay thế.
- **Kiểm thử:** 18/18 qua tiến trình Unity lưu và 78/78 qua tiến trình Unity riêng mở lại. Đi thật qua ngã rẽ, khảo sát VT-01, chọn lối thoải, uống nước và nghỉ tại trại trong mưa, lưu hai lần. F9 khôi phục đúng vị trí, đồng hồ, cơn mưa/áo ướt, đường đã chọn, 1/3 mốc, hai ngụm và trạng thái nhiệm vụ. Đã kiểm bản cũ, lỗi, bản sao, phiên bản mới và chuyến đã kết thúc. Chưa nghiệm thu trọn §28.

### 2026-12-16 — Đá gặp mưa làm chậm bước chân (ValleyTrail)

- Khi thực sự đứng trên nền đá gặp mưa, tốc độ ngang giảm tối đa 20% theo cường độ mưa. Bảng C hiện “Đá ướt”. Đường đất, sỏi, tuyết, lòng suối và vật thể trên mặt đá không chịu hệ số này. Chưa thêm trượt ngã hay độ ướt tồn lại trên đá sau khi tạnh.
- **Kiểm thử:** 20/20 Play Mode trên địa hình thật; tốc độ trung vị trên đá khi mưa mạnh bằng 80,0% lúc khô, trên đường đất và sỏi không đổi. 28/28 kiểm tra logic và dữ liệu bề mặt. Chưa tạo đoạn đá mới trên tuyến hay nghiệm thu cả §28.

### 2026-12-16 — Cơn mưa ValleyTrail và áo ngoài bị ướt (GDD v0.3 §20, §28)

- Mưa bắt đầu khi vào gần ngã rẽ trong chuyến đi, dù nhận hay bỏ qua VT-01. Mỗi chuyến có một cơn kéo dài khoảng 2 phút thực ở 12×. Ngoài trời, áo ướt dần; đứng dưới mái lán hoặc ngồi trong lều thì áo không ướt thêm. Khi tạnh, áo khô dần.
- Hàng đồng hồ hiện thời tiết và độ ướt, kể cả khi tắt minimap bằng N. Bật mô-đun Particle System có sẵn của Unity cho hiệu ứng mưa; hạt chưa tương tác với mái.
- **Kiểm thử:** 42/42 Play Mode Unity chạy nền, trên hồ sơ nhận và bỏ qua VT-01; 42/42 kiểm thử model. Kiểm nút N/M/E/R, đúng vị trí kích hoạt, lượng nước không đổi, trú ở lán/lều và không mưa lần hai trong cùng chuyến. Chưa xác nhận hình ảnh hạt mưa trong bản build. Chưa lưu thời tiết qua F5/F9 và chưa thay đổi tốc độ trên đá ướt.


### 2026-12-16 — VT-01 trả công một lần bằng biên nhận cục bộ (GDD v0.3 §23)

- Ở trạm, **F6** xem yêu cầu đọc biển ngã rẽ và tiền công dự kiến **30 đơn vị trong game**. Chỉ khi đã đọc đúng biển và quay về trạm báo việc mới nhận công; vẫn có thể bỏ qua hoặc báo trước khi lên đỉnh.
- Một hồ sơ chỉ có một lần trả công VT-01. Biên nhận v2 bất biến là nguồn dữ liệu chung cho mã nhận thưởng, trạng thái hoàn tất và số tiền công, công bố bằng một lần đổi tên sau khi kiểm tra bản ghi tạm. Không có file ví hoặc phép cộng riêng. **J** đọc kết quả và mã rút gọn. Quay lại hoặc mở hồ sơ sau khi đã nhận chỉ xem kết quả, kể cả khi F9 đọc một bản chuyến cũ hay `.bak`.
- Biên nhận báo cáo v1 vẫn đọc được theo bản lưu tương ứng, không sửa file hay trả bổ sung. Hồ sơ có dữ liệu biên nhận lỗi hoặc phiên bản chưa hỗ trợ không tự nhận lại hoặc ghi đè. Nếu chưa ghi được, nhiệm vụ đã ghi nhận vẫn chờ báo lại; chuyến đi không nhận việc vẫn tiếp tục được. Nhật ký khứ hồi và tùy chọn HUD giữ tệp riêng.
- **Kiểm thử:** Unity 6000.6.10f1 không đồ họa trên hồ sơ thử nghiệm cô lập: **61/61** lượt kiểm Play Mode trong 7 tiến trình nối tiếp, **53/53** smoke. Lượt chốt thử lại **12/12** cho F6 ở trạm, giữ kết quả biển trong thông báo, chặn có tệp phiên bản mới, chặn lỗi ghi và thử lại thành công; không có lỗi hoặc cảnh báo game. Hai lần mở lại độc lập qua bản chính cũ và bản sao lưu không trả thêm; kiểm biên nhận v1 thật, biên nhận lỗi và hồ sơ bỏ qua đi đủ 3/3. Tệp chuyến, nhật ký khứ hồi và tùy chọn không bị thay đổi do trả công.
- Không thêm hệ thống kinh tế, mua/bán, thời tiết hay giao dịch trực tuyến; chưa kiểm mất điện, Windows hoặc Game View. Không build lại `.app`.

### 2026-12-16 — Lưu và mở lại tiến độ VT-01 trong chuyến đi

- **F5** lưu VT-01 trong cùng ảnh chụp chuyến đi. Đã nhận thì giữ đúng lượt nhận. Đang khảo sát thì lưu là Đã nhận, khi mở lại đọc biển từ đầu. Đã ghi nhận thì giữ mã biển, người đọc, giờ và tình trạng. **F9** đồng bộ mốc VT-01 mà không phát sự kiện hoàn thành, thay đổi tùy chọn HUD hoặc tự báo việc. F9 vẫn từ chối thay thế nhiệm vụ đang làm trong phiên hiện tại.
- ActiveTrip **schema 2** yêu cầu trạng thái và dữ liệu VT-01 hợp lệ; v1 vẫn đọc như chuyến không nhận nhiệm vụ, không tự ghi lại. F5 mới ghi v2 và giữ bản hợp lệ trước trong `.bak`. Dữ liệu hỏng hoặc phiên bản mới hơn bị từ chối, không ghi đè.
- Báo việc bằng F6 tạo một **biên nhận báo cáo cục bộ** bất biến theo mã lượt nhận, không có tiền công hay vật phẩm. Một bản lưu cũ (kể cả `.bak`) có biên nhận sẽ hiện kết quả đã báo, không thể báo thêm. Nếu chuyến đi đã hoàn tất trước khi báo, F9 ở trạm chỉ có thể khôi phục VT-01 còn dở; không phục hồi vị trí, thể lực, giờ, mốc tuyến hay ghi lại nhật ký.
- **Kiểm thử:** Unity 6000.6.10f1 trên bản sao tạm, 5 tiến trình chạy nền nối tiếp, hai hồ sơ riêng: **46/46** Play Mode (7 giữa khảo sát, 11 tại trại, 7 mở lại/báo, 9 bản sao/chuyến đã xong, 12 v1/v2 và bỏ qua), **53/53** smoke, không lỗi hoặc cảnh báo game. Đi thật tới biển và trại, uống F, nghỉ E, lưu F5 rồi F9 qua các lần khởi động độc lập giữ đúng vị trí, hai ngụm và dữ liệu khảo sát. Báo trước đỉnh vẫn được; biên nhận chặn báo lại từ bản sao cũ. Hồ sơ bỏ qua mở bản v1 thật không sửa tệp, F5 chuyển v2 và giữ nguyên v1 trong bản sao, rồi hoàn thành 3/3. Thử trạng thái/mã/giờ sai, phiên bản mới hơn, và dữ liệu chuyến đã xong chỉ khôi phục nhiệm vụ ở trạm.
- Chưa có cơ chế trả thưởng/giao dịch, thời tiết, tự lưu hay kết luận nghiệm thu toàn bộ §28. Không build lại `.app`.

### 2026-12-16 — ValleyTrail, khảo sát biển chỉ đường VT-01 (GDD v0.3 ch23, 28)

- **Tùy chọn:** tại trạm, nhấn **F6** xem việc, rồi nhấn lần nữa để nhận; **Esc** bỏ qua. Đến gần và nhìn đúng biển ở ngã rẽ, nhấn **F6** rồi giữ trong tầm khoảng 1,15 giây để khảo sát. Quay lưng, rời xa hoặc mở bảng khác thì lần khảo sát đang dở dừng; biển khác chỉ cho đọc chỉ đường, không tính tiến độ.
- Bản đồ lớn **M** có dấu VT-01 riêng, chuyển từ biển về trạm sau khi ghi nhận. Không thay mục tiêu GPS hay mốc đi–về. Có thể báo kết quả tại trạm mà không lên đỉnh; tương tác lại chỉ xem kết quả. **Shift+F6** tại trạm hủy việc đang làm, có thể nhận lại. Người bỏ qua vẫn đọc biển và đi cả hai lối bình thường.
- Bản thử chỉ giữ mã biển, giờ, tình trạng và người khảo sát **trong phiên hiện tại**; không có tiền công, phần thưởng hoặc ghi nhật ký nhiệm vụ. R hủy việc đang làm, nhưng không cho báo lại việc đã báo trong cùng phiên. Mở lại game không thể nhận lại kết quả cũ. **F5/F9 bị chặn trước khi ghi hoặc tải khi VT-01 đang làm**, có thông báo; bình thường sau khi báo hoặc chọn bỏ qua. Đây chưa phải nghiệm thu §28 trọn vòng.
- **Kiểm thử:** Unity 6000.6.10f1 chạy nền, hai hồ sơ lưu tạm riêng. Hồ sơ nhận việc **27/27**, hồ sơ bỏ qua **10/10**, mở lại hồ sơ nhận việc bằng tiến trình khác **6/6**, smoke **53/53**. Bấm thật và đi thật đến biển sai rồi biển đúng, thử quay lưng, trở về trạm ở 1/3 để báo, báo lại và khởi động lại. Hồ sơ bỏ qua đi lối thoải, về lối dốc đủ 3/3, F5/F9 và nhật ký chuyến thường hoạt động. Không lỗi hay cảnh báo game; chưa kiểm ảnh Game View.
- Không đổi scene, không thêm thời tiết/mưa, không build lại `.app`.

### 2026-12-16 — ValleyTrail, lưu và tiếp tục một chuyến đang đi (GDD v0.3 ch14)

- **F5 · Lưu chuyến:** trong chuyến đang đi, đứng yên trên nền an toàn và hạ GPS trước khi lưu. **F9 · Tiếp tục:** khi vào ValleyTrail, đứng yên ở trạm trước lúc khởi hành. Xem phím trong bảng **C**. Không tự tải, không cần menu mới. R đặt lại chuyến hiện tại nhưng không xóa bản lưu.
- Khôi phục trong một bước sau khi scene đã sẵn sàng: tọa độ/hướng nhân vật, camera 1P/3P, giờ/tốc độ đồng hồ, lựa chọn đường, mốc, thời gian và quãng đường, tình trạng cơ thể và bình nước. Nếu điểm thay đổi, thử vị trí đứng hợp lệ trong khoảng 4 m ngang và 3 m dọc; từ chối nơi dốc, vướng hoặc nằm trong vùng mốc kế tiếp. Không phát tín hiệu hồi sinh/hoàn tất, không cộng quãng đường dịch chuyển, không lưu hoặc phục hồi tùy chọn N. Vệt minimap bắt đầu lại tại điểm đứng, chưa lưu lịch sử vệt.
- Bản chính hỏng được đọc qua bản sao hợp lệ nếu có; hiển thị thông báo, không tự ghi lại. Tệp sai phiên bản, chuyến đã hoàn tất và dữ liệu không thể xác minh không được dùng. Không ghi đè tệp hỏng hoặc sai phiên bản.
- Chuyến có bản lưu có mã riêng. Khi về trạm, nhật ký ghi kết quả và mã chuyến trong cùng lần ghi, rồi mới tạo một dấu biên nhận nhỏ. Nếu ứng dụng dừng trước khi tạo dấu, mã trong nhật ký vẫn chặn mở lại chuyến đó; trước khi thay bản ghi gần nhất, phải giữ được dấu cho mã cũ. Giữ các dấu cục bộ, chưa tự dọn. Bản ghi cũ không có mã vẫn đọc được. Đây là cơ chế tránh ghi nhật ký hai lần, chưa phải giao dịch trả thưởng nhiệm vụ.
- **Kiểm thử:** ba tiến trình Unity 6000.6.10f1 độc lập, không mở cửa sổ. Smoke **53/53**, phiên đi thật đến mốc 1/3 rồi uống F và lưu F5 **18/18**, phiên khởi động lại/tiếp tục F9 và đi trọn hai lượt **21/21**, phiên khởi động lại kiểm tra biên nhận, bản sao và điều chỉnh nền **12/12**. Không lỗi hay cảnh báo game. Vị trí mở lại trùng điểm lưu, giữ 2 ngụm, chỉ số, thời gian và camera ngay khung F9; không đổi nhật ký hay thiết lập khi lưu/tải. Thử chặn ghi dấu sau khi nhật ký thành công, thay bản ghi bằng chuyến mới, rồi mở lại: dấu được bảo toàn, không ghi trùng. Chưa kiểm ảnh Game View.
- **Chưa có:** tự lưu, menu/hồ sơ mới, lưu thời tiết/mưa hoặc nhiệm vụ VT-01, kiểm thử Windows/mất điện. Không build lại `.app`.

### 2026-12-16 — Nền dữ liệu lưu chuyến ValleyTrail đang đi (GDD v0.3 ch14, 28)

- `ActiveTripSnapshot` lưu mã cảnh/tuyến cố định, tọa độ và hướng người chơi, góc nhìn 1P/3P, đồng hồ, mốc và quãng đường/thời gian lượt đi–về, nghỉ/mệt/thể lực/khát và số ngụm của đúng bình `water_bottle`. Chỉ nhận chuyến đã bắt đầu, mốc 0–2/3. Chặn giá trị thiếu, NaN/vô cực, mã sai, tọa độ vượt biên bản đồ (trục Y có lề 4 m), góc nhìn ngoài khoảng hợp lệ, thời gian chuyến quá 365 ngày thực, tổng quãng đường quá 10 triệu m, dữ liệu lượt về xuất hiện trước mốc đài và số ngụm vượt dung tích. Đây là chốt an toàn dữ liệu, không phải cân bằng gameplay; chưa kiểm va chạm/vị trí đặt chân khi phục hồi.
- `ActiveTrip/active-trip.json` là một ô lưu riêng, JSON v1 tối đa 16 KiB, có dấu kiểm SHA-256. File tạm cùng thư mục được flush, đọc lại và kiểm tra trước khi đổi tên/thay bản chính. Khi thay, giữ bản chính hợp lệ trước đó thành `.bak`. Nếu bản chính mất hoặc hỏng, bản sao hợp lệ được trả về với trạng thái phục hồi riêng. Nếu bản chính có phiên bản không hỗ trợ hoặc không đọc được vì lỗi I/O, báo lỗi thay vì dùng bản cũ. Không tự ghi đè dữ liệu hỏng/mới hơn, không sửa tệp khi tải. Nhật ký chuyến đã xong và tùy chỉnh HUD tiếp tục dùng tệp riêng như trước.
- **Kiểm thử:** Unity 6000.6.10f1 chạy nền trên bản sao và thư mục lưu tạm. Smoke **53/53**; phiên ghi/luân phiên bản sao **13/13**; phiên mở lại với tiến trình Unity khác **31/31**. Bản chính và bản sao giữ nguyên byte khi gặp phiên bản mới hơn, dữ liệu hỏng hoặc lỗi truy cập. Kiểm tra tệp cắt dở, thiếu trường, sai dấu kiểm, vượt giới hạn kích thước, mất bản chính, tệp bị khóa và thư mục chặn bản sao. Hai tệp thiết lập và nhật ký mẫu cũng giữ nguyên byte.
- **Chưa nối vào game:** chưa có nút lưu/tiếp tục, tự lưu, tải cảnh/đặt lại người chơi hoặc phục hồi dữ liệu gameplay; chưa lưu nhiệm vụ, nhận thưởng, thời tiết, dựng trại hay trang bị khác. Chưa thử mất điện giữa lúc ghi hoặc Windows. Không build lại `.app`.

### 2026-12-16 — ValleyTrail, bình nước là vật phẩm đầu tiên (GDD v0.3 ch07, 10, 12, 14)

- `ExpeditionInventory` sở hữu bình `water_bottle` trong bộ đồ khởi hành, dung tích thử nghiệm hiện tại 3 ngụm. Hệ sinh tồn giữ mức mất nước của cơ thể riêng; nút F và bảng C đọc cùng số ngụm, không có bản sao thứ hai. Không thay đổi sáu nút thao tác hiện có thành ô đồ; phím 1/2 vẫn chọn lối.
- **F** ưu tiên châm bình chưa đầy ở nguồn hợp lệ (trạm hoặc suối). Ngoài nguồn, chỉ uống khi bình còn nước và nhân vật đủ khát. Bình rỗng vẫn được mang theo. Kiểm tra vị trí thật lúc bấm F, không dùng lại trạng thái khung trước ở rìa nguồn. **R** đặt lại hành trình và mang bình đầy như trước.
- **Kiểm thử:** Unity 6000.6.10f1 trên bản sao cách ly, không mở cửa sổ. Smoke **43/43** (7 mục hành trang); Play Mode **33/33** và không có lỗi hay cảnh báo game. Đi bộ kiểm cả hai phía mép nguồn ở trạm và suối; xác nhận uống/lấy nước/giữ F, bình rỗng, F khi đang xem GPS, 1/2, M/N, T/Esc và R. Tình huống khát được thiết lập trong kiểm thử để lặp lại nhanh, còn số ngụm chỉ đổi qua phím thật của luồng chơi. Chưa kiểm pixel Game View.
- **Chưa có:** lưu/tiếp tục chuyến đi, đồ ăn và các vật phẩm khác, ô nhanh 1–6, tải trọng, chất lượng/xử lý nước. Không đổi định dạng lưu hay build lại `.app`.

### 2026-12-16 — ValleyTrail, bản đồ nhỏ tròn ở góc trên phải (GDD v0.3 ch10–12)

Đối chiếu tài liệu Trekking Online GDD v0.3, chương 10–12. Không build lại `.app`.

- **Hiển thị:** bản đồ nhỏ chuyển từ khung chữ nhật bên trái sang **hình tròn ở góc trên phải**: đường kính 208 px, cách mép trên và mép phải 32 px ở 1080p cỡ Mặc định; cả hai theo `PrototypeHud.Scale`. **Thích ứng:** đường kính không vượt 20% chiều cao và 16% chiều rộng màn hình, ẩn nếu dưới 96 px (720p: 144 px / 24 px; 900p: 180 px / 28 px; 1080p: 208 / 32; 1440p: 258 / 40).
- **Nội dung dùng lại dữ liệu thật:** nền địa hình, lối đang chọn (chấm hổ phách), lối phụ mờ, vết đã đi, chấm trạm/ngã rẽ/đài ngắm cảnh, cờ mốc kế tiếp, mũi tên người chơi theo `walker.FacingForward`, chữ B chỉ bắc (giờ ở đỉnh vòng tròn), ba mức phóng 1 / 1,5 / 2,25. Mọi nội dung bị **cắt theo hình tròn**: nền vẽ bằng các dải ngang 2 px theo dây cung, đường được cắt đoạn theo vòng tròn, chấm nằm ngoài thì bỏ, cờ mốc và mũi tên kẹp vào trong vành. Mức 0 vẫn nghiêng về mốc kế tiếp. Ở mọi mức, tâm cửa sổ cách người chơi không quá 0,28 bề rộng cửa sổ, kể cả sát mép bản đồ, để người chơi luôn nằm gọn trong vòng tròn. Vì vậy gần mép, cửa sổ có thể vượt ra ngoài bản đồ: phần đó để nền tối, không kéo giãn ảnh. Cửa sổ thế giới giờ vuông (cùng tỉ lệ hai trục).
- **Nút phóng:** cột **+ / chấm mức / −** nằm ngay bên trái vòng tròn, có nền riêng, không che bản đồ. Bấm trong vòng tròn hoặc trên cột nút bị giữ lại như trước; bấm vào bốn góc vuông ngoài vòng tròn hoặc vào dòng đồng hồ thì đi tiếp.
- **Dòng đồng hồ:** ngay dưới vòng tròn, cùng bề rộng, hiện **giờ thật** của `PrototypeWorldClock` (mặt đồng hồ nhỏ với kim theo đúng giờ). Không có thời tiết, nhiệt độ hay độ cao vì prototype chưa có dữ liệu đó. Khi **N** tắt bản đồ nhỏ, dòng này vẫn hiện và dời lên góc. Scene không có đồng hồ thế giới (MovementPrototype) thì không có dòng này.
- **Bỏ:** dải chân của bản đồ nhỏ cũ (tên mốc kế tiếp, số mét, [M]). Các thông tin này vẫn có ở thẻ lộ trình và đồng hồ G.
- **Bố cục:** cột phải (thẻ lộ trình, rồi đồng hồ G / hướng dẫn H / nhật ký J xếp dưới nó) bắt đầu dưới bản đồ nhỏ và dòng đồng hồ (`PrototypeFieldMap.RightRailTop`). Để cột phải vẫn vừa ở 720p, **thẻ độ cao chuyển sang cột trái**, ngay dưới thẻ hành trình (chỗ bản đồ nhỏ cũ để trống). Phương án giữ thẻ độ cao bên phải và đẩy cả cột xuống không vừa 720p (cần thêm khoảng 262 px mỗi đơn vị scale). `PrototypeHud.RailHeightBudget` tăng từ 864 lên 948 (+84 = 286 khối bản đồ nhỏ − 202 khối thẻ độ cao cũ); hệ quả: cỡ **Lớn** ở 1080p giờ là 114% thay vì 125%.
- **Không đổi:** khi **M** mở, bản đồ nhỏ và dòng đồng hồ ẩn, `RightRailTop` trở về `Margin` nên thẻ độ cao và thẻ lộ trình về đúng vị trí cũ ở góc trên phải; bản đồ lớn không đổi. Lựa chọn N, phím N/M, mức phóng (chỉ trong phiên), `HudPreferencesStore` không đổi. Khi giơ cổ tay (T), `NormalHudSuppressed` ẩn cả bản đồ nhỏ lẫn dòng đồng hồ và `HandleMinimapClick` không nhận bấm.
- **Code:** `PrototypeFieldMap` (khung tròn, `DrawReliefDisc`, `DrawClockRow`, `ClipSegmentToCircle`, `AnchorFlagInsideClip`, `RightRailTop`, `MinimapLayout.Rail`), `PrototypeRoute` (vị trí thẻ độ cao và đỉnh cột phải), `PrototypeHud.RailHeightBudget`. Không đổi scene hay định dạng lưu.
- **Đã kiểm (tĩnh):** biên dịch offline bằng Roslyn với DLL của Unity 6000.6.10f1 cho toàn bộ `Assets/Scripts` và harness: không lỗi, không cảnh báo mới.
- **Kiểm thử Unity 6000.6.10f1:** chạy Play Mode với `-batchmode -nographics` trên bản sao có cấu hình và dữ liệu lưu riêng. Lượt đầu đạt **130/135**: bốn trường hợp thẻ lộ trình cao nhất chồng bảng C khoảng 5–8 px theo tính toán bố cục; ở mức phóng 0 sát mép bản đồ, người chơi cách tâm cửa sổ 0,41 bề rộng.
- **Kết quả sau khi sửa:** **134/134**, bao gồm **36/36** smoke check cơ sở; không có lỗi, ngoại lệ hay cảnh báo của game trong console. Đã kiểm bố cục ở 720p/1080p/1440p với hai cỡ Mặc định/Lớn, dòng đồng hồ khi tắt bản đồ nhỏ bằng N, thao tác phóng và vùng bấm, M, T/Esc, cùng hình học cắt theo vòng tròn. Sau khi giới hạn đường kính tối đa bằng 20% chiều cao màn hình, khoảng hở nhỏ nhất giữa thẻ lộ trình và bảng C là 9 px theo công thức. Tâm cửa sổ ở mức phóng 0 giờ không cách người chơi quá 0,28 bề rộng. Bỏ một kiểm tra cũ yêu cầu toàn bộ cửa sổ nằm trong bản đồ: khi sát mép, cửa sổ được phép vượt ra ngoài và để nền tối, để mũi tên người chơi nằm trong vòng tròn.
- **Chưa kiểm:** chạy nền không vẽ IMGUI nên chưa xác nhận pixel thực tế (vành tròn, nền tối sát mép, đồng hồ, thẻ độ cao ở cột trái hoặc chồng lấn giữa các bảng trong Game View). Chưa chạy scene MovementPrototype hoặc đo chi phí hiển thị/cấp phát của các dải nền.

### 2026-12-16 — ValleyTrail, giơ cổ tay xem đồng hồ GPS (T)

Không tìm thấy GDD v0.3 chương 11 trong repo (`GAME_DESIGN.md` vẫn là Draft v0.1), nên tiêu chí lấy theo yêu cầu giao việc của Huy. Không build lại `.app`, không commit.

- **Hành vi:** **T** giơ cổ tay trái: ép góc nhìn thứ nhất, giữ nguyên hướng nhìn (yaw), khóa xoay chuột phải. HUD thường (dock, hướng dẫn H, la bàn, bản đồ nhỏ, thẻ lộ trình/độ cao, đồng hồ G, dải sinh tồn) tạm ẩn. Chỉ còn mặt đồng hồ cổ tay, gợi ý đóng "T / Esc · Hạ tay" và cảnh báo khẩn (sắp kiệt sức, đang khát). Đồng hồ thế giới và đồng hồ lộ trình vẫn chạy. Mặt đồng hồ đọc đúng dữ liệu của `PrototypeGpsWatch`: giờ, hướng, chênh cao, mốc kế tiếp và quãng đường theo lối/chim bay, không tính riêng.
- **Đóng:** **T** hoặc **Esc** hạ tay và trả lại đúng 1P/3P, yaw, pitch. Không đổi hay lưu lựa chọn N (kể cả N đang tắt), la bàn, H hay G. Esc dùng để hạ tay thì bị "tiêu thụ" ngay trong khung đó (`ConsumedEscapeThisFrame`), không đóng bảng U hay kích hoạt thứ khác. Prototype hiện chưa có Pause. T cùng Esc trong một khung: đang mở thì đóng một lần; đang đóng thì không mở.
- **Rơi:** không giơ tay được khi nhân vật mất chạm đất từ 0,25 s trở lên (`PrototypeWalker.AirborneSeconds`). Đang giơ tay mà bắt đầu rơi thì tự hạ tay, có thông báo. Prototype chưa có trạng thái leo trèo nên không xử lý leo trèo.
- **Trong lúc giơ tay:** vẫn đi được (WASD/mũi tên, Shift, Ctrl). R/Backspace vẫn đặt lại vị trí và hạ tay; góc nhìn giữ hướng đã căn lại sau khi đặt lại. Các phím HUD (M/Tab, N, G, V, C, J, U, H, O, − + 0, E, F) và cú bấm chuột vào HUD tạm không có tác dụng. Mở T khi M, C, J hoặc bảng U đang mở thì các bảng này đóng lại (khi hạ tay không mở lại).
- **Code:** thêm `PrototypeWristGps` (trạng thái, phím, camera) và `PrototypeWristGpsView` (mặt đồng hồ IMGUI tạm thời, thay được). `PrototypeHud.NormalHudSuppressed` là cờ chung để các module HUD bỏ qua phần vẽ. Phần thêm vào code cũ: `PrototypeOrbitCamera` (`Yaw`, `Pitch`, `LookLocked`, `RestoreView`), `PrototypeWalker.AirborneSeconds`, `PrototypeSurvival.UrgentAlert`, `PrototypeGpsWatch` (`ExternalReadoutActive`, `RouteFinished`), cùng các chốt chặn vẽ và nhập trong Controls, Compass, FieldMap, Route, Journal, Survival. `MovementPrototype` không có cổ tay.

Unity 6000.6.10f1 batch (`-nographics`) trên bản sao cô lập, có `productName` riêng và thư mục lưu tạm. Bàn phím/chuột ảo qua Input System. Harness chỉ nằm trong bản sao, không đưa vào repo.
- Bắt đầu ở 3P: 95/95. Bắt đầu ở 1P: 95/95. Đã kiểm: mở/đóng bằng T và Esc, giữ phím không lặp, hướng/pitch/1P–3P trở về chính xác, hiker ẩn/hiện; N tắt vẫn tắt và tệp cài đặt không bị ghi lại; giờ thế giới +18 s sau 1,5 s thực ở 12x; đồng hồ lộ trình chạy khi đi bộ lúc giơ tay (đi 7,9 m, không bị nhận nhầm là rơi); quãng đường trên cổ tay trùng với mặt G tại cùng vị trí; cảnh báo khẩn hiện, thông báo thường thì không; thứ tự ưu tiên Esc/T/U; M/C/J/G; từ chối khi rơi và tự hạ tay sau 0,25 s rơi; R; không tạo tệp nhật ký; bố cục mặt đồng hồ tạm ở 1280×720, 1366×768, 1600×900, 1920×1080 × 3 cỡ HUD; MovementPrototype không bị ảnh hưởng.
- Smoke check có sẵn: 36/36.

**Chưa kiểm:** batch không chạy OnGUI nên chưa thấy tận mắt mặt đồng hồ, gợi ý đóng và cảnh báo khẩn (bố cục mới chỉ kiểm bằng phép tính). Chưa mở Game View thật vì không muốn chiếm màn hình khi Huy đang dùng máy. Chưa thử bàn phím không phải US. Hướng dẫn H chưa có dòng cho T (để tránh đổi bố cục bảng H).

#### Tích hợp đồng hồ 3D `ValleyWrist`

Model do worker art giao (`Resources/ValleyWrist.glb`, `ArtSource/generate_wrist.py`), không sửa hai tệp này. `PrototypeWristGpsView` gọi `Resources.Load<GameObject>("ValleyWrist")` và gắn model vào camera: vị trí `(-0,0023; -0,014; 0,125)`, xoay identity, scale 1, tắt đổ bóng và nhận bóng. Model không gắn vào hiker (hiker bị ẩn ở 1P). Khi mở, model nâng lên trong 0,35 s (smoothstep, theo thời gian thực). Khi đóng, model ẩn ngay vì camera được trả về góc cũ trong cùng khung, nếu hạ dần thì phần hạ tay sẽ hiện trong góc nhìn 3P. Dữ liệu GPS trực tiếp (giờ, hướng, chênh cao, mốc, quãng đường) được vẽ bằng IMGUI chồng lên mặt `ScreenAnchor` trống. Bán kính lấy từ phép chiếu anchor ± right × 22 mm, cỡ chữ từng dòng tự thu nhỏ cho vừa dây cung. Nếu không tải được model hoặc thiếu `ScreenAnchor`, quay về mặt đồng hồ 2D cũ và ghi một cảnh báo.

Unity 6000.6.10f1 batch (`-nographics`), import riêng trong bản sao (glTFast 6.22.0, không lỗi import):
- Bắt đầu ở 3P: 125/125. Bắt đầu ở 1P: 125/125. Ép fallback (tên resource không tồn tại): 102/102. Smoke check: 36/36.
- Đã kiểm: 6 renderer, tất cả tắt bóng; cha là camera, không thuộc hiker; `ScreenAnchor` là con trực tiếp ở gốc toạ độ, mặt 44 × 44 mm; camera FOV 54/near 0,07. Đang nâng thì thấy giá trị giữa chừng, cuối cùng đúng tư thế nâng. Vành mặt nằm trong khung nhìn ở tỉ lệ 16:9, 16:10, 4:3, 21:9; tâm ở viewport (0,49; 0,39), bán kính 186,5 px ở 1080p. Khoảng z theo AABB của model là 0,109–0,250 m, đều sau near 0,07. Model ẩn khi đóng bằng T/Esc/rơi/R. Chỉ có một instance sau 13 lần mở; bị hủy khi đổi scene. Toàn bộ kiểm thử nền ở trên vẫn đạt với cả hai góc nhìn ban đầu.

**Chưa kiểm (tích hợp):** chưa xem pixel nào. Chưa kiểm hướng mặt trước/sau thật của mesh (mới chỉ kiểm transform đúng spec), ánh sáng/vật liệu của tay trong 1P, chữ có vừa mặt tròn trên màn hình thật không, độ mờ dần của chữ khi nâng, và tay có xuyên địa hình/cây khi đứng sát vật cản không. QA hình ảnh thật giao cho Antigravity.

### 2026-12-16 — Smoke check WorldClock và gán lối ValleyTrail trong Editor

Thêm `Game/Assets/Editor/PrototypeSmokeChecks.cs` (chỉ Editor, không đổi code game, không thêm package hay CI): 36 kiểm tra trong bộ nhớ cho `WorldClock` (12x, qua nửa đêm, từ chối tràn số mà không đổi trạng thái) và cách `PrototypeRoute` gán Lối dốc/Lối thoải (hành lang chồng nhau, cách đều thì không tính, ngã rẽ/đài ngắm cảnh, cổng chênh cao 3,5 m, hình hộp cũ). Chạy qua menu **Tools › Trekking › Run Smoke Checks** hoặc `-executeMethod TrekkingOnline.Prototype.PrototypeSmokeChecks.RunBatch`; mã thoát và giới hạn ghi trong [Chiến lược kiểm thử](../08-QA/TESTING_STRATEGY.md#smoke-check-trong-editor).

Unity 6000.6.10f1 batch trên bản sao cô lập: code hiện tại 36/36, mã thoát 0. Đối chứng âm (chỉ trong bản sao: nới cổng chênh cao lên 5 m và bỏ chặn mốc thời gian tối đa) cho mã thoát 1 với đúng `WC-11, RT-13, RT-19, RT-20`. Không build lại ứng dụng.


### 2026-12-16 — ValleyTrail, phân biệt biểu đồ độ cao xem trước với tuyến đã chọn

Thẻ độ cao ghi **Xem trước** khi chưa chọn lối bằng 1/2 và chưa đi vào nhánh nào, kể cả lúc đang ở ngã rẽ trên đường chung. Khi chọn lối hoặc đã đi vào một nhánh, nhãn trở lại **Tuyến đường**. Nhấn R đưa thẻ về **Xem trước**. Giữ nguyên biểu đồ mặc định, cách chọn tuyến, bản đồ, GPS và nhật ký.

Unity 6000.6.10f1 batch: ValleyTrail 52/52 và MovementPrototype 5/5, không lỗi gameplay. Đo chữ ở 720p/900p/1080p cho cả ba cỡ HUD; chưa xác nhận bằng ảnh Game View. Không build lại ứng dụng.

### 2026-12-16 — ValleyTrail, sửa nhãn lối đi bị ghi "Cả hai lối" khi chỉ đi Lối thoải

Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Lỗi:** đi trọn Lối thoải (cả lượt đi lẫn lượt về) vẫn bị ghi là "Cả hai lối" (`Mixed`) trên HUD và trong nhật ký hành trình. Nguyên nhân: ngay sau ngã rẽ, hành lang Lối dốc chồng lên Lối thoải và luôn được xét trước. Ngoài ra, khi tới đài bằng Lối thoải, chỗ đứng ở đài vẫn nằm trong hành lang Lối thoải, nên lượt về bằng Lối dốc cũng bị ghi lẫn.
- **Sửa:** mỗi vị trí được tính cho lối có tim đường gần nhất trong số các lối thỏa phép thử hành lang (bề rộng và chênh cao 3,5 m giữ nguyên). Khi hai tim đường gần như cách đều nhau (chênh dưới 1 m, khoảng một bề ngang người đi), vị trí được coi là đoạn chung và không tính cho lối nào. Vùng đến ngã rẽ và đài ngắm cảnh cũng là chỗ chung nên không tính cho lối nào. Không dùng lối đã chọn bằng 1/2 để gán nhãn. Không tạo đối tượng mới mỗi khung hình.
- **Không đổi:** luật checkpoint, phép thử ngoài lối và chênh cao, HUD, GPS, bản đồ, cách phân lối theo vùng hình hộp cũ của `MovementPrototype`. Bản ghi nhật ký cũ không bị chuyển đổi hay ghi lại.

**Kiểm thử:** Unity 6000.6.10f1 chạy `-batchmode -nographics` trên bản sao cô lập (HOME, tên công ty/sản phẩm và bundle id riêng, save và cài đặt HUD trỏ vào sandbox trước khi nạp scene). Người đi bộ được điều khiển bằng phím W ảo và chuột ảo theo các điểm lối của scene, không đặt checkpoint trực tiếp. Cùng một bộ kiểm thử chạy trên code cũ và code mới:
- Code cũ: Lối dốc khứ hồi đạt 38/38. Lối thoải khứ hồi bị ghi `Mixed/Mixed`, còn đi Lối thoải về Lối dốc cũng bị ghi `Mixed/Mixed` (mỗi ca 35/38).
- Code mới: Lối dốc `Direct/Direct`, Lối thoải `Gentle/Gentle`, đi Lối thoải về Lối dốc `Gentle/Direct`. Lượt đi cố ý rẽ vào Lối thoải khoảng 26 m rồi quay lại theo Lối dốc vẫn được ghi `Mixed`. Mỗi ca đạt 38/38, nhật ký lưu đúng các giá trị này.
- Đối chứng trên cả code cũ lẫn mới: phím G/M/N/U/H, đi tắt tới đài không qua ngã rẽ (không được tính), lấy nước ở trạm và ở suối, ghế khu trại, bản ghi nhật ký `Mixed` cũ giữ nguyên từng byte (126/126). `MovementPrototype` cho kết quả giống hệt (7/7). 0 lỗi console.

**Giới hạn:** batch không vẽ HUD, nên chưa xem tận mắt chữ trên HUD hay nhật ký. Việc không cấp phát mỗi khung hình mới được xác nhận qua đọc code, chưa đo bằng profiler. Mỗi lần mở Editor vẫn ghi đường dẫn dự án gần nhất và bộ đếm phiên vào EditorPrefs thật của Unity, đồng thời tạo một plist mang tên bản sao.

### 2026-12-16 — ValleyTrail, xem trước ánh sáng ngày đêm theo World Clock (chỉ dành cho nhà phát triển, mặc định TẮT)

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Thêm:** `PrototypeDaylightPreview` (component) và `DaylightPreviewCurve` (C# thuần, tất định). Khi được bật, driver chỉ đổi rotation và intensity của đèn Directional được gán tường minh, theo World Clock. Keyframe bình minh, ngày, hoàng hôn và đêm chỉ là giá trị xem trước, nội suy liên tục qua nửa đêm. Không chốt giá trị nghệ thuật, mốc giờ hay cài đặt người chơi.
- **Cấu hình:** `ValleyTrailCourse` có thêm nhóm Inspector **Daylight preview (prototype, developer only)**, gồm một ô bật/tắt (mặc định tắt) và ô gán Light. Cách gán đèn Sun được ghi trong `INITIAL_PROTOTYPE.md`. Không sửa scene hay asset.
- **An toàn:** driver không tìm đèn, không đụng `RenderSettings`, ambient, sky, fog, màu đèn, thời tiết, post-processing, save hay scene khác. `Initialize` chỉ nhận một lần, nên không thể đổi đèn trong khi vẫn giữ điểm khôi phục của đèn cũ. Thuộc tính đã đúng giá trị đường cong thì không bị ghi, cũng không bị trả lại. Khi tắt, hủy component hoặc khi World Clock bị hủy, driver chỉ trả lại giá trị nó đã ghi và còn sở hữu rồi dừng, không gây lỗi kể cả khi đèn cũng mất. Nếu nơi khác đã ghi đè thì driver nhường, không giành lại. Driver chỉ ghi khi giá trị đổi vượt ngưỡng, và code cập nhật được viết để không tạo đối tượng mới mỗi khung hình.

**Kiểm thử:** Unity 6000.6.10f1 chạy `-batchmode -nographics` trên bản sao cô lập (HOME riêng, công ty/sản phẩm/bundle id riêng, save và cài đặt HUD trỏ vào sandbox trước khi nạp scene). Bật thử bằng cách gán Inspector trong bộ nhớ, không lưu scene. Lượt cuối có 3 lần chạy, tổng 184/184 kiểm tra đạt, 0 lỗi console, mã thoát 0: mặc định tắt 53/53, bật với Sun 78/78, bật nhưng không gán đèn 53/53. Mã nguồn `Assets/Scripts` khớp SHA-256 giữa repo và bản sao.
- Đã kiểm: các keyframe trúng chính xác; liên tục trên cả ngày (lấy mẫu mỗi giây trong game) và qua 23:59 → 00:00; kết quả tất định; NaN/vô cực không lọt vào đèn; đèn Sun thật khớp đường cong ở 9 mốc giờ; bước 60 fps ở 1440x qua nửa đêm thay đổi tối đa 0,108° mỗi khung; đồng hồ gần như đứng yên thì 0 lần ghi; gọi `LateUpdate` 20.000 lần cho chênh lệch heap bằng 0, trong khi đối chứng dương tăng khoảng 1,6 MB. Đây chỉ là chỉ báo, không chứng minh chắc chắn không có cấp phát mỗi khung hình; tắt rồi bật lại, hủy component đều trả đúng góc nhìn cũ tới từng bit; nơi khác ghi đè thì driver nhường, không ghi lại; đèn null, đèn Point, đèn đổi loại hoặc bị hủy giữa chừng đều được xử lý; ánh sáng không liên quan giữ nguyên; mặc định tắt thì không có component và không đổi giá trị ánh sáng nào sau +12 giờ trong game; World Clock bắt đầu 07:00/12x và vẫn chạy khi `timeScale` = 0; **W** vẫn di chuyển; `MovementPrototype` không đổi.
- Hồi quy cho phần rà soát (chạy trong cả 3 lần): gọi lại `Initialize` với đèn hoặc đồng hồ khác bị từ chối, đèn kia không bị chạm và tắt vẫn trả đúng góc nhìn của Sun; hủy World Clock thì trả lại chính xác và dừng, chỉ có một cảnh báo, không lỗi; hủy đồng hồ sau khi nơi khác giành intensity thì chỉ trả rotation; hủy đồng hồ và đèn cùng một khung hình thì không có exception; Sun đã ở đúng giá trị 12:00 thì 0 lần ghi và 0 lần trả lại; chỉ thuộc tính khác giá trị mới bị ghi rồi trả lại; sau cùng Sun giống hệt lúc đầu tới từng bit.
- Cảnh báo chỉ đến từ các ca kiểm thử cố ý gán sai hoặc ghi đè đèn. Trình biên dịch chỉ báo các cảnh báo “obsolete” có sẵn trong `ValleyTrailCourse` (không phải do lượt này).

**Giới hạn:** batch `-nographics` không render, nên **chưa xem pixel thật** của ánh sáng. Các giá trị xem trước chưa được kiểm bằng mắt. Mỗi lần mở Editor vẫn ghi đường dẫn dự án gần nhất và bộ đếm phiên vào EditorPrefs thật của Unity, đồng thời tạo một plist mang tên bản sao.

### 2026-12-16 — ValleyTrail, nền tảng World Clock cấu hình được và giờ `HH:mm` trên đồng hồ GPS (G)

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Đồng hồ thế giới:** thêm `WorldClock`, lõi C# thuần chạy tất định. Đồng hồ chỉ tiến khi được gọi `Advance(giây thực)` và chạy độc lập với `Time.timeScale`. Thêm `PrototypeWorldClock`, thành phần đẩy đồng hồ mỗi khung hình bằng `Time.unscaledDeltaTime`. Một khung hình hữu hạn dài quá 1 giây chỉ tính 1 giây; khung có thời lượng NaN, vô cực, 0 hoặc âm không cộng gì. Đồng hồ bắt đầu lúc **07:00**, giá trị buổi sáng tạm cho prototype. Tỷ lệ **12x** là mức mặc định *Proposed* để playtest theo DEC-002/GDD. Qua 23:59 đồng hồ sang 00:00 và tăng bộ đếm ngày, không có lịch. Phép cộng có bù sai số nên tổng nhiều khung hình không bị trôi. Giới hạn số học của prototype là `MaxWorldDays` = 1.000.000 ngày trong game (ở 1440x khoảng 1,9 năm thực), chỉ để giữ độ chính xác, không phải luật gameplay. Bước tràn số hoặc vượt giới hạn bị từ chối trước khi đổi trạng thái.
- **Cấu hình cho nhà phát triển:** thêm nhóm Inspector **World Clock (prototype, developer config)** trong `ValleyTrailCourse`, gồm giờ, phút bắt đầu và tỷ lệ. Giờ bắt đầu sai quay về 07:00, tỷ lệ sai quay về 12x. Mỗi trường sai ghi một cảnh báo riêng, nên cả hai cùng sai thì có hai cảnh báo. Không sửa tệp scene: scene chưa lưu giá trị riêng nên dùng mặc định trong code.
- **Hiển thị:** đồng hồ GPS **G** hiện giờ 24h `HH:mm` ở hàng tiêu đề, trong một ô cố định đủ rộng cho số rộng nhất, nằm giữa tiêu đề và `[G]`. Mặt đồng hồ không thêm hàng và không đổi chiều cao. Chuỗi giờ chỉ được tạo lại khi phút đổi.
- **Không đổi và chưa làm:** không đổi di chuyển, vật lý, animation, camera hay sinh tồn. Không có chu kỳ ngày đêm, thời tiết, nhiệt độ, Pause, ngủ, lưu giờ, Multiplayer hay cài đặt người chơi. **R** không đặt lại giờ, đây là hành vi hiện tại chứ chưa phải quyết định. `MovementPrototype` không có đồng hồ. Không thêm package.
- **Code:** `WorldClock`, `PrototypeWorldClock` (mới), `ValleyTrailCourse` (trường cấu hình và gắn đồng hồ), `PrototypeGpsWatch` (`LayoutHeaderRow`, ô giờ, bộ nhớ đệm chuỗi). Tài liệu hành vi nằm trong `INITIAL_PROTOTYPE.md`.

**Kiểm thử:** Unity 6000.6.10f1 chạy `-batchmode -nographics` trên bản sao cô lập, với tên công ty/sản phẩm và bundle id riêng, HOME riêng, cài đặt HUD và nhật ký trỏ vào sandbox trước khi nạp scene. Kết quả lượt cuối: 111/111 kiểm tra đạt, 0 lỗi console, mã thoát 0. Chỉ có 2 cảnh báo, đều do một bài kiểm tra cố ý đặt sai cả giờ lẫn tỷ lệ.
- Đã kiểm: mặc định 07:00 / 12x; bảng quy đổi 12x của GDD (1 s, 1 phút, 5 phút, 30 phút, 60 phút, 120 phút); 216.000 khung 1/60 s cho kết quả giống hệt bit giữa hai lần chạy và đúng 19:00; qua nửa đêm khi cộng từng khung; nhiều ngày và một năm thực ở tỷ lệ tối đa; giờ/phút/tỷ lệ không hợp lệ và `Advance` âm/NaN/vô cực bị từ chối; đổi tỷ lệ giữa chừng vẫn giữ thời gian đã trôi; `Time.timeScale` 0 / 0,25 / 1 / 4 không ảnh hưởng đồng hồ; đọc chuỗi giờ 20.000 lần không làm `GC.GetTotalMemory` tăng (đối chứng dương có tăng). Đây chỉ là chỉ báo qua chênh lệch heap, không phải đo cấp phát bằng profiler; bố cục hàng tiêu đề không cắt chữ và không chồng nhau ở 720p/900p/1080p × Nhỏ/Mặc định/Lớn; **R** không đặt lại giờ; **W** vẫn di chuyển; `MovementPrototype` không đổi. SHA-256 toàn bộ `Assets/Scripts` khớp giữa repo và bản sao.
- Rà soát bổ sung: `Advance(double.MaxValue)` ở 12x trước đây vượt qua kiểm tra đầu vào nhưng tràn phép nhân và làm hỏng trạng thái. Ngoài ra, khung hình vô cực từng bị tính như một lần giật 1 giây. Đã thêm 18 kiểm tra âm/hồi quy: bước rất lớn bị từ chối, trạng thái giữ nguyên tới từng bit, và `Advance(300)` sau đó vẫn ra 08:00. Các kiểm tra mới còn gồm biên `MaxWorldDays` (đúng biên được nhận, vượt 1 s bị từ chối, vẫn chính xác tới phút ở ngày cuối), trường hợp một năm thực ở 1440x vẫn hợp lệ, và `FrameRealSeconds(±∞) = 0`. Đối chứng âm: cùng bộ kiểm thử chạy trên logic cũ báo 15 lỗi; logic cũ cho ra giờ 21:52 với bộ đếm ngày bị tràn.
- Lần chạy đầu phát hiện lỗi thật: tổng các khung 1/60 s thiếu khoảng 5·10⁻⁷ s nên hiện 18:59 thay vì 19:00. Đã sửa bằng phép cộng có bù sai số và dung sai 1 µs tại mốc phút/ngày.

**Giới hạn:** batch không chạy `OnGUI`, nên pixel thật của giờ trên đồng hồ G **chưa được xem trực tiếp**. Bố cục được kiểm bằng hàm `LayoutHeaderRow` dùng chung và `CalcSize` trên skin Game có sẵn. Mỗi lần mở Editor vẫn ghi đường dẫn dự án gần nhất vào EditorPrefs thật của Unity và tạo một tệp plist mang tên bản sao.

### 2026-12-16 — ValleyTrail và MovementPrototype, phân biệt rõ trạng thái không khả dụng ở nút phóng to/thu nhỏ bản đồ nhỏ và “Về mặc định” (U)

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Hiển thị thống nhất cho nút thao tác không khả dụng:** thêm bộ token và hàm chọn trạng thái dùng chung trong `PrototypeHud` (`ActionFill`, `ActionDisabledFill`, `ActionDisabledBorder`, `ActionDisabledContent`, `ActionButtonState`, `ActionButtonVisual`, `ResolveActionButtonVisual`), dẫn xuất trực tiếp từ bảng màu PC hiện có (`PanelInner`, `PanelHeader`, `BackgroundDeep`, `WarmBorder`, `WarmBorderStrong`, `Cream`, `CreamMuted`).
  - **Khả dụng (nhàn rỗi / rê chuột):** nền ô-liu tối hơi nổi (`ActionFill`, rê chuột lên `PanelHeader`), viền đồng ấm `WarmBorder` (`1,15 px`; rê chuột `WarmBorderStrong` `1,25 px`), dấu/chữ `Cream`.
  - **Không khả dụng (`+` ở mức tối đa 2, `−` ở mức mặc định 0, “Về mặc định” khi cả bốn lựa chọn bảng U đã ở mặc định):** nền chìm phẳng `ActionDisabledFill` (`BackgroundDeep` alpha `0,94`), viền mảnh dịu `ActionDisabledBorder` (`WarmBorder` alpha `0,13`, `1 px`), dấu `+`/`−` và nhãn “Về mặc định” màu kem dịu `ActionDisabledContent` (`CreamMuted × 0,28`), không phản hồi hover.
- **Độ tương phản và tách biệt (Linear URP, cả ba mức nền 95% Đậm / 90% Vừa / 85% Nhẹ và nền bản đồ nhỏ trên trời đen / mờ sương / trắng):** chữ/dấu trạng thái không khả dụng giữ tương phản 3,61:1–4,19:1 (vẫn dễ nhận dạng ký hiệu và nhãn, trong khi thấp hơn 5,0× độ sáng tuyến tính so với trạng thái khả dụng 10,77:1–11,55:1); viền dịu hơn 4,11×–4,66× (tương phản 1,75:1–1,90:1 so với 3,44:1–3,66:1); nền chìm tối hơn 2,76×–6,28×.
- **Không đổi:** giữ nguyên kích thước tối thiểu (`≥ 20 px` cho nút phóng, khớp cột nút “Tắt” cho “Về mặc định”), vị trí, hình vùng bấm (kể cả góc bo), hành vi chặn/nuốt cú bấm, giá trị, nhãn, mức phóng mặc định, phạm vi “Về mặc định” (không chạm `guideFolded` và mức phóng), cài đặt lưu và tệp scene. Không thêm texture, asset, font hay cài đặt.
- **Code:** `PrototypeHud` (token và `ResolveActionButtonVisual`), `PrototypeFieldMap` (`ResolveZoomButtonVisual` và `DrawZoomButton`), `PrototypeControls` (`ResolveResetButtonVisual` và `DrawHudPanel`).

**Kiểm thử:** Unity 6000.6.10f1 `-batchmode -nographics` trên bản sao cô lập (danh tính dự án, thư mục người dùng, cài đặt và nhật ký riêng). Kết quả: 108/108 kiểm tra đạt (`ValleyTrail` 102/102, `MovementPrototype` 6/6), 0 lỗi console, mã thoát 0 ở cả ba lượt (`prepare`, `valley`, `movement`).
- Đã kiểm: toán học chọn trạng thái (vô hiệu hóa bỏ qua hover, thống nhất giữa cột phóng và “Về mặc định”), ma trận tương phản trên cả 3 mức nền (95%/90%/85%) và `BackgroundDeep` trên 3 nền trời, cú bấm chuột ảo qua Input System ở mức phóng đầu/cuối và “Về mặc định” khi bật/tắt (gồm giữ nguyên `guideFolded` và mức phóng, không ghi tệp khi đang mặc định hoặc khi bấm phóng), bố cục không chồng chéo ở 720p/900p/1080p × Nhỏ/Mặc định/Lớn, 0 byte tăng heap qua 20.000 lần gọi mỗi hàm (đối chứng dương `new object()` tăng 569.344 byte), và đối khớp SHA-256 toàn bộ `Assets/Scripts/*.cs`.

**Giới hạn:** phiên kiểm thử chỉ chạy `-batchmode -nographics` nên pixel IMGUI thực tế **chưa được xem trực tiếp**; phần hình ảnh và độ tương phản được xác minh theo phép tính từ đúng selector và bảng màu chạy thật.

### 2026-12-16 — ValleyTrail, lưu trạng thái thu gọn bảng hướng dẫn (H) giữa các lần mở game

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Lưu lựa chọn thật của người chơi:** dùng chung tệp cài đặt HUD (`hud-preferences.json`), tăng `schemaVersion` từ 3 lên 4 và thêm `guideState` (`1` = mở rộng, `2` = thu gọn). Khi người chơi bấm **H** hoặc bấm chuột vào tiêu đề bảng hướng dẫn, lựa chọn mới được ghi một lần cùng bốn cài đặt HUD hiện có.
- **Mặc định và tương thích ngược:** tệp chưa có, tệp cũ (schema 1–3 không có `guideState`) hoặc giá trị `guideState` không hợp lệ/tệp hỏng đều quay về mặc định **mở rộng** mà không ghi lại tệp khi nạp. Tệp schema 1–3 giữ nguyên trạng thái `loaded` (không cảnh báo), các lựa chọn cũ được giữ đủ và chỉ nâng lên schema 4 ở lần người chơi thực sự đổi cài đặt.
- **Không ghi đè bởi trạng thái tạm:** việc tạm ẩn bảng hướng dẫn khi mở **M**, **C**, **J** hoặc đồng hồ **G**, cũng như tự thu gọn do cửa sổ thấp (`GuideGeometry`), không đổi lựa chọn đã lưu và không ghi tệp. Khi đóng overlay hoặc mở rộng cửa sổ trở lại, bảng hướng dẫn phục hồi đúng lựa chọn của người chơi.
- **“Về mặc định” trong bảng U không đổi phạm vi:** tiếp tục chỉ tính và đặt lại bốn lựa chọn của bảng (Cỡ HUD, Nền HUD, Bản đồ nhỏ, La bàn) trong một lần ghi, giữ nguyên `guideState` riêng của bảng H; khi bốn lựa chọn đó đã ở mặc định thì không ghi tệp dù bảng H đang thu gọn.
- **Không đổi:** không đổi phím tắt, nhãn hiển thị, bố cục hay scene. Ở `MovementPrototype` (không có điều khiển mở rộng), phím H và cú bấm vào vùng tiêu đề không làm gì và không ghi tệp; đổi Cỡ/Nền HUD ở scene này vẫn giữ nguyên `guideState` đã lưu.
- **Code:** `HudPreferencesStore` (`schemaVersion` 4, `guideState`, `GuideExpanded`/`GuideFolded`, `Load`/`TrySave`) và `PrototypeControls` (nạp/lưu `guideFolded`, thuộc tính `GuideFoldedPreference`).

**Kiểm thử:** Unity 6000.6.10f1 `-batchmode` trên bản sao cô lập (tên công ty/sản phẩm và bundle id riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Phím và chuột ảo thật qua Input System trên tám tiến trình Editor độc lập (`prepare`, lần đầu cài `ValleyTrail`, mở lại lần 2, mở lại lần 3, tệp schema 3 cũ, tệp lỗi/giá trị không hợp lệ, thư mục cài đặt chỉ đọc, và `MovementPrototype`). Kết quả: 170/170 kiểm tra đạt, 0 lỗi console từ game (0 nhiễu editor), đúng 2 cảnh báo dự kiến (tệp `partial` có `guideState` = 7 và thư mục cài đặt chỉ đọc).
- Đã kiểm: H trước lần vẽ đầu, giữ phím/giữ chuột và bấm H cùng khung với chuột chỉ đổi và ghi đúng một lần; bấm nắp U, khung chặn sau khi đổi cỡ bảng U và bấm bản đồ nhỏ không lọt xuống bảng H và không ghi thừa; M/C/J/G (cả khi mở rộng lẫn khi thu gọn, kể cả bấm vào tiêu đề cũ lúc đang ẩn) và tự thu gọn khi cửa sổ thấp (1280×240 và 720p có bảng lộ trình cao) không ghi hay ghi đè `guideState` kể cả khi lưu cài đặt khác; “Về mặc định” giữ nguyên `guideState`; giữ đúng toàn bộ năm cài đặt qua ba tiến trình độc lập; di trú schema 1/2/3/9, JSON hỏng/rỗng/quá cỡ/giá trị âm hoặc ngoài miền, lỗi lưu do thư mục chỉ đọc vẫn đổi trong phiên và giữ nguyên tệp cũ không để lại `.tmp`; `MovementPrototype` không bị H tác động và vẫn bảo toàn `guideState`.

**Giới hạn:** batch mode không chạy `OnGUI`, nên chưa có ảnh chụp Game View thật và ở phần kiểm thử bấm chuột, khung tiêu đề bảng hướng dẫn được gán theo đúng giá trị `GuideGeometry` trả về (cùng giá trị `DrawGuide` lưu khi vẽ).

### 2026-12-16 — ValleyTrail, phím H thu gọn bảng hướng dẫn không còn phụ thuộc lần vẽ đầu tiên

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Lỗi:** phím H chỉ hoạt động khi khung tiêu đề bảng hướng dẫn đã được vẽ ít nhất một lần (`guideHeader` chỉ được gán trong `OnGUI`). Trước lần vẽ đầu, hoặc khi khung này còn giá trị cũ, H bị bỏ qua.
- **Sửa:** H giờ đổi trạng thái thu gọn/mở rộng bất cứ khi nào bảng hướng dẫn đáng lẽ đang hiện, theo cùng điều kiện với phần vẽ: scene có điều khiển mở rộng và không có M, C, J hay đồng hồ G đang mở. Bảng U không ẩn bảng hướng dẫn nên H vẫn dùng được khi U mở, như trước. Bấm chuột vào tiêu đề vẫn cần tiêu đề đã được vẽ, đang hiện, và chưa bị bảng U hay bản đồ nhỏ nhận cú bấm trước. Bấm vào vị trí tiêu đề cũ khi M đang mở không còn thu gọn bảng đang ẩn.
- **Không đổi:** không thêm phím, không thêm cài đặt, trạng thái thu gọn vẫn không được lưu. MovementPrototype không có bảng hướng dẫn nên H không làm gì. Code chỉ sửa điều kiện trong `PrototypeControls.Update`.

**Kiểm thử:** Unity 6000.6.10f1 ở chế độ `-batchmode` trên bản sao cô lập (tên công ty/sản phẩm và bundle id riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Phím và chuột ảo thật qua Input System, không có lần vẽ IMGUI nào. Code đã sửa: 51/51, 0 lỗi console từ game. Cùng bộ kiểm thử trên code cũ: 9 kiểm tra thất bại (H không hoạt động trước lần vẽ đầu, bấm vào tiêu đề cũ khi M mở vẫn thu gọn bảng). Đã kiểm: H trước lần vẽ đầu, mỗi lần nhấn chỉ đổi một lần (kể cả giữ phím 6 khung, H cùng lúc với bấm chuột), M/C/J/G mở thì ẩn bảng và H không tác dụng, đóng lại thì H dùng lại được, U giữ bảng và H vẫn dùng được, bấm vào nắp U mở bảng U mà không thu gọn hướng dẫn, bấm ngoài tiêu đề không làm gì, MovementPrototype không đổi.

**Giới hạn:** batch không vẽ IMGUI, nên ở phần kiểm thử bấm chuột, khung tiêu đề được gán bằng đúng giá trị `GuideGeometry` trả về (giá trị mà `DrawGuide` sẽ lưu), không lấy từ một lần vẽ thật. Chưa có ảnh chụp Game View cho thay đổi này.

### 2026-12-16 — ValleyTrail, nhãn chế độ khoảng cách trên đồng hồ GPS dễ đọc hơn

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi. Sửa lỗi nhỏ về độ dễ đọc ghi nhận ở lượt QA HUD 1080p: dòng “Theo lối (ngang)” / “Chim bay (ngang)” trên đồng hồ G bị vẽ bằng chữ nhỏ, mảnh, màu kem nhạt nên khó phân biệt hai chế độ.

- **Hiển thị:** dòng khoảng cách giờ vẽ thành hai phần liền nhau. Phần khác nhau giữa hai chế độ (**Theo lối** / **Chim bay**) dùng chữ đậm màu kem sáng (`Cream`), cùng cỡ và độ đậm với số mét. Phần chung “ (ngang)” giữ nguyên kiểu chữ nhạt như trước. Hai chế độ phân biệt bằng chữ và độ đậm, không chỉ bằng màu. Số mét vẫn đậm màu hổ phách ở cột phải.
- **Không đổi:** chữ hiển thị (ghép lại đúng “Theo lối (ngang)” / “Chim bay (ngang)”), giá trị khoảng cách và cách chọn chế độ, dòng “Đã về trạm nghỉ” khi hoàn thành, vị trí và kích thước đồng hồ, quy tắc ưu tiên M/C/J/U, bảng màu. Không có thay đổi nào được lưu vào tệp cài đặt.
- **Chiều cao dòng:** dòng khoảng cách cao thêm tối đa 2 đơn vị (18 → 20 × cỡ HUD), chỉ lấy vào khoảng trống sẵn có ở đáy mặt đồng hồ. Khi mặt đồng hồ bị thu thấp ở màn hình nhỏ, dòng giữ chiều cao cũ.
- **Độ tương phản** (WCAG, mặt đồng hồ trên nền trời trắng, đen và mờ sương, cả ba mức nền Đậm/Vừa/Nhẹ): chữ chế độ khoảng 17:1, trước đây khoảng 8,5:1. Mặt đồng hồ vẽ đè lên vỏ nên mức nền gần như không ảnh hưởng.
- **Cỡ chữ:** 13 px đậm ở 1080p Mặc định (trước 12 px thường), 16 px ở 1080p Lớn, 14 px ở 900p Lớn. Ở cỡ HUD nhỏ nhất (hệ số 0,76: 720p, và Nhỏ ở mọi độ phân giải) cả chữ cũ lẫn chữ mới đều ở mức sàn 10 px, nên phần cải thiện ở đó là chữ đậm và màu sáng hơn.
- **Bộ nhớ:** độ rộng ba đoạn chữ cố định được đo một lần mỗi khi dựng lại style (khi đổi cỡ HUD), không đo mỗi khung. Phần nhãn không còn tạo `GUIContent` mỗi lần vẽ; trước đây phép kiểm tra cắt chữ của nhãn tạo 3 lần cấp phát mỗi lần vẽ.
- **Code:** chỉ `PrototypeGpsWatch`: thêm `RouteModeText`, `StraightModeText`, `DistanceQualifierText`, hàm bố cục dùng chung `LayoutDistanceRow` (struct `DistanceRowLayout`), `CreateDistanceModeStyle` và bộ đệm độ rộng. `RouteDistanceLabel` / `StraightDistanceLabel` giữ nguyên giá trị.

**Kiểm thử:** Unity 6000.6.10f1 ở chế độ `-batchmode` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox, cài mới không có tệp cài đặt). Lượt này không mở Editor có giao diện. Kết quả: 143/143, 0 lỗi console.
- Bố cục ở 720p/900p/1080p × Nhỏ/Mặc định/Lớn, cả hai chế độ, tính bằng `LayoutDistanceRow` và `CalcSize` trên label của skin Game dựng sẵn: chữ không bị cắt, không chạm cột số mét, vẫn bắt đầu ở cùng toạ độ x và đỉnh dòng. Phần “ (ngang)” nối liền ngay sau chữ chế độ. Dòng nằm trong mặt đồng hồ. Trường hợp mặt đồng hồ bị thu thấp giữ chiều cao cũ.
- Phím G ảo qua Input System: ở trạm, trên lối thì hiện “Theo lối”; cách 10 m về phía đông, trên đồng cỏ thì hiện “Chim bay” với khoảng cách đường chim bay; quay lại lối thì về đúng giá trị cũ. M, C, J vẫn ẩn đồng hồ. U bị chặn khi đồng hồ đang hiện; G khi bảng U đang mở thì đóng bảng U. Đi hết hành trình (ngã rẽ → đài → về trạm) thì không còn số mét, hiện dòng hoàn thành. R vẫn reset như cũ.
- Cấp phát bộ nhớ: gọi hàm đo dòng thật 20.000 lần cho cả hai chế độ, 0 lần cấp phát. Đối chứng dương phát hiện đủ 20.000 lần.

**Giới hạn:** chưa có ảnh chụp Game View thật cho thay đổi này vì lượt này chỉ được chạy batch, mà batch không vẽ IMGUI. Toạ độ dọc của dòng trong kiểm thử được tính lại theo đúng các bước của `DrawWatchPanel`, không đọc trực tiếp từ một lần vẽ thật. Ở cỡ HUD nhỏ nhất, chữ vẫn 10 px. Hai kiểu chữ khác cỡ (10–16 px so với 10–15 px) cùng căn giữa theo chiều dọc nên chân chữ có thể lệch nhau dưới 1 px.

### 2026-12-16 — ValleyTrail và MovementPrototype, nút phóng to/thu nhỏ bản đồ nhỏ (GDD v1 §08)

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Hiển thị:** bản đồ nhỏ có thêm một cột điều khiển hẹp bên phải, đúng như ảnh tham chiếu GDD §08: nút **+** ở trên, nút **−** ở dưới, giữa hai nút là ba chấm báo mức (chấm sáng màu hổ phách tới mức hiện tại). Cột này nằm **ngoài** khung bản đồ: khung bản đồ, vị trí, chiều cao bảng và dải chân (mốc kế tiếp, số mét, [M]) giữ nguyên từng pixel. Bảng chỉ rộng thêm bằng một nút cộng một lề (31 px ở 1080p Mặc định, 24 px ở 720p). Chữ B chỉ hướng bắc, mũi tên người chơi, lối đi và cờ mốc vẫn nằm trong khung như cũ, không bị nút che.
- **Ba mức, chỉ trong phiên chơi:** mức 0 (mặc định khi vào scene) là đúng phạm vi bản đồ nhỏ trước đây, kể cả cách khung nghiêng về phía mốc kế tiếp. Mức 1 và mức 2 thu hẹp cửa sổ 1,5 và 2,25 lần (ValleyTrail: rộng 189 m → 126 m → 84 m), lấy người chơi làm tâm và chỉ dịch khi chạm mép bản đồ. Bản đồ luôn hướng bắc lên trên và cùng tỉ lệ hai trục. Mức 0 vốn đã là cửa sổ rộng nhất nằm trọn trong bản đồ (vừa khít chiều ngang), nên không có mức “xa hơn mặc định”.
- **Nút ở đầu mút:** ở mức 0, nút **−** mờ đi; ở mức 2, nút **+** mờ đi. Bấm vào nút mờ không làm gì. Nút có góc bo, và vùng bấm khớp đúng hình bo được vẽ (bấm vào góc ngoài phần bo thì không tính).
- **Chỉ dùng chuột:** không thêm phím tắt; các phím = - 0, PgUp/PgDn và con lăn chuột không đổi mức. Mọi cú bấm trái rơi trên bản đồ nhỏ (nút, khe giữa hai nút, khung bản đồ) đều dừng ở đó, không lọt xuống bảng H hay hotbar. Bấm ngoài bản đồ nhỏ vẫn hoạt động như trước. Chuột phải để xoay camera không bị ảnh hưởng.
- **Không lưu, không đổi schema:** mức phóng không ghi vào tệp cài đặt HUD và không thuộc “Về mặc định”. Mở scene mới hay mở lại game thì về mức 0. Trong phiên, mức được giữ qua N tắt/bật, M mở/đóng, R, đổi cỡ HUD và đổi độ phân giải.
- **Không đổi:** bản đồ lớn (M) giữ nguyên kích thước và nội dung ở mọi mức. Khi N tắt bản đồ nhỏ hoặc khi M đang mở, cột nút ẩn theo và không nhận bấm. Bảng U, C, J, đồng hồ G vẫn theo quy tắc cũ; bản đồ nhỏ vẫn hiện khi chúng mở nên vẫn bấm được nút. Lối đang chọn, mốc kế tiếp, cờ mốc (nằm sát mép khi ra ngoài cửa sổ), nhãn mốc, số mét và trạng thái “Hoàn thành” khi hết hành trình đều không phụ thuộc mức phóng.
- **Scene không có điều khiển mở rộng** (MovementPrototype): bản đồ nhỏ vốn có ở đó nên cũng có cột nút. N vẫn không có tác dụng ở scene này như trước.
- **Bộ nhớ:** hàm bố cục `TryGetMinimapLayout` được dùng chung cho cả vẽ lẫn kiểm tra bấm, và chỉ được gọi khi có cú bấm, nên khung `Update` rỗi không tốn gì thêm. Phần vẽ cột nút dùng nét vẽ thay cho chữ, không tạo chuỗi hay `GUIContent` mỗi khung.
- **Code:** chỉ `PrototypeFieldMap` và một nhánh trong `PrototypeControls.Update`. Phần mới gồm `MinimapZoomLevel`, `StepMinimapZoom`, `HandleMinimapClick`, `TryGetMinimapLayout` (struct `MinimapLayout`), `RoundedContains` và phần vẽ cột nút. Khung bản đồ nhỏ giờ đọc `PrototypeHud.ScreenWidth/ScreenHeight`; hai giá trị này bằng đúng `Screen.width/height` khi không có override dùng cho kiểm thử. Không đổi scene, `HudPreferencesStore` hay bản đồ lớn.

**Kiểm thử:** Unity 6000.6.10f1 trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Không dùng tự động hóa hệ điều hành; bàn phím và chuột ảo đi qua Input System, bấm vào đúng hit rect.
- **Batch** (`-batchmode`, ba tiến trình độc lập): ValleyTrail lần đầu cài 239/239, ValleyTrail tiến trình mới 17/17, MovementPrototype 24/24. Tổng 280/280, 0 lỗi console.
  - Bố cục ở 720p, 900p, 1080p × Nhỏ/Mặc định/Lớn: khung bản đồ và vị trí/chiều cao bảng trùng công thức cũ. Nút nằm trong cột phải, không đè khung bản đồ. Bảng rộng thêm vẫn không chạm hotbar, dải chỉ số, banner cảnh báo rộng nhất, cột phải, la bàn hay bảng U. Nút nhỏ nhất 20 px (720p).
  - Mức 0 trùng khung nhìn cũ ở mọi độ phân giải, mọi cỡ HUD, ở trạm, ngã rẽ, đài ngắm cảnh và khi đã về trạm. Mức 1 và 2 đúng tỉ lệ, đặt người chơi ở tâm, chỉ dịch ở mép bản đồ (đã thử bốn góc) và luôn nằm trong bản đồ.
  - Bấm thật: +, + rồi + mờ, góc ngoài phần bo, mép trong, khe giữa hai nút, khung bản đồ, −, −, − mờ. Lối 1/2 ở trạm, đi qua ngã rẽ → đài → về trạm, R. N, M, U (kể cả Về mặc định), C, J, G.
  - Không có cú bấm phóng nào ghi tệp cài đặt. Tiến trình mới bắt đầu ở mức 0 và không ghi lại tệp.
  - Cấp phát bộ nhớ, mỗi phép đo 20.000 lần gọi: `TryGetMinimapLayout`, `HandleMinimapClick` (cả khi bấm ngoài lẫn khi bấm nút mờ) và `PrototypeControls.Update` khi rỗi đều 0 lần cấp phát. Đối chứng dương thấy đủ 20.000 lần.
- **Game View thật** (Editor có giao diện, Play Mode, chụp `ScreenCapture`): 126/126. Có 16 ảnh khung hình đầy đủ: 1080p mức 0/1/2, M khi đang ở mức 2, mức 2 sau ngã rẽ, mức 1 khi đã về trạm, mức 0 sau R, cả ba cỡ HUD ở 1080p và 720p, 720p mức 0 và 2, N tắt.
  - Trong mọi ảnh, hình chữ nhật đã vẽ của bảng, khung, cửa sổ thế giới và hai nút trùng với hàm kiểm tra bấm. Viền bo hiện ở mép nút nhưng không ở góc ngoài, khớp vùng bấm.
  - Mức 0 trùng công thức cũ. Bản đồ lớn ở mức 2 giống hệt ở mức 0. Chữ ở chân bản đồ nhỏ không bị cắt. Bảng rộng thêm không chồng lên hình chữ nhật đã vẽ của phần HUD nào khác. Bấm vào tiêu đề bảng H vẫn gập được bảng.
  - Vẽ cột nút 20.000 lần trong một lần Repaint: trung vị 0 byte. Có một lần duy nhất tăng 24 KB, đúng lúc Unity ghi cảnh báo hết bộ đệm đồ họa (“Ran out of Graphics Ring Buffer”) kèm stack trace vì vòng thử vẽ quá nhiều trong một khung; nhiều khả năng phần tăng này là của dòng log đó. Nếu mỗi lần vẽ tạo một đối tượng 16 byte thì sẽ là 320 KB.

**Giới hạn:** ở mức 2, nền địa hình (một texture 448 px cho cả bản đồ) hơi mờ hơn vì được phóng to; lối đi, mũi tên và cờ vẫn sắc nét. Nút mờ chỉ khác nút thường ở độ sáng viền và dấu, nên trên màn hình sáng có thể khó nhận ra. Trạng thái hover theo con trỏ thật của hệ điều hành nên chưa được chụp. Bộ đếm cấp phát của Unity không thấy được cấp phát trong OnGUI ở Editor có giao diện, nên phần vẽ được đo bằng chênh lệch `GC.GetTotalMemory`, độ chính xác theo khối heap.

### 2026-12-16 — ValleyTrail, nút “Về mặc định” trong bảng “Tùy chỉnh HUD”

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Hiển thị:** bảng **U** có thêm hàng cuối, cao bằng các hàng lựa chọn. Bên trái vẫn là dòng “U hoặc Esc: đóng · tự lưu”. Bên phải là nút **Về mặc định**, cùng cột, cùng rộng và cùng cao với nút **Tắt** ở hàng trên. Nút này là thao tác chứ không phải lựa chọn nên không bao giờ hiện viền “đang chọn”. Khi mọi lựa chọn đã ở mặc định, nút có chữ mờ và không đổi màu khi rê chuột. Chỉ dùng chuột, không thêm phím tắt.
- **Tác dụng:** một lần bấm đưa bốn lựa chọn về mặc định đang khai báo trong code: Cỡ HUD **Mặc định** (100%), Nền **Đậm** (95%), Bản đồ nhỏ **Bật**, La bàn **Bật**. Cả bốn được ghi cùng nhau trong **một** lần lưu. Bảng vẫn mở và hiện thông báo “Tùy chỉnh HUD: đã về mặc định”.
- **Không đổi:** vị trí người chơi, lộ trình và mốc, nước, nghỉ, camera (V), trạng thái gập của bảng H, đồng hồ GPS, bản đồ lớn, bảng C, nhật ký J, R. Không xóa tệp, không thêm phím, không đổi schema (vẫn 3).
- **Không ghi thừa:** nếu cả bốn lựa chọn đang có hiệu lực đều đã là mặc định thì không ghi tệp, kể cả khi bấm nhiều lần và kể cả khi tệp cũ chứa giá trị hỏng mà khi đọc đã quay về mặc định. Lúc đó chỉ hiện “Tùy chỉnh HUD: đang ở mặc định”.
- **Bấm sau khi bảng đổi cỡ:** khi bảng đang mở bị đổi vị trí hoặc kích thước (chọn cỡ, Về mặc định, phím - = 0, đổi độ phân giải), mọi cú bấm rơi vào vùng bảng cũ hoặc mới trong 0,4 giây sau đó đều bị bỏ qua. Cú bấm thứ hai của một lần nhấp đúp vì vậy không trúng nút khác vừa trượt vào chỗ đó, và không lọt xuống bảng H hay hotbar. Bấm ngoài vùng bảng (ví dụ ô hotbar) vẫn hoạt động ngay. Đóng bảng (U, Esc, ×, ô U, hoặc khi M/C/J/G mở) sẽ hủy luôn khoảng chặn đang chờ, nên mở lại ngay thì bấm được bình thường. Vùng chạm luôn được tính lại từ cùng hàm bố cục mà OnGUI dùng để vẽ.
- **Lưu thất bại:** nếu thư mục cài đặt không ghi được, các lựa chọn vẫn về mặc định trong phiên chơi này. Tệp cũ được giữ nguyên, không để lại tệp tạm, và chỉ có một cảnh báo như các lần lưu khác.
- **Scene không có điều khiển mở rộng** (MovementPrototype): không có bảng U nên không có nút này. Bấm vào chỗ nút sẽ nằm không có tác dụng gì và không ghi tệp.
- **Bộ nhớ:** khi bảng đang mở, mỗi khung `Update` chỉ tính khung ngoài của bảng bằng `HudPanelOuterRect()`, hàm này không cấp phát bộ nhớ. Bố cục đầy đủ (mảng, danh sách, chuỗi) chỉ được dựng khi có cú bấm trong bảng và khi OnGUI vẽ như trước. `CurrentHudPanelLayout()` dùng chung `HudPanelOuterRect()` nên vị trí bảng không thể lệch giữa hai nơi. `PrototypeHud.BaseScale` đổi `Mathf.Min(a, b, c)` thành `Mathf.Min(Mathf.Min(a, b), c)`: dạng ba tham số là overload `params float[]` nên cấp phát một mảng nhỏ mỗi lần đọc `Scale`. Giá trị trả về không đổi.
- **Code:** `PrototypeHud.ResetOpacity()` (cùng kiểu với `ResetSize()`) và dòng `BaseScale` nói trên. Trong `PrototypeControls`: `HudChoicesAtDefaults`, `ResetHudChoices()`, `HudPanelOuterRect()`, hàng nút trong `CurrentHudPanelLayout()` (`HudPanelLayout.Reset`), phần vẽ nút và cơ chế chặn bấm sau khi bảng đổi cỡ. Không đổi scene hay `HudPreferencesStore`.

**Kiểm thử:** Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` và `MovementPrototype.unity` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Bàn phím và chuột ảo qua Input System, bấm đúng hit rect của bảng. Sáu tiến trình Editor độc lập: lần đầu cài, mở lại khi đang khác mặc định, mở lại sau khi đã về mặc định, tệp schema 2, giá trị hỏng, scene không có điều khiển mở rộng. Kết quả: 165/165 kiểm tra đạt, 0 lỗi console.
- **Bố cục:** đo ở 720p, 900p, 1080p với cả ba cỡ HUD. Chữ không bị cắt: “Về mặc định” rộng 69–113 px trong ô 92–154 px. Các nút không chồng nhau. Bảng cao hơn vẫn không đè lên la bàn, hotbar, banner cảnh báo, bản đồ nhỏ, cột phải hay bảng H; khoảng cách nhỏ nhất tới banner là 104 px (720p Lớn). Nút nhỏ nhất 26 px (ở 720p).
- **Thao tác:** từ Lớn/Nhẹ/Tắt/Tắt, một lần bấm ghi đúng một lần với 100/95/1/1. Những cú bấm sau mà không còn gì để đổi thì không ghi (hash và thời gian sửa tệp giữ nguyên). Bấm lại trong vòng 16 ms vào vị trí cũ của “Về mặc định”, “Tắt” hay “×” đều bị bỏ qua. Sau 0,4 giây, bấm nút mới hoạt động bình thường. Đóng rồi mở lại ngay (Esc/U, ô U, M) thì bấm được sau 5 ms; nếu không đóng, cú bấm đó vẫn bị chặn như trước. Các phím -, O, N vẫn hoạt động sau khi về mặc định. Khi M, C, J hay GPS đang mở thì bảng bị ẩn và bấm vào chỗ nút không có tác dụng gì. R chỉ đặt lại vị trí người chơi.
- **Cấp phát bộ nhớ:** đo bằng bộ đếm Unity "GC Allocated In Frame", mỗi phép đo là một khung với 20.000 lần gọi, bảng đang mở, không có thao tác. `HudPanelOuterRect()`, `HandleHudPanel` và `PrototypeControls.Update`: 0 lần cấp phát. Khung rỗng: 0. Đối chứng dương: 20.000 lần `new object()` cho 20.000 lần cấp phát, và 20.000 lần gọi bố cục đầy đủ (đúng lời gọi mỗi khung trước khi sửa) cho 260.002 lần, khoảng 31 MB. Trước khi sửa `BaseScale`, riêng `HudPanelOuterRect()` vẫn cấp phát 6 lần mỗi lần gọi. `BaseScale` mới cho cùng giá trị ở 4.482 độ phân giải (800×600 tới 3840×2160), và bố cục đo được giống hệt lần chạy trước. Chỉ khẳng định cho đường mã này, không phải cho toàn bộ HUD: OnGUI không chạy trong batch, và một khung bình thường có tới 6 lần cấp phát từ phần khác.
- **Qua tiến trình mới:** 75/85/Tắt/Tắt được nạp lại đúng. Về mặc định ghi một lần, và tiến trình sau đó nạp mặc định mà không ghi lại tệp. Tệp schema 2 (125/90/Tắt) được ghi thành schema 3 với 100/95/1/1 trong một lần lưu. Tệp có `compassState` 7 nhưng các giá trị khác là mặc định thì không bị ghi lại.

**Giới hạn:** batch mode không chạy OnGUI nên chưa có ảnh chụp và chưa thấy tận mắt nút mờ/sáng hay viền hover. Bố cục được đo bằng hàm layout dùng chung và CalcSize, không phải ảnh thật. Cũng vì thế mà phím H không gập được bảng H trong batch, nên trạng thái gập được đặt trực tiếp để kiểm tra rằng Về mặc định giữ nguyên nó. Ở các độ phân giải đã đo, cú bấm cũ thường trùng lại đúng nút đó hoặc rơi vào nền bảng. Cơ chế chặn 0,4 giây biến điều này thành đảm bảo thay vì trùng hợp, nhưng cũng nghĩa là một cú bấm có chủ đích vào bảng trong 0,4 giây ngay sau khi bảng đổi cỡ sẽ phải bấm lại.

### 2026-12-16 — ValleyTrail, bật/tắt La bàn trong bảng “Tùy chỉnh HUD”

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Hiển thị:** bảng **U** có thêm dòng thứ tư **La bàn** (dòng phụ “dải trên cùng”) với hai nút **Bật / Tắt**, cùng kiểu và cùng cột với dòng Bản đồ nhỏ. Chỉ dùng chuột, không thêm phím tắt.
- **Phạm vi:** **Tắt** chỉ ẩn dải la bàn trên cùng và ô số độ bên dưới. Đồng hồ GPS (G), bản đồ lớn (M), bản đồ nhỏ (N), camera (V) và R không đổi. Phần đọc hướng của la bàn vẫn cập nhật khi dải bị ẩn.
- **Lưu:** dùng chung tệp cài đặt HUD. Schema lên 3 với `compassState` (1 = Bật, 2 = Tắt). Mặc định là Bật, kể cả khi tệp cũ không có giá trị này hoặc giá trị không hợp lệ. Tệp cũ được đọc mà không ghi lại; chỉ ghi khi người chơi thực sự đổi một lựa chọn, và mọi lựa chọn khác được giữ nguyên.
- **Code:** `HudPreferencesStore` (thêm trường, đọc/ghi), `PrototypeCompass` (`SetStripEnabled`, OnGUI bỏ qua khi tắt), `PrototypeControls` (thêm dòng vào bảng, dùng chung hit rect cho vẽ và bấm chuột). Không đổi scene.

**Kiểm thử:** Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Bàn phím và chuột ảo qua Input System, bấm đúng hit rect của bảng. Bốn tiến trình Editor độc lập: lần đầu cài, mở lại, tệp schema 2, giá trị hỏng. Kết quả: 158/158 kiểm tra đạt, 0 lỗi console.
- **Bố cục:** đo ở 720p, 900p, 1080p với cả ba cỡ HUD. Chữ không bị cắt, các nút không chồng nhau, và bảng không đè lên la bàn, thanh hotbar, banner cảnh báo, bản đồ nhỏ hay cột phải. Nút nhỏ nhất 26 px (ở 720p).
- **Thao tác:** Bật/Tắt ghi đúng một lần; bấm lại lựa chọn đang chọn hoặc bấm vào khe giữa hai nút thì không ghi. Đổi cỡ, nền, bản đồ nhỏ, N, 0, O vẫn giữ lựa chọn La bàn. R, V, G và việc M/C/J đóng bảng hay tạm ẩn GPS vẫn như cũ, và không gây ghi tệp.
- **Chuyển đổi tệp:** tệp schema 2 vẫn giữ 125/90/bản đồ nhỏ Tắt và hiện la bàn. Lần đổi đầu tiên ghi schema 3 và giữ mọi giá trị cũ. Giá trị `compassState` 7 hoặc −1, JSON hỏng, tệp rỗng hay tệp v1 đều quay về Bật mà không đụng tới tệp.

**Giới hạn:** batch mode không chạy OnGUI nên chưa có ảnh chụp, chưa thấy tận mắt dải la bàn biến mất hay xuất hiện lại. Bố cục được đo bằng hàm layout dùng chung và CalcSize, không phải ảnh thật.

### 2026-12-16 — ValleyTrail, đồng hồ GPS (G) ước tính quãng đường theo lối tới mốc kế tiếp

Đã kiểm thử trong phạm vi làm việc qua đêm Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Hiển thị:** dòng khoảng cách sẵn có của đồng hồ GPS giờ có hai dạng. Vẫn một dòng, cùng chỗ, cùng cỡ chữ.
  - **Theo lối (ngang)**: khi xác định chắc chắn người chơi đang ở trên lối đang chọn. Số mét là quãng đường dọc theo các waypoint thật của lối, từ điểm chiếu của người chơi tới mốc kế tiếp (ngã rẽ, đài ngắm cảnh, rồi trạm nghỉ khi về).
  - **Chim bay (ngang)**: khi ở ngoài lối, đi nhầm nhánh, hoặc vị trí không rõ (giữa hai đoạn lối gấp khúc sát nhau). Đây là khoảng cách đường thẳng ngang, công thức và giá trị giữ nguyên như trước.
  - Không có thời gian dự kiến, cũng không tính theo độ dốc. "(ngang)" nghĩa là chỉ đo trên mặt phẳng ngang, giống bảng so sánh hai lối.
- **Quy ước mét:** chỉ tính khoảng cách ngang XZ giữa các waypoint, giống `PrototypeRoute.MeasureTrail`. Tổng chiều dài trùng `OneWayMeters` của bảng so sánh: Lối dốc 355,91 m, Lối thoải 626,17 m. Giá trị hiển thị không bao giờ nhỏ hơn khoảng cách đường thẳng, nên không về 0 khi mốc còn xa.
- **Lối đang chọn:** dùng đúng logic sẵn có của bản đồ (`IsGentleRouteActive`): lối đã chọn bằng 1/2; nếu chưa chọn thì theo lối đã đi; mặc định Lối dốc. Đoạn chung từ trạm tới ngã rẽ nằm trên cả hai lối. Lượt về đi lối kia (khác lối đang chọn) hiện "Chim bay" cho tới khi về lại đoạn chung.
- **Khi nào coi là "trên lối":**
  - cách tim lối tối đa 4 m theo phương ngang; khi đã trên lối thì giữ tới 5 m để chữ không nhấp nháy ở mép;
  - lệch cao tối đa 3,5 m so với lối, như phép thử hành lang lối của `PrototypeRoute`;
  - không có đoạn lối khác (khúc cua gấp song song, chỗ lối tự cắt) cũng nằm trong tầm đó. Nếu có thì coi là không rõ và hiện "Chim bay".
- **Lỗi dữ liệu:** waypoint rỗng, một điểm, NaN, hoặc mốc không nằm trên lối đều quay về "Chim bay". Waypoint lặp liền nhau được bỏ qua.
- **Code:** thêm `TrailPathLocator` (tệp mới + `.meta`). Chiều dài cộng dồn được tính một lần cho mỗi mảng waypoint; mỗi lần chiếu không cấp phát bộ nhớ. `PrototypeGpsWatch` chỉ tính khi đồng hồ đang hiện (không bị M/C/J che). `StraightLineDistanceMeters`, `HasActiveDistance`, phím G, việc M/C/J tạm ẩn đồng hồ, tên mốc, trạng thái hoàn thành và R giữ nguyên. Không đổi bản đồ nhỏ/lớn, cài đặt HUD, luật mốc, sinh tồn, scene hay định dạng lưu.

**Kiểm thử** — Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, nhật ký và cài đặt trỏ vào sandbox). Bàn phím ảo qua Input System. Kết quả: 119/119 kiểm tra đạt, 0 lỗi console.
- **Hình học tổng hợp:** khúc cua gấp song song cách 8 m và 4 m, hai đoạn chồng nhau lệch cao 6 m, khúc cua tròn, lối tự cắt, đi dốc 30 m trên 40 m ngang (tính 40 m), waypoint lặp/NaN/rỗng. Cùng đầu vào chạy 1000 lần cho kết quả như nhau.
- **Dữ liệu thật của hai lối:**
  - tim lối được định vị đúng 100% từng mét, sai số 0;
  - lưới 1 m quanh mỗi lối (cao độ địa hình) được đối chiếu với phép kiểm brute-force độc lập: không lần nào bám nhầm sang đoạn khác;
  - Lối thoải có hai đoạn gấp khúc cách 6,4 m; ở giữa chúng đồng hồ hiện "Chim bay";
  - trên Lối dốc, các đoạn lối gần nhau luôn lệch cao hơn 3,5 m.
- **Hành trình thật:** chuyển mốc thật qua ngã rẽ → đài → trạm, kết hợp đi bộ thật bằng W và dịch chuyển. Đã thử:
  - lối dốc đã chọn; chưa chọn rồi đi Lối thoải; tới đài trước ngã rẽ (hiện 602 m theo lối, không phải 0);
  - đi nhầm nhánh, xa lối 40 m, mép lối 3/4,5/7 m;
  - quét tim lối mỗi 3 m: giá trị giảm đều, khớp phần lối còn lại;
  - lượt về theo cùng lối và theo lối kia, hoàn thành (không còn số cũ), R, G, M, C, J;
  - mảng waypoint hỏng truyền qua đồng hồ.
- **Bộ nhớ:** đếm bằng bộ đếm Unity "GC Allocated In Frame". Một khung thêm 20.000 lần cập nhật đồng hồ hay 20.000 lần chiếu: 0 lần cấp phát.
- **Chữ:** đo bằng CalcSize với font IMGUI mặc định ở 720p/900p/1080p × 3 cỡ HUD: "Theo lối (ngang)" (73–109 px) và "Chim bay (ngang)" (79–119 px) đều vừa chỗ trống (217–355 px). Số dài nhất "636 m" cũng vừa ô giá trị.

**Giới hạn** — Batch mode không chạy OnGUI: chưa có ảnh chụp, chưa thấy tận mắt chữ trên đồng hồ, chưa đo khung hình. Khi chưa chọn lối mà đã đi vào hành lang của cả hai lối (lượt đi "Mixed"), logic sẵn có của bản đồ chọn Lối dốc; khi đó trên Lối thoải đồng hồ hiện "Chim bay". Trường hợp này chưa chạy thử riêng. Quãng đường là ước tính theo tim lối, không phải quãng bước chân thật.

### 2026-12-16 — ValleyTrail, bảng “Tùy chỉnh HUD” bằng chuột trên PC

Đã kiểm thử thao tác và kích thước bố cục theo phạm vi làm việc qua đêm Huy duyệt. Không build lại `.app`; bản playtest đã giao không thay đổi.

- **Mở bảng:**
  - Bấm phím **U**.
  - Hoặc bấm chuột vào ô phím **U** mới ở đầu bảng hướng dẫn H, bên trái ô H. Ô này hiện cả khi H gập lẫn khi H mở.
  - Bảng mặc định đóng. Ngoài ô U mới, giao diện lúc mở game giữ nguyên.
- **Đóng bảng:** **U**, **Esc**, nút **×**, hoặc bấm lại ô U.
- **Nội dung:** bảng nhỏ cùng kiểu HUD, đặt giữa màn hình, chỉ gồm ba lựa chọn sẵn có:
  - **Cỡ HUD:** Nhỏ, Mặc định, Lớn. Khi màn hình giới hạn cỡ, dòng phụ ghi mức chọn và mức thực tế, ví dụ “125% → 110%” ở 720p.
  - **Nền HUD:** Đậm, Vừa, Nhẹ.
  - **Bản đồ nhỏ:** Bật, Tắt.
- **Lưu:** bấm chuột đi qua đúng trạng thái và đường lưu của phím (−/=/0, O, N). Bấm lại lựa chọn đang chọn thì không ghi. Không thêm cài đặt, không đổi định dạng tệp, không kéo thả.
- **Phím và bảng khác:**
  - Phím 0, O, N, M, R giữ nguyên.
  - Mở bản đồ lớn (M), bảng chỉ số (C), nhật ký (J) hay đồng hồ GPS (G) sẽ đóng bảng. Khi các bảng đó đang mở, U không mở được bảng HUD.
- **Bấm chuột:** cú bấm trong bảng không lọt xuống thanh nút hay bảng hướng dẫn. Bảng không chặn phím đi lại. Sau khi đóng, mọi cú bấm và phím hoạt động như cũ.
- **Khi không gán được phím:** nếu bố cục bàn phím làm U trùng phím khác, U không được gán và ô vào hiện “...”. Nếu N không gán được, dòng bản đồ nhỏ ghi “chỉ bằng chuột”. Bảng vẫn đổi được bằng chuột.
- **Hỗ trợ kiểm thử:** thêm `PrototypeHud.ScreenSizeOverride` để đo bố cục ở độ phân giải khác trong batch mode. Khi không đặt giá trị, game dùng `Screen` như cũ.

**Kiểm thử** — Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Hai tiến trình Editor độc lập, bàn phím và chuột ảo thật: 111/111 kiểm tra đạt, 0 lỗi console.
- **Bố cục** ở 720p và 1080p, cả 3 cỡ, dùng chính hàm bố cục mà OnGUI vẽ theo:
  - bảng nằm trong lề màn hình, không chồng thanh nút, dải sinh tồn, băng cảnh báo rộng nhất, bản đồ nhỏ, cột phải/bảng H hay la bàn;
  - các nút không chồng nhau, cạnh nhỏ nhất 26–42 px;
  - chữ vừa khung, đo bằng font IMGUI mặc định;
  - tiêu đề H vẫn vừa khi có thêm ô U.
- **Thao tác:** U, Esc, ×, bấm ô U (không làm gập H), bấm cỡ, nền và bản đồ nhỏ (mỗi thay đổi ghi đúng 1 lần, bấm lại không ghi), N, 0, O, R khi bảng mở, M, C, J, G đóng bảng, W vẫn đi và thả ra là dừng, nút V dùng được sau khi đóng.
- **Mở lại game:** bảng đóng, ba lựa chọn được khôi phục.
- **Khi không gán được U/N:** giả lập bằng cách xóa phím đã gán.

**Giới hạn** — Batch mode không chạy OnGUI, nên phần vẽ (`DrawHudPanel`, ô U trong H) đã biên dịch nhưng chưa từng chạy. Chưa có ảnh chụp, chưa thấy tận mắt màu, hover hay chữ. Chưa thử bấm vào đầu H để gập/mở, vì vùng này chỉ có sau khi OnGUI vẽ. Ở 720p ô U chỉ 17 × 17 px, bằng ô H sẵn có. Chưa thử bố cục bàn phím khác US thật. Cần mở trong Editor có cửa sổ hoặc bản build để duyệt phần nhìn.

### 2026-12-16 — ValleyTrail, nhớ lựa chọn bản đồ nhỏ (N) giữa các lần chơi

Đã qua kiểm thử trong phạm vi làm việc qua đêm Huy duyệt. Không build lại `.app`.

Chưa commit, chưa build `.app`. Bản playtest đã giao không thay đổi.

- Lựa chọn ẩn/hiện bản đồ nhỏ bằng **N** giờ được nhớ sang lần mở game sau. Nó nằm trong cùng tệp cài đặt HUD `Settings/hud-preferences.json` với cỡ HUD và nền HUD. Không thêm menu, phím hay tệp mới; nhật ký J và tuyến đi không đổi.
- Tệp có thêm trường `minimapState`: 1 = Bật, 2 = Tắt. Thiếu trường (tệp cũ, lần chạy đầu) hoặc giá trị lạ đều tính là **Bật**. Tệp cũ đọc vẫn được; cỡ và nền hợp lệ được giữ riêng từng giá trị như trước. `schemaVersion` lên 2.
- Chỉ ghi khi người chơi thật sự đổi cài đặt: N, cũng như các phím cỡ/nền sẵn có. Không ghi lại khi đọc, khi vẽ, khi mở/đóng **M**, hay khi **R**.
  - **0** chỉ đưa cỡ HUD về mặc định. **O** chỉ đổi nền. Cả hai đều không đổi lựa chọn N. **R** giữ lựa chọn N.
  - Bản đồ lớn **M** vẫn bật/tắt độc lập. Nhấn N khi M đang mở sẽ lưu lựa chọn, còn bản đồ nhỏ vẫn ẩn sau bản đồ lớn như trước.
- Lựa chọn chỉ được áp khi có phím N (ValleyTrail). Màn nào không có N vẫn luôn hiện bản đồ nhỏ.
- Nếu không lưu được (ổ đầy, không có quyền ghi), N vẫn có tác dụng trong phiên chơi. Game ghi một cảnh báo, và tệp cũ giữ nguyên.
- Nếu bản playtest cũ cùng ghi vào tệp này (đổi cỡ hay nền), nó bỏ trường mới đi, nên lần sau bản đồ nhỏ quay về Bật. Bản cũ vẫn đọc tệp mới bình thường.

**Kiểm thử** — Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, cài đặt và nhật ký trỏ vào sandbox). Ba tiến trình Editor độc lập liên tiếp dùng chung một tệp cài đặt, bấm phím ảo thật: 69/69 kiểm tra đạt, 0 lỗi console.
- Lần 1, chưa có tệp: mặc định Bật, không ghi gì khi đọc, M hay R.
  - N lưu Tắt. =, O, 0 giữ Tắt.
  - N khi M mở lưu lựa chọn. Mỗi lần N đúng 1 lần ghi.
- Lần 2: mở lại, khôi phục Tắt cùng cỡ 100 và nền 90; N lưu Bật. Nạp lại scene với 8 biến thể tệp:
  - tệp v1 cũ, giá trị 7, giá trị −1, Tắt kèm cỡ sai, chỉ có Tắt, giá trị chuỗi, JSON hỏng, tệp rỗng;
  - kết quả: thiếu hay lạ thì Bật, cỡ và nền hợp lệ được giữ, tệp không bị ghi lại.
- Lần 2 cũng kiểm thư mục chỉ đọc: N vẫn đổi trong phiên, có một cảnh báo, tệp không đổi, không sót tệp tạm.
- Lần 2 kiểm thứ tự khởi tạo: tải trước khi gắn bản đồ, chỉ áp khi có N, bản đồ null không lỗi.
- Lần 3: mở lại, khôi phục Tắt cùng cỡ 125 và nền 85. 0 và O không đụng N; R và M không ghi.

**Giới hạn** — Batch mode không vẽ HUD IMGUI, nên chỉ kiểm qua trạng thái (`MinimapEnabled`, `IsOpen`) và nội dung tệp, chưa có ảnh chụp. Chưa thử trong Editor có cửa sổ hay bản build. Một giá trị chuỗi như `"off"` bị JsonUtility bỏ qua, nên trạng thái tải vẫn là "loaded", không có cảnh báo, và bản đồ nhỏ Bật.

### 2026-12-15 — ValleyTrail, ẩn cỏ ở xa camera

Đã qua kiểm thử theo phạm vi Huy cho phép. Không build lại `.app`; bản playtest đã giao không thay đổi.

- Cỏ đồng cỏ (233 ô 16 m, 727.264 tam giác) không còn vẽ hết mọi lúc. `ValleyGrassCulling` bật/tắt từng ô theo khoảng cách từ camera đang vẽ tới mép gần nhất của ô:
  - Hiện khi khoảng cách dưới **85 m**, chỉ ẩn khi vượt **95 m**. Khoảng 10 m ở giữa giữ nguyên trạng thái để ô không nhấp nháy ở ranh giới.
  - Tính ngay trước mỗi lần camera game vẽ, từ vị trí thật của camera. Vì vậy chuyển Góc 1/Góc 3 (V), R về trạm hay dịch chuyển đều không có khung hình nào thiếu cỏ gần.
- Không đổi lưới cỏ, mật độ, vị trí, shader hay vật liệu. Không làm lại scene. Lối đi, checkpoint, nước, nghỉ, nhật ký, cài đặt HUD, bản đồ N/M và chỉ số sinh tồn giữ nguyên. Cỏ cói ven suối không thuộc phạm vi này.

**Kiểm thử** — Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên công ty/sản phẩm riêng, HOME riêng, nhật ký và cài đặt trỏ vào sandbox). So A (tắt culling, giống HEAD) với B (bật) từ cùng camera, trong cùng khung hình, ở 6 góc nhìn.
- Bản sao HEAD cho cùng 233 ô, cùng dấu vân tay lưới và thời gian vẽ tương đương A.
- Tam giác cỏ trong tầm nhìn giảm 56–82% ở trạm (3P và 1P), ngã rẽ, giữa lối Thoải và đài ngắm. Riêng giữa lối Thẳng chỉ giảm 19% vì ít cỏ xa trong khung.
- Thời gian `Camera.Render` + đọc 1 px (ảnh offscreen, không HUD, **không phải FPS**), 120 cặp A/B xen kẽ:
  - Bốn góc có nhiều cỏ xa: nhanh hơn 1,8–2,5 ms (~5%) ở cả 720p và 1080p, khoảng tứ phân vị không cắt 0.
  - Giữa lối Thẳng: không đổi.
  - Giữa lối Thoải: nhanh hơn 0,6–1,0 ms, nhưng khoảng tứ phân vị chạm 0.
  - Đo trên Intel UHD 630.
- Ảnh khác nhau chỉ ở dải thung lũng xa: 0,6% điểm ảnh ở trạm, 0% ở 40% dưới khung. A so với chính nó: 0%.
- 29/29 kiểm tra đạt, 0 lỗi console, qua 7.259 lần vẽ được theo dõi trong lúc đi thật:
  - Đi khứ hồi lối Thẳng 3/3, bấm V sang góc 1 giữa đường rồi về góc 3.
  - Dịch chuyển lên đài ngắm, R về trạm, N/M bật tắt, đi lên lối Thoải 2/3.
  - Không lần nào ô trong 85 m bị ẩn. Ô ẩn gần nhất ở 95,0 m, ô hiện gần nhất ở 83,6 m (camera vừa đi thêm một bước).

**Giới hạn** — Lợi ích đo được nhỏ: trên máy này cỏ xa không phải phần tốn nhất của khung hình. Mới đo thời gian vẽ offscreen trong Editor batch, chưa đo FPS gameplay trên bản chạy độc lập. Ô cỏ hiện/ẩn ở khoảng 85–95 m, trong sương. Các ngọn cỏ ở đó chỉ cao vài điểm ảnh, nhưng người chơi tinh mắt có thể thấy một dải cỏ xa “mọc” khi đi tới. Đồng cỏ xa nhìn hơi mịn hơn vì mất lốm đốm vàng. HUD IMGUI không vẽ trong batch mode nên chưa có ảnh Game View có HUD, và chưa xem cảm giác hiện/ẩn trong Editor có cửa sổ.

### 2026-12-15 — ValleyTrail, ẩn/hiện bản đồ nhỏ bằng phím N trên PC

Huy đồng ý push ngày 2026-12-15; phần nhìn chưa được xác minh trên bản đồ mới.

- Phím **N** ẩn hoặc hiện riêng bản đồ nhỏ (minimap). Mặc định bật, giao diện mặc định không đổi. Mỗi lần nhấn, ô thông báo sẵn có hiện “Bản đồ nhỏ: Tắt · N để bật lại” hoặc “Bản đồ nhỏ: Bật”.
- **M**, **Tab** và nút Bản đồ vẫn mở/đóng bản đồ lớn như cũ; dấu nước, trạm nghỉ, điểm mốc và trạng thái lối đi giữ nguyên. Khi bản đồ lớn mở, bản đồ nhỏ vẫn ẩn như trước, nhưng lựa chọn N không đổi. Nhấn N lúc bản đồ lớn đang mở thì khi đóng bản đồ sẽ theo lựa chọn mới.
- **R** bắt đầu lại chuyến như cũ, không đổi lựa chọn N. N không phải phím di chuyển và không đổi lối, cỡ HUD, nền HUD hay các bảng H/C/J/G.
- Bảng **H** không thêm dòng: dòng M thành [M][N] “Bản đồ lớn / nhỏ”. Ở 720p bảng H đã dùng hết chỗ (13 dòng, mỗi dòng đúng mức tối thiểu 18 px), nên thêm dòng thứ 14 sẽ làm bảng tự thu về tiêu đề. Nếu bố cục bàn phím làm N trùng phím khác, N bị tắt và dòng trở lại [M] “Bản đồ”.
- Lựa chọn chỉ giữ trong phiên chơi. Không ghi vào tệp cài đặt HUD hay nhật ký J; không thêm menu, không di chuyển bảng nào.

**Kiểm thử** — Unity 6000.6.10f1 `-batchmode`, Play Mode `ValleyTrail.unity` trên bản sao cô lập (tên công ty/sản phẩm/bundle id riêng, HOME riêng, thư mục cài đặt và nhật ký trỏ vào sandbox). Hai lượt độc lập đều đạt 17/17 kiểm tra logic bằng phím ảo thật: N, M, Tab, N khi bản đồ mở, 1/2, W, R, H, C, J, G, =, O, 0. Nhật ký giữ nguyên hash; N không ghi tệp cài đặt. Độ rộng chữ của dòng H mới được đo bằng `CalcSize` với font runtime ở 720p/1080p, cả ba cỡ: luôn hẹp hơn dòng sẵn có “Uống / Lấy nước”.

**Giới hạn** — Chưa có ảnh chụp Play Mode. Trong batch mode, HUD IMGUI không được vẽ (0 lần OnGUI, `ScreenCapture` trả về null). Không chạy Editor có cửa sổ vì nó ghi EditorPrefs của tài khoản thật; màn hình AnyDesk 1600×900 cũng không chứa được bản build cửa sổ 1080p. Vì vậy chưa kiểm tra bằng hình: chồng bảng, cắt chữ khi vẽ, bản đồ nhỏ hiện lại sau khi đóng bản đồ lớn, và H gập/mở. Chưa thử bố cục bàn phím khác US.

### 2026-12-15 — ValleyTrail thành lòng chảo núi cao

Huy đã duyệt đưa bản đồ này vào main ngày 2026-12-15. Theo [đề xuất](../05-WorldDesign/ALPINE_CIRQUE_PROPOSAL.md), phương án B. Bố cục, dáng núi, đường hồ và texture đều do dự án tự tạo. Ảnh tham khảo chỉ dùng để định hướng phong cách; không lấy heightmap, đường viền hay texture nào từ đó.

- **Địa hình:** 512 × 512 m (trước là 200 × 200 m), heightmap 513, 6 lớp texture, đỉnh khoảng 190 m.
  - Thung lũng chữ U có lòng thung gợn sóng, vách hai bên chân thoải, càng lên càng dốc, có khe và gờ.
  - Lòng chảo hình móng ngựa mở về phía Nam, ôm một hồ băng màu ngọc. Bờ hồ là bãi sỏi.
  - Suối chảy từ hồ xuống dọc chân vách Đông. Tuyết chỉ phủ trên sống núi.
- **Tạo địa hình:** heightmap sinh bằng mã gồm noise sống núi có lệch miền, xói mòn nhiệt và giới hạn mềm cho đỉnh. Sau đó khoét suối và hồ, rồi san bãi và lối.
  - Độ cao của lối là trung bình trượt 25 m theo mặt cắt thung lũng.
  - Ở các khúc cua tay áo, mặt lối trộn độ cao mọi đoạn lân cận nên không còn bậc giữa hai nhánh.
- **Tuyến đi:** vẫn gồm trạm → ngã rẽ → đài ngắm → về trạm, với 3 checkpoint, hai lối, phím 1/2 và R như cũ.
  - Lối Thẳng (nâu) dài 358 m, leo zíc zắc lên bậc đá.
  - Lối Thoải (xanh) dài 635 m, theo 4 khúc cua tay áo dài.
  - Đài ngắm đặt trên gờ đá nhìn xuống hồ, cao hơn trạm 60,6 m (trước là 14 m).
- **Nước và nghỉ:**
  - Vùng lấy nước (F) chỉ có ở đoạn suối đang chảy và ở trạm. Hồ chỉ để ngắm, không lấy nước.
  - Khu trại dời tới chân đoạn zíc zắc, cạnh lối Thoải; vẫn là chỗ nghỉ (E) và vẫn có dấu trên bản đồ.
  - Nhật ký J không đổi.
- **Bề mặt:** khi đi ngoài lối, nhãn đọc theo lớp texture: Đồng cỏ, Sườn đá, Bãi sỏi, Tuyết. Hệ số tốc độ và gắng sức giữ nguyên.
- **Cảnh vật:**
  - 520 cây thông rải theo cụm dưới ranh giới cây 74 m.
  - Cụm đá ở bờ hồ và dưới vách, đá rải ven lối. Cỏ chỉ mọc gần lối và dưới 104 m.
  - Tầm nhìn camera tăng lên 900 m, sương mù 60–620 m.
- **Mã nguồn:** thêm `ValleyTrailLayout.cs`, nơi duy nhất giữ toạ độ trạm, ngã rẽ, đài, hai lối, suối, hồ và trại. Builder và runtime cùng đọc từ đây.
  - `Creek.shader` không còn ghi cứng đường suối cũ, và có thêm chế độ hồ.
  - Bản đồ lớn bao trọn suối và hồ, đường đồng mức cách 5 m.

**Kiểm thử** — Unity 6000.6.10f1, batch-mode Editor Play Mode trên bản sao cô lập, GPU Intel UHD 630 (Mac mini 2018). Builder chạy trên bản sao, mất 17 s. Lượt cuối đạt 26/26 kiểm tra, không có lỗi console.
- Kết nối gameplay:
  - 3 checkpoint.
  - Khu trại được bật vì vị trí trống.
  - 2 điểm nước trên bản đồ, cả hai nằm trong vùng F.
  - Điểm trại, trạm và đài đều là vùng nghỉ E.
  - Hồ không phải vùng F.
  - Bản đồ bao trọn hồ.
  - Có đủ nhãn Đồng cỏ, Sườn đá và Bãi sỏi.
- Đi bộ thật bằng phím W ảo, camera hướng theo waypoint. Cả hai lối đi đủ vòng, không kẹt, 0% thời gian ngoài lối, checkpoint đúng thứ tự; R đặt lại hành trình ở trạm.
  - Lối Thẳng: đi 2,2 phút, về 2,3 phút. Dốc dưới chân p50 13,8°, p99 19,6°, tối đa 24°.
  - Lối Thoải: đi 3,6 phút, về 3,9 phút. Dốc p50 6,1°, p99 13,6°, tối đa 17°.
- Lượt trước có điểm dốc 35–50° dài vài mét ở đỉnh các khúc cua tay áo. Đã sửa bằng cách trộn độ cao giữa các nhánh lối.
- Thời gian render 1080p, đo bằng `Camera.Render` + đọc lại 1 px, trung vị trong batch:
  - Cảnh cũ: 62–85 ms.
  - Cảnh mới: 75–96 ms, chậm hơn khoảng 10–20%.
  - Số tam giác cỏ tăng từ 147 nghìn lên 727 nghìn.
  - Đây không phải FPS thật trên bản build.
- Có 10 ảnh camera 3D và ảnh bản đồ địa hình. HUD không vẽ được trong batch nên không có ảnh HUD.

**Giới hạn** —
- Chưa đo FPS trên bản build độc lập ở Mac mini.
- Minimap thu nhỏ khoảng 2 lần vì vùng bản đồ rộng ra (189 × 438 m). `PrototypeFieldMap` không được sửa trong lượt này.
- **Cân bằng sinh tồn chưa chỉnh lại.** Nếu đi liên tục không nghỉ, thể lực về 0 sau khoảng 60 s trên lối Thẳng và 87 s trên lối Thoải. Đi hết vòng lối Thoải mà không lấy nước thì nước còn 0. Người chơi cần nghỉ (E), đi chậm hoặc lấy nước ở suối.
- Có thể lội vào mép hồ như với suối cũ.
- Vách núi dốc vẫn kéo giãn texture vì terrain URP không có chiếu triplanar.
- Chưa chạy GUI Editor và chưa xem HUD trên cảnh mới.
- Chạy Rebuild sẽ ghi đè `ValleyTrail.unity` và `ValleyTrailTerrain.asset`. 296 cây vẽ tay cũ sẽ mất.

### 2026-12-15 — ValleyTrail, nhớ cỡ HUD và nền HUD giữa các lần chơi trên PC

- Cỡ HUD (**- = 0**) và nền bảng (**O**) giờ được nhớ sau khi tắt game. Phím, các mức, ô thông báo, bảng H và giao diện giữ nguyên; không thêm menu, mức mới hay dải độ đục.
- Lưu **mức người chơi chọn**, không lưu cỡ đã bị co theo màn hình. Chọn **Lớn** ở 1080p rồi mở lại ở 720p, HUD vẫn là Lớn nhưng hiện khoảng 110% theo giới hạn vừa màn hình sẵn có; về lại 1080p thì trở lại 125%.
- **0** chỉ đặt lại cỡ và lưu việc đặt lại đó; nền bảng giữ nguyên.
- Tệp riêng `Settings/hud-preferences.json` dưới `Application.persistentDataPath` (JSON có `schemaVersion`, `hudSizePercent`, `panelOpacityPercent`), tách khỏi nhật ký J; không dùng PlayerPrefs. Ghi qua tệp tạm rồi thay thế.
- Chỉ ghi khi mức thật sự đổi. Không ghi lúc khởi động, lúc vẽ HUD, khi bấm ở mức biên, khi bấm 0 lúc đã ở mặc định, hay khi dùng phím khác.
- Lần đầu chạy, hoặc tệp hỏng, rỗng, quá 4 KB hay giá trị ngoài các mức: giá trị không hợp lệ dùng mặc định, giá trị hợp lệ còn lại vẫn được giữ. Tệp không bị ghi đè lúc tải; lần đổi mức kế tiếp mới ghi lại tệp sạch. Có cảnh báo (warning) trong console.
- Nếu không ghi được (thư mục chỉ đọc, đường dẫn bị chặn), lựa chọn vẫn áp dụng trong phiên, game chạy bình thường, console có cảnh báo. Chỉ bắt các lỗi lưu trữ đã biết (IO, quyền truy cập, đường dẫn), không nuốt lỗi khác.
- Nhật ký hành trình J không thay đổi.

**Kiểm thử** — Unity 6000.6.10f1, Play Mode `ValleyTrail.unity` trên bản sao cô lập. Thư mục cài đặt và nhật ký được trỏ vào sandbox qua `HudPreferencesStore.StorageRootOverride` và `PrototypeJournal.StorageRootOverride`. Năm tiến trình Unity độc lập dùng chung một thư mục cài đặt sandbox; lượt cuối đạt 67/67 kiểm tra (14 + 12 + 11 + 23 + 7).
- Lần 1, chưa có tệp: mặc định 100% + Đậm. Mở M/M+C/C/J/G và vẽ nhiều khung hình không tạo tệp. Phím thật **=** → Lớn, **O O** → Nhẹ, mỗi lần đổi ghi đúng một lần; **=** ở mức Lớn không ghi.
- Lần 2, khởi động ở 720p: Lớn vẫn được chọn, hiện 110%, nền Nhẹ, không ghi. Đổi Game View sang 1080p trong cùng tiến trình thì về 125%. Tệp vẫn ghi 125, không phải 110.
- Lần 3, khởi động ở 1080p: Lớn 125% + Nhẹ. Phím lối 1/2, H, M, C, J, G không ghi. **0** thật → 100% + Nhẹ và được lưu; bấm **0** lần nữa không ghi.
- Lần 4: mở lại vẫn là mặc định + Nhẹ; H gập/mở bình thường. Tải lại scene với tệp hỏng, rỗng, thiếu một giá trị, ngoài phạm vi, số âm, mảng JSON, quá cỡ: đều đúng như mô tả ở trên. Thư mục chỉ đọc và đường dẫn bị chặn: đổi mức vẫn có tác dụng, lưu thất bại an toàn, vẫn đi bộ được.
- Lần 5, tệp có cỡ sai và nền Vừa: cỡ mặc định, giữ Vừa.
- Ở mọi tổ hợp đã thử: không chồng bảng, không cắt chữ, không ra ngoài màn hình. Nhật ký sandbox giữ nguyên hash ở mọi lần. Ảnh chụp sau khi khởi động lại ở 720p và 1080p cùng góc đã được xem lại. Lỗi console duy nhất là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Chưa thử bản build độc lập, Windows, ổ đầy, hay nhiều phiên game chạy cùng lúc (lần ghi sau thắng). Ở cỡ Lớn (720p và 1080p), bảng H chỉ hiện tiêu đề theo luật vừa màn hình đã có, nên dòng “Cỡ HUD” chỉ thấy khi mở rộng được. Người chơi chưa được báo trên màn hình khi lưu thất bại, chỉ có cảnh báo trong console. Chưa có test tự động trong repo vì dự án chưa cài Unity Test Framework.

_Huy đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, độ đục nền bảng HUD trên PC

- Ba mức nền bảng: **Đậm 95%** (mặc định, đúng α 0,945 cũ), **Vừa 90%**, **Nhẹ 85%**. Phím **O** đổi vòng Đậm → Vừa → Nhẹ → Đậm, nên về mặc định sau tối đa hai lần nhấn. Mỗi lần nhấn, ô thông báo sẵn có hiện mức đang dùng, ví dụ “Nền HUD: Nhẹ 85% · O đổi tiếp, Đậm là mặc định”. Bảng **H** thêm dòng [O] “Nền HUD …”. Phím cỡ HUD (**- = 0**) và phím lối **1/2** giữ nguyên; **0** chỉ đặt lại cỡ.
- Chỉ alpha của nền chính các bảng (`PrototypeHud.Background`) thay đổi. Các bảng chịu ảnh hưởng: phần đệm và khe của dock, bảng H, gợi ý G, vỏ đồng hồ GPS, khung bản đồ M, dải sinh tồn, bảng C, nhật ký J, thẻ nhiệm vụ, thẻ hành trình và thẻ độ cao.
- Những phần giữ nguyên: chữ và biểu tượng, ô cảnh báo, phím, badge, rãnh thanh chỉ số, biểu đồ, mặt đồng hồ, minimap, địa hình và dấu trên bản đồ M, viền, vị trí, bố cục và gameplay. Không dùng GUI tint toàn cục.
- Sáu ô hành động được đặt trên một lớp bù cùng màu, có alpha 1 − 0,055/(1 − α), nên khi nền nhạt đi ô vẫn giữ đúng nền gốc. Ở mặc định không vẽ lớp này.
- Sàn 85% được đo trong Play Mode. Ẩn HUD, chụp cảnh ở 6 hướng sáng quanh trạm nghỉ, rồi vẽ nền tại đúng khung các bảng. Chữ mờ nhất còn 4,98:1 ở 85%, nhưng xuống 4,1:1 ở 80% và 1,4:1 ở 20%. Vì vậy bản này không hỗ trợ dải 20–100%. Mức nền chỉ giữ trong phiên.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode qua `ValleyTrail.unity` trên bản sao cô lập mới; nhật ký lưu trong sandbox. Lượt cuối đạt 102/102 kiểm tra; lượt baseline trên HEAD đạt 14/14.
- Mọi mức ở 1080p/720p, mở bằng phím thật **M**, **M+C**, **C**, **J**, **G**: bố cục trùng mặc định, không chồng bảng, không cắt chữ, dấu nghỉ và dấu nước vẫn có trên bản đồ M.
- Ở Vừa và Nhẹ, sáu ô hành động và canvas minimap giống mặc định từng pixel; khe của dock vẫn đổi theo mức.
- Cảnh báo khát thật ở mức Nhẹ, hướng nhìn sáng, 720p: ô cảnh báo giống Đậm từng pixel, tương phản đo được 11,2:1.
- Cỡ **Lớn** + Nhẹ không lỗi bố cục; **O** không đổi cỡ, lối, vị trí hay trạng thái các bảng.
- So mặc định với HEAD bằng ảnh cùng góc: dock, dải sinh tồn, gợi ý G và canvas minimap khác 0 px. Chỉ bảng H dài thêm một dòng.
- Ảnh đã được xem lại. Lỗi console duy nhất là lỗi `SearchDatabase` của Editor đã có từ trước.
- Lượt 1 (80/84, lộ nền dưới ô) và lượt 2 (98/102, chọn sai vùng minimap đang bị cảnh chuyển động lọt qua) được lưu riêng trong thư mục sandbox.

**Giới hạn** — Đây không phải chứng nhận khả năng tiếp cận. Chỉ đo một vị trí, ban ngày, 6 hướng; bỏ qua bóng chữ và chưa xét riêng chữ 10 px. Chưa thử ban đêm hay thời tiết khác, góc nhìn 1P, tỷ lệ màn hình khác 16:9, bàn phím không phải US, scene khác và bản build độc lập. Các lớp phím, badge và mặt đồng hồ (α 0,96–0,965) không được bù như sáu ô, nên đổi theo nền khoảng 3,5–4%.

_Huy đã duyệt ảnh Play Mode và đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, chọn cỡ HUD trên PC

- Ba mức cỡ HUD: **Nhỏ 75%**, **Mặc định 100%**, **Lớn 125%**. Phím **-** giảm, **=** (phím +) tăng, **0** về mặc định; numpad -, +, 0 cũng dùng được. Các phím này chưa dùng cho việc khác; **1/2** vẫn chọn lối. Bảng “Phím điều khiển” (**H**) thêm dòng [-][+][0] “Cỡ HUD 100%”. Mỗi lần đổi cỡ, ô thông báo sẵn có hiện mức đang áp dụng, ví dụ “Cỡ HUD: Lớn 125% · 0 về mặc định”. Không thêm bảng mới.
- Mức cỡ nhân với scale theo độ phân giải sẵn có, qua `PrototypeHud.Scale`. Mặc định dùng đúng `BaseScale` cũ. Tất cả bảng HUD, chữ và bản đồ M đổi cỡ theo; điểm neo, màu, độ mờ, phím, gameplay, bản đồ, scene và lưu nhật ký giữ nguyên.
- Giới hạn vừa màn hình được đo trong Play Mode. Mức **Lớn** tăng tới min(W/1400, H/864), giới hạn do cột phải khi lập lại hành trình và mở **C**: thẻ nhiệm vụ chồng lên bảng C ở scale 1,30 (1080p) và 0,874 (720p). Kết quả là 125% ở 1080p nhưng chỉ 110% ở 720p. Mức **Nhỏ** dừng ở scale 0,76; từ 0,70 trở xuống chữ bảng C bị cắt. Vì vậy ở 1080p mức Nhỏ là 76%, còn ở 720p bằng mặc định. Không có mức 150% vì scale 1,40–1,50 ở 1080p làm các bảng chồng nhau, lấn vào giữa màn hình và tràn ra ngoài.
- Cỡ HUD chỉ giữ trong phiên: giữ qua **R**, trở về mặc định khi khởi động lại. Không ghi PlayerPrefs hay tệp.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode qua `ValleyTrail.unity` trên bản sao cô lập mới, không có Library hay Temp cũ; nhật ký lưu trong sandbox. Lượt đo trên mã HEAD đạt 12/12 kiểm tra, lượt cuối đạt 230/230.
- Mọi mức × 1080p/720p, ở ba trạng thái: trước xuất phát, sau 3/3 (đi bộ thật, 182,91 m) và sau **R**. Mở bằng phím thật HUD thường, **M**, **M+C**, **C**, **J**, **G**. Không bảng nào chồng nhau, ra ngoài màn hình hay lấn vào vùng giữa 40%. Không chữ nào bị cắt. Dấu nghỉ, dấu nước và chú thích nằm trong bản đồ M.
- Đổi cỡ không làm đổi lối đã chọn, vị trí, M/C/J/G hay nước. **1/2** vẫn chọn lối ở mọi mức.
- So 36 trạng thái mặc định với HEAD: 271/276 khung trùng khít. 5 khung khác đều là bảng hướng dẫn, do thêm một dòng (1080p: mép trên lên 32 px; 720p: hàng 21 → 19 px).
- Ảnh 1080p (mặc định, nhỏ, lớn), 720p (mặc định, lớn) và 720p lớn sau 3/3 có bản đồ M đã được xem lại. Lỗi console duy nhất là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Ở 720p, Lớn chỉ 110% và Nhỏ không nhỏ hơn mặc định. Ở mức Lớn, bảng hướng dẫn tự thu gọn theo luật sẵn có nên không thấy dòng Cỡ HUD. Cách quay về vẫn hiện trong thông báo. Chưa so ảnh từng pixel với HEAD. Chưa thử nhấp chuột ở mức khác mặc định, bàn phím không phải US, tỷ lệ khác 16:9, góc nhìn 1P, scene khác và bản build độc lập. Chưa đo FPS.

_Huy đã duyệt ảnh Play Mode và đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, điểm lấy nước trên bản đồ lớn

- Bản đồ lớn (**M**) đánh dấu hai điểm lấy nước bằng giọt nước xanh nhạt, viền tối, không khung (16 px ở 1080p, 12 px ở 720p). Hình này khác dấu nghỉ vuông có lều, khác chấm mốc tròn và khác nét tuyến. Chân bản đồ thêm dòng “Lấy nước · F khi đến gần” ngay dưới dòng chỗ nghỉ. Hai nhãn đầy đủ không vừa một hàng ở 720p, nên dùng hai dòng thay vì rút gọn chữ; bảng cao thêm 20 px (15 px ở 720p). Không có cờ, khoảng cách hay mục tiêu mới.
- **Trạm nghỉ** — Điểm neo là tâm vùng nạp 8,5 m (`resolvedTrailhead`). Điểm này trùng chấm mốc trạm và vị trí xuất phát, nên giọt nước đặt cách 30 px về phía tây (23 px ở 720p), có đường dẫn về điểm neo. Hướng đặt được chọn cố định, tránh mốc, cờ, dấu nghỉ và tuyến; không đổi theo vị trí người chơi.
- **Suối** — Theo `IsAtWaterSource`, cả dải cách tim suối 6,5 m đều nạp được. Bản đồ chỉ đánh dấu một điểm tiếp cận, đặt đúng trên tim suối tại (44,40; −27,00). Điểm này được chọn là gần đường mòn nhất mà đường thẳng từ tuyến tới bờ trong dải nạp không có bậc dốc quá 35° (bộ điều khiển dừng ở 45°). Đường tiếp cận dài 24,76 m từ Lối thoải. Điểm gần tuyến nhất về hình học (z = 9,1) có bậc dốc 66,5° và nhân vật không xuống được, nên bị loại. Điểm neo được tính một lần khi nạp cảnh.
- `PrototypeFieldMap.AddWaterPoint` là tùy chọn, chỉ vẽ trên bản đồ lớn. Hai bán kính nạp được đặt tên `TrailheadWaterRadius` và `CreekWaterReach`, giá trị giữ nguyên. Phím **F**, luật nạp, dấu nghỉ, bản đồ nhỏ, mốc, nhật ký, scene và phím tắt giữ nguyên.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode qua `ValleyTrail.unity` trên bản sao cô lập mới, không có Library hay Temp cũ. Nhật ký lưu trong sandbox. Lượt cuối đạt 229/229 kiểm tra.
- Đổi ngược tọa độ cả hai dấu ra thế giới cho sai số 0,00 m. `IsAtWaterSource` đúng tại cả hai điểm neo.
- Phím **F** thật: ở trạm nạp đầy 3/3; cách trạm 7,79 m vẫn nạp được, 8,97 m thì chỉ uống. Đi bộ bằng W từ Lối thoải tới suối: cách tim 7,13 m chỉ uống, 6,18 m nạp đầy 3/3. Ở ghế khu trại không nạp được.
- Không dấu nào che mốc, cờ (kể cả khi cờ ở trạm sau 3/3), dấu nghỉ, người chơi hay tuyến. Ngoại lệ: ở suối với 720p, mũi tên người chơi cách điểm neo 17,5 px nên vẽ đè lên giọt nước.
- Phím **1/2** không làm dấu đổi chỗ. Canvas bản đồ nhỏ giống nhau từng pixel dù có hay không có điểm nước, đo tại trạm và tại suối.
- **M** cùng **C** không chồng nhau; **J** vẫn loại trừ với **M**. Đi đủ vòng 3/3 hoàn thành một lần.
- Ảnh 1080p và 720p đã được xem lại. Lỗi duy nhất trên console là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Chưa thử nạp ở các đoạn suối khác. Theo mã, cả dải ven suối nạp được, nhưng bản đồ chỉ đánh dấu một điểm. Ngưỡng 35° chỉ xét độ cao địa hình theo đường thẳng, không xét collider; đo độc lập bước 0,25 m cho 35,2°. Ở 720p giọt nước chỉ 12 px. Trong ảnh suối 1080p, cảnh 3D bị một cây che gần hết. Chưa thử góc nhìn 1P, tỷ lệ màn hình khác 16:9, bản build độc lập. Chưa đo FPS.

_Huy đã duyệt ảnh Play Mode và đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, đánh dấu ghế nghỉ khu trại trên bản đồ lớn

- Bản đồ lớn (**M**) có dấu vuông nhỏ màu xanh lục lam đậm, viền kem, bên trong là hình lều giống ô **E**. Dấu đặt đúng tâm vùng nghỉ của ghế khu trại. Chân bản đồ có thêm dòng chú thích “Chỗ nghỉ · E khi đến gần”, nằm giữa hàng màu tuyến và dòng mốc. Đây không phải waypoint hay mốc: không cờ, không khoảng cách, không đổi mục tiêu.
- Vị trí lấy từ `ValleyCampsite.RestCenter`, cùng nguồn với `IsInRestArea` mà phím **E** dùng. Dấu chỉ được đặt khi trại thật sự được dựng, qua `PrototypeFieldMap.SetRestSpot` (tùy chọn, các cảnh khác không bị ảnh hưởng). Dấu dùng phép chiếu `Project`/`mapBounds` có sẵn. Dấu vẽ sau tuyến, trước chấm mốc, cờ và mũi tên người chơi. Kích thước 15 px ở 1080p, 12 px ở 720p. Dấu giữ nguyên khi chọn **1** hoặc **2**.
- Bảng bản đồ cao thêm một dòng chữ (20 px ở 1080p). Bản đồ nhỏ, GPS, sinh tồn, tuyến, mốc, nhật ký, scene và phím tắt giữ nguyên. Thêm vài property chỉ đọc (`FullMapCanvasRect`, `FullMapRestMarkerRect`…) phục vụ kiểm thử.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode qua `ValleyTrail.unity` trên bản sao cô lập mới, không có Library hay Temp cũ. Nhật ký lưu trong sandbox. Lượt cuối đạt 195/195 kiểm tra. Đổi ngược tọa độ dấu ra thế giới cho sai số 0,000 m so với tâm vùng nghỉ; ghế thật cách 0,45 m. Đi bộ theo Lối thoải, đứng trên tuyến cách trại 7,38 m: HUD báo “Ghế gần”, khoảng cách người chơi tới dấu trên bản đồ cũng là 7,38 m. Tại ghế: HUD báo “Ghế · E”, người chơi cách dấu 0,15 m, **E** nghỉ và đứng dậy đúng. Dấu cách Lối thoải 17,3 px và Lối dốc 49,6 px ở 1080p (11,5 và 35,5 px ở 720p), không chạm chấm mốc hay cờ. Khi tạm dừng thời gian, canvas bản đồ nhỏ giống nhau từng pixel dù có hay không có dấu, đo cạnh trại và tại ghế. **J** vẫn loại trừ với **M**. **M** và **C** vẫn mở cùng lúc như trước và không chồng nhau ở cả hai độ phân giải. Chữ không bị cắt. Đi đủ vòng 3/3 (Lối thoải đi, Lối dốc về) hoàn thành một lần. Ảnh 1080p và 720p đã được xem lại. Lỗi duy nhất trên console là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Ở 720p dấu chỉ 12 px, hình lều bên trong khoảng 8 px. Tại ghế, mũi tên người chơi che gần hết dấu. Chưa thử **E** khi bản đồ đang mở, góc nhìn 1P, tỷ lệ màn hình khác 16:9 và bản build độc lập. Chưa đo FPS.

_Huy đã duyệt ảnh Play Mode và đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, so sánh hai lối tại trạm nghỉ

- Khi còn ở trạm nghỉ và chưa xuất phát, bảng nhiệm vụ hiện hai hàng gọn: **[1] Lối dốc** và **[2] Lối thoải**. Mỗi hàng có ba cột **Dài**, **TB** và **Max**. Dòng chú thích “Một chiều · dốc sau ngã rẽ, Max theo 10 m” giải thích các cột. Hàng này thay hai dòng cũ “[1] Lối dốc · [2] Lối thoải” và “WASD Di chuyển · Chuột phải Xoay”; bảng hướng dẫn phím ngay bên dưới vẫn có hai thao tác này.
- Số liệu được tính một lần từ điểm tuyến đã cache (`fieldMap.DirectTrail`, `GentleTrail`), dùng cùng bộ lấy độ cao với biểu đồ độ cao. **Dài** là chiều dài ngang một chiều từ trạm tới đài. **TB** là chênh cao chia chiều dài ngang của nhánh riêng sau ngã rẽ, tính bằng %. **Max** là độ dốc lên lớn nhất trên đoạn 10 m của nhánh này, lấy mẫu mỗi 1 m. Đoạn trạm–ngã rẽ dùng chung nên không tính vào độ dốc. Không hiện tổng chênh cao vì hai lối như nhau. Không có sao độ khó hay ước lượng thời gian. Giá trị hiện tại: Lối dốc 70 m · 25% · 39%; Lối thoải 114 m · 14% · 19%.
- Lối đang chọn được tô viền màu nhấn. Khi chưa chọn thì không tô lối nào. Chọn lối vẫn dùng phím **1/2** như cũ, chưa có thao tác nhấp chuột. Biểu đồ độ cao và bản đồ đổi theo lựa chọn như trước. Hai hàng ẩn khi xuất phát và hiện lại sau **R**. Mốc, nhật ký, GPS, bản đồ nhỏ, di chuyển, sinh tồn và phím tắt giữ nguyên.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode qua `ValleyTrail.unity` trên bản sao cô lập mới. Lượt cuối đạt 51/51 kiểm tra. Phép tính độc lập dùng waypoint trong scene và `Terrain.SampleHeight`, bước 0,25 m. Kết quả khớp số trong game: Lối dốc 70,468 m, TB 24,78%, Max 38,76%; Lối thoải 114,310 m, TB 13,73%, Max 19,44%. Phím **1/2** thật đổi ô được tô, biểu đồ độ cao và bản đồ cùng lúc. Chọn lối không làm hành trình bắt đầu. Sau khi rời trạm, hai hàng biến mất và phím **2** không đổi lựa chọn. Nhấn **R** thì hai hàng hiện lại và lựa chọn bị xóa. Thử chọn lối thoải nhưng đi lối dốc cả hai chiều: nhật ký trong sandbox ghi “Direct / Direct”. Ở 1080p và 720p, các bảng không chồng nhau, kể cả khi mở **M**, **J**, **C**. Chữ không tràn hoặc xuống dòng; ở lượt thử trước, bước kiểm tra chặt hơn đã phát hiện tiêu đề cột và chú thích bị tràn và đã sửa. Ảnh chụp đã được xem lại. Lỗi duy nhất trên console là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Ở 720p, sau khi hoàn thành một chuyến, bảng nhiệm vụ có thêm dòng kết quả cũ nên hướng dẫn phím tự thu gọn còn tiêu đề. Đã đo được trạng thái này. Theo tính toán, trước thay đổi hướng dẫn vẫn vừa mở ở mức sát giới hạn; chưa đo lại bản cũ. Lúc chưa chọn lối, biểu đồ độ cao hiện Lối dốc theo mặc định có sẵn nhưng không lối nào được tô. Ở 720p, chú thích dùng chữ 10 px. Max lấy mẫu mỗi 1 m; phép tính độc lập bước 0,25 m cho cùng kết quả tới 0,01 điểm %, nhưng chưa chứng minh mọi địa hình đều như vậy. Chưa thử bản build độc lập.

_Huy đã duyệt ảnh Play Mode và đồng ý push ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, nhật ký hành trình v0

- Phím **J** mở và đóng bảng “Nhật ký hành trình” ở cột phải, ngay dưới bảng nhiệm vụ. Bảng ghi một chuyến duy nhất là chuyến khứ hồi hợp lệ gần nhất, gồm lối đi và lối về thực tế, tổng quãng đường, tổng thời gian và 3/3 mốc. Lần chạy đầu tiên hiện “Chưa có chuyến nào được ghi”. Bảng không tự mở khi vào game.
- Lối đi và lối về lấy từ `OutboundTrail` và `ReturnTrail` tại thời điểm `JourneyCompleted`, không lấy lựa chọn 1/2 hiện tại. Bản ghi chỉ được tạo từ tín hiệu hoàn thành 3/3 theo thứ tự. Đi dở, đi tắt bỏ ngã rẽ hoặc quay lại trạm lần nữa đều không ghi. Mỗi lần hoàn thành chỉ được ghi một lần.
- `ExpeditionJournalStore` lưu tệp JSON nhỏ có số phiên bản tại `Application.persistentDataPath/Journal/expedition-journal.json`. Tệp không chứa đường dẫn hay dữ liệu cá nhân. Hệ thống ghi qua tệp tạm rồi thay thế. Tệp hỏng, khác phiên bản hoặc quá lớn được báo “Không đọc được nhật ký đã lưu” và giữ nguyên khi tải. Khi có chuyến hợp lệ mới, tệp cũ được giữ thành `expedition-journal.unreadable-N.json` trước khi ghi bản mới. `PrototypeJournal.StorageRootOverride` chỉ dùng cho test.
- Bảng **J** không chồng với **M** hoặc **C**: mở bảng này thì bảng kia đóng. Khi nhật ký mở, đồng hồ GPS, gợi ý **G** và bảng hướng dẫn tạm ẩn. Hướng dẫn phím thêm dòng “J Nhật ký”. Dòng cuối bảng hoàn thành đổi thành “R chuyến mới · J xem nhật ký”. **R**, hai lối, di chuyển, sinh tồn, mốc, bản đồ, GPS và khu trại giữ nguyên.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode với `ValleyTrail.unity` trên bản sao cô lập mới, thư mục lưu đặt trong sandbox. Tiến trình A đạt 81/81 kiểm tra. Lần đầu mở game, nhật ký trống. Phím **J** thật phối hợp đúng với M, C và G. Đi dở 1/3 và 2/3 rồi nhấn R, cũng như đi tắt bằng cách đặt nhân vật trực tiếp lên đài, đều không ghi. Chuyến đầu chọn lối dốc nhưng đi lối thoải rồi về lối dốc (182,07 m, 50,30 s) được ghi “Lối thoải / Lối dốc”. Quay lại trạm lần nữa và phát lại tín hiệu hoàn thành không làm đổi tệp. Chuyến thứ hai đi lối dốc cả hai lượt (137,52 m, 40,11 s) thay bản ghi. Tiến trình B là một tiến trình Unity độc lập, đạt 49/49 kiểm tra. Tệp giữ nguyên từng byte và bản ghi được khôi phục. Chín dạng dữ liệu hỏng hoặc không hỗ trợ không gây ngoại lệ và không bị ghi đè. Nạp lại scene với tệp hỏng hoặc thiếu đều chạy đúng. Ở 1080p và 720p, các bảng không chồng nhau và chữ tiếng Việt không bị cắt. Lỗi duy nhất trên console là lỗi `SearchDatabase` của Editor đã có từ trước.

**Giới hạn** — Chỉ giữ một chuyến, không lưu ngày giờ. Phép thử đi tắt đặt nhân vật trực tiếp, không đi bộ tới. Ở 720p, chữ nhỏ nhất của bảng là 11 px. Khi bảng nhiệm vụ có hai dòng kết quả cũ, hướng dẫn phím ở 720p chỉ còn hàng cao khoảng 18 px. Kết quả này tính theo công thức, chưa đo; bảng đã tự thu gọn như vậy từ trước. Chưa thử bản build độc lập và trường hợp ổ đĩa đầy hoặc không có quyền ghi.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, gợi ý trại trên ô E và trả lại thứ tự cảnh báo

- Gợi ý khu trại rời khỏi ô cảnh báo. Ô cảnh báo trở lại đúng thứ tự cũ: thông báo vừa thao tác, kiệt sức, khát, ngoài đường mòn, gần nguồn nước. Gợi ý trại chuyển thành một nhãn nhỏ trên mép trên của dock, ngay trên ô **E** của thanh phím, không rộng quá ô.
- Nhãn có ba trạng thái. Đứng cách ghế không quá 10 m và nhìn thấy ghế thì hiện “Ghế gần”. Đứng trong vùng nghỉ thì hiện “Ghế · E” với viền màu nhấn. Khi đang nghỉ tại ghế thì hiện “Đang nghỉ”, và nhãn vẫn hiện khi ô cảnh báo bị chiếm bởi cảnh báo khác hoặc thông báo đã tắt.
- `PrototypeSurvival.CurrentPlaceCue` thay cho chuỗi gợi ý trong ô cảnh báo. Phím **E**, vùng nhấp chuột của ô, thông báo xác nhận, mức hồi sức, bán kính và hình học trại, tuyến, nạp nước, scene và camera giữ nguyên.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode với `ValleyTrail.unity` trên bản sao sạch mới. Lượt cuối đạt 60/60 kiểm tra, không có lỗi console mới. Khi đến gần trại trong lúc kiệt sức, ảnh 1080p và 720p cho thấy cảnh báo kiệt sức và nhãn “Ghế gần” hiển thị cùng lúc. Tại ghế, nhãn “Ghế · E” giữ nguyên trong khi ô cảnh báo lần lượt hiện kiệt sức, khát và ngoài đường mòn. Kiệt sức vẫn được ưu tiên hơn khát. Nhấn phím **E** và nhấp chuột vào giữa ô E đều bật và tắt nghỉ. Nhấp vào nhãn, phía trên vùng của ô, không có tác dụng. Đang nghỉ mà nhấn **W** vẫn dừng nghỉ. Ở 1080p và 720p, nhãn và ô cảnh báo không chồng lên bảng HUD hay các ô khác, chữ tiếng Việt không bị cắt. Hồi sức ở trại (58,30 / 37,45 / 79,96) và ven đường (43,95 / 48,72) khớp lượt trước. Ở ven đường, cách trại 18,46 m, không có nhãn.

**Giới hạn** — Nhãn ở 720p nhỏ, cao 15 px. Thông báo vừa thao tác vẫn được ưu tiên hơn cảnh báo trong 3,5 giây như trước. Sau khi nhấn **W** để dừng nghỉ, dòng “Đang nghỉ tại ghế…” có thể còn hiện tới 3,5 giây; hành vi này có từ trước. Chỉ số đầu được đặt bằng mã chỉ dùng trong test. Chưa thử bản build độc lập và tỷ lệ màn hình khác. Lỗi `SearchDatabase` của Editor đã có từ trước.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, nghỉ tại ghế khu trại

- Khoảng đất trước ghế gỗ trở thành điểm nghỉ. Vùng nghỉ là hình tròn bán kính 1,3 m, tính từ hằng số bố cục trại `Site`, `DoorYaw` và vị trí ghế, không gồm phần lều. Vùng cách tim lối thoải 6,17 m, cách lối dốc 14,62 m, cách tim suối 36,74 m. `ValleyTrailCourse.IsAtRestSpot` thêm vùng này. Phím **E** và mức hồi sức giữ nguyên như ở trạm nghỉ và đài ngắm cảnh. Hệ số nước, vùng lấy nước, mốc, tuyến và collider giữ nguyên.
- Gợi ý dùng lại ô cảnh báo sẵn có phía trên thanh sinh tồn, không thêm khối HUD mới. Khi cách vùng nghỉ không quá 10 m và có tầm nhìn thẳng tới ghế, ô hiển thị “Ghế nghỉ ở khu trại gần đây (E tại ghế)”. Khi đứng trong vùng nghỉ, ô hiển thị “Ghế khu trại: nhấn E để nghỉ”. Nhấn **E** để xác nhận “Đang nghỉ tại ghế khu trại, hồi sức nhanh”. Ở trạm nghỉ, đài ngắm cảnh và ven đường, nội dung thông báo giữ nguyên. Gợi ý ẩn khi đang nghỉ. `PrototypeSurvival.SetPlaceHints` là tùy chọn, các cảnh khác không bị ảnh hưởng.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode với `ValleyTrail.unity` ở Game View 1920×1080, trên bản sao cô lập sạch. Lượt cuối đạt 61/61 kiểm tra, không có lỗi console mới. Đi bằng phím ngang trại trên hai đoạn `Gentle_05`–`07`. Gợi ý hiện ở khoảng cách 7,39–9,97 m, không lần nào bật vùng nghỉ trên đường mòn. **E** vào và ra khỏi trạng thái nghỉ đúng. Đang nghỉ mà nhấn **W** thì dừng nghỉ và đi tiếp như trước. Nhấn **F** ở trại chỉ uống, không nạp nước. Với cùng chỉ số đầu (thể lực 5, mệt mỏi 60, nước 80) và 2 giây mô phỏng, trại đạt +53,30 thể lực và −22,55 mệt mỏi. Ven đường, cách trại 18,46 m, đạt +38,95 và −11,28. Mức hao nước khi nghỉ bằng nhau. Đài ngắm cảnh và trạm nghỉ hồi sức bằng trại. Vòng 3/3 mốc hoàn thành một lần, collider giữ 17.

**Giới hạn** — Chưa có động tác ngồi, nhân vật đứng tại chỗ khi nghỉ. Gợi ý thay chỗ cảnh báo “Sắp kiệt sức” và “Ngoài đường mòn” khi ở gần trại. Kiểm tra tầm nhìn chỉ xét collider; trại và cây không có collider nên không che gợi ý. Chỉ số đầu được đặt bằng mã chỉ dùng trong test. Chưa đo FPS, chưa thử bản build độc lập. Lỗi `SearchDatabase` của Editor đã có từ trước và vẫn xuất hiện.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, khoảng trống cắm trại bên lối thoải

- `ValleyCampsite` dựng một điểm dừng nhỏ trên vai đất bằng phía nam đoạn `Gentle_06`–`Gentle_07`, tâm lều tại `(13.0, 28.1)`. Vị trí chọn theo heightmap và waypoint thật: chênh cao dưới lều khoảng 0,33 m, cách thân thông gần nhất 4,2 m, cách tim suối hơn 37 m. Các bộ phận gồm lều chữ A màu ô liu (cao 1,31 m tính cả đầu cột), cột nhôm chữ V hai đầu, dây néo và cọc, cửa nửa mở có cuộn vạt. Bên cạnh có ghế gỗ bổ đôi trên hai gốc, túi đồ, cuộn đệm màu đất son và vài hòn đá. Tổng cộng 3 mesh với 672 tam giác. Mesh tạo một lần khi nạp cảnh và giữ `UploadMeshData(true)`.
- Shader `Trekking/Camp Prop` và `CampProp.mat` dùng màu đỉnh. Texture vỏ cây và đá lấy lại từ asset CC0 đã ghi trong danh mục, không thêm asset bên ngoài. `ValleyMeadow` nhận tùy chọn bỏ cỏ trong khoảng trống trại và vẫn rút đủ số ngẫu nhiên, nên cỏ ở các vùng khác giữ nguyên.
- Trại chỉ để hiển thị. Không có collider, trigger, POI bản đồ, vùng nghỉ hay vùng lấy nước. Tuyến, mốc, địa hình, nước, HUD, input và sinh tồn giữ nguyên. Builder chỉ nạp `CampProp.mat` sẵn có, không tạo lại vật liệu. Scene thêm đúng một tham chiếu `campMaterial`.

**Kiểm thử** — Chạy Unity 6000.6.10f1 Play Mode với `Assets/Scenes/ValleyTrail.unity` ở Game View 1920×1080, trên bản sao cô lập. Lượt sau sửa đạt 58/58 kiểm tra, baseline cùng harness đạt 48/48, cả hai không có lỗi console mới. Lộ trình đi bằng input: chọn lối thoải bằng **2**, qua ngã rẽ (1/3), đi 3P, nhấn **V** sang 1P để đi ngang trại, nhấn **V** về 3P, lên đài ngắm cảnh (2/3), rồi về trạm theo lối dốc (3/3). Quãng đường 112,63 m, khứ hồi 183,05 m, khớp baseline. Đo trên chính hình học do generator tạo, trại cách tim lối thoải 5,30 m, cách lối dốc 11,13 m và cách tim suối 37,60 m. Đứng cạnh trại, nhấn **F** chỉ uống một ngụm, không nạp nước. Ở bờ suối, **F** vẫn nạp đầy tại 6,1 m. Collider giữ 17, cảnh vẫn một camera. Camera 3P/1P không giật, khoảng cách 3P từ 4,49 đến 4,58 m ở cả hai lượt. Có 5 cặp ảnh trước và sau ở cùng vị trí, gồm 2 khung rõ tại trại.

**Giới hạn** — Lều và ghế không có collider nên nhân vật có thể đi xuyên qua nếu rời tuyến. Shadow pass của shader dùng lại `Lit/ShadowCaster`. Chưa đo FPS hoặc thời gian GPU, chưa thử bản build độc lập. Lỗi `SearchDatabase` của Editor đã có từ trước, xuất hiện ở cả hai lượt và được ghi riêng.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, mặt suối và bờ đá

- Giữ nguyên mesh mặt nước và địa hình. Shader URP tạo hai lớp gợn trôi xuôi dòng theo chiều giảm Z. Nước trong hơn ở rìa nông, có vệt bọt gần đá và phản chiếu nhẹ từ ảnh nền trời Alps sẵn có. Cảnh vẫn dùng một camera.
- `ValleyCreekBanks` tạo sỏi, cụm đá và cỏ theo từng đoạn 20 m khi nạp cảnh. Đá dùng lại texture Marble Cliff 02 và Rocky Trail đã ghi nguồn trong danh mục asset. Cỏ dùng vật liệu Meadow. Đá và cỏ chỉ để hiển thị, không có collider riêng.
- Chạy `python3 ArtSource/generate_creek_flow.py` để tạo lại `CreekFlow.png` 256×256 trong thư mục tạm mới. Kênh RG lưu độ dốc, kênh B điều biến vệt nước. Import dạng dữ liệu tuyến tính, lặp, bật mipmap. Trình tạo cảnh dùng lại vật liệu suối và gắn vật liệu bờ như trong scene đã lưu.

**Kiểm thử** — Unity 6000.6.10f1 Play Mode mở `Assets/Scenes/ValleyTrail.unity` trên bản sao cô lập. Lượt cuối đạt 58/58 kiểm tra. Đã đi từ ngã rẽ theo lối thoải tới suối và lên bờ tây nam. Phím **F** không nạp ở cách tim suối 6,81 m và nạp đầy ở 6,18 m. Mở và đóng **M** giữ nguyên tuyến và mốc. Đã đổi góc nhìn bằng **V** và đối chiếu ảnh Game View 1920×1080 trước và sau ở cùng vị trí. Hai tuyến, địa hình và 17 collider giữ nguyên.

**Giới hạn** — Unity Editor báo `ArgumentOutOfRangeException` trong `SearchDatabase` cả trước và sau khi sửa. Báo cáo cuối ghi riêng lỗi này và không phát hiện lỗi mới. Đá sát mép nước có thể che chân khi đi xuyên qua cụm đá. Chưa đo hiệu năng GPU hoặc thử bản build độc lập.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — ValleyTrail, HUD tiếng Việt trên PC

Dùng hình tham chiếu trang 9 GDD làm cơ sở sắp xếp thông tin. Giữ nguyên cảnh, camera, điều khiển di chuyển, luật sinh tồn, dữ liệu hành trình và cơ chế lưu hiện có.

- Cột trái hiển thị tên khu vực, bề mặt đang đứng, quãng đường và thời gian hành trình. Bản đồ nhỏ ở khoảng 57% chiều cao màn hình, hướng Bắc lên trên. Lớp địa hình tạo một lần từ độ cao thật, có bóng sườn núi, đường đồng mức, tuyến chấm vàng, cờ và mũi tên nhân vật. Mở bản đồ lớn bằng **M** sẽ ẩn hai khối này.
- Cột phải tách tên tuyến, chênh cao so với trạm và độ dốc khỏi danh sách nhiệm vụ. Biểu đồ lấy mẫu theo tuyến, dùng cùng mốc chân nhân vật với GPS. Danh sách phân biệt mốc đã qua, mốc hiện tại và mốc còn lại. Dùng **H** hoặc nhấp tiêu đề để thu gọn và mở hướng dẫn. Bảng hướng dẫn tạm ẩn khi mở **M**, **G** hoặc **C**.
- Sáu ô **M**, **R**, **V**, **E**, **F**, **C** có hình minh họa riêng tạo bằng mã trong `PrototypeGearIcons.cs`, có phản hồi khi nhấn và hiển thị số ngụm nước còn lại. Thanh sinh tồn và cảnh báo đặt cùng cụm dưới màn hình. La bàn giữ dấu mục tiêu bên trong dải hướng khi mục tiêu ở ngoài góc hiển thị.
- Không thêm dữ liệu mô phỏng tổ đội, chat, thời tiết hay kho đồ. Cảnh 3D vẫn dùng ánh sáng, địa hình, nhân vật và thực vật của bản hiện tại.

**Kiểm thử** — Unity 6000.6.10f1 mở trực tiếp `Assets/Scenes/ValleyTrail.unity` trong bản sao `HudProject`. Đạt 435/435 kiểm tra ở lượt cuối. Đã chạy Game View 1920×1080 và 1280×720 với HUD thường, GPS, bản đồ lớn và bảng tình trạng. Kiểm tra vùng trung tâm, giao nhau giữa các bảng, kích thước chữ, thu mở hướng dẫn, sáu nút chuột, đổi góc nhìn, chọn lối 1/2, thông báo nghỉ và hoàn thành vòng 3 mốc rồi đặt lại. GPS và biểu đồ cùng ghi +1,84 m ở vị trí thử giữa dốc. Không đổi số camera, bản đồ địa hình chỉ tạo một lần.

Ảnh Play Mode đã gửi để duyệt; báo cáo kiểm thử lưu riêng ngoài kho. Dùng cùng góc quay như lần trước, vị trí dừng lệch dưới một bước do nhân vật đi bằng input. Chưa thử bản build độc lập, màn hình dọc, riêng scene `MovementPrototype` hoặc mọi tình huống cảnh báo.

_Đã được Product Owner duyệt ngày 2026-12-15._

### 2026-12-15 — Ghi chú kiểm thử & bàn giao cho Codex (ValleyTrail toggleable PC GPS Watch)

- **Phạm vi triển khai**: Bổ sung đồng hồ GPS dạng HUD bật/tắt gọn nhẹ cho PC `ValleyTrail` (chưa làm prop 3D trên cổ tay), vỏ xanh thông đậm có tai dây/nút bên hông, chữ kem và điểm nhấn hổ phách; mặc định ẩn, chỉ hiện gợi ý gọn `G Đồng hồ GPS` góc trên-phải. Giữ nguyên hoàn toàn minimap đã duyệt (`PrototypeFieldMap.cs`), các module HUD khác, input, movement, art, scene và logic mốc.
- **Thay đổi mã nguồn**:
  - `Game/Assets/Scripts/PrototypeGpsWatch.cs` (+ `.meta`): Phím `G` (đã xác nhận chưa gán và có kiểm tra chống trùng phím) bật/tắt theo cạnh nhấn `wasPressedThisFrame` (giữ phím không lặp). Hiển thị hướng quay thực & phương vị (`walker.FacingForward`, đúng cả TPS không theo camera yaw lẫn FPS), chênh cao tương đối so với trạm nghỉ (`Chênh cao (so với trạm)`, không dùng mực nước biển), tên mốc kế tiếp và khoảng cách đường thẳng ngang (`Chim bay (ngang)`) đọc read-only từ `PrototypeFieldMap`/`PrototypeRoute`; khi hoàn thành hiển thị `Đã hoàn thành` / `Đã về trạm nghỉ` không còn khoảng cách cũ; `R` (`walker.Respawned`) đặt đồng hồ về tắt. Tách biệt trạng thái bật (`IsToggledOn`) và tạm ẩn (`IsSuppressed` khi mở bản đồ lớn `M` hoặc bảng tình trạng `C`), tự khôi phục đúng trạng thái bật khi đóng hai bảng đó. Chỉ dùng dữ liệu trong game (không dùng GPS thiết bị, không bịa pin/nhịp tim).
  - `Game/Assets/Scripts/ValleyTrailCourse.cs`: Khởi tạo và gắn `PrototypeGpsWatch` với `resolvedTrailhead.y` (+3 dòng).
- **Kiểm thử Unity `6000.6.10f1` Play Mode (bản sao dự án cô lập)**: Đạt `80/80` assertions (`0` lỗi): mặc định tắt + gợi ý `G`; nhấn/giữ `G` 10 khung không lặp; không ảnh hưởng `WASD`/`M`/`C`/`V`/`R`; tạm ẩn khi mở `M`/`C` và tự hiện lại khi đóng; hướng TPS (`0° B`, xoay camera `+130°` giữ nguyên `0° B`, đi Đông `90° Đ`) và FPS (`180° N`, `270° T`); chênh cao (`0.00 m` → `+1.77 m` → `+13.99 m` → `+0.01 m`) & cự ly ngang (`16.0 m` → `43.3 m` → `65.5 m` → xóa khi hoàn thành); `R` tắt đồng hồ; layout sạch không chồng lấn & `textClipped = False` ở cả `1280x720` (`228x208`, `136x26`) và `1920x1080` (`228x208`, `136x26`). Đã chụp cặp ảnh `1920x1080` ON/OFF tại cùng vị trí sau warm-up shader (`0.000%` cyan placeholder) cùng `gps_watch_test_report.txt`.
- **Phạm vi còn lại & bàn giao cho Codex**: Các phần ngoài phạm vi: prop đồng hồ 3D, pin/nhịp tim, inventory, thiết kế lại HUD khác, package mới, build phát hành; `MovementPrototype.unity` không gắn đồng hồ GPS (đúng phạm vi `ValleyTrail`). Lưu ý đã kiểm tra bấm `G` khi đang mở gameplay thường, chưa chạy kịch bản riêng nhấn `G` trong lúc đang bị tạm ẩn bởi `M`/`C` (theo code vẫn đảo `IsToggledOn` và giữ `IsVisible = false` cho đến khi đóng `M`/`C`).

_Product Owner đã duyệt đồng hồ GPS và yêu cầu push ngày 2026-12-15._

### 2026-12-15 — Ghi chú kiểm thử & bàn giao cho Codex (GDD v1 Mục 08 & 12 — In-game PC Minimap)

- **Tiêu chí GDD v1 triển khai**: Triển khai duy nhất PC minimap trong game đặt góc dưới-trái ngay phía trên dãy phím tắt (`ButtonTop`), theo bảng màu xanh thông đậm (`MinimapBg`), chữ/UI kem (`CreamText`) và điểm mục tiêu màu hổ phách (`PrototypeHud.Accent`), nhãn tiếng Việt gọn rõ (`Bản đồ`, `[M]`, `Bắc ↑`, mục tiêu mốc kế tiếp `Ngã rẽ` → `Đài ngắm cảnh` → `Về trạm nghỉ` → `Hoàn thành`). Tái sử dụng trực tiếp `mapBounds`, texture địa hình cache `reliefMap`, 2 tuyến `Direct`/`Gentle`, POI và trạng thái mốc read-only của `PrototypeRoute`; không thêm camera phụ, không tạo texture theo khung hình.
- **Thay đổi mã nguồn (giữ nguyên HUD khác, input, movement, art, scene, render pipeline và logic mốc)**:
  - `Game/Assets/Scripts/PrototypeWalker.cs`: Bổ sung property read-only `FacingForward` trả về hướng quay thực của nhân vật trên địa hình (`visual.transform.forward` trong TPS thay vì camera yaw; fallback về `orbitCamera.Heading` trong FPS).
  - `Game/Assets/Scripts/PrototypeFieldMap.cs`: Bổ sung vẽ minimap north-up nhỏ gọn góc dưới-trái khi bản đồ lớn `M` đóng, tự ẩn khi `IsOpen == true` để tránh trùng bản đồ và chồng lên bảng sinh tồn góc dưới-trái; hiển thị cả 2 tuyến, `Bắc ↑`, vị trí & mũi tên hướng nhân vật theo `FacingForward`, beacon hổ phách cho mốc kế tiếp (tự xóa khi hoàn thành và khôi phục khi nhấn `R`), cùng các property read-only phục vụ kiểm thử. Cập nhật luôn mũi tên hướng của bản đồ lớn `M` dùng chung `FacingForward`.
- **Kiểm thử Unity `6000.6.10f1` Play Mode (bản sao dự án cô lập)**: Đạt `54/54` assertions (`0` lỗi): `cameras = 1`, `ReliefTextureBuildCount = 1`; kích thước & độ hở đo thực tế tại `1280x720` (`panel 189x239`, `canvas 173x179`, `belowRoute=227px`, `aboveKeyHints=12px`, `leftOfSurvival=779px`, `textClipped=False`) và `1920x1080` (`panel 240x291`, `canvas 224x231`, `belowRoute=535px`, `aboveKeyHints=12px`, `leftOfSurvival=1368px`, `textClipped=False`); xoay camera TPS `+125°` không làm lệch mũi tên (`dot=1.0000`), đi Bắc/Đông/Nam đúng chiều north-up; cập nhật mốc `Ngã rẽ → Đài ngắm cảnh → Về trạm nghỉ → Hoàn thành (xóa marker) → R (khôi phục Ngã rẽ)`; bật/tắt `M` ẩn/hiện minimap sạch sẽ. Đã lưu 3 ảnh Game View (`1280x720`) và `minimap_test_report.txt`.
- **Phạm vi còn lại & bàn giao cho Codex**: Các phần ngoài phạm vi increment này gồm: GPS watch, Edit HUD, bộ lọc bản đồ, đổi render pipeline, và không chạy Play Mode riêng cho góc nhìn FPS (`V`) hay `MovementPrototype.unity` (đã soát code).

_Product Owner đã duyệt minimap và yêu cầu push ngày 2026-12-15._

### 2026-12-15 — Ghi chú kiểm thử & bàn giao cho Codex (GDD v1 Mục 13 Mốc 1 & Mục 14 T01 — ValleyTrail ordered checkpoints)

- **Tiêu chí GDD v1 triển khai (Increment 1)**: Hệ thống mốc tuần tự cho `ValleyTrail`: **Trạm nghỉ (xuất phát) → Ngã rẽ chung hiện có → Đài ngắm cảnh → Quay về trạm nghỉ**. Cả hai tuyến (`Lối dốc` / `Direct` và `Lối thoải` / `Gentle`) đều chơi được; đi tắt thẳng lên `Đài ngắm cảnh` bỏ qua `Ngã rẽ` không được tính mốc; quay lại `Ngã rẽ` rồi lên lại `Đài ngắm cảnh` phải ghi nhận hợp lệ; hoàn thành chỉ kích hoạt một lần duy nhất và không lặp lại cho đến khi Reset (`R`). Bảng tuyến đường tiếng Việt hiện có hiển thị tiến độ (`MỐC 0/3 → 3/3`), mục tiêu kế tiếp (`Qua ngã rẽ` → `Đến đài ngắm cảnh` → `Quay về trạm nghỉ`), gợi ý khi đi tắt (`Cần qua ngã rẽ trước khi lên đài`) hoặc kết quả hoàn thành (`Đã về trạm nghỉ` + quãng đường/thời gian + hướng dẫn nhấn `R`); giữ nguyên các module HUD khác.
- **Thay đổi mã nguồn (không đổi movement, art, render pipeline, collider hay scene geometry)**:
  - `Game/Assets/Scripts/PrototypeRoute.cs`: Thêm `SetJunctionCheckpoint`, trạng thái mốc tuần tự (`HasJunctionCheckpoint`, `ReachedJunction`, `MissedJunctionAtLookout`, `CompletedCheckpoints`, `TotalCheckpoints`, `CompletionCount`, `CurrentObjective`, sự kiện `JourneyCompleted`), chống hoàn thành trùng trước khi reset, reset sạch qua `Respawned`, và cập nhật bảng route tiếng Việt hiện có. Giữ tương thích ngược cho `MovementPrototype` (khi không gọi `SetJunctionCheckpoint`, `TotalCheckpoints = 2`).
  - `Game/Assets/Scripts/ValleyTrailCourse.cs`: Nối mốc `junction` hiện có (`SetJunctionCheckpoint(junction, Max(arrivalHalfExtent, 3.2f), Max(arrivalHeight, 2.0f))`) vào `PrototypeRoute` trước `Initialize`.
  - `Game/Assets/Scripts/PrototypeFieldMap.cs`: Đồng bộ dòng mục tiêu chân bản đồ với `Mốc X/3 · CurrentObjective` khi có mốc ngã rẽ.
- **Kiểm thử Unity `6000.6.10f1` Play Mode (bản sao dự án cô lập)**: Đạt `62/62` assertions (`0` lỗi) gồm: trạng thái khởi đầu `0/3`, đi tắt bỏ qua `Ngã rẽ` (`minDist = 10.78 m`) lên `Đài ngắm cảnh` rồi quay về `Trạm nghỉ` không ghi nhận, phục hồi qua `Ngã rẽ` (`1/3`) → quay lại `Đài ngắm cảnh` (`2/3`) → về `Trạm nghỉ` (`3/3`, `CompletionCount = 1/1`), rời rồi quay lại `Trạm nghỉ` không hoàn thành trùng, nhấn phím `R` thực tế reset sạch, hoàn thành đủ cả tuyến `Gentle` (`223.8 m`, `76.5 s`, `CompletionCount = 2/2`) lẫn tuyến `Direct` (`137.6 m`, `50.0 s`, `CompletionCount = 3/3`) và kiểm tra không lặp lại sau đó. Đã xuất 2 ảnh Play Mode Game View (`playmode_checkpoint_progress.png`, `playmode_route_finish.png`) và báo cáo `checkpoint_test_report.txt`.
- **Phạm vi còn lại & bàn giao cho Codex**: Các hạng mục GDD chưa làm ở increment này theo đúng phạm vi gồm: EXP/progression, save/load, multiplayer, thiết kế lại toàn bộ HUD, hiển thị marker tiến độ từng mốc trên minimap/3D world, và không đổi scene `ValleyTrail.unity`. Lưu ý file `Trekking_Online_GDD_v1.docx` nằm ngoài repo nên phần đối chiếu dựa trên yêu cầu trực tiếp của Huy; `MovementPrototype.unity` và mở bản đồ `M` trực quan trong Play Mode chỉ mới soát code, chưa chạy Play Mode riêng.

_Product Owner đã duyệt increment checkpoint và yêu cầu push ngày 2026-12-15._

### 2026-12-15 — Ghi chú kiểm thử & bàn giao (ValleyTrail Trailhead Shelter Deck Floor foot contact)

- **Phạm vi**: Chỉ sửa visual foot placement trong `Game/Assets/Scripts/PrototypeHikerVisual.cs`; giữ nguyên movement, collider, scene gốc `ValleyTrail.unity`, HUD và assets.
- **Lỗi đo được ở baseline (`08bad1a`, Unity `6000.6.10f1`, Play Mode trên bản copy tạm)**: Trên sàn gỗ `Deck Floor` của `Trailhead Shelter` (`+22.00 cm` so với mặt đất), `FootTarget` chỉ đọc `Terrain.SampleHeight` nên đế giày chìm `-20.70` đến `-22.00 cm` khi đi qua sàn (`meanAbs` `16.63–18.58 cm`), chìm `-17.98 cm` khi đứng yên trên sàn, và chân sau hở `+4.50 cm` ở mép bước lên từ đường đất.
- **Sửa tối thiểu**: Bổ sung `SampleWalkableSurface` dùng `Physics.RaycastNonAlloc` tìm bề mặt đi bộ cao nhất (`hit.normal.y >= 0.7071`, bỏ qua trigger, hierarchy của player và vật cản đứng/trần cao hơn `+0.48 m`), fallback về `Terrain.SampleHeight` (cả khi hit cao nhất là `TerrainCollider`), và mở giới hạn `RequiredDrop` từ `0.14 m` lên `0.22 m` cho mép bậc sàn.
- **Kết quả kiểm thử lại**: Tuyến chính `ShelterDeck_FrontOn_RightOff` (đất → bước lên sàn gỗ → đi ngang sàn → bước xuống đất) đạt `0.00 cm` sink / `0.00 cm` hover (`meanAbs 0.00 cm` trên cả `DECK` và `DIRT`); `ShelterDeck_IdleOnWood` đạt `0.00 cm`; tuyến `ShelterDeck_RightOn_NearPost_LeftOff` qua sát cột `Post Front Right` đạt `0.00 cm` toàn bộ trên sàn và không bám nhầm cột/tường (chỉ còn 1 khung hình mũi giày chạm mép bậc đứng `22 cm` khi gót/cổ chân vẫn đứng trên đất sát bậc). Hồi quy dốc đất giữ nguyên (`uphill` `-0.15 cm` / `meanAbs 0.02 cm`, `downhill` `-0.23 cm` / `meanAbs 0.04 cm`).
- **Bàn giao**: Huy đã xem ảnh Play Mode và duyệt bản sửa này. Nếu nối tiếp bằng Codex, kiểm tra HEAD và trạng thái Git trước khi sửa tiếp. Lưu ý khi đứng sát mép bậc thẳng đứng `22 cm` (gót trên đất, mũi giày vươn qua mặt phẳng bậc), single-point ankle sampling vẫn để mũi giày giao cắt nhẹ vào mặt đứng bậc; không ảnh hưởng khi cổ chân đã bước lên sàn.

_Đã được Product Owner duyệt._

### 2026-12-15 — Ghi chú kiểm thử & bàn giao cho Codex (ValleyTrail third-person foot contact)

- **Phạm vi**: Chỉ sửa visual gait trong `Game/Assets/Scripts/PrototypeHikerVisual.cs`; không đổi map, scene gốc `ValleyTrail.unity`, collider, HUD hay gameplay.
- **Lỗi đo được ở baseline (`0c2bac5`, Unity `6000.6.10f1`, Play Mode trên bản copy tạm)**: Khi `|grade| < 0.14` hoặc `walkBlend < 1` (chuyển tiếp phẳng-sang-dốc, dốc-sang-phẳng, dốc nhẹ, mặt phẳng, dừng trên dốc), `PrototypeHikerVisual` pha về `PoseLeg`, làm đế giày trong pha stance chìm tới `-4.53` đến `-4.82 cm` và hở tới `+2.89` đến `+5.62 cm` (dừng trên dốc `23.4°` hở `+3.01 cm`). Rock step không áp dụng vì `ValleyTrail` hiện có `0` collider trên boulder/rock/cairn.
- **Sửa tối thiểu**: Giữ world-space terrain IK (`FootTarget` + `RequiredDrop` + `PlaceLeg`) luôn hoạt động khi có `ground` và đủ xương chân; chỉ giữ `PoseLeg` làm fallback khi thiếu `ground`/xương; trừ `restBlend * 0.08f` trong `FootTarget` để bàn chân giữ nguyên vị trí khi nghỉ.
- **Kết quả kiểm thử lại**: Chuyển tiếp phẳng-sang-dốc & dốc-sang-phẳng giảm xuống còn `-0.06` đến `-0.17 cm` sink, `0.00 cm` stance hover (`meanAbsStance` `0.01–0.02 cm`); dừng trên dốc `23.4°` còn `-0.19 cm` sink / `0.00 cm` hover; uphill (`16.6°–25.3°`) giữ `-0.14 cm` / `0.00 cm` và downhill (`15.2°–24.1°`) giữ `-0.15 cm` / `0.00 cm`.
- **Gợi ý cho Codex khi tiếp nối**: Huy đã xem ảnh Play Mode và duyệt bản sửa này. Khi nối tiếp trong Codex, kiểm tra HEAD và Git status của repo chính trước khi sửa tiếp. Nếu sau này thêm collider cho boulder/rock step hoặc cần tiếp đất lên sàn gỗ `Deck Floor` của Shelter/Lookout, cần mở rộng `FootTarget` từ `Terrain.SampleHeight` sang truy vấn bề mặt collider (raycast/layer filter) thay vì chỉ đọc heightmap.

_Đã được Product Owner duyệt._

## Lịch sử phát hành

_Chờ bổ sung và phê duyệt._
