# Đề xuất: ValleyTrail thành tuyến trekking núi cao có lòng chảo băng hà

**Trạng thái: Draft v0.2 — Huy duyệt phương án B (512 m) ngày 2026-12-15; Q2–Q4 theo mặc định đề xuất. Huy duyệt đưa địa hình vào main ngày 2026-12-15.**

## Mục lục

- [Ranh giới bản quyền](#ranh-giới-bản-quyền)
- [Những gì lấy từ ảnh tham khảo](#những-gì-lấy-từ-ảnh-tham-khảo)
- [Sơ đồ bố cục](#sơ-đồ-bố-cục)
- [Gắn gameplay hiện có vào địa hình mới](#gắn-gameplay-hiện-có-vào-địa-hình-mới)
- [Phương pháp dựng địa hình](#phương-pháp-dựng-địa-hình)
- [Texture và giấy phép](#texture-và-giấy-phép)
- [Hiệu năng trên Mac mini 2018 (UHD 630)](#hiệu-năng-trên-mac-mini-2018-uhd-630)
- [Các bước thực hiện và cách kiểm chứng](#các-bước-thực-hiện-và-cách-kiểm-chứng)
- [Rủi ro và câu hỏi cần Product Owner quyết](#rủi-ro-và-câu-hỏi-cần-product-owner-quyết)

## Ranh giới bản quyền

20 ảnh tham khảo là ảnh render quảng cáo của một asset địa hình thương mại của bên khác. Dự án **không có** asset đó, chỉ có ảnh.

- **Không** dò lại, đo lại hay tái tạo heightmap, bố cục sống núi, hình dạng hồ hay vị trí đá của asset đó.
- **Không** dùng ảnh render làm texture, decal, skybox hay ảnh nền.
- **Chỉ** lấy phong cách chung, vốn là đặc điểm địa lý phổ biến: lòng chảo băng hà (cirque), hồ băng (tarn), đỉnh có tuyết, sườn đá xám nâu có rãnh, bãi đá vụn (scree), đồng cỏ núi cao, trời chiều hoặc nhiều mây.
- Bố cục bên dưới được thiết kế mới cho trekking, xuất phát từ tuyến Direct/Gentle hiện có. "Mở rộng" ảnh không làm cho việc sao chép trở nên an toàn; việc tự thiết kế địa hình mới làm được điều đó.

## Những gì lấy từ ảnh tham khảo

| Đặc điểm | Áp dụng trong ValleyTrail |
| --- | --- |
| Hồ màu ngọc lam trong lòng chảo | Hồ băng là cảnh đích, nhìn từ đài ngắm cảnh trên gờ băng tích (moraine lip) |
| Bờ sỏi, cụm đá tảng | Lớp splat bãi sỏi quanh hồ và chân sườn; dùng lại `boulder_01..03.glb` do dự án tự dựng |
| Sườn dốc có rãnh, tuyết trên đỉnh | Noise dạng ridged và rãnh xói theo hướng dốc; tuyết theo độ cao và độ thoải trên đỉnh |
| Đồng cỏ xanh ở thung và khe | Giữ lớp Meadow, cỏ `ValleyMeadow`, rừng thông ở thung dưới |
| Trời chiều/nhiều mây | Chỉnh màu `AlpineSky` và sương mù hiện có; không thêm ảnh trời mới |

## Sơ đồ bố cục

Hướng Bắc ở trên. Người chơi đi từ thung lũng rừng thông phía Nam, lên lòng chảo phía Bắc. Khác ảnh tham khảo: hồ lệch về phía Đông Bắc, lòng chảo mở về hướng Đông Nam theo dòng suối thoát nước, đài ngắm cảnh đứng trên gờ băng tích phía Nam hồ, và có một đỉnh chính ở góc Tây Bắc làm điểm nhấn cho bản đồ tương lai.

```
                 ▲▲▲ sống núi hình móng ngựa (tuyết) ▲▲▲
        ▲▲ Đỉnh Tây Bắc (+150 m, chỉ làm cảnh)        ▲▲
       ▲▲           ~~~~~~~~~~~~~~~~~~~~                ▲▲
      ▲▲          ~~~   HỒ BĂNG (tarn)   ~~~  bãi sỏi    ▲▲
      ▲▲   scree   ~~~~~~~~~~~~~~~~~~~~~~~~~~~ ──┐ cửa thoát ▲
       ▲▲            ════ gờ băng tích ════      │ suối      ▲
        ▲▲        [3] ĐÀI NGẮM CẢNH (+60 m)       │           ▲
        ▲▲     Direct  /\/\/\  zíc zắc            │   Gentle  ▲
        ▲▲    (dốc,   /\/\/\   lên bậc đá         ╲  men sườn ▲
         ▲▲   ~380 m) \/\/\/                     KHU TRẠI ●   ▲
         ▲▲             ╲                        ╱ suối      ▲
          ▲▲             ╲                      ╱ (lấy nước) ▲
          ▲▲   rừng thông  [1] NGÃ RẼ ─────────╯             ▲
           ▲▲                  │                            ▲
           ▲▲              [0] TRẠM XUẤT PHÁT (lấy nước)    ▲
            ▲▲▲  thung lũng rừng thông, cửa thung mở về Nam ▲▲
```

Kích thước đề xuất (phương án B, xem câu hỏi Q1):

| Hạng mục | Hiện tại | Đề xuất |
| --- | --- | --- |
| Terrain | 200 × 200 m, cao tối đa 45 m, heightmap 257 | 512 × 512 m, khung cao 200 m (đỉnh thực tế ~190 m nhờ giới hạn mềm), heightmap 513 |
| Vùng đi được | gần như cả terrain | khoảng 240 × 380 m ở giữa; vòng ngoài là núi dốc > 45° làm ranh giới tự nhiên và phông nền |
| Độ cao trạm → đài | ~14 m | ~60 m |
| Lối Direct | ~75 m | ~380 m, 6–8 khúc zíc zắc, dốc trung bình ~9°, tối đa ~18° |
| Lối Gentle | ~110 m | ~620 m men sườn theo suối, dốc trung bình ~5–6°, tối đa ~12° |
| Thời gian đi bộ (4 m/s) | < 30 giây | Direct ~1,6 phút, Gentle ~2,6 phút mỗi chiều |

## Gắn gameplay hiện có vào địa hình mới

Mọi hệ thống giữ nguyên cách hoạt động; chỉ đổi tọa độ và tham số.

| Hệ thống | Cách gắn |
| --- | --- |
| Trạm xuất phát | Bãi phẳng trong rừng thông ở thung Nam, giữ `ValleyTrailheadShelter`, vùng nghỉ và vùng lấy nước bán kính 8,5 m |
| Ngã rẽ (checkpoint 1) | Bãi cỏ cách trạm ~25 m về phía Bắc, biển chỉ đường và ụ đá như hiện tại |
| Lối Direct (nâu, đất) | Rẽ Tây, zíc zắc lên bậc đá dưới gờ băng tích; mỗi khúc có bậc được "đóng dấu" phẳng vào heightmap như cách hiện tại |
| Lối Gentle (xanh, sỏi) | Rẽ Đông, men theo suối, qua khu trại, vòng lên vai Đông rồi đi ngang tới gờ |
| Hành lang lối đi | Giữ `trailCorridorHalfWidth` 4,6 m và `onTrailSurfaceHalfWidth` 3,6 m |
| Đài ngắm cảnh (checkpoint 2) | `ValleyLookoutPlatform` trên gờ băng tích, lan can quay về hồ |
| Về trạm (checkpoint 3) | Không đổi |
| Suối lấy nước | Suối thành dòng thoát của hồ, chảy xuống thung Đông. `CreekCenterX`/`CreekWaterY` đổi sang đường cong mới (spline theo Z); điểm nước trên bản đồ lớn vẫn tìm bằng `TryFindCreekAccess` |
| Bờ hồ lấy nước | **Tùy chọn, cần duyệt (Q3):** thêm vùng lấy nước ở bờ hồ gần đài |
| Khu trại | `ValleyCampsite.Site` dời tới bậc cỏ bên lối Gentle, giữa đường, cách suối ≥ 12 m và lối ≥ 5 m như quy tắc hiện tại |
| Bản đồ nhỏ/lớn | `contourStep` 2 m → 5 m; vẽ hồ như vùng nước; khung bản đồ vẫn tính từ lối đi + padding |
| Profile độ cao | Tự cập nhật theo lối mới; thang đo lớn hơn |
| Nhãn bề mặt | Ngưỡng `y > 21 → Sườn đá` đổi sang theo lớp splat (đá/sỏi/tuyết/cỏ) thay vì độ cao cố định |
| Nhật ký J | Không đổi định dạng. Mục cũ ghi số liệu tuyến cũ; đề xuất ghi chú phiên bản bản đồ trong mục mới (Q4) |
| Camera | Far clip 280 m → ~700 m, sương mù kéo xa để thấy sống núi |

Tọa độ đang bị lặp ở builder, `ValleyTrailCourse`, `ValleyCampsite` và `ValleyCreekBanks`. Đề xuất gom về một lớp dữ liệu chung `ValleyTrailLayout.cs` (trạm, ngã rẽ, đài, điểm điều khiển lối, suối, hồ, khu trại) để builder và runtime đọc cùng một nguồn.

## Phương pháp dựng địa hình

**Đề xuất: sinh bằng code trong `ValleyTrailSceneBuilder` như hiện nay**, không mua hay nhập địa hình dựng sẵn.

- Heightmap = nền thung chữ U + lòng chảo (hàm bát tròn lệch tâm) + sống núi móng ngựa + noise ridged có domain warp cho rãnh sườn + vài vòng xói nhiệt (thermal erosion) đơn giản chạy lúc build trong Editor.
- Đóng dấu bãi phẳng và bậc lối đi giống `AccumulatePad`/`ClosestPointOnPolyline` hiện có; zíc zắc dùng spline Catmull-Rom sẵn có.
- Splat tính theo độ dốc, độ cao, khoảng cách tới lối, suối và hồ.
- Hồ: một mesh mặt nước phẳng được sinh trong code, shader riêng `Tarn.shader` màu ngọc lam, đậm dần theo độ sâu, có sóng nhẹ.
- Đá bờ hồ và dưới scree: rải lại `boulder_01..03.glb` của dự án.
- Rừng thông chỉ dưới ranh giới cây (treeline); trên gờ chỉ có cỏ thấp, đá, tuyết.

Ưu điểm: không phụ thuộc asset bên ngoài, tái tạo được, dễ chỉnh lối, đúng với quy trình dựng lại scene hiện có.

## Texture và giấy phép

Mặc định **không tải thêm gì**:

| Lớp | Nguồn |
| --- | --- |
| Meadow | `leafy_grass` (Poly Haven, CC0, đã ghi) |
| Rock | `marble_cliff_02` (CC0, đã ghi) |
| Direct dirt / Gentle gravel | `rocky_trail_02` / `rocky_trail` (CC0, đã ghi) |
| Scree / bờ sỏi | **Mới, tự sinh** bằng script trong `ArtSource/` (texture sỏi 512², không dùng ảnh tham khảo) |
| Snow | **Mới, tự sinh** bằng script trong `ArtSource/` |

Nếu bản tự sinh chưa đủ đẹp, có thể thay bằng texture CC0 của Poly Haven (ví dụ snow, aerial rocks). Trước khi tải sẽ xin phép, kiểm tra trang nguồn và ghi tác giả + giấy phép vào `ASSET_REGISTRY.md`.

## Hiệu năng trên Mac mini 2018 (UHD 630)

| Hạng mục | Kế hoạch |
| --- | --- |
| Lớp splat | URP Terrain Lit vẽ 4 lớp mỗi pass. 6 lớp (thêm Scree, Snow) = **2 pass**. Đo trước/sau; nếu tụt nhiều thì gộp còn 4 (tuyết và sỏi tô bằng màu trong một lớp) |
| Heightmap 513 | Tăng `heightmapPixelError` 4 → 6–8 ở xa; `basemapDistance` ~120 m |
| Cỏ `ValleyMeadow` | Hiện rải theo ô trên toàn terrain; diện tích tăng ~6,5 lần. Sẽ giới hạn trong vùng đi được và giữ tổng số cụm gần mức hiện tại |
| Cây | Giữ khoảng 300–450 cây, chỉ ở thung dưới; LOD hiện có |
| Mặt nước hồ | 1 mesh vài trăm tam giác, shader không phản chiếu thời gian thực |
| Bóng | Giữ khoảng cách bóng hiện tại; sống núi xa không đổ bóng động |
| Mục tiêu | Không thấp hơn bản hiện tại quá 15% FPS ở cùng vị trí camera (trạm, ngã rẽ, đài). Đo bằng bản build trên Mac mini |

## Các bước thực hiện và cách kiểm chứng

1. Gom tọa độ vào `ValleyTrailLayout.cs`, chưa đổi giá trị: scene dựng lại phải y hệt bản hiện tại.
2. Heightmap, splat, suối và lối mới; log độ dốc từng lối (`LogTrailSlopeMetrics` sẵn có).
3. Hồ, bờ sỏi, đá, tuyết, cỏ, cây, chỉnh trời/sương.
4. Chỉnh khu trại, nước, bản đồ, nhãn bề mặt, camera.
5. Kiểm chứng trên bản sao cô lập dưới `/private/tmp` (tên công ty/sản phẩm khác, sao lưu EditorPrefs trước): dựng lại scene, chạy Play Mode đi tự động hết 3 checkpoint theo cả hai lối, thử vùng nước/nghỉ/khu trại, chụp ảnh camera 3D từ trạm, ngã rẽ, đài (camera 3D chụp được trong batch mode, HUD IMGUI thì không).
6. Mục CHANGELOG ở trạng thái Draft. Không commit, không push.

Lệnh **Rebuild Valley Trail Scene** sẽ ghi đè `ValleyTrail.unity` và `ValleyTrailTerrain.asset`. Chỉ chạy trên bản sao để lấy bằng chứng; chỉ thay bản thật khi Huy đồng ý.

## Rủi ro và câu hỏi cần Product Owner quyết

- **Q1 — Quy mô.** (A) Giữ 200 × 200 m, chỉ đổi hình dạng và thêm hồ (ít rủi ro, cảm giác núi yếu). (B) 512 × 512 m như trên (**đề xuất**). (C) Lớn hơn, ~1 km, tuyến 10+ phút (cần cân lại nước/sức bền, rủi ro hiệu năng).
- **Q2 — Đích đến.** Đài ngắm cảnh trên gờ nhìn xuống hồ (**đề xuất**), hay đặt đài ngay bờ hồ?
- **Q3 — Thêm vùng lấy nước ở bờ hồ?** Đổi cân bằng sinh tồn: chuyến về dễ hơn.
- **Q4 — Nhật ký J:** chấp nhận số liệu cũ/mới lẫn nhau, hay thêm nhãn phiên bản bản đồ?
- **Cân bằng sinh tồn:** tuyến dài gấp ~5 lần; nước và sức bền có thể cạn giữa chừng. Sẽ đo và báo, chưa tự đổi tham số sinh tồn.
- **CHANGELOG:** `CHANGELOG.md` đang có thay đổi chưa commit của bản vá phím N. Đề nghị Huy commit bản vá N trước khi tôi thêm mục mới, hoặc tôi ghi mục Draft vào tệp riêng để Huy gộp sau.
- **Hiệu năng thật:** chỉ đo được FPS chính xác trên Mac mini bằng bản build do Huy chạy.
