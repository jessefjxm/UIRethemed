# RimExodus 无边世界（Borderless 并入上游）

把 `RimExodus.Borderless` 的能力并入 RimExodus 本体，作为上游 PR 的第 13 个提交提交。
本文记录功能边界、开关、与 Borderless 的差异、构建与回滚。

## 1. 位置

| 项 | 值 |
|---|---|
| 源码 | `src/RimExodus/`（分支 `feature/endless-view`，基线上游 `8b3c18e`） |
| PR | <https://github.com/Laurence-042/RimExodus/pull/6>（fork `jessefjxm/RimExodus`，remote 名 `fork`） |
| 装机 | `RimWorld\Mods\RimExodus` + `Mods\RimExodusFramework`（本地副装；About 已改正式 id `RimExodus.SeamlessWorld` / `RimExodus.Framework`） |
| 测试档 | `testdataEndless/`、`testdataSeam/`（最小档） |

## 2. 新能力（全部受「无边世界」总开关门控，默认关）

- 连续摄像头 / 覆盖守卫 / 自动铺图 / 可见邻圈 / 家园圈 / 接缝扣留 / 近战兜底 / 特殊树；
- 新增「无边世界」设置页；`hideEmptyMapGroups`（默认开）只保留家园，隐藏无人地图分组；
- 焦点跟随只在两张**都有效**的地图之间切换（点进空图看东西不会被自动拽回）；
- 无效图成为当前图时**不扩大镜头活动范围**（范围严格只按有效图，镜头夹在最近有效图，避免露出未加载边缘）；
- 接缝附近 ≥12 格时对端预热（`EnsureRingAwake` / `PrewarmApproach`）。

## 3. 与 Borderless 原始实现的有意差异

- Borderless 的 `normalizeNeighborOffsets` 未移植；
- 与上游 1.1.9 收进的 native 帧修复（`SeamlessNativeRenderFrame`）共存，不重复打补丁；
- 总开关默认**关**（用户 2026-12 定夺），Borderless 默认开。

## 4. 构建

```bash
cd src/RimExodus
dotnet build RimExodus.csproj -c Release -p:RimWorldDir="D:\program\steam\steamapps\common\RimWorld"
```

本机不装 `just`，不走仓库的 justfile。1.6 同理（改 `TargetFramework`/引用目录）。

## 5. 本机默认值（用户实际在用的配置）

`Mod_RimExodus_RimExodusMod.xml`（默认档 + `testdataSeam` + `testdataEndless`）：
`endlessWorldEnabled=True`、`borderPreloadDistance=10`、`frameworkBackendEnabled=True`、
`dormancyThrottlePercent=5`、`hideEmptyMapGroups=True`。

## 6. 已知问题

- **接缝黑带（阻塞）**：不是本功能引入的回归，见 `problems/2026-12-03-seam-black-band.md`。
- WR 阴影（capture 路径）尚未裁剪。

## 7. 回滚

`feature/endless-view` 整体回滚：`git reset --hard 8b3c18e` 到上游基线即可；旧失败尝试只在本地
`archive/failed-attempts-20261202` 与 `_attic/RimExodus-fork-failed-attempts-20261202/`。
