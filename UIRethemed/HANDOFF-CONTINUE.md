# UI Rethemed 附属模组 — 接续交接（2026-12-02 16:25 第三次定稿）

> 给下一个会话用。**先读这一份**。
> 历史流水账在 `交接-2026-12-01-UI主题化-接续.md`（12-01～12-02 的逐轮记录）与
> `交接-2026-11-30-UI主题化系列.md`（系列起步）。那两份只当档案查，不要按它们逐条重做。
> 本文只写：**现在什么状态、还剩什么没做、怎么改怎么验、坑在哪**。

---

## 1. 一句话状态

七个界面模组（Assign / Options / Scenario / MainMenu / NewColony / ModsConfig / LoadGame）全部可编译、
已装机、源码与装机 DLL 哈希一致。**12-02 13:40 第六轮反馈的四类问题已在本轮修完并在座位里截图验证**
（派系顶部栏与滚动条、MOD 配置页四条、角色页右列）。剩下的只有下面 §2 三条尾巴。

- 装机 DLL 哈希：`UIRethemedNewColony.dll` = `1d148368c2ac`，`UIRethemedModsConfig.dll` = `1714203cb12e`，
  `UIRethemedLoadGame.dll` = `aec88f18dd0a`
- 代码仓：<https://github.com/jessefjxm/UIRethemed>（分支 `main`）；工作区 `src/<mod>/` 与仓库副本
  `UIRethemed/<mod>/` 两份要一起改。

---

## 1.9 本轮完成状态（2026-12-02 22:50，供下一次接手）

角色页（创建角色）已按玩家拖拽的 JSON + 布局工作台对齐，实机验证过：
- 窗口固定 1010×820（`PageSize.cs`，夹到屏幕内；1280×720 下自动 1010×680）；
- 已选择列表 = 有边灰面板 (16,52,134,窗高-120)；卡片 (162,52,462,580)；健康/关系 (636,52,358,300 / 364,354,268)；
  团队 (162,644,832,104)；页脚整宽 58；卡片内 背景故事 208×200、特性 204×224、技能 218×436；
- 配色三层：窗口黑 → 卡片/列表面板灰 → 卡片内块（深色标题条 + 边框）。

测试循环：`-savedatafolder=...testdataAssign -uitabletest` → 自动读档 → 约 90～110 秒角色页自动弹出。
（读档后 `Game.InitData` 为 null，TestEntry 会自建并用地图里的殖民者填充。）

存档对话框：信息面板高度与边框已修（见 2.3）。

仍未做：确认框（Dialog_MessageBox）鼠标按钮在实机上点不动（键盘 Enter 可以）；长列表滚动条交互未实测。

## 2. 还剩什么

### 2.1 进创建角色页卡顿（唯一没定位的）

用户 12-02 13:40：「角色创建UI又是卡半天才能进去！又出这个bug！」。
**三轮座位测试（1920×1080、testdataNoLoadProgress）都没复现**：文化形态页点「继续」后角色页立刻出来。
所以既没有证据说明是本模组，也没能排除。下一步仍是加计时日志（`Page_ConfigureStartingPawns.DoWindowContents`
前后、`CharacterPage.Draw` 前后、`CharacterCardUtility.DrawCharacterCard` 前后），而不是猜。

### 2.2 确认框的鼠标按钮点不动（新发现，待查）

> 注：16:00 之后这一版（`405b233c`）改过角色页卡片的底边，`newcolony-*` 截图是 16:16～16:21 与
> 16:37 两批拍的；若要严格按「截图晚于 DLL」，下一次跑档时顺手把其余几张重拍一遍。

12-02 16:20 实机：`Dialog_MessageBox`（落地被污染提示）的「返回 / 确认」用鼠标点没反应，
**键盘 Enter 能确认**。位置核对过：按钮可见范围 (960..1128, 692..714)，点在 (1050,700) 没触发。
可能是 `SeriesUi.Click` 里的 `Mouse.IsOver` 被 `Mouse.IsInputBlockedNow` 挡住（`mouseOverScrollViewStack`
或 `windowStack.CurrentWindowGetsInput`），下次先打日志确认；在此之前别动这段。

### 2.3 存档预览信息栏溢出（玩家 20:26 图）

已定位到代码：RimSaves 的 `Dialog_FileList.DoWindowContents` 里，预览面板是
`Rect(0, 230, 335, 400 - ___bottomAreaHeight)` + `Widgets.BeginScrollView(Rect(5, 235, 330, 395 - h))`，
内容用 `Listing_Standard` 画 `ARS_SavePreview*`（存档大小/种子/…/最近事件，最后是带颜色的逐行事件）。
主题给它的是 `inRect = (0, 0, window.width-16, window.height-56)` 再整体平移 (8,46)、`bandless`。
**2026-12-02 22:20 已改并实机对照**：`___bottomAreaHeight` 是从传进去的 rect 算的，主题少给 56px →
底部区更高 → 信息面板只剩约 85px（滚动条 85 高），预览文本自然溢出到下面按钮区。现在传**整高**
（`window.height`），信息区涨到约 180px（滚动条 180 高），实机 `保存` 对话框已确认。
⚠️ 还没用「带预览数据的存档」复验：本轮存了 `testdataAssign/Saves/uifix.rws`（RimSaves 同时写了
`RimSaves/Previews/uifix.dat`），下次打开保存对话框选中它，就能看到 种子/剧本/最近事件 那一长串，
确认不再溢出。信息面板底纹是 `Widgets.DrawLightHighlight`，在主题黑底上几乎看不见——玩家图中"红框"指的就是这块。
**2026-12-02 22:35 已补**：`Patch_Widgets_DrawLightHighlight` 里按高度区分（`height >= 80` 视为预览面板），
给面板加了 0.05 白底 + 55% 灰边，列表行仍用原来的 0.035。实机确认：面板有可见边框、预览文本被裁在框内
（不再盖住下面的名字栏/按钮），滚动条可翻页。`testdataAssign/Saves/uifix.rws` 就是带完整预览数据的复验档。

### 2.4 长列表的自绘滚动条交互仍未实测

测试档的派系都放得下，不出滚动条；「DEV: Show all」的勾选框也没点中。
下次弄一个 12+ 派系的档，确认：①滚轮；②拖 thumb；③点轨道；④拖动时 thumb 跟随。

## 2.9 已修掉的东西（别再改回去）

1. **根因：`PatchAll` 被歧义方法打断，上一轮所有特性补丁根本没挂上。**
   `Widgets.HorizontalSlider` 有两个重载，`[HarmonyPatch(typeof(Widgets), nameof(...))]` 抛
   `AmbiguousMatchException`，`harmony.PatchAll(assembly)` 在它那里中断 —— 排在这个类后面的
   `Patch_DialogFaction_InitialSize`、`Patch_FactionUIUtility_FillRect` 全部没生效。
   所以 12-02 13:54 那轮「加了二级标题、滚动条收进面板」只有手写的 `DialogFrame` 部分起作用，
   滚动条补丁一次都没跑——这就是「改了五六次都不对」的真因。
   修法（`UIRethemedNewColonyMod.cs`）：
   - 不再用 `PatchAll`，逐个类型 `harmony.CreateClassProcessor(type).Patch()` 并各自 try/catch；
   - 检测特性用 `type.GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0`
     （用 `GetCustomAttribute<T>()` 会在「一个类挂两个 `[HarmonyPatch]`」时抛
     `Multiple custom attributes`，因为外层 try 又把整轮吞了）；
   - 滑块补丁按**完整参数表**指定重载。
2. **派系对话框**（`ThemedDialogs.cs`）：
   - 顶部不再是一条空的 caption 条：`FactionBar` 在列表画完之后用主题的二级标题铺满
     「派系 / 文化 / 关系 / 好感度 / 敌对派系」五列（列宽对齐 `DrawFactionRow` 的 90/40/60/70/54 列），
     并盖掉原版 `EnemyOf` 文本；
   - 滚动条改成主题自绘：从**面板顶边**（plate.y+6）到底边，12 px 宽、距面板右边界 8 px；
     原版滚动条用 `Widgets.BeginScrollView` 的 prefix 关掉（`FactionBar.Drawing` 作用域），
     拖动/点击/滚轮都驱动对话框自己的 `scrollPosition`（反射取字段）；
   - 窗口高度改成 `76 + 行数*80 + 40 + 26`，上限 `screenHeight-110`；**行数放得下就没有滚动条**，
     不再出现「列表下面 80 px 空档」或「滚动条压边框」；
   - 行的隔行高亮用 `DrawLightHighlight` prefix 补宽 40 px，免得右端出现一条接缝。
3. **MOD 配置页**（`Patches_ModsConfig.cs` + `SeriesUi.Heading`）：
   - 详情面板从 group 顶边开始画（原来 `r.y-5` 被 group 裁掉 → 没有上圆角和顶边）；
     group 再下移 6 px、缩短 22 px，让预览图不再盖住面板顶边，面板底边上抬到页脚带上方 12 px；
   - 模组名：`ModMetaData.Name` 是 `string`，走 `Widgets.Label(Rect,string)` 重载，
     新加 `Patch_Widgets_Label_String` 把 Medium 字体、40 px 高的那一行换成 `Headings.Secondary` 样式；
   - 「禁用 / 高级…」两个按钮：向右内缩 8 px、用 chip 画（**不要加图标**：WidgetRow 的宽度是按
     纯文字算的，加 18 px 图标会把「禁用」「高级…」挤成「…」「高…」——本轮踩过一次）；
   - 页脚：`SeriesUi.FooterBar` 后补 `Rounded.WindowBorder(rect)`，底边窗框不再被灰带盖掉。
4. **角色页右列**：本轮没改代码；上一轮 `CharacterPage.RightColumn` 的改动在实测里已经是
   「健康 / 关系 两块铺满右列 + 团队技能总和吸底」，与用户 13:40 图5 的问题对上了。
5. **异象设置对话框**：实测重开（选好难度 → 异象设置），标题栏下面的空档已经没有了
   （13:40 图2 的那条）；「异象设置…」按钮本身是好的，**只有没选难度时**才弹「请选择一个难度」。
6. **MOD 配置第二轮（16:00 用户图1）**：
   - 详情面板右边界消失：页面 group 在内容右边裁切，面板原来伸到 group 外 5px，填充被裁、边框没了；
     现在 `r.width -= 6` 让整张卡（含边框）落在裁切区内；
   - 禁用/启用面板上顶搜索框、下压按钮：面板顶从 `area.y-5-Head` 改为 `area.y-Head`（不再伸进搜索框），
     列表区域高度再减 12px，面板底 = `area.yMax+4`，行和面板都不再进页脚带；
   - 行首的 Steam/文件夹图标 24px 压边框：新增 `ContentSourceUtility.DrawContentSource` prefix，
     改画 16px、内缩 6px，tooltip/点击照旧；
   - 页脚按钮行再上抬 8px，离窗口底边留白。
7. **角色页第二轮（16:00 用户图2/图3）**：
   - 左侧「已选择/丢弃」的人物卡加宽：`DrawPawnList` 的左右内缩从 16 改为 6（上下仍 16），
     人物卡占满列宽，右侧不再空一条；
   - 「当前角色」卡片删掉「背景故事」块，左列只放「特性」（高度按内容算，不再整列空面板），
     右侧仍是技能；
   - 特性 chip 补 tooltip（悬停显示特性说明）；
   - 「团队技能总和」面板缩短（行高 22、内边距收紧），并**钉在页脚上方 10px**（原来停在页面给的
     矩形底边，下面空 40+px）；
   - 页脚带高 58 → **50**（按钮仍 40，上下各 5px）；
   - 卡片与团队面板之间那 55px 的空档：页面把肖像区在 summary 条处截断，而主题把 summary 面板钉到了
     页脚上方，于是卡片停在原处。现在 `DrawPortraitArea` 的 prefix 把卡片 rect 的底拉到
     「窗口底 - 页脚带 - 10 - 面板高 - 12」，卡片和面板之间只留 12px。
8. **角色页按玩家的最终版布局（19:47 的 JSON）**：
   - 玩家用 `tools/character-layout.html` 拖出最终版（`D:\Downloads\character-layout.json`），坐标是
     1010×820 画布：list 16,52,134,700 / card 162,52,462,580 / bio 172,182,208,200 / traits 172,394,204,224 /
     skills 392,182,218,436 / health 636,52,358,300 / relations 636,364,354,268 / team 162,644,832,104 /
     footer 0,762,1010,58。
   - `CharacterPage.Draw` 改成按窗口算这张网格：`cardX = 16+134+12`、`rightX = cardX+462+12`、
     `teamBottom = H-58-14`、`cardBottom = teamBottom-104-12`；健康高度 `min(300, 卡片高*0.62)`，关系占其余；
     财产生成时把关系区 62/38 分给「关系 / 财产」。
   - `CharacterPanel.Draw` 卡片内固定块：头部条 130、背景故事 208×200、特性在背景下、技能在右列；
     头部只留 性别/年龄/种系（幼年标签已删）。
   - 健康/关系/财产块改成和卡片内块同一种「抬升面板 + 标题条」样式（`CoreWidgets.Panel`），不再是裸标题。
   - ⚠️ 游戏里这页窗口实际约 1010×725（1080p），画布是 820：所以竖直方向不是像素照搬，而是按
     「卡片顶对齐列表/健康、卡片底 = 团队面板顶 - 12、团队面板 = 页脚带上方 14+104」这套关系落地，
     窗口越矮卡片越矮（19:58 实拍 `newcolony-pawns.png`）。
9. **角色页第三轮（21:0x，玩家图1 的五个标号）**：
   - 卡片从 `Theme.BG` 黑底改成 **`Theme.BGLight` 灰底二级面板**：窗口黑 → 卡片灰 → 块（标题条 + 边框）；
   - 卡片标题条 `+6..+30`，头像从 `+34` 起，名字 `+38`，chips `+80..+106`，块从 `+130` 起——标题/头像/chips 不再互相压；
   - 团队面板不再用页面给的整宽 summary 条，改成按窗口网格（`x = 16+134+12`，右到内边，`y = 底-58-14-104`）；
   - 主题页脚按钮（角色编辑器/异种人编辑器）改用**窗口**底边算 y（原来用页面内缩 rect，高 16px）；
   - 右内边距：窗口 rect 含 6px 边框，健康面板原来离内沿只有 4px，现在 `w-(16+6)` → 约 10px，和左侧 12px 基本对称。

13. **已选择列表也做成面板**（2026-12-02 22:45）：`DrawPawnList` 的 prefix 不再只是内缩页面给的
    140px 条，而是整块替换成布局里的 `(16, 52, 134, 窗口高-52-58-10)` 并画 `SeriesUi.Panel`；
    这样左侧列表和卡片/块一样是有边的灰面板（和玩家的布局工作台一致），标题/卡片都画在面板上。

10. **测试加速：试过、暂时拿掉了**（`TestEntry.cs` 已移到 `_attic/TestEntry.cs.attempt-20261202`）。
    结论先记下，别再踩：
    - 这个引擎（Waylith）的 IMGUI **不喂 `UnityEngine.Input`**：在 `Root.Update` 里 `Input.GetKeyDown` 永远 false；
      `Root.Update` 在 `Root_Entry`/`Root_Play` 里都被 override，要挂两个类。
    - 在 `Root.Update` 里读 `Event.current` 会**每帧抛异常把主菜单卡死**（点击、ESC 全无反应，连续截图 sha 一模一样）。
    - 纯 **F10 是游戏自己的截图键**（dev 模式），Ctrl+Alt+F10 也照样触发截图。
    - 走 `UIRoot_Entry.UIRootOnGUI` 的 prefix 能拿到 `Event.current`，但**主菜单里 `Current.Game` 是 null**；
      为开页临时 `new Game()` + `GeneratePawn` 会踩别的 mod：AlienRace 的 `PawnGenerator` prefix 读
      `Faction.OfPlayerSilentFail → Find.FactionManager`，没有 world 直接 NPE。
    - 在一局里从 OnGUI 里 push 页面（marker 文件自动开）把渲染搞成整屏黑（5.6 GB 内存那局）。
    **要再做**：改成「进一局后由玩家手动点一个调试按钮」，或者在 `Page_ConfigureStartingPawns` 自己的 `DoWindowContents` 里
    读一个开关，不要在 OnGUI 时序里 push 窗口。

11. **角色页窗口尺寸定成 1010×820**（2026-12-02 22:40，`PageSize.cs`）：
    玩家拖的布局画布是 1010×820，而游戏默认给这页约 1018×725，纵向永远对不上。现在
    `Patch_Page_InitialSize` 只对 `Page_ConfigureStartingPawns` 返回 1010×820（其余 Window 不变），
    并夹到屏幕内（`Min(1010, screenW-40)` / `Min(820, screenH-40)`）；1080p 下就是 1010×820，
    卡片/团队/页脚与 JSON 的绝对坐标一致；1280×720 下自动变 1010×680，整页仍在屏内（已实机验）。
12. **命令行加速方案的实测结论（2026-12-02 21:50～22:10）**：
    - `GenCommandLine.CommandLineArgPassed("uitabletest")` 能读到 `-uitabletest`（`steam_launch` 的参数确实进了命令行，
      日志第一行可见）；`Root_Entry.Update`/`Root_Play.Update` 的 prefix 能正常跑（`Root.Update` 被 override，必须挂这两个）。
    - `-quicktest` 会在 ~60s 内自动建一局（`Root_Play.SetupForQuickTestPlay`：造 Game + 生成世界 + 随机落点），
      但**这局的 `GameInitData` 是半成品**：直接 `Find.WindowStack.Add(new Page_ConfigureStartingPawns())` 后，
      页面自己的 `DoWindowContents` 每帧 NRE（`Assembly-CSharp` token 0x600bfc4+0x2b3），补了
      `startingPawnCount / allowedDevelopmentalStages / starting*Required / playerFaction` 也仍然 NRE（4550 次）。
    - 结论：**quicktest 到角色页这条路走不通**（页面依赖的正常建局流程不止这些字段，可能还有 Scenario/地图/派系相关状态）。
    - 2026-12-02 22:05 改成：`-uitabletest` 只在**已经读好一局**（`Current.ProgramState == Playing &&
      Current.Game != null && Find.CurrentMap != null` 且 `GameInitData.startingAndOptionalPawns` 非空）时，
      从 `Root_Play.Update`（不是 OnGUI）里 push 页面。代码已装进 `8a8bd0e0`，但**还没在「读档进一局」的场景里验证过**。
    - 实测发现：手动存档在**增量地图生成期间会被 RimExodus 拒绝**（`存档已被拒绝`，
      `Patches_IncrementalMapGen...BlockDuringGeneration`），而存档窗口一开游戏就暂停 → 地图永远生成不完 →
      一直拒。要存档必须先关窗、取消暂停、等 `正生成地图…` 走完再存。
    - **2026-12-02 22:16 打通了**：用现成的 `testdataAssign`（自带 `Saves/autostart.rws`，ModsConfig 已含
      `local.UIRethemedNewColony`）+ `-uitabletest` 启动 → 游戏自动读档 → 我的 hook 在 `Root_Play.Update` 里
      发现 `Find.GameInitData == null`（**读档后 InitData 不存在**），就新建一个并把 `CurrentMap` 的
      `FreeColonists` 填进 `startingAndOptionalPawns`、设 `startingPawnCount`，然后 push 页面。
      证据：`tools/verify-queue/runs/20261202T221450034-e0f5-UIRethemedNewColony/screenshots/t+0090s.png`
      （页面已开、显示存档里的 BigVee/Leonid）。**从启动到页面出现约 90 秒**，比走新建殖民地流程（3～4 分钟）快一半以上。
    - ⚠️ 这次 run-job 的 marker（`character page opened`）没命中，`Player.log` 里也 grep 不到那行日志（页面却确实开了），
      原因未查明；做自动化验证时 marker 换成别的可靠标记，或改用 MCP 截图判据。

---

## 3. 位置、构建、装机、实机验证

| 东西 | 路径 |
|---|---|
| 源码 | `D:\工作综合区\rimworld-mod-lab\src\UIRethemed*`（7 个模组，每个自带一份 `SeriesUi.cs`） |
| 装机 | `D:\Program\Steam\steamapps\common\RimWorld\Mods\UIRethemed*` |
| 代码仓 | <https://github.com/jessefjxm/UIRethemed>（SSH，仓库根是 `UIRethemed/`） |
| Core（依赖） | 工坊 `3832843406`，提供 `UIRethemedCore.dll` 的 `CoreWidgets` / `Theme` / 图标集 |
| 反编译产物 | `_tmp/uir/`（Core）、`_tmp/game17/uir/`（本轮补下的 `Page_ConfigureStartingPawns`、`StartingPawnUtility`、`FactionUIUtility`、`Widgets`、`Verse.Window` 等） |
| 证据截图 | 各模组 `docs/*.png`，**截图时间必须晚于 DLL 时间**，否则审核判证据不成立 |
| 测试档 | `testdataNoLoadProgress/`（新建殖民地流程用）、`testdataNoRimSaves/`、`testdataMainMenu/`、`testdataAssign/` |

构建 + 装机：

```bash
cd src/UIRethemedNewColony/Source
dotnet build UIRethemedNewColony.csproj -c Release -p:NuGetAudit=false
sha256sum ../1.7/Assemblies/UIRethemedNewColony.dll        # ← 必须确认哈希变了
cp -r ../1.7/. "D:/Program/Steam/steamapps/common/RimWorld/Mods/UIRethemedNewColony/1.7/"
```

> ⚠️ **每次改完先核对 DLL 哈希变了再装机**。本轮出现过「build 成功、哈希没变、装机装的是旧的」
> 导致一整轮验证白做。`-t:Rebuild` / `--no-incremental` 不一定有用，哈希才是判据。
>
> 装 DLL 写的是工作区外的 `D:\Program\...`。当前策略 danger-full-access，直接 `cp`；
> 若回到 workspace-write 会被沙箱拒，那是策略不是 ACL，别去查权限。

实机验证（Anode 座位，1440×900）：

1. `seat_lease acquire` → `seat_display 1440x900` →
   `steam_launch appId 294100 -savedatafolder=D:\工作综合区\rimworld-mod-lab\testdataNoLoadProgress`
2. 等 **约 215 秒**到主菜单；关 Debug log 点 `(1067,240)`
3. 新建殖民地 `(976,316)` → 剧本页 `继续 (1141,803)` → 叙述者页 `继续 (1146,803)`
   → 创建世界页 `生成世界 (1141,806)` → 等 90s → 起始地点页 `继续 (1005,867)`
   → 文化形态页 `继续 (1141,803)` → 创建角色页
4. 页脚：`返回 (315,804)` / `角色编辑器` / `异种人编辑器` / `开始 (1136,803)`；
   起始地点页 `派系 (832,867)`；叙述者页 `异象设置… (510,647)`（**要先点一个难度**才有反应）
5. 收尾：`seat_kill_process` 自己的 pid → `seat_display reset` → `seat_lease release`

> ⚠️ 每一步**先截图再点**。同一页在不同分辨率下按钮 y 会变；800 宽预览图换算要除以 0.5556，
> 换算错会点到「返回」上把流程退回去。
>
> ⚠️ 用户自己的游戏在跑时 DLL 被锁（`cp` 报 `Device or resource busy`）。**不要杀 session 1 的 RimWorld**。
> 应急做法：复制一份 `Mods/ZZProbeXxx`、改 `About/About.xml` 的 `packageId`、把测试档 `ModsConfig.xml`
> 里的 id 换掉，用探针包装机验证；验完把探针包和测试档送回收站。

---

## 4. 这套 UI 的设计规矩（改任何页面都照这个来）

- 颜色：窗底 `BG(21,25,29)`；面板 `BGLight(47,51,55)`；按钮面 `Lerp(BG, HighlightGray, 0.14)`；
  **按钮边必须是 `HighlightGray(138)`**（`BGDark` 描边在黑底上只差 7 点色阶，等于没有边）；
  强调绿 `HighlightGreen(44,172,65)`。
- **层次**：最底 `BG` 黑面 → 中间 `BGLight` 灰面板（**四周都要留 margin，绝不能贴住上一级面板的边框**，
  这条是用户反复强调次数最多的）→ 上面黑底按钮/黑标题条。
- 每个面板 30px 标题条（`CoreWidgets.Panel`），标题带 Phosphor 图标；
  原版没有的区块要**大胆加二级标题** `Headings.Secondary(rect, icon, title)`（图标+文字+下横线）。
- 底栏：`SeriesUi.FooterBarHeight = 58`，按钮 40px **垂直居中**，左右各 14px。
  灰底带会盖掉窗框底边——`SeriesUi.FooterBar` 填完必须重画 `Rounded.WindowBorder`。
- 面板描边统一用 `SeriesUi.PanelEdge`（`Lerp(BGLight, HighlightGray, 0.45)`）。
- 图标名必须是 Phosphor 里真实存在的，不存在的会画成红叉。踩过：`file-text`、`tent`、`pickaxe`、`book-open-text`。

---

## 5. 坑（按类型，都是真踩过的）

### Harmony

1. **参数类型必须和方法一致**：`Widgets.Label(Rect, TaggedString)` 的 prefix 写成 `string` → 绑定失败 →
   **整个 `PatchAll` 静默丢失**（本模组所有补丁一起失效）。
1a. **更狠的一条：`PatchAll` 遇到第一个抛异常的类就停，后面所有类都不挂。** 本轮的真因就是
   `Widgets.HorizontalSlider` 两个重载导致 `Ambiguous match`，排在它后面的派系补丁全部没生效，
   表现为「改了完全没反应」。现在 `UIRethemedNewColonyMod` 改成逐类
   `harmony.CreateClassProcessor(type).Patch()` + 每类 try/catch；**新模组也照这个来**。
   另外检测类上的特性要用 `GetCustomAttributes(typeof(HarmonyPatch), true)`（复数），
   `GetCustomAttribute<HarmonyPatch>()` 在「一个类挂两个 `[HarmonyPatch]`」时会抛异常，
   而那个异常在 try 外部，会把整轮吞掉。
1b. **同一个方法名有多个重载时，特性必须写完整参数表**（`Widgets.HorizontalSlider` 就是：
   9 个参数 `Rect,float,float,float,bool,string,string,string,float`）。写 `nameof` 或字符串都会歧义。
2. **`harmony.Patch` 是五个位置参数**（prefix, postfix, transpiler, finalizer）。塞错槽 → 读 IL 时 NRE。
3. **同一方法上别挂两个干同一件事的 prefix**：角色卡曾同时挂「画底板」和「画角色卡」，底板大 3px，
   那条 1px 灰线查了两轮。
4. **新增一个要主题化的对话框，要动两处**：① `DialogFrame.Apply()` 的补丁清单；
   ② `DialogFrame.Themed()` 的类型判断。**只加①不加②，prefix 会早退，实机一点变化都没有**
   （`Dialog_AnomalySettings` 就白改了一轮）。
5. **嵌套类上的 `[HarmonyPatch]` 不一定被 `PatchAll` 认**——按现在的经验，把补丁类放成**顶层类**最稳。

### IMGUI / 布局

6. **滚动条别跟原版较劲，自己画。** `Widgets.BeginScrollView` 的条会画在传入 rect 的边缘，
   和主题面板的边框永远错半个身位；本轮派系列表改成：`Widgets.BeginScrollView` prefix 把
   `showScrollbars` 关掉（只在 `FactionBar.Drawing` 作用域），主题自己画 12 px 条
   （从面板顶边到底边、距右边界 8 px），拖动/点击/滚轮直接改对话框的 `scrollPosition`
   （`AccessTools.Field` 取）。列表行仍由游戏画，只是把 rect 收窄 36 px 给它。
   窗口高度按行数精确算，放得下的列表**根本不出现滚动条**。
7. **`GUI.matrix` / `BeginGroup` 只移动它包住的内容**。页面自己画的面板在 group 外面，
   于是「内容往里挪、面板没动」，左右 margin 就不对称了。要整体内缩请**改传进去的 rect**，
   不要用 matrix 挪内容（角色页左列就是这么翻车的）。
8. **`Window.windowRect` 在窗口自己的 `DoWindowContents` 里改不动**：`Window.OnGUI` 是
   `windowRect = GUI.Window(ID, windowRect, ...)`，返回值会把你的修改覆盖掉。
   要改尺寸只能走 `InitialSize`（窗口创建时读一次）。
9. **`FactionUIUtility.DoWindowContents` 只读传入 rect 的宽高，x/y 一概忽略**（它自己从窗口原点
   `BeginGroup`）。它的行从「组原点 + 50 标题栏 + 一行字」开始，每行固定 80；作画底边是
   `rect.height - CloseButSize(40)`。**「最后一行正好落在页脚上」要求 `H = 76 + N*80 + 40 + 26`**
   （本轮把上限从 684 放开到 `screenHeight-110`；7 行 702、9 行 862，放得下就没有滚动条）。
   它的 caption 行（`EnemyOf` 在 x=614、y=50）可以用**后画的标题带整条盖掉**，不用去 patch `Widgets.Label`。
9a. **MOD 配置页的详情面板：group 顶部就是面板顶。** 原来在 group 顶上再往上画 5 px 会被
   `BeginGroup` 裁掉（没有圆角）；而预览图画在 group 自己的 y 上，会盖住面板顶边——把 group
   整体下移 6 px（`r.y += 6f`）并在外面用 `r.y-6f` 画面板，预览就落进面板里面了。
10. **吞掉对话框自己的标题之后，它后面的 `yMin += LineHeight + 10` 还在**——被吞掉的那段高度会变成
    标题栏下方的空档。body 起点要把这段减回去。
11. **`Page_ModsConfig` 自己覆盖 `Margin => 25f`**，只 patch `Window.Margin` 对它无效。
12. **RimSaves 不是用子类接管**，而是给 `Dialog_FileList.DoWindowContents` 挂整幅自绘的 prefix，
    所以连原版命名空间的存档框也是它画的。判断「是不是它画的」要看**补丁类型是否存在**
    （`aRandomKiwi.ARS.Dialog_FileList_Patch`），不能看对话框的命名空间。
    它自带的下方文件夹按钮按内容区底边定位——给它缩短内容区，按钮就会顶到信息文字上。

### 事件 / 点击

13. **页脚按钮别只靠 `Widgets.ButtonInvisible`**（= `GUI.Button`，要它自己吃到 MouseDown）。
    页面上的滚动视图会先吃掉 MouseDown，页脚就整片点不动（用户报的「卡死」）。
    `SeriesUi.Click` 用 `Event.current.rawType == MouseUp` + `Mouse.IsOver` 兜底。
    **`rawType` 不是 `type`**：事件被前面 `Use()` 过以后只有 `rawType` 还留着原值。
14. **页脚那行提示走 `Widgets.Label(Rect, TaggedString)` 重载**，`(Rect,string)` 的补丁抓不到。

### 工具链

15. **build 成功 ≠ DLL 变了**：每次改完必须 `sha256sum` 核对哈希，再装机、再验。
16. **改文件不要用「从锚点到文件尾」的替换**，会把后面的补丁整段删掉；改完 `grep -c "class XXX"` 核实。
17. 本机禁永久删除：`rm` / `Remove-Item` 被拦，走回收站
    （`[Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory(<绝对路径>,'OnlyErrorDialogs','SendToRecycleBin')`）。

---

## 6. 已经做完的（别改回去）

按界面列，每条都实机验过：

- **通用**：`SeriesUi.PanelEdge` 让所有二级面板有了轮廓（一处改动七模组生效）；按钮边统一 `HighlightGray`。
- **主菜单 / 选项 / 剧本编辑器 / 方案页**：多轮审核判达标。
- **MOD 配置**：两列列表之间有了 gutter；详情面板上圆角/顶边、模组名二级标题、禁用/高级两个图标 chip、
  页脚窗框（`Rounded.WindowBorder`）都已在 12-02 本轮补齐（见 §2.9.3）。
- **读档 / 存档框**：主题窗 + 标题栏（`Shell`）、RimSaves 内容整体下移进内容区、选中行绿框铺满整行、
  右下角「取消」按真实 `inRect` 定位、RimSaves 文件夹按钮留 10px 底边距。
- **新建殖民地**：
  - 角色页右半边由 `CharacterPage` 接管 `StartingPawnUtility.DrawPortraitArea`，
    健康/关系/财产改成二级标题块，从卡片顶端开始排（消掉 125px 空白）；
  - 卡片顶部加「当前角色」二级标题；
  - 团队技能 → **团队技能总和**：蓝条 = 全队合计、绿段 = 当前 pawn 那份，
    分母按「本页最大的那个合计」归一化（**不能写死 20**，一队人合计普遍超过 20）；
  - 面板吸底（右下各 10px），省下的高度回给角色卡（`TeamSkillPanel.LastTop`）；
    面板顶不得高于卡片底 +10（`LastBottom`），否则会压住卡片；
  - 左列用 `DrawPawnList` 的 rect 四边内缩 16px（**不要用 matrix**，见 §5.7）；
  - 页脚按钮 40 高、58px 带里上下各 9px；「异种人编辑器」由页脚画，不画页面自己那颗。
- **叙述者页 + 异象设置**：`Dialog_AnomalySettings` 纳入主题（窗 + 标题栏，吞掉它自己的标题并补偿高度）；
  单选按钮统一在 `Widgets.RadioButtonDraw` 这个绘制点换成主题圆角方块；
  滑条用 **postfix 重绘**（原函数照旧处理拖拽，主题只按返回值重画底槽+绿进度+白滑块）。
- **派系列表**：窗口高度 `76 + N*80 + 40 + 26`（上限 `screenHeight-110`，放得下就没有滚动条）；
  底板离窗框 8px、四角圆角；列表 rect 高度 `h-26`；顶部整条改成五列二级标题
  （派系 / 文化 / 关系 / 好感度 / 敌对派系，列宽对齐 `DrawFactionRow`），原版 `EnemyOf` 被标题带盖住；
  滚动条主题自绘：从面板顶边到面板底边、12px 宽、距右边界 8px，拖动/点击/滚轮驱动对话框自己的
  `scrollPosition`（原版条在 `Widgets.BeginScrollView` prefix 里关掉）。

---

## 7. 审核机制（用户很看重）

- 每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**，否则审核判「证据不成立」。
- 历史上用 `subagent` 派独立审核员（美术角度），要求逐条给「已达标 / 只差细节 / 未达标」+ 截图依据，只列阻塞项。
- 用户会直接贴截图并写红色批注，**批注里的每一句都要当成一条待办**，不能只挑容易的做。

---

## 8. 给下一个会话的第一步

1. 先把用户这轮新贴的图当成待办逐条读（12-02 16:00 的两张图：MOD 配置的右边界/面板压边/Steam 图标，
   角色页的人物卡宽度/团队面板/底部按钮，都已按图改过，见 §2.9.6/§2.9.7）。
2. 读 §2 三条尾巴：卡顿（先加计时）、确认框鼠标按钮（先打日志）、长列表滚动条交互实测。
3. 动完按 §3 编译 → **核对哈希** → 装机 → 座位里点到那一页 → 截图 → 更新对应 `docs/*.png`（截图必须晚于 DLL）。
4. 提交：源码 `src/<mod>/` 与 `UIRethemed/<mod>/` 两份要一起改（仓库里是副本），消息写清改了什么、为什么。
5. 更新本文 §2（做掉一条删一条），并把新踩的坑加进 §5。

> **给下一个会话的提醒**：本轮之前连续几轮「改了没效果」，不是设计问题，是 `PatchAll` 被歧义方法打断
> （§5.1a）。以后看到「明明改了实机完全没变化」，第一件事是看 `Player.log` 里有没有
> `could not apply its patches` / `patch class ... failed` / `Ambiguous match`，别再盲改 UI。
