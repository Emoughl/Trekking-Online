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
| Cây thông thung lũng (1–3 biến thể) | `pine_tree_01.glb` .. `03.glb` | Cao `3,0 – 6,5 m`, tán rộng `1,5 – 2,8 m` | Đáy thân cây `(0, 0, 0)` | 300 – 1.200 tris / cây | Sơn trực tiếp bằng Terrain Trees trên `Valley Terrain` và ẩn/xóa `Valley Scenery/Valley Pines` | Placeholder mesh |
| Đá tảng / ụ đá mốc đường | `boulder_01.glb` .. `03.glb`, `trail_cairn.glb` | Đường kính `0,6 – 1,6 m` | Đáy đá `(0, 0, 0)` | 200 – 800 tris / cục | Đặt dọc ngã rẽ / sườn núi và thay `Valley Scenery/Valley Boulders` | Placeholder mesh |

### Kiểm tra cây và đá khi dựng lại ValleyTrail

Lưu bản sao scene và TerrainData trước khi chạy **Trekking Online → Rebuild Valley Trail Scene**. Lệnh này dựng lại scene, địa hình và các asset sinh tự động. Các file dưới đây nằm trong `Game/Assets/Art/Models/`.

- **Cây thông** — Sơn cây trực tiếp bằng Terrain Trees với prefab `pine_tree_01.glb`, `pine_tree_02.glb` hoặc `pine_tree_03.glb`. Khi dựng lại, chỉ cần có một cây thuộc nhóm này trên Terrain thì builder bỏ qua toàn bộ mesh cây placeholder. Nếu chỉ thêm prototype mà chưa sơn cây, mesh vẫn xuất hiện.
- **Đá tảng** — Builder chọn trong các file `boulder_01.glb` đến `boulder_03.glb` đã import được, kể cả khi thiếu một số biến thể. Nếu thiếu cả nhóm, builder dùng mesh đá cũ.
- **Ụ đá** — Khi có `trail_cairn.glb`, builder đặt một ụ gần ngã rẽ và một ụ bên đường dốc. Hai vị trí này độc lập với nhóm đá tảng.

## Nguồn và giấy phép

- Ghi nguồn, tác giả và giấy phép thương mại (CC0 / tự dựng / bản quyền mua) cho từng file `.glb` khi đưa vào `Game/Assets/Art/Models/`.
