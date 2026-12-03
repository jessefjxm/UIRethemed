# 2026-12-03 接缝黑带（阻塞）

## 现象

出生点上方、地图边缘外的一条深棕色锯齿带（「黑带」）。用户 2026-12-03 报，至今未修。

## 一句话结论

不是「无边世界并入 RimExodus」引入的回归：**上游 workshop 1.1.9 同一存档、同一 loadout 原样复现**；
最小 mod 档（Core + Harmony + RimExodus + Framework，`frameworkBackendEnabled=False`）也复现。
RimExodus 侧已逐项排除，剩余只可能落在 **1.7 的 Waylith 引擎 / 上层渲染管线**，故标记阻塞。

## 复现

- 档：`testdataVoid/`（全量 mod，`海边.rws` 作 autostart）、`testdataVoidMin/`（最小档）。
- 起游戏：座位 + `steam_launch 294100 -savedatafolder=...testdataVoidMin`（`devMode=True` 启动即读档）。
- 观察点：出生点上方、跨地图边界的一条深棕色锯齿带；开/关「无边世界」、切 `frameworkBackendEnabled`
  都不改变它。

## 已排除（全部实机验证，黑带不变）

地形回填、void 守卫、阴影、裁剪、水体（含「写入海水仍黑」）、光照、雾、污染、天气、休眠、
邻图图层合成、云层；RimExodus 的 13 个提交逐个回退也复现。

## 关键代码事实

- **void 不可变守卫会静默吞掉回填**：往 void 地形里写东西不报错、也不生效——这是早期「回填实验全都无效」的原因。
- **生成期铺 void 是直写 `topGrid`**：绕过了地形生成管线，事后从 `topGrid` 反查得不到「这里原本是什么」。
- **Waylith 的暂停/渲染**：`Root.AverageFrameTime`、`Find.TickManager.MeanTickTime` 可用；
  尝试强制不暂停失败（见下一点）。
- 事实更正：早期把「写入海水」当作反证，之后确认那一片本来就是 void，写入海水也被守卫吞掉——
  不能据此排除地形层。

## 下一步（三选一）

| 方案 | 说明 |
|---|---|
| A 引擎级排查 | 想在本地修：从 Waylith 的渲染管线（`Waylith.UnityCompat` 的图层提交）查，成本最高 |
| B 提上游 issue（推荐先做） | 用最小档 + 截图 + 版本号提给 RimExodus 作者，成本最低 |
| C 搁置 | 记录在案，等上游/引擎版本更新 |

**不要再重复地形回填类实验**（已被 void 守卫与「写入海水仍黑」证伪）。

## 文件索引

- 回归/合并背景：`docs/design/rimworld-exodus-endless-world.md`
- 测试档：`testdataVoid/`、`testdataVoidMin/`、`testdataVoidNoUnity/`（后者进过「从错误中恢复」，不再使用）
- 本地 DLL：`Mods\RimExodus\1.7\Assemblies\RimExodus.dll`（干净构建哈希见提交记录）
