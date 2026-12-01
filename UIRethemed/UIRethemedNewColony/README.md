# UI Rethemed - New Colony（新建殖民地）

「新建殖民地」这一串页面的 UI Rethemed 风格重制，附属模组。

![选择剧本](docs/newcolony-scenario.png)

> 2026-12-01 重做：窗口改为 `Margin=0` + 主题圆角窗口铺满整窗；页面内容 `GetMainRect` 内缩 12 并坐在
> 主题面板上；每页自己的底栏（返回 / 中间按钮 / 继续）由 `Page.DoBottomButtons` 的 patch 换成主题按钮
> ——左返回 chip、右绿色主按钮、中间保留页面自己的标签。

![创建角色](docs/newcolony-pawns.png)

## 覆盖的页面

| 页面 | 类 | 处理 |
|---|---|---|
| 选择剧本 | `Page_SelectScenario` | 完整外壳 + 标题栏，剧本行换主题卡片 |
| 选择 AI 故事叙述者 | `Page_SelectStoryteller` | 同上（讲述者卡用 `DrawOptionBackground` → 主题卡） |
| 游戏内更换讲述者 | `Page_SelectStorytellerInGame` | 同上 |
| 创建世界 | `Page_CreateWorldParams` | 同上；滑条保留原版（见下） |
| 选择起始地点 | `Page_SelectStartingSite` | 只换底部按钮条（这页本身是星球地图，不能盖窗口） |
| 选择你的文化形态 | `Page_ChooseIdeoPreset` | 完整外壳 + 标题栏（有文化 DLC 时） |
| 配置文化 | `Page_ConfigureIdeo`、`Page_ConfigureFluidIdeo` | 同上（有文化 DLC 时） |
| 创建角色 | `Page_ConfigureStartingPawns` | 完整外壳 + 标题栏 |

图标按页区分（卷轴 / 骰子 / 星球 / 用户 / 教堂 / 地图）。

## 怎么做的

这八个页面各有一份自己的 `DoWindowContents`，所以在模组构造时**按类型名逐个反射找到并 patch**
（有文化 DLC 时才存在的页面自然跳过）：

- **外壳页**：prefix 里画 `Rounded.WindowBackground` + Core 蜂巢标题栏（标题取 `Page.PageTitle`），
  然后让原方法继续画内容；finalizer 关作用域。
- **起始地点页**：这页 `InitialSize` 为 0、`Margin` 为 0，是盖在星球上的交互页，盖窗口会挡地图；
  所以只 patch 它的 `ExtraOnGUI` 打开作用域，让底部按钮条（它自己用 `Widgets.DrawWindowBackground`
  + 4 个 `Widgets.ButtonText` 画的）变成主题的。
- 公共 patch：`Page.DrawPageTitle`（替换原版那行白字）、`Window.Margin`（18 → 8）、
  `Window.PostOpen`（不画原版背景）。
- 作用域内的控件：`Widgets.ButtonText` → Core 按钮、`Widgets.CheckboxLabeled` → Core 方勾、
  `Widgets.DrawOptionBackground` → Core 卡片（未选中的补一条淡边框）、`Widgets.DrawWindowBackground` → Core 窗口底。

**关键：Harmony 的参数名要对上**。这些页面的 `DoWindowContents` 参数名不统一（`rect` / `inRect`），
所以 prefix 用位置参数 `Rect __0`，不能用 `Rect rect`。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedNewColony\Source
dotnet build UIRethemedNewColony.csproj -c Release -p:NuGetAudit=false
```

装机：`About/ Common/ 1.7/ LoadFolders.xml` → `Mods\UIRethemedNewColony\`（先关游戏）。

## 测试

用**不带 autostart** 的 profile（`testdataMainMenu`）：新建殖民地 → 选择剧本 → 继续 → 讲述者 → 继续 →
创建世界 → 生成世界（约 1 分钟）→ 选择起始地点 → 继续 → 文化形态 → 继续 → 创建角色。
整条链路都截图验证过（2026-11-30）。

## 已知

- 世界参数页的滑条仍是原版 `Widgets.HorizontalSlider`：它把左/中/右三个标签画在滑条里，
  换成 Core 滑条要连标签一起重画，暂未做。
- 讲述者页的难度单选圈、创建角色页的角色详情表格仍是原版自绘。
- 只支持 1.7。
