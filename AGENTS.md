# rimworld-mod-lab · 本项目的约定

> 只写会改变 agent 行为、不写就会踩坑的规则。机器级约定见 `C:\Users\Lenovo\.dsh\AGENTS.md`
> 与工作区根 `..\AGENTS.md`。

## 1. 实机测试一律在 Anode 座位里跑（用户 2026-11-30 明确要求）

- RimWorld 测试**不要**在桌面会话（session 1）起游戏，也不要杀桌面上用户正在玩的 RimWorld。
  用 Anode MCP（`mcp__anode__*`）：`seat_lease action=acquire` → `seat_exec` 跑
  `D:\Program\Anode\seat-clean.ps1` → `steam_launch`/`seat_run` 起游戏 → `seat_screenshot` 取证。
- 起游戏：`steam_launch` appId `294100`，参数 `-savedatafolder=D:\工作综合区\rimworld-mod-lab\<profile>`。
  Steam 留在桌面（session 1），座位里的游戏连它；**不要**在座位里再起一份 Steam。
- 自动进档：把要测的 `.rws` 复制成 `<profile>\Saves\autostart.rws`，**不带** `-quicktest` 启动；
  `Prefs.xml` 里 `devMode=True` 时启动即读档。profile 的 `Config\` 从 `testdata19` 之类的模板复制，
  需要额外的 mod 就改 `Config\ModsConfig.xml` 的 `<activeMods>`。
- 桌面游戏与座位游戏**共享** `%LocalAppDataLow%\...\Logs\Player.log`：两边同时跑时日志会被后启动的实例覆盖，
  所以判据优先用**座位截图 A/B**，不要只信日志。（座位里可先用 `Get-CimInstance Win32_Process` 看实例的
  `CommandLine` 确认哪个 pid 是自己的。）
- 座位分辨率会随 lease/重启变化（见过 1280×720、1920×1080）：每次截图后按当次截图坐标点击，
  不要复用上一轮的像素坐标。
- 座位是共享的：起东西前先 `seat_status` / `seat_lease action=status`；看到别人起的 RimWorld 实例
  （别的 `-savedatafolder=`）**不要杀**，只操作自己起的那个 pid。
- 收尾：杀掉自己起的进程（`seat_kill_process`），`seat_lease action=release`；
  不要 `anode quit` / `seat_stop`（会关掉座位里所有 agent 的程序）。

## 2. Waves 兼容包（2026-11-30）

- 源码 `src/RimExodusWaves/`，装机 `Mods/RimExodusWaves`，packageId `RimExodus.WavesCompat`。
- 交接/原理/未完成项：`..\交接-2026-11-30-Waves兼容.md`。
- 测试档模板：`testdataWaves/`（= testdata19 的 Config + 无名安息处1.rws 作 autostart）。
- 发布物：Steam 创意工坊 `3848620944`；GitHub <https://github.com/jessefjxm/RimExodusWaves>。
- **下次发 mod / 改工坊描述 / 建仓库先读 `..\交接-2026-11-30-Waves兼容.md` §8–§10**：
  工坊描述**分语言**（`SetItemUpdateLanguage` + 每种语言一次 Submit，`?l=` 校验）、
  游戏自带「更新」不会改描述、新条目约 2 分钟才 public（`result=9` 不是失败）、
  `About/Preview.png` 就是工坊预览图。

## 2.1 方案页 UI 主题化（2026-11-30）

- 源码 `src/UIRethemedAssign/`，装机 `Mods/UIRethemedAssign`，packageId `local.UIRethemedAssign`。
- 交接（调研结论、架构、实机记录、未做项）：`..\交接-2026-11-30-方案页UI主题化.md`。
- 测试档 `testdataAssign/`（= testdata19 的 Config + autostart.rws，`ModsConfig` 里加了本模组）。
- **不要**用 Harmony 去 patch `MainTabWindow_PawnTable.DoWindowContents`：Work / Schedule 会把它
  报成「别的模组改了这一页」。本模组走 XML 换 `MainButtonDef.tabWindowClass`。
- 系列作者的 API 文档在工坊 `3832843406/README.md`（49 KB）+ `Core/Docs/Images/`；
  DLL 无混淆，`ilspycmd` 可直接读（照 `UIRethemed.Schedule` / `Work` 的骨架抄）。
- 构建：`cd src\UIRethemedAssign\Source && dotnet build UIRethemedAssign.csproj -c Release -p:NuGetAudit=false`。
  游戏在跑时 DLL 被占用，先杀进程再复制。

## 2.2 UI 主题化系列（进行中，2026-11-30 起）

- **新会话先读 `..\交接-2026-12-02-UI主题化-接续.md`**：现状、待办清单、编译/装机/实机流程、坐标、坑。
  12-01～12-02 的逐轮流水（含失败尝试）是档案：`..\交接-2026-12-01-UI主题化-接续.md`。
- 目标与进度：`..\交接-2026-11-30-UI主题化系列.md`（六个界面，每个一个附属模组）。
- 已完成：方案页 `UIRethemedAssign`、设置菜单 `UIRethemedOptions`、剧本编辑器 `UIRethemedScenario`、
  主菜单 `UIRethemedMainMenu`、新建殖民地 `UIRethemedNewColony`、MOD 配置 `UIRethemedModsConfig`、
  读档 `UIRethemedLoadGame`（packageId 都是 `local.UIRethemedXxx`）；六个界面已完成；
  `testdataAssign` 与 `testdataMainMenu` 的 `ModsConfig` 都已加入。
- **Harmony 参数名**：这些 Page 的 `DoWindowContents` 参数名有 `rect` 也有 `inRect`，prefix 用位置参数 `Rect __0`；
  用命名参数会抛 `Parameter not found`（`PatchPages` 已逐页 try/catch）。
- ⚠ **不要用 `harmony.PatchAll(assembly)`**（2026-12-02 真因）：一个类绑定失败（歧义重载就够）会让它
  停在那一类，**后面所有 `[HarmonyPatch]` 类全部不挂**，表现为「改了实机完全没变化」。改成逐类
  `harmony.CreateClassProcessor(type).Patch()` + 每类 try/catch；检测特性用
  `GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0`（`GetCustomAttribute<T>()` 在「一类挂两个特性」时会抛）。
  同名多载的方法（`Widgets.HorizontalSlider`）必须写**完整参数表**。
  实机「没变化」先查 `Player.log` 的 `could not apply its patches` / `patch class ... failed` / `Ambiguous match`。
- 主菜单要**不带 autostart** 的档才能看到：`testdataMainMenu`（只有 Config/）；从游戏内退出到主菜单会卡清图。
- `Page_ScenarioEditor` 没有 `PostOpen`（是 `PreOpen`）；patch 不存在的方法会让整个 `PatchAll` 失效——新模组都包 try/catch。
- 游戏内「查看剧本」是 ScenarioAmender 的 `Page_MidGameEditor : Page_ScenarioEditor`，类型判断要用 `is`。
- 两条路线：有自己窗口类的用 **XML 换 `tabWindowClass`**（不要 patch `MainTabWindow_PawnTable`）；
  内容多但行样式统一的（设置菜单）用**按窗口作用域换 `Listing_Standard` 三个行方法 + `Widgets.CheckboxLabeled`
  /`ButtonText`/`DrawOptionBackground`**，作用域开关只在自绘那一段打开。
- **家具规范**（2026-12-01 §7.2 修订）：面板 `BGLight` 底 + `BGDark` 边、**带 30px 标题条**
  （`CoreWidgets.Panel(rect, title, icon, out bar, 0)`）；按钮 `Lerp(BG, 138灰, 0.14)` 面 + `138 灰` 边；
  主按钮 `raised:true`+`HighlightGreen`；页面 `Margin=0`、`drawShadow=false`、内容 `GetMainRect` 内缩 12
  **并再下移 40 让出标题栏**；chip 高 38–40 间距 8、列表行高 26 间距 7（链接行按 `Text.CalcHeight` 实测）。
  `SeriesUi.cs` 每个模组各带一份。
- **不要用 prefix 返回 false 接管游戏自己的列表绘制**：会跳过别的模组后加载的 prefix
  （ScenarioAmender fork 就是在 `OptionListingUtility.DrawOptionListing` 的 prefix 里换「查看剧本」的动作）。
  只画背景、返回 true，行交给 `ListableOption.DrawOption` 的 patch。
- `Widgets.DrawWindowBackground` 有两个重载，patch 必须给参数类型，否则 Ambiguous match 会**中断整个 PatchAll**。
- `Page_ModsConfig` **自己覆盖了 `Margin => 25f`**：只 patch `Window.Margin` 对它无效，得单独 patch 它的 getter，
  否则主题窗口套在 25px 框里、关闭按钮露在框外。
- `SeriesUi.Chip` 内部已经处理点击；patch 里再判一次点击会被第一次吞掉（主菜单「点了没反应」就是它），用 `clickable: false`。
- **页脚按钮别只靠 `Widgets.ButtonInvisible`**（= `GUI.Button`，要它自己吃到 MouseDown）：页面上的滚动视图会先吃掉 MouseDown，页脚就整片点不动（用户报的「卡死」）。`SeriesUi.Click` 用 `Event.rawType == MouseUp` + `Mouse.IsOver` 兜底，`rawType` 不是 `type`——事件被前面 Use() 过以后只有 rawType 还留着原值。
- **同一方法上不要挂两个干同一件事的 prefix**：角色卡曾同时挂「画底板」和「画角色卡」，底板比卡片大 3px，那条 1px 灰线被当成「技能块右边多余的细边」查了两轮。
- **面板的边用 `SeriesUi.PanelEdge`**（`Lerp(BGLight, 138灰, 0.45)`），不是 `BGDark`：BGDark 边在 BG 黑底上只差 7 点色阶，子面板没有轮廓，整页看起来就是「所有二级面板叠在一起」（用户 2026-12-01 图2/图6 的原话）。改的是 `SeriesUi.Panel` 一处，七个模组各带一份。
- **`Window.windowRect` 在窗口自己的 GUI 回调里改不动**：`Window.OnGUI` 是 `windowRect = GUI.Window(ID, windowRect, ...)`，在 `DoWindowContents`/它的 prefix 里改会被返回值覆盖。要改窗口尺寸只能走 `InitialSize`（创建时读一次），除非把 `resizeable` 打开走 `resizeLaterRect`。
- **页脚那行提示走 `Widgets.Label(Rect, TaggedString)` 重载**（`"Key".Translate()` 是 TaggedString），`(Rect,string)` 的补丁抓不到；补时小心别把 `Busy` 重入标志弄丢。
- **按钮的边必须是 `HighlightGray(138)`**：本体按钮是 `Lerp(BG, 灰, 0.14)` 面 + 138 灰边；
  `BGDark(14)` 边在 `BG(21)` 上只差 7 点色阶，看着像 label（这是「所有按钮要看得见」的根因，不是缺底带）。
- `CoreWidgets.Icon(name)` 只认作者图标集里的名字（`scroll`/`sliders`/`list`/`folder`/`pencil`…），
  不存在的名字会画成红色缺失贴图。
- 主菜单是在 `BeginGroup(paneRect)` 里画的，面板/控件超出 group 左边或上边会被裁掉——面板要从列原点开始画，内容自己内缩。
- 主菜单作用域挂在 `MainMenuDrawer.MainMenuOnGUI`（不是 `DoMainMenuControls`，那样翻译公告与 DLC 条在作用域外）。
- 系列作者 API 文档：工坊 `3832843406/README.md` + `Core/Docs/Images/`；DLL 无混淆可反编译。
- RimSaves 的**源码随工坊发布**（`…\294100\1713367505\Source\1.6\RimSaves.cs`）。它给
  `Dialog_FileList.DoWindowContents` 挂默认优先级 prefix 整幅自绘；主题化要挂 **priority 800** 的 prefix 抢在前面画背景、
  返回 true 让它继续画，作用域控件才能生效。**不要**给它加标题栏（它从 `inRect.AtZero()` 画，会被压住搜索框）。

## 2.3 鸦液 × Living Waters 兼容（2026-12-01）

- 源码 `src/RavenLiquidLWCompat/`（已发布：GitHub <https://github.com/jessefjxm/RavenLiquidLWCompat>、
  工坊 `3849166632`），装机 `Mods/RavenLiquidLWCompat`，packageId `jessefjxm.RavenLiquidLWCompat`。
- 原理、证据链、未做项：`..\交接-2026-12-01-鸦液-LivingWaters兼容.md`。
- LW 的判定入口是 `RimWorldRivers.WaterField.ClassifyRaw`（private static）：**没有 `waterDepthShader`
  的水地形 = Marsh（沼泽）**，于是鸦液湖被盖一层深橄榄泥水、且拿不到湖泊层。渡鸦族的鸦液地形
  刻意不写 `waterDepthShader`（它自己用 `Raven/LiquidSurface` 画），所以必然踩这个坑。
- **不要**用 XML 改 `<waterBodyType>Other` 绕开：本体钓鱼/鱼群/水体追踪直接读这个字段
  （`WaterBody.SetFishTypes`、`Designator_ZoneAdd_Fishing`），改了等于砍掉鸦液湖钓鱼。
- LW 内部 **kind 4 = 海**（`seaDistance[i] = kind==4 ? 0 : 18`），别把鸦液标成 Other；
  要“不画”就标成 0（None）。
- 不启动游戏的验证：`_probe/RavenLWProbe`（反射目标 + Harmony 真绑定，2026-12-01 全过）；
  实机（座位 `testdataRavenLWSmoke` 最小档）已验证三补丁挂载、`VertexPostfix` 真的被调用、20 个 LW 材质反射成功、零异常；
  **鸦液格上的最终画面 A/B 仍未做**。

## 2.4 发布 mod：GitHub + Steam 创意工坊（2026-12-01 实战，照抄）

- 完整流程：`..\交接-2026-11-30-Waves兼容.md` §8–§10；本轮新增的坑：`..\交接-2026-12-01-鸦液-LivingWaters兼容.md` §9。
- **GitHub**：本机 SSH 直推 `git@github.com:jessefjxm/<repo>.git`（`ssh -T git@github.com` 应回 `Hi jessefjxm!`）。
  仓库根＝源码目录，`.gitignore` 忽略 `1.7/` 与 `Source/obj|bin`；`About/Preview.png`、`About/PublishedFileId.txt` 入库。
  空仓库特征：`git ls-remote` 退出码 0 且**无任何 ref** → 直接 `git push -u origin main`。
- **创意工坊**：座位里起游戏 → 主菜单「MOD 配置」→ 选中本 mod → 右上「高级…」→「上传到 Steam 创意工坊」
  → 两个确认框（第二个「是(N)」要等倒计时走完）。成功后 `Mods/<mod>/About/PublishedFileId.txt` 立刻写入；
  **新条目约 2 分钟才 public**（这期间 `GetPublishedFileDetails` 返回 `result=9`，不是失败）。
- ⚠️ **上传用的 profile，`ModsConfig.xml` 的 `activeMods` 必须含 `ludeon.rimworld`（和启用的 DLC）**。
  只写 `brrainz.harmony` + 自己的 mod 会让 `LanguageDatabase.InitAllMetadata` 抛 `No default language found!`，
  游戏弹「Recovered from incompatible or corrupted mods errors」并停用全部模组 —— 这是**假故障**，别去查自己的 mod。
- ⚠️ 座位 1280×720 时**把 `Prefs.xml` 改成 `<fullscreen>True</fullscreen>`**：窗口模式底部那排按钮
  （获取Mods / 保存并应用）会被任务栏切掉，点不到。
- **手写模组设置文件**（跳过 UI 改设置）：必须放 `Config/Mod_<FolderName>_<Mod 子类名>.xml`，形状是
  `<SettingsBlock><ModSettings Class="命名空间.类">…</ModSettings></SettingsBlock>`；写成 `<ModSettings>` 直接被忽略。
  `Scribe_Values.Look` 会省略等于默认值的字段。
- **工坊说明必须中/英分开单独推，不要把中文混进默认英文说明里**（用户 2026-12-02 明确要求）。
  两次独立提交：默认（英文）不调 `SetItemUpdateLanguage`；`schinese` 先 `SetItemUpdateLanguage(h,"schinese")`
  再 `SetItemTitle/SetItemDescription` → `SubmitItemUpdate`。`About/About.xml` 的 `<description>` **只放英文**
  （它既是游戏内说明，也是将来新建条目的默认说明）；中文放 `schinese` 本地化。
- 现成工具：`_attic/wsfix-rlw-20261202/`（=`_attic/wsfix-devmod/ZZWorkshopFix-v3` 的副本，dev mod，
  `[StaticConstructorOnStartup]` 读 `target.txt`/`mode.txt`/`title.txt`/`<mode>.txt` 后 Submit；**不动预览/标签/内容**）。
  用法：改 `mode.txt`(`english`|`schinese`) + `title.txt`，装到 `Mods/ZZWorkshopFix`，用含 `local.wsfix` 的最小档起一次游戏。
  校验：抓 `?l=english` / `?l=schinese` 页面，解析 `workshopItemTitle` / `workshopItemDescription`，数中文字符。
- **工坊说明只在创建条目时写一次**（`Workshop.SetWorkshopItemDataFrom(creating:true)`）；之后要改就调 SteamUGC。
  ⚠️ 游戏里点「更新到 Steam 创意工坊」会**把默认标题改回 `About.xml` 的 `<name>`**——内容更新完记得再推一次英文（标题+说明）。
- 预览图就是 `About/Preview.png`（1280×720 PNG）；工坊 Gallery 多图只能网页手动加。

## 3. 旧规矩（仍有效）

- 本机禁永久删除：临时产物 `mv` 进 `_attic/`，不要 `rm`。
- 构建 RimExodus 1.7 用 `dotnet build ... -p:RimWorldDir="D:\program\steam\steamapps\common\RimWorld"`
  （见 `交接-2026-11-29-第五次.md §1`）。
