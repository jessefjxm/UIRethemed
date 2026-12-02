# UI Rethemed 附属模组 — 接续交接（2026-12-01 22:15 更新）

> 给下一个会话用。**先读这一份**；历史细节在 `交接-2026-11-30-UI主题化系列.md`（§7.1–§7.38，按时间顺序，
> 每条都有根因与验证方式）。本文件只写「现在是什么状态、怎么动、坑在哪、下一步做什么」。

---

## 1. 一句话状态

七个界面模组全部可编译、已装机、源码与装机 DLL 哈希一致（2026-12-01 23:35 核对，`be613aed`）。
**主菜单 / 选项 / 剧本 / MOD 配置 / 读档 / 方案页** 已多轮审核判为达标；
**新建殖民地**收掉了角色页层次、高级设定通知列、「页脚点不动」；
**第二轮（23:00 之后）**按用户 6 张图改了「子面板没有轮廓/挤在一起」这条全局问题，
剩下的零碎项见 §7。

---

## 2. 位置

| 东西 | 路径 |
|---|---|
| 源码 | `D:\工作综合区\rimworld-mod-lab\src\UIRethemed*`（7 个模组） |
| 装机 | `D:\Program\Steam\steamapps\common\RimWorld\Mods\UIRethemed*` |
| 代码仓 | <https://github.com/jessefjxm/UIRethemed>（SSH 推送，`~/.ssh/id_ed25519`；仓库根 `UIRethemed/`） |
| 作者本体（参考） | 工坊 `3832843406`（Core 的 `CoreWidgets`/`Theme`/`Phosphor` 图标，`UIRethemedCore.dll` 从这儿引用） |
| 更精致的参考 | 工坊 `3828206639`（Colonist Card）、`3825029855`（Inspector Tabs） |
| 反编译产物 | `_tmp/uir/`（Core 源码 `core/`）、`_tmp/game17/uir/`（原版本轮补下的页面：`Page_ConfigureStartingPawns`、`Verse.StartingPawnUtility`、`CharacterCardUtility`、`Dialog_AdvancedGameConfig`、`Dialog_FactionDuringLanding`、`FactionUIUtility`、`RimWorld.Page`、`Widgets`） |
| 实机截图（证据） | 每个模组 `docs/*.png`；`UIRethemedNewColony/docs/` 五张都在 22:01 之后重拍，**只有 `newcolony-messagebox.png` 还是 17:08 的旧图**（对话框只在踩到极端/污染地块时才弹，靠运气） |
| 测试档 | `testdataNoLoadProgress/`（主菜单进新殖民地用）、`testdataNoRimSaves/`、`testdataMainMenu/`、`testdataAssign/` |

---

## 3. 怎么改、怎么装、怎么验

```bash
cd src/UIRethemedNewColony/Source
dotnet build UIRethemedNewColony.csproj -c Release -p:NuGetAudit=false
cp -r ../1.7/. "D:/Program/Steam/steamapps/common/RimWorld/Mods/UIRethemedNewColony/1.7/"
```

> 装 DLL 会写工作区外的 `D:\Program\...`。当前策略是 danger-full-access，直接 `cp` 即可；
> 若哪天回到 workspace-write，会被沙箱拒（不再是权限问题，别去查 ACL）。

**实机验证流程（座位，1440×900）**：
1. `seat_lease acquire` → `seat_display 1440x900` → `steam_launch appId 294100 -savedatafolder=<档>`；
2. 等约 150–200 秒到主菜单；关 Debug log 点 `(1067,240)`；
3. 新建殖民地 `(1041,315)` → 剧本页 `继续 (1141,803)` → 叙述者页 `继续 (1146,803)`
   → 创建世界页 `生成世界 (1141,806)` → 等 90s → 起始地点页 `继续 (1005,867)`
   → 文化形态页 `继续 (1141,803)` → 创建角色页；
4. 角色页底部：`返回 (315,804)` / `角色编辑器 (551,803)` / `异种人编辑器 (698,803)` / `开始 (1136,803)`。
   创建世界页：`编辑… (576,495)` 打开高级设定；起始地点页 `派系 (832,867)` 打开派系列表。
5. 收尾：`seat_kill_process` 自己的 pid → `seat_display reset` → `seat_lease release`。

> ⚠️ **每一步先截图确认按钮位置再点**。同一页在不同分辨率下按钮的 y 会变（1440×900 的页脚在 ~803，
> 800 宽预览图上换算要除以 0.5556，容易差 60 px 点到「返回」上去——本轮就因为换算错，
> 两次把流程点回了上一页）。

---

## 4. 这套 UI 的设计规矩（改任何页面都照这个来）

- 窗底 `BG(21,25,29)`；面板 `BGLight(47,51,55)`；按钮面 `Lerp(BG, HighlightGray, 0.14)`；**按钮边必须是 `HighlightGray(138)`**
  （用 `BGDark` 描边等于没有边，第一轮审核的头号问题）；强调绿 `HighlightGreen(44,172,65)`。
- **层次（用户 r3 反复强调）**：最底 `BG` 黑面 → 中间 `BGLight` 灰面板（四周留 margin）→ 上面黑底按钮/黑标题条。
  角色页就是这么改的：页面主体黑、块灰、块标题条黑。
- 每个面板要 30px 标题条（`CoreWidgets.Panel`），标题带图标。
- **二级标题**：`Headings.Secondary(rect, icon, title)`（图标 + 文字 + 下横线），用户要求给原版没有的区块大胆加。
  条带颜色用 `Lerp(BG, BGLight, 0.6)`，因为在黑面和灰面上都要能读。
- **底栏**：`SeriesUi.FooterBarHeight = 58`，按钮槽 38px **垂直居中**，左右各 14px。
  灰色底带会盖掉窗框的底边——`SeriesUi.FooterBar` 填完必须 `Rounded.WindowBorder` 重画一遍。
- 图标名必须是 Phosphor 里真实存在的；不存在的名字会画成红叉。已踩过：`file-text`、`tent`、`pickaxe`、`book-open-text`。

---

## 5. 踩过的坑（都已修掉，**别改回去**）

1. **Harmony 参数类型必须与方法一致**：`Widgets.Label(Rect, TaggedString)` 的 prefix 写成 `string` → 绑定失败 →
   **整个 PatchAll 静默丢失**。
2. **`harmony.Patch` 是五个位置参数**（prefix, postfix, transpiler, finalizer）。塞错槽 → 读 IL 时 NRE。
3. **prefix 里 `GUI.BeginGroup` 必须在补丁自己的标志上配对 `EndGroup`**，不能依赖作用域标志。
4. **`Theme.SectionHeader` 自己是用 `Widgets.Label` 画字的**：patch `Widgets.Label` 又调 `SectionHeader`
   会无限递归爆栈。已加 `Busy` 重入标志。
5. **同一方法上别挂两个 prefix 干同一件事**：本轮的「技能块右边多余细边」就是
   `Patch_CharacterCardUtility_DrawCharacterCard`（画底板+描边）和 `..._Themed`（画角色卡）同时挂着，
   底板比卡片大 3px，那条 1px 灰线就是它。**只剩 `..._Themed` 一个**。
6. **页脚按钮别只靠 `Widgets.ButtonInvisible`**（= `GUI.Button`，要它自己吃到 MouseDown）。
   `Page_ChooseIdeoPreset` 的滚动视图盖住了页脚上方，MouseDown 被它吃掉 →
   鼠标点「继续/返回」完全没反应（用户报的「卡死/点不动」）。现在 `SeriesUi.Click` 用
   `Event.current.rawType == EventType.MouseUp` + `Mouse.IsOver` 兜底，页脚三个槽都走 `FootChip`/`FootPrimary`。
   **`rawType` 不是 `type`**：事件被前面 Use() 过以后 `type` 变 `Used`，只有 `rawType` 还是 `MouseUp`。
7. **动文件时不要用「从锚点到文件尾」的替换**——上一轮这样干把文件后半段的补丁整段删了。
   改完用 `grep -c "class XXX"` 核实在不在。
8. **自己的游戏在跑时 DLL 被锁**：`tasklist | grep RimWorld`，若 PID 在 session 1（用户桌面）**不要杀**。
9. `Page_ModsConfig` 自己覆盖 `Margin => 25f`；RimSaves 从窗口原点自绘（加标题栏会压搜索框）。
10. **`FactionUIUtility.DoWindowContents` 只读传进去 rect 的宽高，x/y 一概忽略**（它从窗口原点 `BeginGroup`）。
    所以派系列表的底板和列表必须同宽，否则滚动条右边会多一条空带；改 y 要用底板自己的 rect 画。

---

## 6. 新建殖民地 / 创建角色页的现状

`Source/Patches_NewColony.cs` 现在有的补丁：

- 页面基座：`Page.GetMainRect` 内缩、`DrawPageTitle` 跳过、`Window.Margin/PostOpen`；
- 底栏：`Page.DoBottomButtons` 接管（照搬游戏矩形 + 主题画法）、`NewColonyTab.Footer`；
- `Widgets.ButtonText`（含带 Color 的重载）、`Widgets.CheckboxLabeled`、`Widgets.DrawOptionBackground`、
  `Widgets.DrawWindowBackground`、`Widgets.DrawMenuSection`（**角色页上填 `Theme.BG`，别的页面填 `BGLight`**）；
- `Widgets.Label(Rect,string)`：健康/关系/财产→`Theme.SectionHeader`，「已选择/丢弃」→`Headings.Secondary`，
  拖拽提示→丢弃；**带 Busy 重入标志**；
- `CharacterCardUtility.DrawCharacterCard` → `CharacterPanel.Draw`（**唯一的角色卡补丁**）；
- `StartingPawnUtility.DrawSkillSummaries` → `TeamSkillPanel.Draw`（团队技能 8 格，技能名宽度按文字实测）；
- `Page_ConfigureStartingPawns.DrawApparelOptions`（跳过原版勾选框）、`DrawXenotypeEditorButton`（GUI group 上移 10px）、
  `CharacterEditor.CEditor.AddCharacterEditorButton`（改由主题在底栏给「角色编辑器」chip）。

弹窗：`ThemedDialogs.cs` 接管 `Dialog_MessageBox` / `Dialog_AdvancedGameConfig` / `Dialog_FactionDuringLanding`。
后两个另外 patch 了 `InitialSize`：
- 高级设定宽 700→880（注意列从 ~120px 变成 ~300px，警告文字改成换行不再截断）；
- 派系列表高度按派系数算（`50 + 行高 + 派系数*80 + 页脚 + 12`，上限是游戏原值 684）。

**`CharacterPanel.cs` 的布局**：
`Frame(上提 26px 盖住头像，黑底+`Lerp(BG,HighlightGray,0.45)` 边) → Header(头像+名字+chip) → 左列 背景故事块(保底 120、最多留 84 给特性) → 特性块 → 右列 技能 12 行`；
画完要在 `finally` 里还原 `Text.Font / Text.Anchor / GUI.color`（否则页面后面的文字会用错字号，表现为「半个字」）。

---

## 6.9 第三轮（12-02 早晨）改了什么

用户第三轮反馈 3 张图（存档 UI / 派系 / 创建角色）。

1. **角色页右半边被接管**：新 `CharacterPage`（在 `CharacterPanel.cs` 里）patch 掉
   `Verse.StartingPawnUtility.DrawPortraitArea`，自己排「角色卡 + 右列三块」。
   健康/关系/财产 改成 `Headings.Secondary` 的二级标题块，**从卡片顶端开始排**，
   「健康」上方那 125px 空白消失。健康/关系的内容仍调 `HealthCardUtility.DrawHediffListing` /
   `SocialCardUtility.DrawRelationsAndOpinions`；财产自己画（`Find.GameInitData.startingPossessions`）。
   `StartingPossessions`/`StartingAndOptionalPawns` 是 private 属性，但它们只是 `Find.GameInitData` 的转发。
2. 卡片顶部加「当前角色」二级标题（新 key `UIRethemedNewColony_Character`，中英都加了）。
   原来那个「上提 26px 盖住头像」的白边没用了——头像不再画。
3. 团队技能：二级标题 + 底部收 8px，不再压到按钮行。
4. **异种人编辑器改由页脚画**（`NewColonyTab.Footer` 里和「角色编辑器」并排居中），
   页面自己那颗（`DrawXenotypeEditorButton`）直接跳过——它和同排 chip 高度不一致。
   点击走 `Dialog_CreateXenotype(curPawnIndex, cb)`，`curPawnIndex` 反射读。
5. 角色页内容边距 18→24；左侧「已选择/丢弃」标题内缩 6px。
6. **RimSaves 存档框**：`LoadGameTab` 那条 foreign 分支改成 `Shell`（带标题栏）+ 用
   `GUI.BeginGroup`+`GUI.matrix` 把 RimSaves 的整幅自绘推进内容区，再给它一个减掉标题栏与页脚的 rect。
   ⚠️ **这条没验到位**：本机只截到「保存」对话框（该档没有存档，列表是空的），
   看不出标题栏是否真的画出来了，需要用户下一张图确认。

## 7. 用户当前未处理的意见（2026-12-02 08:00）

0. **派系列表底部那片灰：几何已算准，形态还需用户确认**。真正的算式是三段叠加：
   `窗口高 - 标题栏 - 页脚 - 2` 才是递给列表的 rect，`FactionUIUtility` 再减 `Window.CloseButSize.y`(40)
   才是它真正作画的底边，而它的行从「组原点 + 50 + 一行字」开始。底板以前按第一段算，
   于是比视口低 40px——那就是用户量到的「80px 空白」（含页脚上沿）。现在底板按第三段收，
   正好停在最后一个派系行；下面留给窗口本身，不再画页脚条
   （`SeriesUi.FooterBar` 和底板同色，看起来还是「列表没结束」，所以干脆不画）。
   ⚠️ **这条只做了 A/B 截图取证，没经过用户确认**；若他仍觉得那片深色不好看，
   唯一的根治办法是接管整个派系列表（自己排行数与行高）。
1. **派系列表底部那片灰没真收掉**。查到的原因：
   - `Dialog_FactionDuringLanding.InitialSize` 的 postfix 确实生效，但 `FactionRows()` 数出来的派系数比列表
     真正画的行多（实测窗口 684 时只画 6 行、`scrollViewHeight` 却够撑出滚动条），公式落回 `Clamp(…, 684)`
     等于没缩；
   - 窗口**创建之后改不动尺寸**：`Window.OnGUI` 是 `windowRect = GUI.Window(ID, windowRect, …)`，
     在 `DoWindowContents` 里改 `windowRect` 会被返回值覆盖（试过，无效）。
   想彻底解决要自己接管这块列表（把行数、行高、底板一起算），或者接受「一片灰=列表内边距」。
   把底板改成「到列表视口为止」反而变成一片黑（试过，已回退）。
2. **角色页右列（健康/关系/财产）上方那 100px 空白**：`StartingPawnUtility.DrawPortraitArea` 里
   `rect3.yMin += 100f`（给头像让位），右列在卡片之外所以那块是空的。要收得整列重画或 transpiler 改常量。
3. **角色页右列的三个标题**还是居中 `Theme.SectionHeader`，没做成「图标+文字」的二级标题。
4. **MOD 配置底栏 chip 26px 与主按钮 30px 差 4px**（`UIRethemedModsConfig`）：记录在案，没动。
5. `newcolony-messagebox.png`（17:08）、`newcolony-scenario.png`（16:31）、各模组 `docs/` 里的旧图
   没有全部重拍；`UIRethemedScenario/docs/scenario.png` 里还没有新的面板轮廓。

---

## 7.5 存档 / 读档对话框（RimSaves）——已修（12-02 09:05）

用户第三张图说它「崩坏得很厉害」。根因找到并修掉了：

- RimSaves **不是**用子类接管，而是给 `Dialog_FileList.DoWindowContents` 挂 prefix 整幅自绘；
  所以连 RimWorld 自己的 `Dialog_SaveFileList_Save` / `_Load` 也是它画的。
- 而 `LoadGameTab.Foreign()` 以前靠**命名空间**判断（`!StartsWith("RimWorld")`），
  于是原版命名空间的存档框走了「自家绘制」分支：主题画了标题栏，RimSaves 紧接着整幅重画盖掉它，
  内容还从窗框左上角开始 —— 就是用户截图里的样子。
- 现在改成**探测 RimSaves 的补丁类型**（`aRandomKiwi.ARS.Dialog_FileList_Patch` 存在即视为它接管），
  所有 file list 对话框都走 `Shell`（标题栏）+ `GUI.BeginGroup`/`GUI.matrix` 把它的自绘推进内容区，
  再给它一个减掉标题栏与页脚的 rect。
- 顺手修了标题：`"SaveGame"` 在 1.7 没有翻译，标题栏里直接显示 key；改用 `"Save"`。

实机验证：标题栏「保存」+ 图标 + 齿轮/关闭都在，内容落在标题栏之下，底部是主题页脚。
截图 `UIRethemedLoadGame/docs/loadgame.png`（晚于 DLL）。

⚠️ 仍要观察的：列表为空时内容区比较空（该档没有存档）；RimSaves 的分栏/预览在窄窗口下的表现没量。

## 7.7 派系那 80px：根治了（12-02 11:10）

前几轮一直想「把底板画小一点」，方向错了。真正的算式只有一条：

```
窗口高 H  →  递给列表的 rect = H - 标题栏(40) - 页脚(58) - 2
          →  FactionUIUtility 再减 CloseButSize(40) 才是作画底边
          →  行从「组原点 + 50 标题栏 + 一行字(26)」开始，每行固定 80
所以「最后一行正好落在页脚上」要求：H = 40 + 58 + 2 + 40 + 50 + 26 + N*80 ≈ 134 + N*80
```

- `Patch_DialogFaction_InitialSize`（postfix `InitialSize`）：`H = 134 + rows*80`，
  上限 `min(684, screenHeight-110)`。**长列表封顶到原版 684**，那时视口是满的（滚动），也不会有空带。
- prefix 里把列表 rect 给成 `H - 18`（不是 `H - 页脚`），这样它的作画底边正好等于页脚上沿；
  底板 `(8, 标题栏+2, 宽-16, H-标题栏-页脚-6)`，四角圆角。
- **删掉了** `Patch_FactionUIUtility_DrawFactionRow` 那个「撑行距」的临时补丁（行高恢复 80，
  不再靠改别人的返回值凑）。

实测：7 个派系时窗口封顶 684、列表 7 行铺满、页脚紧贴最后一行；短列表（≤6 行）会随行数变矮。
截图 `UIRethemedNewColony/docs/newcolony-factions.png`。

## 7.6 第四轮反馈（12-02 10:00）的处置

### 图2 派系：已做两条，空带缩到约 35px 但没归零

- **面板 margin**：列表底板改成 `(8, 标题栏+2, 宽-16, 高-标题栏-10)`，四角圆角 ——
  这是用户第三次点名的「内部二级面板没 margin」。
- **空带**：新增 `Patch_FactionUIUtility_DrawFactionRow`，postfix 改 `__result`（行的推进距离），
  让固定 80px 的行按 `(可用高-76)/行数` 撑开（clamp 80..130），行距变大把面板填满；
  底板铺到窗口底、页脚再用 `SeriesUi.FooterBar` 盖在它下半部，保证面板与按钮之间没有缝。
  实测 6 个派系时行距 90、面板与页脚之间仍剩约 35px。**没归零**。
- ⚠️ 为什么算不准：`Dialog_FactionDuringLanding.InitialSize` 固定 684，但列表实际作画区域是
  `inRect` 再减 `Window.CloseButSize`(40)，而行从「组原点+50+一行字」开始；三次实测落点与按公式
  算的差 20~80px 不等。要真归零只能接管整块列表（自己排行高与滚动）。

### 图3 角色页：两条已修（12-02 10:56 实机验证）

- **左列表顶到窗框** → 新增 `Patch_ConfigureStartingPawns_DrawPawnList`：prefix 开 group +
  `GUI.matrix` 右移 12px，finalizer 还原。列表现在离框 12px。
- **团队技能面板「飞起来」** → `StartingPawnUtility.DrawSkillSummaries` 的 prefix 改成 `ref Rect`，
  把面板上提 16px、高度相应加 16（底边不动）。卡与面板之间的空格从约 30px 收到约 13px，
  面板底边仍不与页脚按钮重叠。
- 「面板压住下面面板边界」在本轮构建里没有复现，面板四边都在界内。

### 图1 存档：三条里修掉两条（12-02 10:45 实机验证）

1. **选中行绿框比行背景矮** → 根因是 `Patch_Widgets_DrawHighlightSelected` 里手写
   `GenUI.ContractedBy(rect, 8f)`：绿底比行的小一圈，看起来就是「框套框」。
   改成绿底铺满 `rect`（边框只内缩 1px）。
2. **右下角「取消」不见了** → `LoadGameTab.Footer` 原来用 `footerOn.windowRect` 定位，
   但那不是它被画进去的那个 rect（RimSaves 会改 windowRect），页脚条和 chip 被推到窗口外面。
   现在在 prefix 里把真实 `inRect` 存进 `footerRect`，finalizer 用它定位。
3. **RimSaves 的黄色文件夹按钮压住左侧文字** → **没改**，那是 RimSaves 自己按内容区底边定位的按钮；
   我们把内容区缩掉标题栏+页脚后它自然上移。要真修只能不缩高度（把按钮藏到页脚下面）或接管它的左侧面板。

验证截图：`UIRethemedLoadGame/docs/loadgame.png`（载入框、autostart 一行被选中，绿框铺满整行、右下角有「取消」）。
⚠️ 测试档 `testdataNoLoadProgress/Saves` 里为了出列表，从 `testdata19` 拷了一份 `autostart.rws`。

## 7.8 角色页三条收尾（12-02 11:20）

1. **「已选择」压住面板上边框** + **左右 margin 不一样** ⇒ 同一个根因：
   上一轮用 `GUI.matrix` 把列表内容右移 12px，但**画面板的是页面自己**（在 group 外面），
   于是内容往里挪了、面板没动 —— 左边多一截、右边被裁掉，标题还压在边框上。
   现在改成在 `DrawPawnList` 的 prefix 里把**传进去的 rect 四边各内缩 5px**（不再动 matrix）：
   滚动视图照旧把内容裁到这个 rect，于是四边 margin 相同（~5px），标题落到边框下方。
2. **团队技能面板底边侵占按钮区** ⇒ `DrawSkillSummaries` 的 rect 改成 `y-16, height-26`
   （顶边上去 16、底边也上去 26），面板与按钮行之间现在留 ~17px。

实测截图：`UIRethemedNewColony/docs/newcolony-pawns.png`。

## 7.9 第五轮反馈（12-02 11:52）

### 角色页：四条已做（实机验证）

- **左列压线**：上一轮的内缩 5px 不够。改成 `DrawPawnList` 的 rect 四边内缩 **16px**，
  加上卡片自己的 4px 内缩 = 离面板边 20px。
- **团队技能 → 团队技能总和**：新 key `UIRethemedNewColony_TeamSkillTotal`（中/英都加了）。
- **双色条**：蓝 = 全队合计，绿 = 当前 pawn 那份。**分母不能写死 20** —— 一队人合计普遍
  超过 20，第一版每根条都是满的、蓝色什么信息都没传达；改成按「本页最大的那个合计」归一化。
- **面板吸底**：高度只按内容算（8+26+6+行×24+8），右边、下边各留 10px（下边以页脚带上沿为准），
  省下的高度通过 `TeamSkillPanel.LastTop` 回给上面的角色卡（`CharacterPage.Draw` 拿它压 yMax）。
- **页脚按钮**：38 → 40 高，在 58px 带里上下各 9px。

### 存档框：RimSaves 的文件夹按钮

它按内容区底边定位，我们上一版把内容区缩掉「标题栏+页脚」共 112px，按钮就被顶到信息文字上。
现在**把全高还给 RimSaves**（只减标题栏 46px），页脚改成**不画底带**、只画右下角「取消」。
⚠️ 这条**没有实机验证**（改完没再进存档框）。

### 还没做的

- 派系框：滚动条压在两个面板边框上、顶部比第一行高 30px；底部 5px 露出内容（底板比列表视口低）。
- **两个没被主题化的窗口**：`选择AI故事叙述者`（叙述者选择）和 `异象设置`（Anomaly 设置）。

### 存档框文件夹按钮 + 派系滚动条（12-02 12:25 实机验证）

- **存档框**：内容区还给 RimSaves 全高（只减标题栏 46px，再留 10px 底边距），页脚不画底带、
  只画右下角「取消」。RimSaves 那个黄色文件夹按钮回到左下角、离窗底约 10px，不再压信息文字。
  截图 `UIRethemedLoadGame/docs/loadgame.png`。
- **派系滚动条**：新增 `Patch_FactionUIUtility_FillRect`（prefix，`ref Rect fillRect`），
  把 `fillRect.width` 收窄 12px —— `FactionUIUtility` 的滚动条画在「组原点的 rect 右边缘」，
  收窄后它就落在底板（离框 8px）里面，不再压两个面板的边框。
  同轮还把列表 rect 再收 8px（`h-26`），底部的 5px 露馅也没有了。
  ⚠️ 这两条**没进实机**（改完只验了存档框），下一轮看一眼。

### 异象设置对话框：已纳入主题（12-02 12:35 实机验证）

- `Dialog_AnomalySettings` 加进 `DialogFrame.Apply` 的补丁清单 + `Themed()` 的类型判断
  （**两步都要**：只加补丁不加判断，prefix 会直接早退，实机就是白改了一轮）。
- 它自己画标题、单选、滑条和两个按钮；主题只负责窗面 + 标题栏 + 把 body 移到标题栏下方。
  自己那颗标题用 `DialogFrame.SwallowLabel` 吞掉一次（`Widgets.Label(Rect, TaggedString)` 里判），
  否则会出现两个标题。
- `doCloseX = false`，关闭交给标题栏。它的「接受」按钮在 body 底边，所以**不画页脚带**。
- 仍留在原样的：单选圆点、滑条（那是 `Listing_Standard` 的控件，本模组没接管）。
  截图 `UIRethemedNewColony/docs/newcolony-anomaly.png`。

### 派系滚动条 + 底部露馅：已验证

- `Patch_FactionUIUtility_FillRect` 收窄 `fillRect.width` 12px → 滚动条进到面板里。
- 列表 rect 收到 `h-26`，底板在内容下方多留 4px → 底部不再露 5px 内容。
- 实测 7 个派系：面板 228..1200、滚动条 1192..1204 在面板内、行铺到面板底、关闭紧贴其下。
  截图 `docs/newcolony-factions.png`。

### 单选按钮：已改成主题样式（12-02 12:45 实机验证）

叙述者页和异象设置里的单选圆点，原来都是游戏的白圈。两者最终都落在
`Widgets.RadioButtonDraw(x, y, chosen, disabled)` 这一个绘制点上，所以只补这一处：
`SeriesUi.Radio(rect, chosen, disabled)` 画成主题的圆角方块，选中时中间填 `HighlightGreen`。
实测：叙述者页「普通模式」点选后变绿。截图 `docs/newcolony-storyteller.png`。

### 滑条：已改成主题样式（12-02 12:55 实机验证）

`Widgets.HorizontalSlider` 用 **postfix 重绘**：原函数照旧处理拖拽与取值，主题只把它画出来的
那条细线盖掉、按返回值重画「底槽 + 绿色进度 + 白滑块」。这样**拖拽行为一点没动**，也不用
重写 `GUI.HorizontalSlider` 的交互。用 `DialogScope.On` 限定只在我们自己的对话框里生效。
异象设置里三条滑条实测已是主题样式。截图 `docs/newcolony-anomaly.png`。

### 仍未做

- 「选择AI故事叙述者」**页面本身**（`Page_SelectStoryteller` 的立绘列、难度单选）仍是原版控件；
  窗体和页脚是主题的，中间内容没接管。
- 叙述者左侧立绘列的**选中高亮框**是画在立绘纹理上的（美术层），不打算动。

## 7.11 第六轮反馈（12-02 13:40）

### 已修并验证

- **异象设置顶部空一截**：我们吞掉了它自己的标题，但它后面照样 `yMin += LineHeight + 10`，
  被吞掉的那段高度就成了空档。现在 body 的起点把这段**减回去**（`TitleHeight + 8 - eaten`），
  高度相应加回来。
- **派系列表顶部空条**：那一行是 `FactionUIUtility` 自己的标题行，左半截没字看着像空条。
  主题在这条带子里画 `Headings.Secondary`「派系」，右端的「敌对派系:」照旧。
- **派系滚动条压边框**：关键事实——**RimWorld 的 `BeginScrollView` 把滚动条画在传入 rect 的
  右边外侧（16px 宽）**，不是在 rect 里面。所以收窄 rect 的宽度必须「16（条宽）+ 想留的边距」，
  只收 12/24 都会让它骑在边框上。现在收 44，实测滚动条在底板内约 5px。
- **团队技能总和压住角色卡**：角色卡按 `LastTop`（上一帧的面板顶）往下长，而页面布局可能在这一帧
  把面板下移，两边就对不上了。加了反向约束 `TeamSkillPanel.LastBottom`：面板顶不得高于卡片底 +10。

### 本轮没做

- **MOD 配置页**（图1）：右侧详情面板顶部被截断/没圆角、模组名没走二级标题、
  「禁用/高级…」按钮抄原版样式且压线、底部按钮行压边框。
- **角色页「右边空这么多」**：右侧三块（健康/关系/财产）在卡片变矮后第三块被挤掉，未改。
- **进入创建角色页卡顿**：`又是卡半天` —— 未定位，怀疑是游戏自己生成 8 个 pawn 的开销，没证据。

## 8. 审核机制（用户很看重）

每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**，否则审核会判「证据不成立」。
历史上用 `subagent` 派独立审核员（美术角度），要求它逐条给「已达标 / 只差细节 / 未达标」+ 截图依据，只列阻塞项。

---

## 8.5 第二轮（23:00–23:35）改了什么

用户第二轮反馈是 6 张图，核心一句：「一级面板里的诸多二级面板，中间应该要有一定间隔……现在感觉就好像
所有二级面板一个叠一个」。根因是**所有面板的边是 `BGDark`**，在 `BG` 黑底上只差 7 点色阶 = 没有轮廓，
所以七张图里的「块」全都粘成一片。

1. **`SeriesUi.PanelEdge`**（七个模组各一份 `SeriesUi.cs`）：面板边从 `BGDark` 改成
   `Lerp(BGLight, HighlightGray, 0.45)`。一处改动，主菜单/选项/MOD 配置/剧本/读档/新建殖民地全部生效。
2. **MOD 配置**：两列列表的面板各往回收 2px（`DoModList` 原本外扩 5px，两列只隔 4px → 面板互相压 6px，
   看起来是一块板中间有条缝），现在两块卡之间有 gutter。
3. **选项 → Mod选项**：`Widgets.DrawOptionBackground` 的补丁加了 hover（0.10 白 + 边线提亮）。
   原来整片列表悬停毫无反应。
4. **叙述者页**：底部「叙述者和游戏模式可以随时更改。」原来钉在右下角贴住「继续」，现在居中在页脚带里。
   注意这行走的是 `Widgets.Label(Rect, TaggedString)` 重载，`(Rect,string)` 的补丁抓不到——新加了
   `Patch_Widgets_Label_Tagged` + `FootHints`。
5. **创建世界页**：「重置全部 / 重置派系」由页面自己在 `rect.yMax - 38` 画，比主题页脚低 10px；
   `Patch_Widgets_ButtonText` 现在把落在窗口底边的按钮抬进页脚带（`FooterSlot`），四个按钮平了。
6. **角色页**：团队技能面板左右各内缩 17px，和角色卡左边缘对齐（原来一直顶到窗框和左侧列表）。
7. **高级设定弹窗**：宽 700→880，注意列 ~120→~300px，警告文字改换行（上一轮已做，本轮仍在）。

## 9. 一句话给下一个会话的建议

先看 §7 那四条要不要收；动角色页只改 `CharacterPanel.cs`，改完 grep 确认补丁没重复、再编译装机、
按 §3 的坐标一路点到角色页并把 `docs/newcolony-pawns.png` 重拍（截图必须晚于 DLL）。
