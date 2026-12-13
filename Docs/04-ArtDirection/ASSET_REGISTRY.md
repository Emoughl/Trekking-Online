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
| Nhân vật trekker | `hiker_trekker.glb` | Cao `~1,75 m`, vai rộng `~0,5 m` (khớp `CharacterController` cao 2 m, bán kính 0,5 m) | Đáy giữa hai bàn chân `(0, 0, 0)`, mặt nhìn `+Z` | 4.000 – 12.000 tris | Kéo vào `Valley Trail → ValleyTrailCourse → Custom Hiker Model Prefab` | Placeholder hình khối |
| Nhà nghỉ xuất phát | `trailhead_shelter.glb` | Rộng `~3,0–3,6 m`, sâu `~2,4–2,8 m`, cao mái `~2,6 m` | Đáy móng `(0, 0, 0)`, cửa mở quay về `+Z` | 2.000 – 6.000 tris | Thay mesh/con trong `Game/Assets/Environment/TrailheadShelter.prefab` (giữ collider cột/móng) | Placeholder prefab |
| Sàn ngắm cảnh | `lookout_platform.glb` | Rộng `~2,0–2,6 m`, sâu `~1,6–2,0 m`, lan can cao `~1,0 m` | Đáy sàn `(0, 0, 0)`, lối bước lên `-Z`, lan can nhìn cảnh `+Z` | 1.500 – 5.000 tris | Thay mesh/con trong `Game/Assets/Environment/LookoutPlatform.prefab` (giữ collider sàn/lan can) | Placeholder prefab |
| Cột biển chỉ đường | `trail_signpost.glb` | Cao `~2,1–2,2 m`, bản bảng `~0,9 × 0,35 m` | Đáy cột `(0, 0, 0)`, mũi tên chỉ `+X` | 400 – 1.200 tris | Thay các object trong `ValleyTrail.unity → Valley Trail/Signposts` | Placeholder hình khối |
| Cây thông thung lũng (1–3 biến thể) | `pine_tree_01.glb` .. `03.glb` | Cao `3,0 – 6,5 m`, tán rộng `1,5 – 2,8 m` | Đáy thân cây `(0, 0, 0)` | 300 – 1.200 tris / cây | Sơn trực tiếp bằng Terrain Trees trên `Valley Terrain` và ẩn/xóa `Valley Scenery/Valley Pines` | Placeholder mesh |
| Đá tảng / ụ đá mốc đường | `boulder_01.glb` .. `03.glb`, `trail_cairn.glb` | Đường kính `0,6 – 1,6 m` | Đáy đá `(0, 0, 0)` | 200 – 800 tris / cục | Đặt dọc ngã rẽ / sườn núi và thay `Valley Scenery/Valley Boulders` | Placeholder mesh |

## Nguồn và giấy phép

- Ghi nguồn, tác giả và giấy phép thương mại (CC0 / tự dựng / bản quyền mua) cho từng file `.glb` khi đưa vào `Game/Assets/Art/Models/`.
