# UI Rethemed 附属模组 — 接续交接（2026-12-01 21:15）

> 给下一个会话用。**先读这一份**；历史细节在 `交接-2026-11-30-UI主题化系列.md`（§7.1–§7.38，按时间顺序，
> 每条都有根因与验证方式）。本文件只写「现在是什么状态、怎么动、坑在哪、下一步做什么」。

---

## 1. 一句话状态

七个界面模组全部可编译、已装机、源码与装机 DLL 哈希一致（2026-12-01 21:15 核对），
**主菜单 / 选项 / 剧本 / MOD 配置 / 读档 / 方案页** 已被多轮独立审核判为达标；
**新建殖民地**（尤其**创建角色页**）刚按用户要求重做，还能继续打磨。

---

## 2. 位置

| 东西 | 路径 |
|---|---|
| 源码 | `D:\工作综合区\rimworld-mod-lab\src\UIRethemed*`（7 个模组） |
| 装机 | `D:\Program\Steam\steamapps\common\RimWorld\Mods\UIRethemed*` |
| 代码仓 | <https://github.com/jessefjxm/UIRethemed>（SSH 推送，`~/.ssh/id_ed25519`；仓库根 `UIRethemed/`） |
| 最新提交 | `640e499` |
| 作者本体（参考） | 工坊 `3832843406`（Core 的 `CoreWidgets`/`Theme`/`Phosphor` 图标） |
| 更精致的参考 | 工坊 `3828206639`（Colonist Card）、`3825029855`（Inspector Tabs） |
| 反编译产物 | `_tmp/uir/`（原版 `van2/`、Core `core/`）、`_tmp/ce/`（Character Editor）、`_tmp/cc/`（Colonist Card） |
| 测试档 | `testdataNoLoadProgress/`（去掉了 Loading Progress，主菜单进新殖民地用）、`testdataNoRimSaves/`（看原版读档窗口）、`testdataMainMenu/`、`testdataAssign/`（进游戏看内存档/菜单） |

**测试档作用**：`-savedatafolder=...` 指定。`testdataNoLoadProgress` 是当前最常用的——因为装了
Loading Progress（简中汉化）会把语言目录接管，主菜单「翻译组成员」列表会变空（那是那个包的问题，不是我们的）。

---

## 3. 怎么改、怎么装、怎么验

```bash
# 改完编译（每个模组各自一个 csproj）
cd src/UIRethemedNewColony/Source
dotnet build UIRethemedNewColony.csproj -c Release -p:NuGetAudit=false

# 装机（游戏必须完全退出，否则 DLL 被占用）
cp -r ../1.7/. "D:/Program/Steam/steamapps/common/RimWorld/Mods/UIRethemedNewColony/1.7/"
```

**实机验证流程（座位）**：
1. `seat_lease acquire` → `seat_display 1440x900` → `steam_launch appId 294100 -savedatafolder=<档>`；
2. 等约 150 秒到主菜单；截图后关闭 Debug log（`(1067,240)`）；
3. 新殖民地路径坐标（1440×900，主菜单 → 创建角色）：
   `新建殖民地 (1041,315)` → `继续 (1115,802)` → `继续 (1115,802)` → `生成世界 (1151,802)`
   → 等 80s → `继续 (1017,864)`（起始地点页底栏，**注意 x 是 1017**）→ `继续 (1146,809)`（文化形态页）→ 创建角色页；
4. 收尾：`seat_kill_process` 自己的 pid → `seat_display reset` → `seat_lease release`。

> ⚠️ **不要用自己猜的坐标硬点**。上一轮我以为「页卡死」，实际是把 `继续` 点在了右侧空白处。
> 每一步先截图确认按钮位置，再点。

---

## 4. 这套 UI 的设计规矩（改任何页面都照这个来）

- 窗底 `BG(21,25,29)`；面板 `BGLight(47,51,55)`；按钮面 `Lerp(BG, HighlightGray, 0.14)`；**按钮边必须是 `HighlightGray(138)`**
  （用 `BGDark` 描边等于没有边，第一轮审核的头号问题）；强调绿 `HighlightGreen(44,172,65)`。
- 每个面板要 30px 标题条（`CoreWidgets.Panel`），标题带图标。
- **底栏**：`SeriesUi.FooterBand = 58`，按钮槽 38px **垂直居中**，左右各 14px。
- **层次**：页面主体用 `BG` 深色面，里面的卡片/列表用 `BGLight`，形成「黑底 → 灰面板 → 按钮」。
  用户明确要求这个层次（图2），不要把所有东西铺在同一层。
- **二级标题**：`Headings.Secondary(rect, icon, title)`（图标 + 文字 + 下横线），用户要求给原版没有的区块大胆加。
- 图标名必须是 Phosphor 里真实存在的（`_tmp/uir/glyphs` 或工坊 `3832843406/**/Phosphor/*.png`）；
  **不存在的名字会画成红叉**。已踩过：`file-text`、`tent`、`pickaxe`、`book-open-text`。

---

## 5. 踩过的坑（都已在代码里修掉，但**别改回去**）

1. **Harmony 参数类型必须与方法一致**：`Widgets.Label(Rect, TaggedString)` 的 prefix 写成 `string` → 绑定失败 →
   **整个 PatchAll 静默丢失**（MOD 配置那页曾因此半失效）。
2. **`harmony.Patch` 是五个位置参数**（prefix, postfix, transpiler, finalizer）。把 finalizer 塞进 transpiler 槽 →
   读 IL 时 NRE，三个弹窗全部 patch 失败。
3. **prefix 里 `GUI.BeginGroup` 必须在补丁自己的标志上配对 `EndGroup`**，不能依赖作用域标志
   （作用域可能在两者之间被清掉 → group 栈不平衡 → 整个界面失去输入）。
4. **`Theme.SectionHeader` 自己是用 `Widgets.Label` 画字的**：patch `Widgets.Label` 又调 `SectionHeader`
   会无限递归爆栈。已加 `Busy` 重入标志，**改这两个补丁时要保住它**。
5. **IMGUI 的 y 向下为正**：把原版按钮上移要写 `-10f`，写 `+10f` 会再往下推。
6. **动文件时不要用「从锚点到文件尾」的替换**——上一轮这样干把文件后半段的补丁整段删了，
   症状是「明明写过的东西不生效」。改完用 `grep -c "class XXX"` 核实在不在。
7. **自己的游戏在跑时 DLL 被锁**：`tasklist | grep RimWorld`，若 PID 在 session 1（用户桌面）**不要杀**，请用户退出。
8. `Page_ModsConfig` 自己覆盖 `Margin => 25f`；RimSaves 从窗口原点自绘（加标题栏会压搜索框）。

---

## 6. 新建殖民地 / 创建角色页的现状（重点）

`UIRethemedNewColony` 现在有的补丁（`Source/Patches_NewColony.cs`）：

- 页面基座：`Page.GetMainRect` 内缩、`DrawPageTitle` 跳过、`Window.Margin/PostOpen`；
- 底栏：`Page.DoBottomButtons` 接管（照搬游戏矩形 + 主题画法）、`NewColonyTab.Footer`；
- `Widgets.ButtonText`（含带 Color 的重载）、`Widgets.CheckboxLabeled`、`Widgets.DrawOptionBackground`、
  `Widgets.DrawWindowBackground`、`Widgets.DrawMenuSection`（画主题面板）；
- `Widgets.Label(Rect,string)`：健康/关系/财产→分组标题，「已选择/丢弃」→二级标题，拖拽提示→丢弃；**带 Busy 重入标志**；
- `CharacterCardUtility.DrawCharacterCard` → `CharacterPanel.Draw`（**重做的角色卡**）；
- `StartingPawnUtility.DrawSkillSummaries` → `TeamSkillPanel.Draw`（团队技能 8 格）；
- `Page_ConfigureStartingPawns.DrawApparelOptions`（跳过原版勾选框）、`DrawXenotypeEditorButton`（GUI group 上移 10px）、
  `CharacterEditor.CEditor.AddCharacterEditorButton`（跳过 CE 的图标与浮动按钮，改由主题在底栏给「角色编辑器」chip）。

弹窗：`ThemedDialogs.cs` 接管 `Dialog_MessageBox` / `Dialog_AdvancedGameConfig` / `Dialog_FactionDuringLanding`
（标题栏 + 分组 + 底栏居中按钮）。

**`CharacterPanel.cs` 的布局**（改这里最容易出问题）：
`Frame(上提 26px 盖住头像) → Header(头像+名字+chip) → 左列 背景故事块 → 特性块 → 右列 技能 12 行`；
画完要在 `finally` 里还原 `Text.Font / Text.Anchor / GUI.color`（否则页面后面的文字会用错字号，表现为「半个字」）。

---

## 7. 用户当前未处理的意见（下一轮就从这里开始）

1. **图1「这里到底遮住什么了」**：技能块标题条右侧有一段多余的细边，来源未定位。
2. **「注意」列文字被截断**（「警告：你将在冬…」）：`ThemedDialogs.AdvancedSettings` 里 note 列宽约 117px，
   要么加宽、要么改两行显示。
3. **「重置全部 / 重置派系」曾用 `Level()` 抬进底栏**，但那次改动连同底部条带一起引起画面问题，已撤回；
   目前这两颗走游戏原本的 y（视觉上与主题底栏齐平）。**若用户仍嫌不齐，再单独接管，别顺手加 `FooterBar`。**
4. **用户报的「卡死」尚未复现**：他那边点了「继续/返回」无效、连日志面板都点不动。
   我这边按正确坐标能一路走通；已撤回可能与点击冲突的改动。**下次遇到先要截图 + 具体页面**，别猜。
5. MOD 配置底栏 chip 26px 与主按钮 30px 差 4px；`FooterBar` 会盖住窗框底边 1px —— 都是记录在案的打磨项。

---

## 8. 审核机制（用户很看重）

每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**，否则审核会判「证据不成立」。
历史上用 `subagent` 派独立审核员（美术角度），要求它逐条给「已达标 / 只差细节 / 未达标」+ 截图依据，
只列阻塞项。最近一次（第八轮）判定：**可以交付**；之后用户又提了角色页重做与细节，仍在迭代。

---

## 9. 一句话给下一个会话的建议

先按 §7 的四条把角色页收干净 → 跑一遍完整流程截图 → 更新 `docs/newcolony-pawns.png`（等）→
再派一轮审核；**每次改动只动一个补丁族，改完 grep 确认代码在文件里，再编译装机。**
