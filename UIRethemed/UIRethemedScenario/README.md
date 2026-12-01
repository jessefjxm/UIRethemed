# UI Rethemed - Scenario Editor（剧本编辑器）

「剧本编辑器」页的 UI Rethemed 风格重制，附属模组。

![剧本编辑器](docs/scenario.png)

## 做了什么（2026-12-01 重做版）

- 窗口：`Margin=0` + 不画原版背景 + 主题圆角窗口铺满整窗，标题栏是系列的蜂巢样式（剧本名带 `*` 修改标记）。
- 左栏：一块主题面板（`BGLight` 底、`BGDark` 边），载入 / 保存 / 随机种子是**等宽、居中、带间距**的
  chip（`BG` 底、悬停描边提亮），下面是种子输入与「编辑模式」方勾，编辑模式下再加「添加部件」「上传」。
- 右栏：剧本说明/编辑界面仍是游戏自己的 `ScenarioUI`，外面换成主题面板。
- 底栏：左「返回」chip，右「继续」绿色主按钮（ScenarioAmender 的页面自动变成「保存」），中间按钮保留页面自己的
  （如选择剧本页的「剧本编辑器」），回车 / Esc 照旧。
- 所有这些芯片、面板、间距都由 `SeriesUi.cs` 统一提供，与作者 MenuWindow 的家具尺寸/配色一致。

所有内容与行为都没有改动：剧本描述的滚动、编辑/查看两种模式、载入/保存/随机种子/添加部件/上传、
返回与下一步、兼容性检查（`CheckAllPartsCompatible`）、ScenarioAmender 的重载（它的 `Page_MidGameEditor`
继承本页并加了「保存」按钮）都还是游戏/那些模组自己的代码。

## 覆盖范围

- 原版 `RimWorld.Page_ScenarioEditor`（新建殖民地流程里「剧本编辑器」按钮打开的那个）；
- 以及继承它的页面（例如 **ScenarioAmender** 的 `Page_MidGameEditor`，也就是游戏内「查看剧本」打开的那个）。
  判断用的是 `is Page_ScenarioEditor`，所以子类自动跟着主题化。

别的页面（选择剧本、新建殖民地各页）不受影响：标题栏、窗口底与按钮只在编辑器这一页换。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedScenario\Source
dotnet build UIRethemedScenario.csproj -c Release -p:NuGetAudit=false
```

装机：`About/ Common/ 1.7/ LoadFolders.xml` → `Mods\UIRethemedScenario\`（先关游戏）。

## 踩过的坑（给下一个人）

1. **`Page_ScenarioEditor` 没有 `PostOpen`**，它重写的是 `PreOpen`。patch `PostOpen` 会让
   `PatchAll` 抛 `Undefined target method`，整个模组的补丁全部不生效（构造函数中断）。
2. 游戏内「查看剧本」打开的**不是**原版页面，而是 **ScenarioAmender** 的 `Page_MidGameEditor`
   （继承 `Page_ScenarioEditor`）。用 `GetType() == typeof(...)` 会漏掉它，必须用 `is`。
3. 页的窗口有 18px 的 `Window.Margin`；主题窗口要在 group 里画满，因此把 Margin 调到 8。

## 已知

- 右栏说明的文字仍是游戏自己的富文本样式（标题粗体、颜色），没有换成 Core 的排版。
- 只支持 1.7。
