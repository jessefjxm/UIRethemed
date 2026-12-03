# 文档索引

这个目录只放**长期有效**的内容：设计、问题复盘、流程规范。一次性的交接记录不进仓库。

| 目录 | 放什么 | 不放什么 |
|---|---|---|
| `docs/design/` | 架构、几何、配色/家具规范、与上游 mod 的集成设计 | 某一轮改了哪几个像素 |
| `docs/problems/` | 出过的问题的复盘：现象、判据、根因、修法、怎么验证 | 还没定位的猜测（猜测留在 issue/会话里） |
| `docs/workflow/` | 构建、装机、座位测试、排队、工坊发布的可复用步骤 | 某一次的具体截图坐标 |

各模组自己的实机截图放 `UIRethemed/<模组>/docs/`；`docs/` 只放文字和跨模组的图。

## 设计

- [UI Rethemed 附属模组：架构与补丁策略](design/ui-series-architecture.md)
- [UI Rethemed 家具与版式规范](design/ui-series-style.md)
- [RimSaves 兼容：窗口几何与列表](design/rimsaves-geometry.md)
- [RimExodus 无边世界（Borderless 并入上游）](design/rimworld-exodus-endless-world.md)
- [RimExodus / Waves / Living Waters 视觉兼容](design/rimworldwaves-compat.md)

## 问题复盘

- [2026-12-03 保存窗口：列表压住保存行 + 信息面板多一条边框](problems/2026-12-03-save-window-save-mode.md)
- [2026-12-03 接缝黑带（阻塞）](problems/2026-12-03-seam-black-band.md)
- [Harmony / IMGUI / 输入：踩过的坑](problems/harmony-imgui-pitfalls.md)

## 流程

- [座位实机测试循环](workflow/seat-testing.md)
- [多会话共用一个座位：验证排队](workflow/verification-queue.md)
- [Steam 创意工坊发布](workflow/workshop-publishing.md)
- [仓库卫生：stage、行尾、文档放哪](workflow/repo-hygiene.md)
