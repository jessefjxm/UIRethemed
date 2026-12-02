# UI Rethemed 附属模组 — 交接（2026-12-02 23:00 定稿）

> 给下一个会话用，**先读这一份**。历史流水在 `交接-2026-12-01-UI主题化-接续.md`（12-01～12-02 逐轮）
> 和 `交接-2026-11-30-UI主题化系列.md`（系列起步），只当档案查。
> 本文只写：现在什么状态、怎么快速测、角色页布局规格、坑、还剩什么。

---

## 1. 一句话状态

七个界面模组（Assign / Options / Scenario / MainMenu / NewColony / ModsConfig / LoadGame）
全部可编译、已装机。本会话的核心两件事都已交付并实机验证：

1. **创建角色页按玩家拖拽的 JSON 逐项对齐**（窗口 1010×820，面板布局/配色/边界全部对上）；
2. **测试加速**：`-uitabletest` 参数 + 带 `autostart.rws` 的档，**约 90～110 秒**直达角色页
   （原来走新建殖民地流程要 3～4 分钟）。

顺带修掉：存档对话框的预览信息栏溢出（RimSaves）、布局工作台改成 1:1 游戏尺寸预览。

- 装机 DLL 哈希：
  - `UIRethemedNewColony.dll` = `1d148368c2ac91491253a0851cc8706e884bac012110afd9098eb0a8a12a6486`
  - `UIRethemedModsConfig.dll` = `80fa08f36095167b2c37d8729ba0cf0f1bce66f0131ac1cf33d70a7efbfdf44c`
  - `UIRethemedLoadGame.dll` = `f3a68506ada416e2b9f3a4860c20023f596b190a74fbb15ffb0d18bb2adce3b5`
- 代码仓：<https://github.com/jessefjxm/UIRethemed>（`main`）。工作区 `src/<mod>/` 与仓库副本
  `UIRethemed/<mod>/` **两份一起改**。
- 最近提交：`1fc2fc2`（列表面板）、`438e8ac`（工作台 1:1）、`c58f506`（窗口 1010×820）、
  `24d5e2e`（存档面板边框）、`57fcc5f`（截图）、`c68e599`（交接）。

---

## 2. 快速测试循环（先读这段，能省 10 分钟/轮）

### 2.1 一条命令直达创建角色页

```text
RimWorld.exe -savedatafolder=D:\\工作综合区\\rimworld-mod-lab\\testdataAssign -uitabletest
```

- `testdataAssign` 自带 `Saves/autostart.rws`（devMode 下启动即读档），`ModsConfig.xml` 已含
  `local.UIRethemedNewColony`；
- `-uitabletest` 是**只给开发用**的开关（`TestEntry.cs`，玩家正常启动没有这个参数，完全不生效）：
  游戏读档进局后，在 `Root_Play.Update` 里检查 `ProgramState.Playing + CurrentMap != null`，
  然后打开 `Page_ConfigureStartingPawns`；
- ⚠️ **读档后 `Current.Game.InitData` 是 null**（它只在新建殖民地过程中存在）。`TestEntry` 会新建一个，
  把当前地图 `FreeColonists` 填进 `startingAndOptionalPawns` 并设 `startingPawnCount`；
- 从启动到页面出现约 **90～110 秒**（1280/1920 都验过）。

### 2.2 排队验证（多会话共用座位）

`AGENTS.md` §4 要求起游戏前先拿 ticket：

```powershell
$t = pwsh -NoProfile -File tools/verify-queue/enqueue.ps1 -Mod UIRethemedNewColony `
  -Profile testdataAssign -RequiredMarker "test page requested" -LaunchArg "-uitabletest" -Quiet
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action claim   -Ticket $t -Agent lead
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action prepare -Ticket $t -Agent lead
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action gate    -Ticket $t -Agent lead
```

`gate` 打印 `MCP_ORDER`：`seat_lease acquire → seat_exec(run-job watch) → 等 watch-ready ≤20s
→ steam_launch → seat_lease release`。

坑（本会话踩过）：
- **没 finalize 的 ticket 会一直占队首**（`verify.ps1 -Action finalize` 或把它移到
  `_attic/queue-abandoned-*/`）；`prepare` 还会被「live RimWorld」挡住，先杀自己的 pid；
- `prepare` 会**部署 `src/<mod>` 到装机目录**（等于自动装机），所以改完代码直接 prepare；
- `run-job watch` 的 marker 有一次没命中（页面实际已开），做自动化时换可靠 marker 或直接用 MCP 截图判；
- 座位分辨率随 lease 重置成 **1280×720**：要 1920 的截图，在 launch 前 `seat_display 1920x1080`
  （launch 后拿不到 lease 了，除非再取）。

### 2.3 手动走新建殖民地流程（没有 autostart 档时）

`seat_lease acquire` → `seat_display 1920x1080` → `steam_launch 294100 -savedatafolder=...testdataNoLoadProgress`
→ 等 80s 到主菜单 → 关 Debug log → 新建殖民地 → 剧本`继续` → 叙述者`继续` → 创建世界`生成世界`
→ 等 70s → 起始地点`继续` →（有确认框按 Enter）→ 文化形态`继续` → 创建角色页。
坐标见 §3.3。

---

## 3. 构建 / 装机 / 证据

### 3.1 构建

```bash
cd src/UIRethemedNewColony/Source
dotnet build UIRethemedNewColony.csproj -c Release -p:NuGetAudit=false
sha256sum ../1.7/Assemblies/UIRethemedNewColony.dll   # 必须确认哈希变了
```

### 3.2 装机

- 优先用 `verify-queue verify.ps1 -Action prepare`（会部署整个 `1.7/` 目录并记录哈希）；
- 手动：`cp -r src/<mod>/1.7/. "D:/Program/Steam/steamapps/common/RimWorld/Mods/<mod>/1.7/"`；
- 游戏在跑时 DLL 被锁（`Device or resource busy`）。**不要杀桌面上用户的 RimWorld**；
  自己起的实例可以先 `seat_kill_process`，或对锁住的文件用「改名再拷贝」：`mv X.dll X.dll.locked && cp 新 X.dll`。

### 3.3 证据

- 每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**；
- 角色页最新截图：`src/UIRethemedNewColony/docs/newcolony-pawns.png`（1010×820 版）；
- 存档面板：`src/UIRethemedLoadGame/docs/save-info.png`。

---

## 4. 创建角色页布局规格（玩家 JSON ↔ 实现）

玩家用 `tools/character-layout.html`（布局工作台）拖出的最终版，画布 **1010×820**：

| 组件 | JSON (x,y,w,h) | 实现位置 |
|---|---|---|
| 已选择列表 | 16,52,134,700 | `Patches_NewColony.cs` → `Patch_ConfigureStartingPawns_DrawPawnList`：整块替换成 `(16,52,134,窗高-52-58-10)` 并画 `SeriesUi.Panel` |
| 当前角色卡片 | 162,52,462,580 | `CharacterPanel.cs` → `CharacterPage.Draw`：`cardX = 16+134+12` |
| 背景故事 | 172,182,208,200 | `CharacterPanel.Draw`：卡片内 `(10,130)`、208×200 |
| 特性 | 172,394,204,224 | 背景故事下方（gap 12），高度撑到卡片底-14 |
| 技能 | 392,182,218,436 | 背景故事右侧（gap 12），高度到卡片底-14 |
| 健康 | 636,52,358,300 | `CharacterPage.Draw`：`rightX = cardX+462+12`，高 300 |
| 关系 | 636,364,354,268 | 健康下方（gap 12），到卡片底；有财产时关系/财产 62/38 分 |
| 团队技能总和 | 162,644,832,104 | `TeamSkillPanel.Draw`：`x=cardX`，宽到窗口内边，`y=窗口底-58-14-104` |
| 底部按钮 | 0,762,1010,58 | `SeriesUi.FooterBarHeight=58` + `NewColonyTab.Footer`（按钮 40 高、窗口底居中） |

关键决定（别改回去）：
- **窗口尺寸**：`PageSize.cs` 只对 `Page_ConfigureStartingPawns` 返回 1010×820，并夹到屏幕
  （`Min(1010, screenW-40)` / `Min(820, screenH-40)`；1280×720 时为 1010×680，整页仍可见）；
- **配色三层**：窗口 `BG(21,25,29)` → 卡片/列表面板 `BGLight(47,51,55)` → 卡片内块（深色标题条 `CoreWidgets.Panel` + `PanelEdge` 边）；
- 卡片内：标题条 `+6..+30`、头像 `+34`、名字 `+38`、chips `+80..+106`、块从 `+130` 起；
- 头部只留 性别/年龄/种系（**幼年标签删掉**，玩家明确要求）；
- 特性 chip 悬停显示特性说明（`TooltipHandler.TipRegion`）；
- 关系/财产块用 `CoreWidgets.Panel`（和卡片内块同一样式），不再是裸标题；
- 右内边距 `w-(16+6)`：窗口 rect 含 6px 边框，这样健康面板离内沿约 10px，和左侧 12px 对称。

---

## 5. 本会话修掉的（按主题，别再改回去）

### 5.1 创建角色页（多轮迭代后定稿）

1. 卡片黑底 → **灰底二级面板**（三层配色）；
2. 标题/头像/chips/块四段不再重叠；
3. 团队面板按窗口网格（不再用页面给的全宽 summary 条）；
4. 主题页脚按钮（角色编辑器/异种人编辑器）按**窗口**底边对齐（原来用页面内缩 rect，高 16px）；
5. 页脚带 58、按钮 40、窗口底居中；`FooterBar` 填完重画 `Rounded.WindowBorder`；
6. 卡片底边 = 团队面板顶 −12（`DrawPortraitArea` prefix 拉长 rect）；
7. 列表 = 有边灰面板（见 §4）。

### 5.2 存档对话框（RimSaves）

- 根因：主题给 RimSaves 的 `inRect` 少了 56px，而它用这个 rect 算底部区域高度 →
  预览信息面板只剩约 85px → 预览文本溢出到名字栏/按钮上；
- 修：`Patches_LoadGame.cs` 传**整高** `inRect = (0,0,w-16,window.height)`；
- 再修：`DrawLightHighlight` 按高度区分（`height >= 80` 视为预览面板），面板加 0.05 白底 + 55% 灰边，
  列表行仍是 0.035；
- 复验档：`testdataAssign/Saves/uifix.rws`（RimSaves 同时写了 `Previews/uifix.dat`），
  选中它能看到 种子/剧本/…/最近事件 全在带边框面板内、可滚动。

### 5.3 布局工作台（`tools/character-layout.html`）

- 画布 1010×820，**默认 100% = 与游戏同尺寸**（1 CSS px = 1 游戏 px），可选 75/50/适配；
- 组件默认坐标就是游戏里的实际值（打开即所见）；
- 右侧 JSON 面板可复制/下载，拖完把 JSON 发回来即可照搬。

### 5.4 更早修掉的（摘要）

- Harmony：不再用 `PatchAll`（歧义重载会中断后面所有补丁），逐类 `CreateClassProcessor().Patch()`；
  检测特性用复数 `GetCustomAttributes`；重载方法写完整参数表；
- 派系对话框：五列二级标题、自绘滚动条（`FactionBar`）、窗口高度 `76+N*80+40+26`（≤screenH-110）；
- MOD 配置：详情面板右/上边被 group 裁切 → `r.width-=6`、group 下移 6；列表区减 12px 不进页脚带；
  Steam 图标 16px 内缩 6；底行上抬 8px；
- 按钮边必须是 `HighlightGray(138)`（`BGDark` 边在黑底上等于没有边）。

---

## 6. 坑（都是真踩过的）

### Harmony
1. `PatchAll` 遇第一个异常类就停 → 后面所有补丁不挂（本系列「改了没反应」的真因）；
2. 检测 `[HarmonyPatch]` 用 `GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0`；
3. 同名重载必须写完整参数表（如 `Widgets.HorizontalSlider` 9 个参数）；
4. `harmony.Patch` 五个位置参数（prefix, postfix, transpiler, finalizer），塞错槽会 NRE；
5. 同一方法别挂两个干同一件事的 prefix；
6. 新增要主题化的对话框要动两处：`DialogFrame.Apply()` 的清单 + `DialogFrame.Themed()` 的类型判断。

### IMGUI / 布局
7. 滚动条别跟原版较劲，自己画（派系列表就是这么做的）；放得下的列表不出现滚动条；
8. `GUI.matrix`/`BeginGroup` 只移动包住的内容，页面自己画的面板在组外 → margin 不对称；
   要整体内缩就改传进去的 rect；
9. `Window.windowRect` 在 `DoWindowContents` 里改不动，尺寸只能走 `InitialSize`（本会话的
   `PageSize.cs` 就是 patch 这个 getter）；
10. `Page_ModsConfig` 自己覆盖 `Margin => 25f`；
11. RimSaves 是给 `Dialog_FileList.DoWindowContents` 挂整幅自绘 prefix（不是子类），
    判断它看补丁类型 `aRandomKiwi.ARS.Dialog_FileList_Patch`；它的底部区域高度用传入 rect 算；
12. 吞掉对话框标题后，它后面的 `yMin += LineHeight + 10` 还在，body 起点要减回去。

### 事件 / 输入（本会话新增，很关键）
13. **Waylith 引擎的 IMGUI 不喂 `UnityEngine.Input`**：`Input.GetKeyDown` 在 `Root.Update` 里永远 false；
14. `Root.Update` 在 `Root_Entry`/`Root_Play` 里都被 override，要挂两个类；
15. **在 `Root.Update` 里读 `Event.current` 会每帧抛异常把主菜单卡死**（点击/ESC 全无反应、
    连续截图 sha 一模一样）；
16. 纯 `F10` 是游戏自己的截图键（dev 模式）；Ctrl+Alt+F10 也会触发截图；
17. 从 OnGUI 里 `WindowStack.Add` 页面会把渲染搞黑（5.6GB 那局）；从 `Root_Play.Update` 里 push 才安全；
18. `-quicktest` 建的局 `GameInitData` 是半成品，直接开角色页每帧 NRE（补了已知字段也不行）——别走这条路；
19. 读档后 `Current.Game.InitData == null`，要自己建并用 `CurrentMap.mapPawns.FreeColonists` 填。

### 工具链
20. build 成功 ≠ DLL 变了，每次核对 `sha256sum` 再装机；
21. 改文件别用「从锚点到文件尾」的替换（会删掉后面的补丁），改完 grep 核实；
22. 本机禁永久删除（`rm`/`Remove-Item` 被拦），走回收站。

---

## 7. 还剩什么

1. **进创建角色页卡顿**（用户 12-02 13:40 报的「卡半天」）：三轮座位测试都没复现。
   下一步是加计时日志（`DoWindowContents`/`CharacterPage.Draw` 前后），不要猜。
2. **确认框 `Dialog_MessageBox` 的鼠标按钮点不动**（键盘 Enter 可以）。
   怀疑 `SeriesUi.Click` 的 `Mouse.IsOver` 被 `Mouse.IsInputBlockedNow` 挡住
   （`mouseOverScrollViewStack` 残留 / `CurrentWindowGetsInput`）；先打日志再动。
3. **长列表滚动条交互未实测**：需要一个 12+ 派系的档，验滚轮/拖 thumb/点轨道/thumb 跟随。
4. 玩家对 1010×820 这版的最终确认（若还有格子不对，直接改 `CharacterPage.Draw` /
   `CharacterPanel.Draw` 里的常量，或让玩家在布局工作台里改坐标）。

---

## 8. 审核与提交规矩

- 每模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**；
- 用户会贴截图写红色批注，**批注里每一句都当一条待办**，不能只挑容易的；
- 提交消息写清楚改了什么、为什么；`src/` 与 `UIRethemed/` 两份要一起改；
- 代码提交信息一律中文（用户 2026-12-02 定夺）。

---

## 9. 给下一个会话的第一步

1. 读 §2，用 `-uitabletest` 循环把游戏开起来（90 秒到角色页）；
2. 对照 §4 的表格看实机，有偏差直接改常量；
3. 处理 §7 的三条尾巴（卡顿先加计时、确认框先打日志、滚动条准备 12+ 派系档）；
4. 改完：build → 核对哈希 → prepare（或手动装机）→ 实机截图 → 更新 `docs/*.png` → 提交；
5. 更新本文：做掉一条删一条，新坑补进 §6。
