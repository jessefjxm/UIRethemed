# UI Rethemed - Options（设置）

「选项 / 设置」窗口的 UI Rethemed 风格重制，作为附属模组接在 LazyFridayStudio 的 UI Rethemed 系列后面。

![设置窗口](docs/options.png)

## 做了什么

- 窗口：Core 的窗口底、蜂巢标题栏（图标 + 「选项」+ 关闭键），没有原版那种 1 像素边框。
- 窗口：`Margin=0`、主题圆角窗口铺满整窗，标题栏是系列的蜂巢样式。
- 左侧分类是**面板 + 等宽 chip 竖排**（`BGLight` 面板、`BG` 底 chip、选中亮绿），图标仍是游戏原本的。
- 右侧内容：`CoreWidgets.Panel` 标题面板；每一行标签在左、控件在右——勾选是 Core 绿色方勾，
  按钮是 `BG` 底 + `BGDark` 描边的 chip（悬停提亮），滑条是 Core 的蓝色滑条。
  （第一版直接用 `CoreWidgets.Button`，它的面色只比面板亮 14%，玩家反馈"和黑面板糊在一起"，已换成 chip。）
- 底栏：一个绿色的「确定」主按钮。

## 怎么做到的：按窗口作用域换行，不重写任何选项

RimWorld 1.7 的设置页是 def 驱动的，每一行只有三种来源：`Listing_Standard.CheckboxLabeled`、
`ButtonTextLabeledPct`、`SliderLabeled`（外加 1 处 `Widgets.CheckboxLabeled`、若干 `ButtonText`、
`DrawOptionBackground`）。

本模组**只在它自己绘制的那一段里**把这些方法换成 Core 的画法（`OptionsScope.On` 标志，
在 `Dialog_Options.DoWindowContents` 的 patch 里打开、画完关闭），于是：

- 所有分类的所有行自动主题化，包括别的模组通过 `OptionCategoryDef` 注册的分类；
- 行内容、行为、提示、存档写入全部还是游戏自己的代码，没有一行选项被复制；
- 窗口一关，作用域立刻结束，游戏里其它任何列表（包括别的模组的设置对话框）保持原版画法。

窗口本身：`DoWindowContents` 前缀接管（`doWindowBackground = false`，`doCloseX = false`），
自己画标题栏、分类列表、面板和底栏；`InitialSize` 换成设置里的尺寸；内容区通过反射调用
私有的 `DoOptions(category, rect)`，所以 scrolled 区域、Mod 列表、每个分类的滚动位置都还是原版的。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedOptions\Source
dotnet build UIRethemedOptions.csproj -c Release -p:NuGetAudit=false
```

产物落在 `..\1.7\Assemblies\`；装机＝把 `About/ Common/ 1.7/ LoadFolders.xml` 复制到
`Mods\UIRethemedOptions\`。游戏在跑时 DLL 被占用，先关游戏再复制。

## 已知 / 未做

1. Mod选项 分类顶部那个搜索框还是原版控件（`QuickSearchWidget` 自己画的，没换）。
2. 开发者分类里的「保存翻译报告 / 清理翻译文件」等用的 `Widgets.ButtonImage` 仍是原版图标按钮。
3. 只支持 1.7。
