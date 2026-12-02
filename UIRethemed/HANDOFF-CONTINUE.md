# UI Rethemed 附属模组 — 接续交接（2026-12-02 14:20 定稿）

> 给下一个会话用。**先读这一份**。
> 历史流水账在 `交接-2026-12-01-UI主题化-接续.md`（12-01～12-02 的逐轮记录）与
> `交接-2026-11-30-UI主题化系列.md`（系列起步）。那两份只当档案查，不要按它们逐条重做。
> 本文只写：**现在什么状态、还剩什么没做、怎么改怎么验、坑在哪**。

---

## 1. 一句话状态

七个界面模组（Assign / Options / Scenario / MainMenu / NewColony / ModsConfig / LoadGame）全部可编译、
已装机、源码与装机 DLL 哈希一致，用户从 12-01 到 12-02 提的意见**只剩下面 §2 那三条**没做。

- 装机 DLL 哈希：`UIRethemedNewColony.dll` = `f044aa7ee485`，`UIRethemedLoadGame.dll` = `aec88f18dd0a`
- 代码仓最新提交：`eba98e0`（<https://github.com/jessefjxm/UIRethemed>，分支 `main`）
- 每轮改动都同步提交并在 `UIRethemed/` 里更新交接副本

---

## 2. 还没做的（按用户最后一次反馈，优先做这个）

### 2.1 MOD 配置页（用户 12-02 13:40 图1，四条）

1. **右侧详情面板顶部被截断、没有圆角** —— 面板顶边压在标题栏下面，圆角被切掉。
2. **模组名没用二级标题样式** —— 用户点名要「比如说明模组名称用二级标题样式?」，即
   `Headings.Secondary(rect, icon, title)` 那一套。
3. **「禁用 / 高级…」两个按钮抄了原版样式、还压线** —— 原话「按钮别抄原版样式了，还压线，你直接重新设计一下」。
4. **底部按钮行压边框** —— 「获取Mods… / 取消订阅… / 保存/读取列表… / 保存并应用」这一行贴住了窗口底边。

改动入口：`src/UIRethemedModsConfig/Source/Patches_ModsConfig.cs`。
注意这个页面**自己覆盖了 `Margin => 25f`**，只 patch `Window.Margin` 对它无效（见 §5.6）。

### 2.2 角色页右侧“空这么多”

用户 12-02 13:40 图5：「左边总算对了，但是右边为什么空这么多?」
现象：右列三块（健康 / 关系 / 财产）在卡片被压矮之后，第三块（财产）被挤掉不显示。
相关代码：`CharacterPanel.cs` 的 `CharacterPage.RightColumn`（按三等分排块）。

### 2.3 进创建角色页卡顿

用户：「角色创建UI又是卡半天才能进去！又出这个bug！」。
**没有定位到原因**，也没有证据说明是本模组（我们的绘制每帧只有几十次 `GetSkill` 调用）。
下一步要做的是加计时日志（`Page_ConfigureStartingPawns.DoWindowContents` 前后、`CharacterPage.Draw` 前后），
而不是猜。注意这个 bug 用户说「又」出现，说明在我接手之前就有。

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
2. **`harmony.Patch` 是五个位置参数**（prefix, postfix, transpiler, finalizer）。塞错槽 → 读 IL 时 NRE。
3. **同一方法上别挂两个干同一件事的 prefix**：角色卡曾同时挂「画底板」和「画角色卡」，底板大 3px，
   那条 1px 灰线查了两轮。
4. **新增一个要主题化的对话框，要动两处**：① `DialogFrame.Apply()` 的补丁清单；
   ② `DialogFrame.Themed()` 的类型判断。**只加①不加②，prefix 会早退，实机一点变化都没有**
   （`Dialog_AnomalySettings` 就白改了一轮）。
5. **嵌套类上的 `[HarmonyPatch]` 不一定被 `PatchAll` 认**——按现在的经验，把补丁类放成**顶层类**最稳。

### IMGUI / 布局

6. **`Widgets.BeginScrollView` 把滚动条画在传入 rect 的「右边外侧」，16px 宽**，不在 rect 里面。
   所以要把它收进面板，收窄的宽度必须是 **16 + 想要的边距**（本轮最终用 44）。
   只收条宽或只收一点，它都会骑在边框上——这个坑我前后改了三轮才对。
7. **`GUI.matrix` / `BeginGroup` 只移动它包住的内容**。页面自己画的面板在 group 外面，
   于是「内容往里挪、面板没动」，左右 margin 就不对称了。要整体内缩请**改传进去的 rect**，
   不要用 matrix 挪内容（角色页左列就是这么翻车的）。
8. **`Window.windowRect` 在窗口自己的 `DoWindowContents` 里改不动**：`Window.OnGUI` 是
   `windowRect = GUI.Window(ID, windowRect, ...)`，返回值会把你的修改覆盖掉。
   要改尺寸只能走 `InitialSize`（窗口创建时读一次）。
9. **`FactionUIUtility.DoWindowContents` 只读传入 rect 的宽高，x/y 一概忽略**（它自己从窗口原点
   `BeginGroup`）。它的行从「组原点 + 50 标题栏 + 一行字」开始，每行固定 80；作画底边是
   `rect.height - CloseButSize(40)`。**「最后一行正好落在页脚上」要求 `H = 134 + N*80`**。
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
- **MOD 配置**：两列列表之间有了 gutter（详情面板那四条见 §2.1，还没做）。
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
- **派系列表**：窗口高度 `134 + N*80`（上限仍是原版 684，长列表滚动）；底板离窗框 8px 四角圆角；
  列表 rect 高度 `h-26`（底部不再露 5px 内容）；滚动条收 44px 进面板；顶部空条用 `Headings.Secondary`「派系」填上。

---

## 7. 审核机制（用户很看重）

- 每个模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**，否则审核判「证据不成立」。
- 历史上用 `subagent` 派独立审核员（美术角度），要求逐条给「已达标 / 只差细节 / 未达标」+ 截图依据，只列阻塞项。
- 用户会直接贴截图并写红色批注，**批注里的每一句都要当成一条待办**，不能只挑容易的做。

---

## 8. 给下一个会话的第一步

1. 读 §2 三条，从 **§2.1 MOD 配置页**开始（那是用户最后一次明确点名的）。
2. 动完按 §3 编译 → **核对哈希** → 装机 → 座位里按坐标点到那一页 → 截图 → 重拍 `docs/modsconfig.png`。
3. 提交：源码 `src/<mod>/` 与 `UIRethemed/<mod>/` 两份要一起改（仓库里是副本），消息写清改了什么、为什么。
4. 更新本文 §2（做掉一条删一条），并把新踩的坑加进 §5。
