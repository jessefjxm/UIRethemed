# RimExodus / Waves / Living Waters 视觉兼容

源码 `src/RimExodusWaves/`，装机 `Mods/RimExodusWaves`，packageId **`RimExodus.WavesCompat`（改名后不变**，
避免存档/ModsConfig 把它当成另一个 mod），显示名「RimExodus Visual Compat — 邻图视觉兼容」。
工坊 `3848620944`，GitHub <https://github.com/jessefjxm/RimExodusWaves>。

## 1. 门控：RimExodus 只合成四层

`RimExodus.SeamlessTileRenderer.CollectNeighborLayers(Map, IntVec3, Vector3, CellRect)` 只收集
`SectionLayer_Terrain`、`SectionLayer_ThingsGeneral`、`SectionLayer_LightingOverlay`、`SectionLayer_FogOfWar`
（外加水深子相机）。任何别的 `SectionLayer`（Waves 的浪、原版积雪、Living Waters 的河流层……）在邻图上
都不会提交 mesh，边界就是硬切边。

做法是**追加到主 mod 自己的 `drawCommands`**，沿用它的平移矩阵 / renderQueue / 三条提交路径，
不要自己 `Graphics.DrawMesh`：`WaveLayerBridge` 是 `CollectNeighborLayers` 的 postfix，
用主 mod 自己的 `private void CollectLayer(Section, Matrix4x4, Type, Material)` 追加目标层。

## 2. Waves 的官方口子（不用逆向）

Waves `docs/API.md`（工坊 `3831078430`）提供 `WavesApi.AddShoreBeyondMap(provider)`：
图外格由提供者回答 `ShoreCell` 的 8 个量（distance/strength/reach/calmDistance/covered/frozen/blocked/clearance）。
`ShoreBeyond.cs` 把图外格按 `NeighborInfo.offset` 落回邻图（`lx = x - offset.x`，与合成矩阵同一约定），
向那张邻图的 `WavesApi.Shore(map)` 取数。**提供者抛异常会被 Waves 永久摘掉**，所以内部全包 try/catch。

## 3. 邻图偏移是「大面积重叠」，不是边贴边

实测 overlap **30–156 格**。主 mod 对不透明层无所谓，但本包补的半透明层（浪 / 河 / 雪 / 雪檐）会在重叠区
**双画**。v1.7.0 起用**逐格实际覆盖裁剪**：`Source/WaveCoverage.cs` + `Source/WaveClip.cs` 读
`SectionLayer_Waves` 子网格顶点 alpha，只丢「宿主/先画的邻图真的画了浪」的那些 quad；quad 级、
走 `TerrainDrawCommand`、带缓存。v1.6.0 的整图矩形裁剪曾导致露原版水 / 黑缝，已回退
（`HostOverlapClip.cs` 保留但 `#if RIMEXODUS_WAVES_CLIP` 关掉）。

## 4. 世界坐标 UV 只修纹理不连续

Waves / Living Waters 的浪面 UV 原来按地图本地坐标算，邻图拼上来以后纹理在接缝处断开。
改成世界坐标 UV（v1.4.0 / v1.5.0）只解决**纹理连续性**，不解决重叠双画——两者是不同的问题。

## 5. 邻图雪：镜像，不是重画

- 邻图不被天气 tick，`snowGrid` 恒为 0，「只有当前地图有雪」不是层没画。
- `Source/SnowMirrorPatch.cs` 在 `SectionLayer_Snow.Regenerate` 的 prefix 里按邻图 offset 临时把雪深写进宿主、
  postfix 还原；对「没有可见雪」的邻图雪层直接强制 `Regenerate`（预算 32/邻图/帧）。
- **仍未解决**：邻图在宿主覆盖范围之外的部分（没有宿主格可镜像）仍是棕色块；
  把宿主边缘值钳制延伸进这些格会让整屏雪消失（已回退，不要再直接重试）。
- 天气 SkyOverlay（雨/雪/雾）由 `CameraDriver → Find.CurrentMap.weatherManager` 只画当前图，引擎限制，不修。

## 6. 已知但不在本包

- **海边地图边界上的细白线**：2026-12-03 隔离实验里，本包所有邻图层关闭后白线仍在 → 不是本包画的，
  不要再往邻图浪层上查。上游 1.1.9 + 最小档（Core+Harmony+RimExodus+Framework）可复现，
  地形/void/阴影/裁剪/水体/光照/雾/污染/天气都已排除，剩余疑似 1.7 Waylith 引擎层。
- WR 阴影（capture 路径）尚未裁剪。

## 7. 设置

`WavesCompatSettings`：绘制邻图波浪 / 图外岸线由邻图回答 / 诊断日志（默认关），每个功能一个开关，便于 A/B。
