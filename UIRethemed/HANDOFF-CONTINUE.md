# UI Rethemed 附属模组 — 接续交接（2026-12-01 22:15 更新）

> 给下一个会话用。**先读这一份**；历史细节在 `交接-2026-11-30-UI主题化系列.md`（§7.1–§7.38，按时间顺序，
> 每条都有根因与验证方式）。本文件只写「现在是什么状态、怎么动、坑在哪、下一步做什么」。

---

## 1. 一句话状态

七个界面模组全部可编译、已装机、源码与装机 DLL 哈希一致（2026-12-01 22:01 核对，`6aebd528`）。
**主菜单 / 选项 / 剧本 / MOD 配置 / 读档 / 方案页** 已多轮审核判为达标；
**新建殖民地**这一轮把角色页层次、高级设定、派系列表和「页脚点不动」全部收掉，
实机从主菜单一路点到创建角色页（含返回/继续来回），鼠标全程可用。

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

## 7. 用户当前未处理的意见

1. **MOD 配置底栏 chip 26px 与主按钮 30px 差 4px**（`UIRethemedModsConfig`）：记录在案的打磨项，没动。
2. **角色页右列（健康/关系/财产）**还是原版的居中 `Theme.SectionHeader`，没做成「图标+文字」的二级标题。
   用户点了「不少面板都漏了二级标题」，这三处属于同一类，可以下一轮统一。
3. **派系列表底部还有约 60px 灰底**：`FactionUIUtility` 固定从窗口原点 50+行高 开始排，底板比视口低 50px。
   要真收干净得自己接管这块列表（风险高，先量一下值不值得）。
4. `newcolony-messagebox.png` 是旧图（17:08），只在踩到极端/污染地块时才弹，需要时重新触发再拍。

---

## 8. 审核机制（用户很看重）

每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**，否则审核会判「证据不成立」。
历史上用 `subagent` 派独立审核员（美术角度），要求它逐条给「已达标 / 只差细节 / 未达标」+ 截图依据，只列阻塞项。

---

## 9. 一句话给下一个会话的建议

先看 §7 那四条要不要收；动角色页只改 `CharacterPanel.cs`，改完 grep 确认补丁没重复、再编译装机、
按 §3 的坐标一路点到角色页并把 `docs/newcolony-pawns.png` 重拍（截图必须晚于 DLL）。
