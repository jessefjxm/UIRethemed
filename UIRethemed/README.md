# UI Rethemed — 附属模组系列

把原版 RimWorld 1.7 的界面换成 [UI Rethemed](https://steamcommunity.com/sharedfiles/filedetails/?id=3832843406)
（LazyFridayStudio）那套皮肤：`BG(21,25,29)` 窗口底、`BGLight(47,51,55)` 面板、
`Lerp(BG,138灰,0.14)` 按钮面 + `138 灰` 描边、`HighlightGreen(44,172,65)` 强调色、
30px 面板标题条、6px 圆角。

每个界面一个独立模组，可以只装需要的：

| 模组 | 作用 | 截图 |
|---|---|---|
| `UIRethemedAssign` | 方案页（Work tab 风格的任务分配页） | `docs/before-after.png` |
| `UIRethemedOptions` | 设置菜单 | `docs/options.png` |
| `UIRethemedScenario` | 剧本编辑器 | `docs/scenario.png` |
| `UIRethemedMainMenu` | 主菜单 | `docs/mainmenu.png` |
| `UIRethemedNewColony` | 新建殖民地的六个页面 | `docs/newcolony-scenario.png`、`docs/newcolony-pawns.png` |
| `UIRethemedModsConfig` | MOD 配置 | `docs/modsconfig.png` |
| `UIRethemedLoadGame` | 读档（兼容 RimSaves） | `docs/loadgame.png`、`docs/loadgame-vanilla.png` |

## 依赖

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [UI Rethemed - Core](https://steamcommunity.com/sharedfiles/filedetails/?id=3832843406)（提供 `CoreWidgets` 与 Phosphor 图标）

## 构建

```bash
cd UIRethemed/UIRethemedOptions/Source
dotnet build UIRethemedOptions.csproj -c Release -p:NuGetAudit=false
```

输出到 `../1.7/Assemblies/`。把整个模组目录（`About`、`Common`、`1.7`、`LoadFolders.xml`）复制到
`RimWorld/Mods/` 下即可。游戏运行中 DLL 被占用，先退出游戏再复制。

## 说明

- 六个 `Source/SeriesUi.cs` 是同一份文件（只差 namespace），改样式要六处一起改。
- 设计规范、逐轮修订记录与踩过的坑（Harmony 参数绑定、PatchAll 静默丢失、RimSaves 自绘等）
  见仓库根目录的 `HANDOFF-UI主题化.md`。
- 读档页在装了 RimSaves 时只做「框住」：它从窗口原点自绘搜索/文件夹/预览，加标题栏会压住搜索框。
