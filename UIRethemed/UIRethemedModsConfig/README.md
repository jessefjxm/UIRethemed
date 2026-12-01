# UI Rethemed - Mod Config（MOD 配置）

「MOD 配置」页面的 UI Rethemed 风格重制，附属模组。

![MOD 配置](docs/modsconfig.png)

## 做了什么

- 窗口：`Margin=0`、主题圆角窗口铺满整窗，蜂巢标题栏带关闭按钮；页面自己的 `Margin`（这页把它覆盖成 25）也被清零，
  否则主题窗口会被套在一个 25px 的框里、游戏的关闭按钮跑到框外。
- 两列模组列表（禁用 / 启用）各坐一块主题面板；选中行是主题的绿，奇数行有一点提亮。
- 右侧模组详情也是一块主题面板（预览图、名称、作者、包名、游戏版本、描述、依赖/冲突提示都是游戏自己画的）。
- 页面上的按钮全部换成主题 chip：自动排序、获取Mods…、取消订阅…、保存/读取列表…、保存并应用。
- 搜索框仍是游戏自己的（`QuickSearchWidget`），只是画在主题窗口上。

**页面内容、布局与行为完全没有改动**：拖拽排序、多选、右键菜单、警告图标、版本兼容提示、Steam 订阅状态、
依赖与冲突检查都还是游戏自己的代码；改的只是它们被画出来的样子。

## 怎么做的

- `Page_ModsConfig.DoWindowContents` 的 prefix：画窗口与标题栏，然后把 `rect` 往下挪 48px 再做剩下的布局
  （用 `ref Rect` 改参数，页面自己的布局数学完全不用动）。
- 列表与详情面板：`DoModList` / `DoModInfo` 的 prefix 各画一块 `SeriesUi.Panel`（它们在页面自己的 group 里被调用，
  坐标天然对齐）。
- 行：作用域内 `Widgets.DrawLightHighlight` → 淡色，`DrawHighlightSelected` → 主题绿。
- 按钮：作用域内 `Widgets.ButtonText` → `SeriesUi.Chip`；`Widgets.CheckboxLabeled` → Core 方勾。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedModsConfig\Source
dotnet build UIRethemedModsConfig.csproj -c Release -p:NuGetAudit=false
```

装机：`About/ Common/ 1.7/ LoadFolders.xml` → `Mods\UIRethemedModsConfig\`（先关游戏）。

## 已知

- 列标题「禁用 / 启用」还是游戏的原版白字（`Widgets.Label`，没单独去换）。
- 底部那几个 150 宽的按钮文字会被截断（游戏给的就是 150，原版也截断）。
- 只支持 1.7。
