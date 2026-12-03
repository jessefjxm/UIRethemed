# UI Rethemed 附属模组：架构与补丁策略

本仓库是 `Lazy Friday Studio` 的 [LFS] UI Rethemed 系列的**附属模组**（`local.UIRethemed*`），
不修改、不替换核心 mod。Core（工坊 `3832843406`，`LazyFridayStudio.UIRethemed.Core`）提供
`UIRethemed.Core` 程序集：主题色板、`Rounded` 绘制、`CoreWidgets` 家具、窗口/标题栏、失败兜底。

## 1. 目录与产物

| 路径 | 作用 |
|---|---|
| `src/<模组>/Source/` | 开发用源码树（含 `obj/`，不提交） |
| `UIRethemed/<模组>/Source/` | 仓库里的源码副本，**与 `src/` 同步提交** |
| `UIRethemed/<模组>/About/` | `About.xml`、`Preview.png`、`PublishedFileId.txt` |
| `UIRethemed/<模组>/docs/` | 该模组的实机截图（README 引用） |
| `UIRethemed/workshop/` | 工坊发布用：每模组 `description-{en,zh}.txt` + `Preview.png`；清单 `mods.json`（全部）或 `<模组>-update.json`（单个） |
| `src/<模组>/1.7/Assemblies/<模组>.dll` | 构建产物（gitignore），装机时复制到 `RimWorld\Mods\<模组>\1.7\Assemblies\` |

每个模组都是独立 package（`local.UIRethemedAssign` 等），`About.xml` 只依赖 Core（读档另依赖 RimSaves）。

## 2. 两条技术路线

1. **能换窗口类的页面**（Scheme/Assign 这类 `MainTabWindow_*` 或 `Page_*`）：用 XML 把
   `MainButtonDef.tabWindowClass` 换成自己的子类，在子类里画主题窗口。Work / Schedule 例外：**不要** patch
   `MainTabWindow_PawnTable.DoWindowContents`，游戏会报「别的模组改了这一页」。
2. **不能让出绘制的窗口**（Mod 配置、主菜单、读档……）：在对方 `DoWindowContents` 上挂 prefix，
   **画背景/标题栏后返回 true**，把控件绘制留在对方手里；再用作用域内的 `Widgets.*` 补丁换皮。
   读档窗口的 RimSaves 就是这一类的极端例子（见 `design/rimsaves-geometry.md`）。

原则：**只换皮，不接管绘制**。prefix 返回 false 会跳过别的模组后加载的 prefix（ScenarioAmender 的
「查看剧本」就是这样被顶回原版的）。

## 3. 作用域与兜底

- 每个模组有 `Failsafe`（Core）：补丁里抛异常只记一次并停用该模组，不拖垮整个 UI。
- 作用域开关（`LoadGameScope.On` 这类）只在本次绘制期间有效，由同一方法的 finalizer 清掉；
  补丁里先判作用域，越界的控件一律放行。
- 所有 `Harmony.PatchAll` 都包 try/catch，并优先用 `CreateClassProcessor(type).Patch()` 逐类应用，
  避免一个类绑定失败让后面的类全部静默丢失（见 `problems/harmony-imgui-pitfalls.md`）。

## 4. 各模组与接入点

| 模组 | packageId | 接入点 |
|---|---|---|
| Core（上游） | `LazyFridayStudio.UIRethemed.Core` | 被依赖，不修改 |
| Assign（方案） | `local.UIRethemedAssign` | XML 换 `tabWindowClass` → `MainTabWindow_AssignThemed`；表格仍由游戏画 |
| Load Game（读档） | `local.UIRethemedLoadGame` | `Dialog_FileList.DoWindowContents` prefix（priority 900），RimSaves 兼容 |
| Main Menu（主菜单） | `local.UIRethemedMainMenu` | `MainMenuDrawer.MainMenuOnGUI` 作用域 |
| Mod Config（MOD 配置） | `local.UIRethemedModsConfig` | `Page_ModsConfig` prefix + 单独 patch 它的 `Margin` getter |
| New Colony（新建殖民地） | `local.UIRethemedNewColony` | `Page_ConfigureStartingPawns` 等页面的 prefix + 自绘角色页 |
| Options（设置） | `local.UIRethemedOptions` | `Dialog_Options` 等 + `Listing_Standard` 行 |
| Scenario（剧本编辑器） | `local.UIRethemedScenario` | `Page_ScenarioEditor`（`PreOpen`，没有 `PostOpen`） |

## 5. 构建与装机

```bash
cd src/<模组>/Source
dotnet build <模组>.csproj -c Release -p:NuGetAudit=false
sha256sum <模组>/1.7/Assemblies/<模组>.dll      # 必须确认哈希变了
```

装机：游戏运行时 DLL 被锁 → `mv <dll> <dll>.locked.<时间戳>` 再 `cp` 新的；**改完必须重启游戏**
（游戏不会热加载）。`.locked.*` 是垃圾文件，不要跟着上传工坊。

## 6. 已完成的模组

Assign、Options、Scenario、MainMenu、NewColony、ModsConfig、LoadGame 七个页面均已完成并上架；
Core 的 `SeriesUi.cs` 每个模组各带一份（不共享程序集，保持独立可装）。

## 7. 作者系列里已经有的，别重复造

- **`[LFS] UI Rethemed - Main Bar`（1.11.1）自带底栏读数**：日期、温度、风、时钟、速度/播放设置，
  以及 **FPS 和 TPS**（`BarItems.Performance`，默认关）。打开方式：设置 → 底部栏 → 条目里勾「FPS 和 TPS」，
  或配置里 `<barItems>Performance, Date, ...</barItems>`；显示成底栏一行 `66 FPS · 64 TPS`，颜色随健康度变。
  2026-12-03 差点为此另写一个「FPS/TPS 显示器」附属 mod——先查这个开关。
- 同一 mod 的 `cornerPanels` / `barItems` / `layout` 已经把按钮排序、分组、角标、名称都做成配置，
  再想主题化底栏时优先用它的 Def/设置，别 patch 它的绘制。
