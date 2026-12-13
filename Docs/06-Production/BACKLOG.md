# Backlog

**Trạng thái: Draft v0.1**

## Mục lục

- [Danh sách công việc](#danh-sách-công-việc)
- [Thứ tự ưu tiên](#thứ-tự-ưu-tiên)
- [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

## Danh sách công việc

| Task ID | Task Name | Priority | Status | Dependencies | Notes |
| --- | --- | --- | --- | --- | --- |
| INIT-001 | Initialize Project Repository | P0 | Done | None | |
| DESIGN-001 | Establish Project Vision | P0 | Done | INIT-001 | |
| DESIGN-002 | Game Design Document | P0 | In Progress | DESIGN-001 | |
| DESIGN-002.01 | Core Gameplay Loop | P0 | Done | DESIGN-001 | Core Gameplay Loop v0.1 đã được Product Owner phê duyệt. Configurable Time Scale được xác nhận; tỷ lệ 12x chờ playtest. |
| DESIGN-002.02 | Player Movement & Traversal | P0 | Done | DESIGN-002.01 | Player Movement & Traversal v0.1 đã được Product Owner phê duyệt. Các thông số cân bằng và kiến trúc kỹ thuật vẫn để ngỏ. Phạm vi Initial Prototype không thay đổi. |
| DESIGN-002.03 | Survival & Character Condition | P0 | Done | DESIGN-002.02 | Survival & Character Condition v0.1 và DEC-004 đã được Product Owner phê duyệt. |
| PROTO-001 | ValleyTrail 3D Trekking & Survival Slice | P0 | Done | DESIGN-002.03 | Đã hoàn thiện chuyển động theo độ dốc/bề mặt, nhịp đi, góc nhìn 1P/3P, Stamina/Fatigue/Hydration/Rest + UI 3 lớp, slot `.glb`, Play Mode và 2 bản build Intel. |
| ART-001 | Custom 3D `.glb` Assets for ValleyTrail | P1 | In Progress | PROTO-001 | Đã tích hợp 4/6 model `.glb` (`hiker_trekker`, `trailhead_shelter`, `lookout_platform`, `trail_signpost`); còn lại `pine_tree_01..03.glb` và `boulder_01..03.glb` / `trail_cairn.glb`. |

## Thứ tự ưu tiên

_Chờ bổ sung và phê duyệt._

## Tiêu chí nghiệm thu

_Chờ bổ sung và phê duyệt._
