# Danh mục asset

**Trạng thái: Draft v0.1**

## Mục lục

- [Quy ước chuẩn bị file `.glb`](#quy-ước-chuẩn-bị-file-glb)
- [Cách đưa `.glb` vào Unity 6000.6.10f1](#cách-đưa-glb-vào-unity-6000610f1)
- [Danh mục slot `.glb` cho cung ValleyTrail](#danh-mục-slot-glb-cho-cung-valleytrail)
- [Nguồn và giấy phép](#nguồn-và-giấy-phép)

## Quy ước chuẩn bị file `.glb`

Để model khớp ngay với địa hình, collider và camera hiện có (cấu hình tham chiếu Mac mini 2018, Intel UHD Graphics 630):

- **Tỷ lệ**: `1 unit = 1 mét`, Apply Scale = `1, 1, 1` trước khi export.
- **Trục hướng**: mặt trước quay về `+Z` (trong Blender: hướng `-Y` rồi bật *+Y Up* khi export glTF/GLB).
- **Điểm gốc (Pivot)**: đặt ở đáy giữa của vật thể (`y = 0` nằm ngay mặt đất) để đặt sát mặt Terrain mà không bị lún hoặc lơ lửng.
- **Vật liệu**: PBR Metallic/Roughness cơ bản (Albedo + Roughness/Normal tối đa 1024×1024 hoặc 2048×2048 cho công trình lớn), tránh shader tùy biến ngoài URP Lit.
- **Thư mục đích đề xuất**: lưu file trong `Game/Assets/Art/Models/` (tên tiếng Anh dạng `snake_case` hoặc `PascalCase`).

## Cách đưa `.glb` vào Unity 6000.6.10f1

Unity 6000.6.10f1 không đi kèm sẵn importer `.glb` built-in. Chọn một trong hai cách sau:

1. **Import trực tiếp `.glb` bằng glTFast**: mở Unity Editor → **Window → Package Manager** → `+` → **Add package by name** → nhập `com.unity.cloud.gltfast`. Sau khi cài, thả file `.glb` vào `Game/Assets/Art/Models/` là dùng được như prefab.
2. **Chuyển `.glb` sang `.fbx` qua Blender**: mở `.glb` trong Blender rồi **Export → FBX (.fbx)** với *Path Mode: Copy* + bật *Embed Textures*, sau đó thả vào `Game/Assets/Art/Models/`.

## Danh mục slot `.glb` cho cung ValleyTrail

| Asset | Tên file đề xuất | Kích thước tham chiếu | Pivot & Hướng | Ngân sách tam giác (đề xuất) | Vị trí gắn trong Unity | Trạng thái |
| --- | --- | --- | --- | --- | --- | --- |
| Nhân vật trekker | `hiker_trekker.glb` | 11.796 tris, cao `1,75 m`, 26 xương humanoid | Đáy `(0, 0, 0)`, mặt nhìn `+Z` | 4.000 – 12.000 tris | Gắn vào `ValleyTrailCourse → Custom Hiker Model Prefab` (vung chân/tay/gối, thở và dáng nghỉ theo thủ tục trong `PrototypeHikerVisual`) | **Đã tích hợp** |
| Nhà nghỉ xuất phát | `trailhead_shelter.glb` | 4.558 tris, `3,56 × 2,71 × 2,63 m` | Đáy `(0, 0, 0)`, cửa mở `+Z` | 2.000 – 6.000 tris | Prefab `Game/Assets/Environment/ValleyTrail/ValleyTrailheadShelter.prefab` (kèm BoxCollider sàn, vách sau, 4 cột) | **Đã tích hợp** |
| Sàn ngắm cảnh | `lookout_platform.glb` | 3.666 tris, `2,48 × 1,98 × 1,38 m` | Đáy `(0, 0, 0)`, lối lên `-Z`, lan can `+Z` | 1.500 – 5.000 tris | Prefab `Game/Assets/Environment/ValleyTrail/ValleyLookoutPlatform.prefab` (kèm BoxCollider sàn và 3 lan can) | **Đã tích hợp** |
| Cột biển chỉ đường | `trail_signpost.glb` | 1.018 tris, cao `2,15 m` | Đáy `(0, 0, 0)`, sau import glTFast mũi tên chỉ `-X` | 400 – 1.200 tris | Đặt trên 5 vị trí trong `ValleyTrail.unity → Signposts` (xoay `-X` theo hướng đường, kèm vạch màu nâu/xanh và bảng phụ ở ngã rẽ/đỉnh) | **Đã tích hợp** |
| Cây thông thung lũng | `pine_tree_01.glb` .. `03.glb` | Cao lần lượt 5,1 / 6,3 / 3,9 m | Đáy thân cây | 978 / 1.146 / 782 tris | Terrain Trees trên `Valley Terrain` | **Đã tích hợp** |
| Đá tảng | `boulder_01.glb` .. `03.glb` | Cao 1,06 / 0,65 / 0,54 m | Đáy đá | 224 tris / mẫu | `Valley Scenery/Valley Boulders` | **Đã tích hợp** |
| Ụ đá mốc đường | `trail_cairn.glb` | Cao 0,96 m, xếp 5 viên | Đáy viên dưới cùng | 700 tris | Ngã rẽ và đường dốc | **Đã tích hợp** |

### Kiểm tra cây và đá khi dựng lại ValleyTrail

Lưu bản sao scene và TerrainData trước khi chạy **Trekking Online → Rebuild Valley Trail Scene**. Lệnh này dựng lại scene, địa hình và các asset sinh tự động. Các file dưới đây nằm trong `Game/Assets/Art/Models/`.

- **Cây thông** — **Draft (lòng chảo alpine)**: builder tự rải tới 520 cây bằng Terrain Trees mỗi lần dựng lại, theo cụm, chỉ dưới ranh giới cây (74 m), tránh lối, bãi, suối và hồ. Dùng các prefab `ValleyPine01.prefab` đến `ValleyPine03.prefab` trong `Assets/Environment/ValleyTrail/`; mỗi prefab kế thừa một GLB và dùng LODGroup. 296 cây vẽ tay của thung lũng cũ không còn được giữ lại. Nếu thiếu cả ba prefab, builder dùng mesh cây placeholder.
- **Đá tảng** — Builder chọn trong các file `boulder_01.glb` đến `boulder_03.glb` đã import được, kể cả khi thiếu một số biến thể. Nếu thiếu cả nhóm, builder dùng mesh đá cũ. Bản lòng chảo alpine thêm cụm đá ở bờ hồ và dưới vách (cỡ 0,7–3,2 lần) cùng đá rải ven lối.
- **Ụ đá** — Khi có `trail_cairn.glb`, builder đặt một ụ gần ngã rẽ và một ụ bên đường dốc. Hai vị trí này độc lập với nhóm đá tảng.

## Nguồn và giấy phép

- Ghi nguồn, tác giả và giấy phép thương mại (CC0 / tự dựng / bản quyền mua) cho từng file `.glb` khi đưa vào `Game/Assets/Art/Models/`.

Bảy model cây thông, đá tảng và ụ đá do dự án tự dựng bằng [generate_scenery.py](../../ArtSource/generate_scenery.py). Mesh, màu đỉnh và texture hạt 256 × 256 đều sinh từ mã nguồn, không dùng asset bên thứ ba. Chạy `python3 ArtSource/generate_scenery.py` để tạo lại các file trong thư mục mới và so sánh trước khi thay bản trong Unity.

### Bản xem trước thung lũng và nhân vật v0.2

**Draft, chờ Product Owner duyệt.** Tất cả texture bên ngoài nằm trong `Game/Assets/Art/Highlands/`, lấy theo [giấy phép CC0 của Poly Haven](https://polyhaven.com/license). Giữ tên tác giả để truy xuất nguồn.

| Nguồn | Tác giả | Cách dùng |
| --- | --- | --- |
| [Alps Field](https://polyhaven.com/a/alps_field) | Andreas Mischok | `Alps.hdr` 2K làm phông xa. Không xác định địa danh của game. |
| [Leafy Grass](https://polyhaven.com/a/leafy_grass) | Charlotte Baglioni | Đồng cỏ, diffuse và normal OpenGL 1K |
| [Marble Cliff 02](https://polyhaven.com/a/marble_cliff_02) | Amal Kumar | Sườn đá, diffuse và normal OpenGL 1K |
| [Rocky Trail 02](https://polyhaven.com/a/rocky_trail_02) | Amal Kumar | Lối dốc, diffuse và normal OpenGL 1K |
| [Rocky Trail](https://polyhaven.com/a/rocky_trail) | Amal Kumar | Lối thoải, diffuse và normal OpenGL 1K |
| [Fir Tree 01](https://polyhaven.com/a/fir_tree_01) | Rob Tuytel và Rico Cilliers | Chỉ dùng texture 1K vỏ cây, cành và mặt nạ lá cho mesh gần |

Các script trong `ArtSource/` chạy bằng Python 3 và in đường dẫn thư mục kết quả tạm. Giữ nguyên GUID của asset khi cập nhật model đã duyệt.

- [generate_pack.py](../../ArtSource/generate_pack.py) tạo `expedition_pack.glb` 2.400 tam giác. Gốc đặt tại xương Chest. Balô, bình nước và cuộn đệm chỉ phục vụ hình ảnh.
- [generate_sign_label.py](../../ArtSource/generate_sign_label.py) tạo `trail_label_vi.glb` 124 tam giác. Hai mặt chữ “LỐI MÒN” gắn lên biển GLB gốc khi vào Play Mode.
- [generate_branches.py](../../ArtSource/generate_branches.py) tạo `Branches01.obj` đến `Branches03.obj` cho LOD gần, lần lượt 1.038, 1.110 và 858 tam giác. Các prefab ValleyPine giữ GLB cũ làm LOD xa. Shader Conifer dùng vùng UV riêng cho thân và lá.
- `ValleyMeadow` tạo các cụm cỏ theo trọng số lớp đồng cỏ trên Terrain khi vào Play Mode. Shader Meadow làm ngọn cỏ đung đưa, không thêm collider.
  - `ValleyGrassCulling` ẩn các ô cỏ 16 m ở xa camera đang vẽ: hiện lại khi mép ô vào trong 85 m, chỉ ẩn khi ra quá 95 m. Cỏ gần giữ nguyên mật độ; tắt component thì mọi ô hiện lại như cũ.
- **Draft, chờ duyệt** — [generate_alpine_ground.py](../../ArtSource/generate_alpine_ground.py) tạo `alpine_scree_Diffuse.png`/`alpine_scree_nor_gl.png` (bãi sỏi, đá cuội xám kiểu Voronoi) và `alpine_snow_Diffuse.png`/`alpine_snow_nor_gl.png` (tuyết), 512 × 512, lặp liền mạch, trong `Game/Assets/Art/Highlands/`. Chỉ dùng Python chuẩn, không lấy ảnh hay texture bên ngoài. Hai lớp Terrain `AlpineScree` và `AlpineSnow` dùng các file này.
- **Draft, chờ duyệt** — Mặt hồ trong lòng chảo là mesh hình elip sinh bằng mã, dùng vật liệu `ValleyTarn.mat` sao từ vật liệu suối. Shader `Creek.shader` thêm chế độ hồ (`_Lake`: tắt bờ và bọt, nước chảy rất chậm) và hai màu `_Shallow`/`_Deep`; suối giữ nguyên màu cũ.
- **Draft, chờ duyệt** — `ValleyCampsite` dựng khoảng trống nghỉ chân (lều chữ A màu ô liu, cột nhôm, dây néo và cọc, ghế gỗ bổ đôi, túi đồ, cuộn đệm, vài hòn đá) bằng mã khi nạp cảnh. Hình khối do dự án tự tạo, không dùng model bên thứ ba. Shader `CampProp` dùng lại texture vỏ cây Fir Tree 01 và đá Marble Cliff 02 đã ghi nguồn CC0 ở bảng trên. Chỉ để hiển thị: không collider, không điểm bản đồ, không vùng nghỉ hay lấy nước.
