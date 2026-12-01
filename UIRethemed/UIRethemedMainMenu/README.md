# UI Rethemed - Main Menu（主菜单）

主菜单（标题画面右侧那一列按钮）的 UI Rethemed 风格重制，附属模组。

![主菜单](docs/mainmenu.png)

## 做了什么（2026-12-01 重做版）

- 按钮列与链接列各有一块主题面板（`BGLight` 底、`BGDark` 边，内缩 8），大小按这一帧实际的条目算。
- 按钮是**等宽、带间距、居中**的 chip（`BG` 底、悬停描边提亮），不再贴面板左上角。
- 链接列是图标 + 文字的行（悬停 6% 白），语言选择是链接列底部的一张 chip，不再孤零零浮在右边。
- 左上角版本信息、右下角 DLC 图标、RIMWORLD 标题与 Ludeon 标志保持原样。

## 怎么做的

主菜单的每一项都是 `ListableOption`，`OptionListingUtility.DrawOptionListing` 逐项调用
`ListableOption.DrawOption`，而 `DrawOption` 里就是一句 `Widgets.ButtonText`。所以：

1. `MainMenuDrawer.DoMainMenuControls` 的 prefix 打开作用域、finalizer 关闭；
2. `OptionListingUtility.DrawOptionListing` 的 prefix 在按钮列（不含 WebLink 的那一份列表）后面画面板；
3. `Widgets.ButtonText` 在作用域内换成 Core 的按钮。

作用域只在主菜单这一段，所以别的任何界面（包括游戏内菜单——那是 **UI Rethemed - Main Bar** 的
`MenuWindow` 在画，它的补丁只在 `MenuWindow.InContents` 时生效）都不受影响。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedMainMenu\Source
dotnet build UIRethemedMainMenu.csproj -c Release -p:NuGetAudit=false
```

装机：`About/ Common/ 1.7/ LoadFolders.xml` → `Mods\UIRethemedMainMenu\`（先关游戏）。

## 测试

主菜单要**不带 autostart 存档**启动才能看到：新建一个只有 `Config/` 的 profile（`testdataMainMenu`），
`-savedatafolder=...\testdataMainMenu`。从游戏内「退出到主菜单」在这台机器的 modlist 下会卡在清图
（RimWorld 的长事件，与本模组无关），不要用那条路。

## 已知

- 链接列没有面板背景（它们是图标 + 链接，不是按钮）。
- 面板高度按选项累计，若某个模组在主菜单里塞了很长的选项会自动变高。
- 只支持 1.7。
