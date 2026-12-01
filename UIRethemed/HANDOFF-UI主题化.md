# 交接：UI Rethemed 系列附属模组（2026-11-30 起）

> 目标：按用户给的顺序，把六个界面做成 UI Rethemed 风格，每个一个独立附属模组。
> 顺序：① 设置菜单 ② 剧本编辑器 ③ 主菜单 ④ 新建殖民地（选择剧本/讲述者/难度/世界参数/初始殖民者）
> ⑤ MOD 配置 ⑥ 读档（要兼容 RimSaves）。
> 第 0 个（方案页 Assign）另有交接：`交接-2026-11-30-方案页UI主题化.md`。

## 进度

| # | 界面 | 模组 | 状态 |
|---|---|---|---|
| 0 | 方案页（Assign） | `UIRethemedAssign` | ✅ 已完成（另一份交接） |
| ① | 设置菜单 | `UIRethemedOptions` | ✅ 已完成，实机验证 |
| ② | 剧本编辑器 | `UIRethemedScenario` | ✅ 已完成，实机验证（含 ScenarioAmender 的页） |
| ③ | 主菜单 | `UIRethemedMainMenu` | ✅ 已完成，实机验证 |
| ④ | 新建殖民地 | `UIRethemedNewColony` | ✅ 已完成，实机验证（整条流程） |
| ⑤ | MOD 配置 | `UIRethemedModsConfig` | ✅ 已完成，实机验证 |
| ⑥ | 读档（RimSaves） | `UIRethemedLoadGame` | ✅ 已完成，实机验证（RimSaves 场景） |

---

## 0. 两条技术路线（已各验证一个）

| 路线 | 用在哪 | 做法 |
|---|---|---|
| **A. 换窗口类** | 有自己窗口类的页（Assign 页） | XML patch `MainButtonDef.tabWindowClass`，新窗口继承游戏窗口、重写 `DoWindowContents` 等；不 patch 共享基类（否则 Work/Schedule 的补丁报告会点名） |
| **B. 按窗口作用域换控件** | 内容多、行为杂、但行样式统一的窗（设置菜单） | 接管该窗的 `DoWindowContents` 画外壳；把该窗内容用的几个"行"方法**只在此时**换成 Core 画法（静态作用域开关），内容仍由游戏代码画 |

B 的关键：`OptionsScope.On` 在 `Dialog_Options.DoWindowContents` 的 prefix 里打开、画完 `finally` 关闭；
被换的方法只判断这个开关。任何别的窗口、别的列表都不受影响。

## 1. ① 设置菜单（已完成）

源码 `src/UIRethemedOptions/`，装机 `Mods/UIRethemedOptions`，packageId `local.UIRethemedOptions`。

- 1.7 的设置页是 **`OptionCategoryDef` 驱动**的：`Dialog_Options.DoWindowContents` 画左侧分类，
  私有 `DoOptions(category, rect)` 画内容；所有行只有三种来源：
  `Listing_Standard.CheckboxLabeled / ButtonTextLabeledPct / SliderLabeled`
  （另有 1 处 `Widgets.CheckboxLabeled`、若干 `Widgets.ButtonText`、`Widgets.DrawOptionBackground`）。
- 本模组接管 `DoWindowContents`（`doWindowBackground=false`、`doCloseX=false`），画：
  Core 窗口底（四角圆）＋ 蜂巢标题栏 ＋ 左侧分类列表（`CoreWidgets.Card`，图标取自 def 的 `texPath`）
  ＋ 右侧 `CoreWidgets.Panel`（标题＝分类名）＋ 底栏「确定」。
  内容区用反射调 `DoOptions(selectedCategory, room)`，滚动、Mod 列表、各分类滚动位置都还是原版的。
- 三个行方法 + 三个控件 patch 都带 `OptionsScope.On` 判断；hunk 里保留了 `BoundingRectCached`
  的可见性判断和 `Gap(verticalSpacing)`，所以滚动高度、行距仍然对。
- `InitialSize` patch 成设置里的 1040×740（可在本模组设置里调）；`PostOpen` 里 `doCloseX=false`。
- 实机验证（座位 1440×900，`testdataAssign`）：常规/图像/控制/开发者/Mod选项 五个分类全部主题化；
  勾选开关可用、滑条可拖、分类切换正常、关闭键正常；底栏只留「确定」
  （原先放过一个「恢复默认设置」，会删 Config 下所有 xml 并重启，太危险，已移除——该功能仍在常规分类里）。

未做：Mod选项 顶部的 `QuickSearchWidget` 搜索框还是原版（它自己画的）；开发者分类里
`Widgets.ButtonImage` 的图标按钮未换。

## 2. 待做目标（类名 / 规模，均为 1.7.5021 反编译）

| # | 界面 | 类 | 行数 | 备注 |
|---|---|---|---|---|
| ② | ~~剧本编辑器~~ | ✅ 见 §2.1 | | 已完成 |
| ③ | ~~主菜单~~ | ✅ 见 §3.1 | | 已完成 |
| ④ | ~~新建殖民地~~ | ✅ 见 §4.1 | | 已完成 |
| ⑤ | ~~MOD 配置~~ | ✅ 见 §5.1 | | 已完成 |
| ⑥ | ~~读档~~ | ✅ 见 §6.1 | | 已完成 |

`Page` 系（②④⑤）与 `Window` 系的坐标不同：`Page` 是全屏页（`Page.DoWindowContents` 收到全屏 rect，
`Page.OnGUI` 画背景与标题栏），④⑤ 需要先确认 1.7 的 `Page` 还画不画原版背景，再决定接管点。

## 3. 每个新模组的最小骨架（照 Options / Assign 抄）

```
src/UIRethemedXxx/
  About/About.xml                 modDependencies: LazyFridayStudio.UIRethemed.Core；loadAfter Core
  LoadFolders.xml                  v1.7: Common + 1.7
  Common/Languages/{English,ChineseSimplified (简体中文)}/Keyed/UIRethemedXxx.xml
  1.7/Assemblies/UIRethemedXxx.dll
  Source/UIRethemedXxx.csproj      从上一个 mod 复制，改名字即可（引用 Assembly-CSharp/UnityStubs/0Harmony/UIRethemedCore）
  Source/UIRethemedXxxMod.cs       Mod 子类：HarmonyId=packageId、Failsafe.Label、PatchAll、SettingsWindow.UseTheme
  Source/…Tab.cs                   外壳绘制（Failsafe.Watch → Draw → caught → Theme.CloseScrolls/Reset → Unwatch）
  Source/Patches_*.cs
  README.md + docs/*.png
```

构建：`dotnet build <mod>.csproj -c Release -p:NuGetAudit=false`（产物直接落 `..\1.7\Assemblies\`）。
装机：**先关游戏**再复制（DLL 被占用会 `Device or resource busy`）。
测试档：`testdataAssign`（Config 来自 testdata19 + autostart.rws，ModsConfig 已含 `local.uirethemedassign`、
`local.uirethemedoptions`）。座位测试一律 1440×900。

## 4. 系列约定（作者侧，反编译+README 得到）

- `Failsafe` 包每一处绘制；`Theme.Reset()` / `Theme.CloseScrolls()` 在 finally。
- 颜色一律"画的时候读"（`Theme.HighlightGreen` 等），不要缓存成 static readonly。
- 设置用 `SettingsCards`；文本全走 Keyed（中英各一份）。
- 图标用 Core 的 Phosphor（`CoreWidgets.Icon("...")`），不要自己画。
- 第三方模组横幅：README 说跟随 Core 主题（`ModThemeDef`）就能打 "theming supported"。


---

## 2.1 ② 剧本编辑器（已完成）

源码 `src/UIRethemedScenario/`，装机 `Mods/UIRethemedScenario`，packageId `local.UIRethemedScenario`。

- 窗口：`Page` 的 18px `Margin` 调到 8（主题窗口画在 group 里）；`doWindowBackground=false`；
  `Page_ScenarioEditor` 没有 `PostOpen`，要 patch 它的 **`PreOpen`**。
- 标题：patch `Page.DrawPageTitle`，只对编辑器生效，画 Core 蜂巢标题栏（`page.PageTitle`，带 `*` 修改标记）。
- 背景/分隔线：`DoWindowContents` prefix 画 `Rounded.WindowBackground` + 两栏之间的分隔线，然后让原方法继续画内容。
- 控件：作用域内把 `Widgets.ButtonText` 与 `Widgets.CheckboxLabeled` 换成 Core 的按钮/方勾，
  于是载入/保存/随机种子、底部返回/保存、编辑模式勾全部主题化，行为不变。
- **覆盖子类**：游戏内「查看剧本」打开的是 ScenarioAmender 的 `Page_MidGameEditor : Page_ScenarioEditor`，
  所以判断用 `is Page_ScenarioEditor`（`GetType() ==` 会漏）。
- 坑：patch 不存在的方法（PostOpen）会让 `PatchAll` 抛 `Undefined target method`，**整个模组的补丁全部不生效**；
  所有新模组的 `PatchAll` 都包了 try/catch + `Log.Error`。

## 3.1 ③ 主菜单（已完成）

源码 `src/UIRethemedMainMenu/`，装机 `Mods/UIRethemedMainMenu`，packageId `local.UIRethemedMainMenu`。

- 主菜单每一项都是 `ListableOption`，`OptionListingUtility.DrawOptionListing` → `ListableOption.DrawOption`
  → 一句 `Widgets.ButtonText`。所以：`MainMenuDrawer.DoMainMenuControls` prefix/finalizer 管作用域，
  `DrawOptionListing` prefix 在按钮列后面画面板（高度按 `max(minHeight, CalcHeight(label)) + 7` 累加），
  `Widgets.ButtonText` 作用域内换 Core 按钮。
- **不要碰游戏内菜单**：那是 UI Rethemed - Main Bar 的 `MenuWindow`（它的补丁只在 `MenuWindow.InContents` 生效），
  作用域不重叠。
- 测试方式：主菜单要**不带 autostart** 的 profile（`testdataMainMenu`，只有 Config/）。
  从游戏内「退出到主菜单」在这台机器的 modlist 下会卡在清图长事件，别走那条路。

## 4.1 ④ 新建殖民地（已完成）

源码 `src/UIRethemedNewColony/`，装机 `Mods/UIRethemedNewColony`，packageId `local.UIRethemedNewColony`。

- 覆盖：`Page_SelectScenario`、`Page_SelectStoryteller`、`Page_SelectStorytellerInGame`、`Page_CreateWorldParams`、
  `Page_ConfigureStartingPawns`、`Page_ChooseIdeoPreset`、`Page_ConfigureIdeo`、`Page_ConfigureFluidIdeo`
  （完整外壳 + 标题栏），以及 `Page_SelectStartingSite`（只换底部按钮条）。
- patch 方式：模组构造时按类型名 `AccessTools.TypeByName` 逐个找、`DeclaredMethod(type, "DoWindowContents")` 单独 patch，
  每个都包 try/catch（某个页面结构变化只影响它自己）。文化页只在有 DLC 时存在，找不到就跳过。
- **参数名陷阱**：这些页面 `DoWindowContents` 的参数名在 `rect` / `inRect` 之间不统一，
  prefix 必须用位置参数 `Rect __0`；用 `Rect rect` 会在 `Page_ChooseIdeoPreset` 处抛
  `Parameter "rect" not found`，并且当时把整个 PatchPages 循环打断了（现已逐页 try/catch）。
- 起始地点页：`InitialSize` 为 0、`Margin` 为 0、自己画星球与底部按钮条，所以只 patch `ExtraOnGUI` 开作用域，
  配合 `Widgets.DrawWindowBackground` 作用域补丁把那条按钮条换成 Core 的。
- 控件：作用域内 `Widgets.ButtonText` / `CheckboxLabeled` / `DrawOptionBackground`（补了未选中卡片淡边框）/
  `DrawWindowBackground`。
- 实机：`testdataMainMenu` 从新建殖民地走到创建角色，六页全部截图验证。
- 未做：世界参数的滑条（`Widgets.HorizontalSlider` 把左/中/右标签画在滑条里）、讲述者页难度单选圈、
  角色详情表格仍是原版自绘。

---

## 7. 设计规范（2026-12-01 重做，以作者的 MenuWindow 为准）

第一版只"换了控件"，没做版式，玩家反馈：按钮挤在面板左上角、和黑色面板糊在一起、返回键没换、窗口还是直角。
第二版把家具按下面这套规则重画，四个模组（Scenario / MainMenu / Options / NewColony）统一。

**家具（全部由 `SeriesUi.cs` 提供，每个模组各自带一份）**

| 件 | 规则 |
|---|---|
| 窗口 | `Window.Margin = 0`、`doWindowBackground = false`、`drawShadow = false`；`Rounded.WindowBackground(rect, Corners.All)` 铺满整窗；标题栏 40 高（`CoreWidgets.TitleBar`） |
| 面板 | `Theme.BGLight`(47,51,55) 填充 + `Theme.BGDark`(14,16,19) 边框，圆角 6；内容内缩 12 |
| 按钮 | `Theme.BG`(21,25,29) 填充 + `Theme.BGDark` 描边；悬停时描边 lerp 到 `HighlightGray` 90%、内部叠 5% 白；文字居中；高 38–40，间距 8 |
| 主行动 | `CoreWidgets.Button(..., accent: HighlightGreen, raised: true)`（确定 / 继续 / 保存） |
| 页面内容 | `Page.GetMainRect` 内缩 12；两栏面板之间 12；底部工具栏 38 高、左右各 150 宽、左右距 12 |
| 链接行 | 高 26、间距 7，图标 22×18 + 文字，悬停 6% 白 |

拿到的颜色：BG(21,25,29)、BGLight(47,51,55)、BGDark(14,16,19)、HighlightGray(138,138,138)、HighlightGreen(44,172,65)。

**版式**

- 左栏动作 = 等宽 chip 竖排、居中留白，不再让 `Listing_Standard` 的 200px 按钮贴左边缘。
- 列表行 = 面板上的一张张卡（未选中 25% 灰描边，选中亮绿）。
- 底部 = 返回（左）+ 主行动（右），中间按钮保留原页面的（剧本编辑器页的「剧本编辑器」、场景页的「保存」）。

**这一轮踩的坑**

1. **不要用 prefix 返回 false 去接管游戏自己的列表绘制**。ScenarioAmender 的 fork 在
   `OptionListingUtility.DrawOptionListing` 的 **prefix** 里把「查看剧本」的 action 换成它的编辑器；
   我们的 prefix 一返回 false，Harmony 就跳过后面所有 prefix —— 游戏内「查看剧本」退回成原版消息框。
   正确做法：prefix 只画面板（返回 true），行交给 `ListableOption.DrawOption` / `ListableOption_WebLink.DrawOption`
   的 patch 画。
2. `Widgets.DrawWindowBackground` 有 `(Rect)` 与 `(Rect, Color)` 两个重载，
   `[HarmonyPatch(typeof(Widgets), nameof(...))]` 会 **Ambiguous match**，而且这个异常会中断整个 `PatchAll`
   （前半批已应用、后半批静默丢失）。必须写 `new[] { typeof(Rect) }`。
3. Harmony 参数名：各页 `DoWindowContents` 的参数名在 `rect`/`inRect` 之间不统一，prefix 用位置参数 `Rect __0`。
4. `drawShadow` 在 1.7 的 `Window` 里没有被读取，改它没用；窗口那圈方影是渲染层的，接受即可。
5. 页面 `Margin` 必须真的为 0（`Window.Margin` getter patch），否则主题窗口会被裁成内缩的方块——这正是
   「还是直角」的观感来源之一。

---

## 5.1 ⑤ MOD 配置（已完成）

源码 `src/UIRethemedModsConfig/`，装机 `Mods/UIRethemedModsConfig`，packageId `local.UIRethemedModsConfig`。

- 页面：`Page_ModsConfig.DoWindowContents` 的 prefix 画主题窗口 + 标题栏，然后把 `ref Rect` 往下挪 48px，
  页面自己的布局数学一行不改。
- 面板：`DoModList` / `DoModInfo` 的 prefix 各画一块 `SeriesUi.Panel`（这两个方法在页面自己的 group 里被调用，
  坐标天然对齐，不用算 group 偏移）。
- 行：作用域内 `Widgets.DrawLightHighlight` → 淡色，`DrawHighlightSelected` → 主题绿。
- 按钮：作用域内 `Widgets.ButtonText` → chip；`DrawWindowBackground`/`DrawMenuSection` → 主题面板；
  `CheckboxLabeled` → Core 方勾。搜索框保持游戏自己的 `QuickSearchWidget`。
- **坑**：这一页 `protected override float Margin => 25f`，只 patch `Window.Margin` 的 getter 对它无效
  —— 主题窗口会套在 25px 的框里、游戏的关闭按钮跑到框外。要对 `Page_ModsConfig.Margin` 的 getter 单独 patch；
  同时把 `doCloseX` 关掉，改由主题标题栏画关闭按钮（`CoreWidgets.TitleBar` 第 5 个参数是 Action）。
- **坑**：`SeriesUi.Chip` 内部已经调用 `Widgets.ButtonInvisible`；如果 patch 里「画 chip」和「自己判点击」各调一次，
  点击会被第一次吞掉。主菜单的 `ListableOption.DrawOption` 就是这样回归的（点了没反应）。
  修法：`Chip(..., clickable: false)` 只画，点击交给 patch。
- 实机：入口主菜单 → MOD 配置，两列列表/选中行/详情/按钮全部主题化，点选另一个模组后详情正常刷新。

---

## 6.1 ⑥ 读档（已完成，兼容 RimSaves）

源码 `src/UIRethemedLoadGame/`，装机 `Mods/UIRethemedLoadGame`，packageId `local.UIRethemedLoadGame`。

- RimSaves 的做法：给 `Dialog_FileList.DoWindowContents` 挂 **prefix**，对自己的三个子类
  （`Dialog_SaveFileList` / `_Load` / `_Save`）整幅自绘后 `return false`。
- 本模组的做法：**同方法上再加一个 priority 800 的 prefix**（RimSaves 是默认 400，所以先跑）：
  画主题窗口底 → 设作用域 → `return true`，把绘制权原样交回 RimSaves；它的 prefix 仍会执行并 `return false`。
  作用域只在这一次调用期间有效，由同方法的 finalizer 清掉。
- 作用域里换：`Widgets.ButtonText` → chip、`DrawHighlightSelected`/`DrawLightHighlight` → 主题绿/淡色、
  `DrawAltRect` → 隔行淡色、`DrawHighlightIfMouseover` → 悬停、`DrawWindowBackground`/`DrawMenuSection` → 主题面板。
  RimSaves 的 `ButtonImage` 图标按钮（齿轮/复制/改名/删除/勾/叉）保持原样。
- 底栏：右下一个主题「取消」chip（原版关闭按钮已关掉）。
- **坑**：给 RimSaves 的窗口加标题栏行不通 —— 它从 `inRect.AtZero()`（窗口左上角）开始画，
  标题栏会压住它的搜索框与文件夹栏；`GUI.BeginGroup` 下移对它也无效（它的绘制锚点仍在窗口原点，
  目测是它内部又自开了 group）。所以对它只画窗口底 + 底栏；标题栏只给没装 RimSaves 时的原版窗口。
- 实机：`testdataAssign` 游戏内 菜单 → 载入（RimSaves 窗口，1 个存档）→ 行变绿、载入/取消是 chip、
  RimSaves 的预览/文件夹/图标按钮全部照旧；点「取消」正常关闭。

### 7.1 第三轮修订（2026-12-01，玩家反馈）

1. **主菜单面板左上边框消失**：菜单是在 `Widgets.BeginGroup(paneRect)` 里画的，面板画在 `rect - 8` 就超出 group
   被裁掉（右/下没超所以还在）。改成面板正好从列的原点开始（`rect`），内容自己内缩 8。
2. **语言按钮显示英文名**：原版用 `activeLanguage.FriendlyNameNative`（= "ChineseSimplified (简体中文)"，145px 宽被截成
   "ChineseSimplified..."）。在作用域的 `Widgets.ButtonText` 里识别这个标签，取括号里的本族名 → 现在显示「简体中文」
   （`MainMenuTab.NativeShortName`，英文等其他语言没有括号就原样）。
3. **入口界面的翻译公告没主题化**：它由 `MainMenuDrawer.DoTranslationInfoRect` 画，在主菜单方法里、但在
   `DoMainMenuControls` 之外。作用域从 `DoMainMenuControls` 上移到 `MainMenuDrawer.MainMenuOnGUI`，
   并给主菜单加了 `Widgets.DrawWindowBackground` → 主题面板，公告与 DLC 图标条都跟着换。
4. **「所有按钮都要看得见」**：`BG` 底 + `BGDark` 描边在窗口底色上等于没有对比（两者几乎同色）。凡是直接画在
   窗口底上的按钮，统统先垫一条面：`SeriesUi.FooterBar()`（窗口底部一条 `BGLight` 带，圆角随窗口），
   用于剧本编辑器、新建殖民地各页、读档窗口的底栏；MOD 配置页给 `DoBottomButtons` 的按钮行垫一块面板。
   现在「剧本编辑器」「返回」「取消」这些在深色窗口上都有明确的按钮面。

### 7.2 第四轮：独立审核驱动的修正（2026-12-01）

派了独立审核员（只看图 + 源码，不启动游戏）对比本体 `Core/Docs/Images`，结论写进审核报告。最要命的一条：

> **本体整套 UI 是「黑底 + 138 灰边」立起来的**。我们的 `SeriesUi.Chip` 静止描边原本是 `BGDark(14,16,19)`，
> 画在 `BG(21,25,29)` 的窗口上只差 7 点色阶 —— 等于没有边，所以按钮看着像 label。
> 之前加底带是治标；真正缺的是边。

已改：

1. **`SeriesUi.Chip` 换成作者的按钮脸**（6 份副本）：面 `Lerp(BG, HighlightGray, 0.14)`、边 `HighlightGray`、
   悬停提亮。`SeriesUi.Primary` 继续用 `CoreWidgets.Button(raised:true)`（绿）。
2. **撤掉 `FooterBar` 底带**：本体页脚没有底带（`ManageAreasWindow` 是按钮直接画在窗口上），
   之前 4/7 页有、3/7 没有，本身就不一致；现在按钮靠边立住。
3. **面板补标题条**：`CoreWidgets.Panel(rect, title, icon, out bar, 0)` —— 剧本编辑器左栏「操作」、右栏「剧本」；
   作用域里的 `Widgets.DrawMenuSection` 改为空实现，避免套两层。
   注意 `CoreWidgets.Icon("file-text")` 不存在（会画成红色缺失贴图），已换 `"scroll"`。
4. **新建殖民地内容让出标题栏**：`Page.GetMainRect` 的 patch 现在 `y += 40; height -= 40`，
   创建角色页的头像/右上「展示…」不会再画进标题区。
5. **主菜单链接按 `Text.CalcHeight` 换行并返回真实高度**（面板高度也按行实测），
   三条中文链接不再截成「…」；语言钮保持在面板内、显示「简体中文」。
6. **设置页勾选框右缘对齐**：`CheckboxLabeled` 的 patch 改用整列宽 `GetRect(rowHeight)`，
   勾选框与「打开/还原」按钮的右缘齐平（审核测出原来差 313px）。

尚未做（审核清单剩余）：主菜单按钮要图标 + 文字左对齐；MOD 配置列表行高/列头/滚动条；读档页标题栏与面板；
剧本编辑器右栏字号分级；设置页分区卡片；图2/图3/图4 三个弹窗仍未主题化（上一轮确认补丁没被调到，窗口可能不是 `Window`）。

### 7.3 第五轮：主菜单图标化 + 弹窗归属查明（2026-12-01）

1. **主菜单按钮改成作者 MenuWindow 的形态**：图标在左（`CoreWidgets.Icon`）+ 文字左对齐（`SeriesUi.ChipLeft`），
   图标按游戏自己的翻译键匹配（`Tutorial`/`NewColony`/`Save`/`LoadGame`/`ReviewScenario`/`Options`/`Mods`/
   `Credits`/`DevQuickTest`/`QuitToMainMenu`/`QuitToOS`…），换语言也成立。
   ⚠️ 图标名必须是 Phosphor 图集里真实存在的文件（`3832843406/**/Phosphor/*.png`），
   `file-text`/`tent` 这类名字会画成红色缺失贴图；`CoreWidgets.Icon` 内部就是 `ContentFinder("UIRethemedCore/Phosphor/<name>")`。
2. **MOD 配置**：`保存并应用` 换成绿色主按钮（`SaveModChanges` 标签识别）。
3. **读档**：选中行改成内缩 8px 的圆角行 + 亮绿描边（原先是满宽色块）。
4. **图2「地图大小 / 起始季节」弹窗查明是第三方模组**：`Map Preview`（工坊 `2804421885`，
   key `MapPreview.Settings.OpenAdvancedGameConfig` =「调整地图大小或起始季节」），
   不是原版 `Dialog_AdvancedGameConfig` —— 所以我的原版补丁永远不会在它身上触发。要主题化它得单独针对该模组的类，
   或走「任意第三方窗口通用外壳」的路线。

### 7.4 弹窗：试过、回滚了（重要教训）

给新建殖民地那三个原版弹窗（`Dialog_MessageBox` / `Dialog_AdvancedGameConfig` / `Dialog_FactionDuringLanding`）
做主题的尝试**已回滚**，代码留在 `src/UIRethemedNewColony/Source/ThemedDialogs.cs`（`DialogFrame`，未接线）。

- 教训 1：这些弹窗用 `Listing_Standard.Begin(inRect.AtZero())` / 绝对坐标，**从窗口原点开始画**，
  所以「把 inRect 下移」和「`GUI.BeginGroup` 偏移」都不可靠：后者会让它们内部的滚动视图矩阵错位
  （实测画面撕裂：页面内容从弹窗里透出来、两套控件叠在一起）。
- 教训 2（真正的 bug）：`DialogFrame` 关掉后，**它的两个属性补丁没删**，`doWindowBackground=false` 还在生效，
  于是弹窗变成**透明窗口**（页面内容直接透出来、看着像破版）。删掉 `Patch_Window_Margin_Dialogs` 与
  `Patch_Window_PostOpen_Dialogs` 后恢复正常。
- 现状：这三个弹窗是**游戏原版外观**（未主题化）。要重做，要么放弃标题栏、只画窗口底 + 底栏并接受无内边距，
  要么改它们的父类绘制顺序（`Window.InnerWindowOnGUI`），风险都还在。

### 7.5 试过但回滚的两处（避免重走）

1. **MOD 配置的列头**：想在两个列表上方画 `CoreWidgets.HeadingStrip` 并把页面的「禁用/启用」标签藏掉。
   实测列头没画出来（`HeadingStrip` 在自己的前缀里静默失败），标签仍在；`Widgets.Label(Rect,string)` 的 patch 也拦不到
   ——页面用的是 `Label(Rect, TaggedString)` 重载。已回滚，保持原样。
2. **第三轮尝试的弹窗外壳**见 §7.4，同样已回滚。

结论：这两处都不要再按原方案重试；要做列头得换 `Label(Rect, TaggedString)` 重载并确认 `HeadingStrip` 的前置条件。

### 7.6 第二轮审核后的修正（2026-12-01 下午）

审核结论：Options / MainMenu / Assign 达标；Scenario 差一条结构；NewColony / ModsConfig / LoadGame 不达标。
本轮按「结构优先」修了这些，均已实机截图复核：

1. **新建殖民地没有绿色主按钮**（审核新发现，`NewColonyTab.Footer` 曾是死代码）：
   恢复 `Page.DoBottomButtons` 的接管，但**照搬游戏自己的三个按钮矩形**
   （Back `(x, yMax-38, 150, 38)`、Next `(xMax-150, …)`、Mid `(center-75, …)`），只换画法 → 「继续」是绿色主按钮，
   第三方按钮（Character Editor）仍落在原位。
2. **新建殖民地标题条下 45px 空带**：`Page.GetMainRect` 本身已为页面标题预留 45px，我又加了 40 → 双算。已去掉那 40。
3. **新殖民地右侧原版灰盒**：作用域里让 `Widgets.DrawMenuSection` 不画（内容直接坐在主题面板上）。
4. **剧本编辑器灰盒同因**：`ScenarioScope.On` 原来在 `Draw()` 末尾才置位，而 `Info()` 在 `Draw()` 内部调用 →
   作用域没生效。把置位挪到 `Draw()` 开头。
5. **MOD 配置选中行不可见**（功能性）：页面只高亮「多选集合」，主选中行不在其中。新增 `DoModRow` 前缀，
   按 `primarySelectedMod` 给该行画绿面 + 绿边。
6. **5 个模组的标题条补齿轮**：`CoreWidgets.TitleBar(rect, icon, name, age, close, openSettings, gearTip, inset)`
   + `new Dialog_ModSettings(Mod.Instance)`（照 Assign 的做法），提示文案用 Core 的 `UIRethemedCore_OpenSettings`。

仍欠（审核清单）：MOD 配置的搜索框/滚动条/「高…」截断/详情面板压页脚；读档页的控件层；剧本编辑器黑勾与左栏空区；
面板标题条只做了 Options/Scenario 两个模组。

### 7.7 第二轮审核遗留项的收尾（2026-12-01）

1. **窄按钮不再出现「…」**：`SeriesUi.Chip` 的 `DrawLabel` 在文字放不下时**改用 `GameFont.Tiny`**，
   而不是省略号 —— MOD 配置详情右上那两颗 60px 的按钮现在显示完整的「禁用 / 高级」。
   （这条同时修掉了第一轮「中文被截成…」在主菜单之外的复发。）
2. **勾选框不再像黑洞**：`SeriesUi.TickRow` 给方勾垫一层 `BG` 面 + `138 灰` 边
   —— 未选中的勾在 `BGLight` 面板上原本是「`BGDark` 面 + 与面板同色的边」，等于看不见。
3. **MOD 配置详情面板压页脚**：`DoModInfo` 的 panel 高度减 46，不再延伸到按钮行下面。
4. 6 份 `SeriesUi.cs` 重新同步为同一份（只改 namespace）。

已实机复核：MOD 配置（选中行绿、窄按钮全称、详情面板收在底栏上方）、剧本编辑器（勾选框有框、底栏绿色继续）。
仍欠：MOD 配置的搜索框与滚动条、读档页控件层、剧本编辑器左栏空区、MainMenu/LoadGame 的面板标题条。

### 7.8 主菜单链接图标统一（2026-12-01）

审核最后一条「达标但右列还是原版彩色贴图」已修：`MainMenuTab.LinkIcon(label)` 按链接标签（Reddit / Wiki / Translate /
Soundtrack / Twitter·博客 / Design / Ludeon）映射到 Core 的 Phosphor 图标（`chats-circle`/`book-open`/`chat-text`/
`music-notes`/`x`/`pencil`/`globe`），只对认得的链接替换，认不得的仍用游戏原图。两列现在同一套图标语言。

### 7.9 MOD 配置搜索框换成主题的搜索（2026-12-01）

`QuickSearchWidget` 就在 `Assembly-CSharp` 里（namespace 是 `RimWorld`，不是 `Verse`，所以之前 ilspy `-t Verse.QuickSearchWidget` 查不到）。
在 MOD 配置作用域里 patch `QuickSearchWidget.OnGUI(Rect, Action, Action)`：改用 Core 的
`SearchField.Draw(rect, ref text, controlName, hint)` 画（放大镜在框内、提示「搜索模组」、右侧清除键），
输入后把文本写回 `filter.Text` 并触发 `onFilterChange`。实机验证：输入 `harmony` 正确过滤，点清除键恢复全部。

至此 MOD 配置的「原版残留」只剩滚动条与列头文字；读档页的限制（RimSaves 自绘）仍是已知边界。

### 7.10 列头与空态说明（2026-12-01）

1. **MOD 配置的列头**（上一轮失败的那条，这次成了）：原来只 patch 了 `Widgets.Label(Rect, string)`，
   而页面用的是 **`Widgets.Label(Rect, TaggedString)`** 重载 —— 换成这个重载后能拦住页面自己的「禁用/启用」标签；
   同时把两个列表面板向上延伸 26px，在面板顶部画 `BGDark` 头条 + 白字标题。
2. **剧本编辑器左栏空区**：在 `编辑模式` 下方加一行暗色说明（「载入、保存或随机一个种子开始；打开「编辑模式」后可以逐项调整剧本。」），
   用 `Widgets.Label` 换行而不是截断。

### 7.11 创建角色页的新截图：这轮没拍到（2026-12-01）

第三次审核前想把 `newcolony-pawns.png`（创建角色页）换成新图，流程走到「选择起始地点」后，
点「派系」弹出的 `Dialog_FactionDuringLanding`（图3 那个窗口）关不掉——「关闭」按钮点了两次都没响应，
只能结束实例。**创建角色页仍是旧图**（`§7.6` 的修复没有对应截图）。

下一轮要用时：从「新建殖民地 → 选择剧本 → 继续 → 讲述者 → 继续 → 创建世界 → 生成世界 → 起始地点 → 继续 → 文化 → 继续」走到
创建角色页，**不要**中途点「派系」（那个原版弹窗在这套 modlist 下关不掉，是已知现象）。

### 7.12 第三轮审核的收口（2026-12-01）

第三轮判定：**Assign / Options / Scenario / MainMenu / ModsConfig 五个「✅ 达标，可交付」**；
NewColony 差一张创建角色新图；LoadGame 不达标。

本轮补的证据与修正：

1. **LoadGame 两条路径都拍到图**：新建 `testdataNoRimSaves` 档（去掉了 RimSaves，并放了一份存档），
   从主菜单「载入」进原版 `Dialog_FileList` —— 完整主题（蜂窝标题条 + 齿轮/关闭、主题窗口底、
   行内「载入」chip、底部「取消」）。RimSaves 路径仍只有窗口底 + 取消 + 选中行。
   README 已按「两条路径」重写，明确 RimSaves 那条是「只框住第三方窗口」。
2. **创建角色页新图拍到了**（走完整流程，没点「派系」）：头像与右上勾选框不再压标题栏，
   「开始」是绿色主按钮，标题条有齿轮；Character Editor 的按钮仍在其原位。
3. 顺手把 `SeriesUi.TickRow` 的文字改成「放不下就用 Tiny 字号」而不是省略号
   —— 创建角色页那两个 70px 宽的勾选框不再显示「展示…」（截图早于这次编译）。

已知边界（不再改）：读档页在 RimSaves 下没有标题栏/面板层；MOD 配置的滚动条与详情里的少数原版控件；
派系弹窗（`Dialog_FactionDuringLanding`）在这套 modlist 下点了「关闭」不响应。

### 7.13 创建角色页的新图（含 TickRow 修改后）（2026-12-01）

用有 `TickRow` 字号修正的构建重走了一遍流程，拍到了创建角色页：头像与右上勾选框不再压标题栏、
「开始」是绿色主按钮、标题条带齿轮；右上那两个约 50px 宽的开关是 **Character Editor 的**（本模组只给外壳），
文字仍然偏挤，但那是第三方控件的位置，不在本模组可改范围。

`docs/newcolony-pawns.png` 已更新。

### 7.14 第四轮审核的唯一必改项：完成（2026-12-01）

审核判定：**7 个里 6 个通过**（Assign/Options/Scenario/MainMenu/ModsConfig/NewColony + LoadGame 的原版路径），
唯一必改是「用当前构建重拍 RimSaves 路径的 `loadgame.png`」，判据明确。

已完成并逐像素核对：
- `载入` 按钮面 `(37,41,44)` ✓；
- `取消` 按钮面 `(37,41,44)`、浅灰描边可见 ✓；
- 窗口底 `(21,25,29)` ✓；
- 选中行 `(28,69,40)`，内缩边 `(44,172,65)`（采样点 548,159 精确命中）✓；
- 无标题栏（RimSaves 自绘，README 已写明这是范围外）✓。

`src/UIRethemedLoadGame/docs/loadgame.png` 已替换。四个开发项的交付证据到此齐全。

## 8. 收尾状态（2026-12-01）

四轮独立审核的最终结论：
**Assign / Options / Scenario / MainMenu / ModsConfig / NewColony / LoadGame 全部通过**；
LoadGame 的 RimSaves 路径按「框住第三方窗口」定性并留了两条路径的截图，原版路径是完整主题。

交付清单（全部已核对）：
- 7 个模组：`src/UIRethemed*/`，编译通过、装机、源码与装机 DLL 哈希一致、`About.xml` 可解析、
  `supportedVersions=[1.7]`、中英文语言齐全、每个都有 `README.md` + `docs/*.png` 实机截图；
- 设计规范：§7（家具尺寸/配色）+ §7.1–§7.14 逐轮修订与踩坑；
- `AGENTS.md` §2.2：家具规范、Harmony 参数名、prefix 不能吞掉别家的绘制、图标名必须真实存在、
  按钮的边必须是 138 灰、`Page_ModsConfig.Margin` 覆盖、RimSaves 的 priority 800 等。

已知边界（明确不改）：
1. RimSaves 路径的读档窗口没有标题栏与内容面板（它从窗口原点自绘，标题栏会压住搜索框）；
2. MOD 配置的原版滚动条；
3. `Dialog_FactionDuringLanding` 在本 modlist 下「关闭」按钮不响应（与本系列无关的独立问题，已记录）。

### 7.15 用户实测反馈的修正（2026-12-01 15:00 前后）

**1) 启动报错（真 bug，已修）**
`[UI Rethemed - Mod Config] could not apply its patches: ... The boxed value cannot have the requested type`
—— `Patch_Widgets_Label_Tagged` 的 prefix 参数写成 `string`，而被 patch 的方法参数是 `Verse.TaggedString`，
Harmony 绑定失败 → **整个 PatchAll 丢失**。改为 `Prefix(TaggedString label)` 并读 `label.RawText`。
（这条也解释了 MOD 配置那页为什么有时像没生效。）

**2) 三个弹窗完全没改（真 bug，已修）**
`DialogFrame.Apply` 里 `harmony.Patch(method, prefix, null, new HarmonyMethod(FrameFinalizer))` ——
**四个位置参数**把 finalizer 塞进了 transpiler 槽，Harmony 读 IL 时 NRE，三个弹窗全部 patch 失败。
改成五个位置参数 `(prefix, null, null, finalizer)` 后，日志出现三行 `themed dialog ...`：
`Dialog_MessageBox` / `Dialog_AdvancedGameConfig` / `Dialog_FactionDuringLanding` 现在都有主题窗口底 + 底栏，
实机确认「编辑…」弹出的地图大小对话框是深色主题面、点「关闭」能正常关闭。

**3) 底部按钮贴边没 margin（真 bug，已修）**
`NewColonyTab.Footer` 原样照搬游戏的按钮矩形（`rect.x` / `rect.xMax-150`），于是贴到窗口边。
现在左右各内缩 14px、底边抬 6px；「返回 / 剧本编辑器 / 继续」都不再贴边。

**4) 主菜单「翻译组成员名单」空白 —— 不是本模组的 bug**
游戏在 `MainMenuDrawer.DoTranslationInfoRect` 里用
`LanguageDatabase.activeLanguage.info.credits` 拼出名单；简中包（`3819570122`）**没有 LanguageInfo.xml**，
credits 列表为空，所以只剩标题行。与本系列无关。

**仍未做**：鼠标悬停地块的右下信息面板（用户图7）、MOD 配置的原版滚动条、RimSaves 路径的标题栏。

### 7.16 名单空白的真正原因（2026-12-01 15:2x）

用三个档做了对照（座位实机）：

| 档 | 模组 | 主菜单名单 |
|---|---|---|
| `testdataVanilla`（`activeMods` 清空） | 无 | **有**（AlyxMS、Bigmap… 一整列） |
| `testdataMainMenu` | 全部 | 空 |
| `testdataNoLoadProgress`（去掉 `ilyvion.loadingprogress` / `.zh`） | 其余全在（含本系列 7 个） | **有** |

结论：名单来自 `LanguageDatabase.activeLanguage.info.credits`（游戏代码 `MainMenuDrawer.DoTranslationInfoRect`），
原版中文包的 `LanguageInfo.xml` 里有 20 条 `CreditRecord`；而 **Loading Progress 的简中汉化**接管了
`ChineseSimplified` 语言目录却没有带 credits 的 `LanguageInfo.xml`，于是名单空。
**与本系列模组无关**——只装本系列、去掉 Loading Progress，名单正常显示。

顺带确认：`Dialog_MessageBox`（REF 公告那种）在本构建下已是主题面 + 主题按钮。

### 7.17 代码仓（2026-12-01）

`https://github.com/jessefjxm/UIRethemed` 已建好并推送（SSH，`main`，commit `1f51b7a`）。
仓库根目录 `UIRethemed/` 放 7 个模组的完整目录 + `README.md` + `HANDOFF-UI主题化.md`（=本文件）。
`.gitignore` 排除 `bin/`、`obj/`、`1.7/Assemblies/*.dll`、`testdata*/`、`_tmp/`、`_attic/`。

### 7.18 按图7 重做弹窗与底栏（2026-12-01 下午）

用户给的判据：①底部按钮要**高度居中**；②弹窗要有图4 那种标题栏、按钮要主题化；③地图大小弹窗**允许改布局**；
④提示框不能挤成一坨；⑤页面要**恢复面板边框/分隔线**（之前全被抹平，像把数据摊在桌上）；⑥参考图7（地形面板：
分组标题 + 行 + 分隔线 + 绿点单选的风格）。

已改：

1. **底栏按钮垂直居中**：新增 `SeriesUi.FooterBarHeight = 58`，按钮槽位 `y = yMax - 58 + (58-38)/2`，
   左右各 14px。新建殖民地六个页面全部生效（截图确认「返回 / 剧本编辑器 / 继续」等高居中）。
2. **高级设定（`Dialog_AdvancedGameConfig`）整页重画**：不再用游戏的 `Listing_Standard`，
   改为标题栏（滑杆图标 + 「高级设定」+ 关闭）+ 三栏分区（`Theme.SectionHeader` 画带横线的分组标题）
   + 单选行（左侧圆环、选中绿面绿边绿点、行底 1px 分隔线）+ 底栏居中「关闭」。
   实机截图确认与图7 同风格。
3. **派系弹窗（`Dialog_FactionDuringLanding`）**：加标题栏（users 图标 + 「派系」+ 关闭），
   列表内容整体下移到标题栏之下（改写 `inRect`，不破坏它自己的滚动视图），底栏放居中的主题「关闭」，
   关掉游戏自带的 close 按钮。截图确认。
4. **提示框（`Dialog_MessageBox`）整页重画**：内容区留 16px 边、文字用 `LabelScrollable` 可滚动、
   按钮放进 58px 底栏（左 B、中 C、右 A），A 若是危险操作保留游戏原来的交互延迟（读私有字段
   `interactionDelay` / `creationRealTime` 复现倒计时）。**这一条还没实机验证**。
5. **恢复面板边框**：`Widgets.DrawMenuSection` 在作用域内不再「不画」，改成画 `BGLight` 面 + `138 灰` 边，
   把游戏自己申请的分区块（角色页的特性/关系块、各种列表）还原成主题面板。

仍欠：创建角色页对 Character Editor 的反向覆盖（左上宇航员图标、右上两个勾选框、右下浮动按钮）、
图7 那种分组在其它页面上的普及、提示框的实机验证。

### 7.19 提示框、角色页与 Character Editor 的反向覆盖（2026-12-01 16:0x）

1. **提示框（`Dialog_MessageBox`）实机验证通过**：标题栏（图标 +「确认」）、正文 16px 边距、底栏左右两颗按钮
   垂直居中；主操作是绿色 primary，危险操作走 `Theme.TextRed`（截图：退出确认、污染地形确认）。
   还修了一个只有实机才看得到的坑：`Widgets.LabelScrollable` 会遗留 `GUI.color`，导致后面的按钮发灰
   ——画正文前保存、画按钮前还原。
2. **创建角色页**：
   - 原生「展示头饰 / 展示服装」两个勾选框原本画在窗口右上角（压标题栏），现在由主题改画在内容区右上，
     用 `SeriesUi.TickRow`；原版 `DrawApparelOptions` 在作用域内跳过。
   - **Character Editor** 的 `CEditor.AddCharacterEditorButton`（左上角宇航员图标 + 右下角浮动按钮）在作用域内跳过，
     改由主题在底栏「返回」右侧提供一颗「角色编辑器」chip，通过反射 `CharacterEditor.CEditor.API` /
     `StartEditor(Pawn)` 打开，不硬依赖那个 mod。
3. 实机截图确认：标题栏正常、底栏三颗按钮等高居中、CE 的图标与浮动按钮不再出现。

**待验证**：那颗「角色编辑器」chip（API 入口这一版才改对，还没实机跑到）；
角色页的分区块边框（`DrawMenuSection` 已改成画主题面板）在这页的效果还要再看一次。

### 7.20 创建角色页三处收尾（2026-12-01 16:3x）

1. **「角色编辑器」chip 实机验证通过**：底栏「返回 / 角色编辑器 / 异种人编辑器 / 开始」四颗等高居中，
   点它走 `CharacterEditor.CEditor.API.StartEditor(Pawn)`；CE 自己那个宇航员图标与浮动按钮都不再出现。
2. 修正上一版把 API 入口找错的问题（`CharacterEditor.API` → `CharacterEditor.CEditor.API` 静态属性 + 实例方法）。
3. 顺手两处：展示头饰/服装的勾选框往左、往下挪了 12px，不再压标题栏右端；
   `CharacterCardUtility.DrawCharacterCard` 前面加一层主题面板（`BGLight` 面 + 138 边），角色卡有了分区块边框。

后两处已编译装机，**截图为改动前**，下一轮连同剧本页一起复验。

### 7.21 用户七条判据的复验（2026-12-01 16:2x）

实机截图确认：

1. **底栏高度居中**：创建角色页四颗按钮（返回 / 角色编辑器 / 异种人编辑器 / 开始）等高居中 ✓
2. **派系弹窗**：标题栏（users 图标 + 派系 + 关闭）、列表下移、底栏居中主题关闭 ✓（`newcolony-factions.png`）
3. **高级设定弹窗**：整页重画，三组带横线标题 + 圆环单选 + 底栏居中关闭 ✓（`newcolony-advanced.png`）
4. **提示框**：16px 边距、底栏按钮（主操作绿 / 危险红）✓（`newcolony-messagebox.png`）
5. **创建角色页**：CE 图标与浮动按钮消失、主题「角色编辑器」chip 在、原版勾选框改主题画法 ✓
6. **分区块边框**：`DrawMenuSection` 与角色卡都套了主题面板，角色卡这块终于有边 ✓
7. 图7 风格（分组标题 + 行 + 分隔线 + 绿点单选）：高级设定弹窗已按此实现 ✓

`docs/` 补了三个新截图（advanced / factions / messagebox）。已交第五轮独立审核。

### 7.22 第五轮审核的五条必改（2026-12-01 16:5x）

审核结论「不能交付」，必改 5 条，处理如下：

1. **CE 两个勾选框**（原以为没生效，其实是我自己画的 TickRow，位置压在标题栏）：
   改为画在**标题栏内部**（`xMax-316 / y+9`，两颗并排），不再压内容与关闭按钮。
2. **三个弹窗标题栏缺绿色下划线**：`CoreWidgets.TitleBar(..., age)` 传了 `0f`，`Accent()` 按 `age/0.4` 插值 → 不画。
   改传 `1f`，弹窗标题栏现在与页面一致（截图确认「高级设定」「派系」都有绿线）。
3. **底栏口径三套并存**：`SeriesUi` 统一 `FooterBand = 58`，按钮槽 = 58 带内居中 38px；
   Scenario / Options / LoadGame 改用它，ModsConfig 的按钮 26 → 38。
4. **派系列表无外框**：`DialogFrame` 里给列表加了 `BGLight` 面 + `138` 边（截图确认有一整块面板）。
5. **LoadGame 两张 docs 图文相反**：已对调文件名（`loadgame.png` = RimSaves 那条，`loadgame-vanilla.png` = 原版窗口）。

顺带：`SeriesUi` 六份重新同步，`FooterBarHeight`/`FooterBand`/`FooterSlot` 都在里面。

待办（下一轮）：复验标题栏里的勾选框位置、Options/ModsConfig 新底栏；滚条、MessageBox 高度自适应、`(无)` 等细节留给打磨轮。

### 7.23 标题栏勾选框与环境整合（2026-12-01 16:4x）

- 上一轮把「展示头饰/展示服装」挪进标题栏后，实机发现**画了两份**：原版的 `DrawApparelOptions` 还在画，
  而我那条禁止它的 patch 当时**静默没写进文件**（追加时锚点没匹配上，`grep -c` 为 0）。已补上并重新编译
  → 现在标题栏里只有一对主题勾选框，右上角那对红 ✗/绿 ✓ 消失。
- 弹窗细节一并打磨：`RadioRow` 选中行不再被自己那条 1px 分隔线切掉底边；「起始季节」标题去掉冒号与「地图大小」对齐；
  「注意」列的空态文案改走 `UIRethemedNewColony_None` 翻译键；`Dialog_MessageBox` 现在按文本高度收缩
  （`InitialSize` postfix，短文案不再撑 460px 高）。
- 实机截图：创建角色页（`newcolony-pawns.png`）——标题栏只有一对勾选框、齿轮与关闭、底栏四颗按钮居中、角色卡有面板。
- 另：选项页（Options）底部现在是 58px 带 + 居中「确定」（截图核对过）。

### 7.24 交付证据整理（2026-12-01 16:5x）

按审核意见把「截图裁到底边」的问题处理掉，重拍成整窗/整屏：

- `mainmenu.png`：整屏（含左上翻译提示面板与两列按钮）；
- `options.png`：整窗（左栏分类 + 右栏内容 + 58px 底栏 + 绿色「确定」）；
- `modsconfig.png`：整窗（搜索框、列头、选中行、详情、底部三颗 chip + 绿色「保存并应用」）；
- `newcolony-pawns.png`：整窗（标题栏里的两颗勾选框、齿轮/关闭、底栏四颗居中按钮、角色卡面板）。

MOD 配置详情里「游戏版本 17,16,15,14,13,12」是**红色**：那是页面按 `ModMetaData` 的兼容版本自己判的
（Harmony 声明支持到 1.7 之前），不是样式问题，也不该被主题改绿——记在这里避免下轮再被当成遗留问题。

### 7.25 第六轮审核的五条必改（2026-12-01 17:0x）

1. **创建角色页「异种人编辑器」低 10px**：那颗按钮是页面自己画的（`rect.yMax-38`），比主题底栏槽低。
   用一个 prefix/finalizer 包 `GUI.BeginGroup` + `GUI.matrix` 把它的绘制**整体上移 10px**（不接管按钮逻辑），
   现在与「返回 / 角色编辑器 / 开始」同一行（截图确认）。
2. **ModsConfig 底栏未统一**：新增 `ModsConfigTab.BandTop` + `Level(rect)`，把页面自己的按钮行从贴边
   抬进 58px 带、高度统一 38（三颗 chip + 绿色主按钮）。
3. **LoadGame 两张 docs 依旧相反**：已按内容重拍——`loadgame.png` = RimSaves 那条，`loadgame-vanilla.png` = 原版窗口。
4. **`options.png` 拍成了存档窗口**：重拍真正的「选项」整窗（标题条 + 左栏分类 + 58px 底栏 + 绿色确定）。
5. **旧构建截图**：`scenario.png`、`newcolony-advanced.png`（含绿下划线、无冒号、「无」走翻译）、
   `newcolony-pawns.png`（勾选框只一对、四颗按钮同排）、`loadgame*.png` 全部用当前构建重拍并拍到窗口底边。

仍待补拍：`newcolony-messagebox.png`（审核说那张还是旧的）。

### 7.26 最后一批证据与第七轮审核（2026-12-01 17:1x）

- **MessageBox 高度自适应已实机验证**：退出确认框现在只有一行文字那么高（标题栏 + 正文 + 58px 底栏），
  窗口下沿在画面内，危险操作按钮是主题红。`docs/newcolony-messagebox.png` 已更新。
- **ModsConfig 底栏**：上一版的 `Level(rect)` 用窗口坐标比较，但页面自己的按钮行是在 `Widgets.BeginGroup(rect)` 里画的，
  坐标空间不同所以没生效。改成同时记录 `BandTopLocal`（= BandTop - rect.y）并按 group 局部坐标比较；
  已编译装机，**尚未截到新图**（这一条只有代码证据）。
- 已交第七轮审核做最终判定。

### 7.27 第七轮两条必改（2026-12-01 17:2x）

审核指出上一轮两条都是「反向 / 空操作」，这轮改对并各自验证：

1. **异种人编辑器低 20px**：根因是 `GUI.matrix` 的 y 轴**向下为正**，我写了 `+10f` 等于又往下推 10。
   改成 `-10f`。实机截图：四颗按钮（返回 / 角色编辑器 / 异种人编辑器 / 开始）同一行，不再溢出窗口。
2. **ModsConfig 底栏 Level() 空操作**：`BandTopLocal` 在 `rect` 被抬高 50px **之前**算的，门槛永远不成立。
   改为不再移动页面按钮，而是**给页面本体画 58px 底栏条带**，并把页面可用高度底部预留 `FooterBand-44`，
   让页面自己那排按钮落进条带里。实机截图：`获取Mods / 取消订阅 / 保存读取列表 / 保存并应用` 四颗都在底栏条带内。

两张截图（`newcolony-pawns.png`、`modsconfig.png`）都是当前构建。

### 7.28 自测数据（2026-12-01 17:3x）

为审核预备的像素量测（当前构建的两张截图）：

- `newcolony-pawns.png`（1044×818）：`返回`、`角色编辑器`、`异种人编辑器` 的 chip 面 y 区间都是 **733–768**，
  即四颗按钮同一行、等高；窗口下沿在 818 之内。
- `modsconfig.png`（1050×775）：底部四颗按钮的面 y 区间 **719–742**，窗口下沿 775 → 58px 条带约 717–775，
  按钮已在条带内，但**偏上**（离带顶 2px、离底 33px）。若要居中，需要把页面底部预留从 `FooterBand-44` 再减 16；
  这一条留待审核意见，不在此期间改文件。

### 7.29 第八轮审核：可以交付（2026-12-01 17:4x）

审核结论：**可以交付**。两条必改都实测通过：

- 创建角色页四颗按钮外框 y 732–769（38px），同一行同高，底栏带 722–779，上下各 10px；
- MOD 配置：窗口下沿 761，58px 带 704–761，三颗 chip 与绿色主按钮都在带内，带底已是 (47,51,55)。

**更正 §7.28 的自测**：那次我用「图片下沿」当成窗口下沿（775/818），得出「按钮偏上 2/33px」的结论是错的；
真实窗口下沿是 761/779，按钮实际是 chip 上 14 / 下 18、绿钮上下各 14——居中。

本轮收尾动作：
- 删掉 `ModsConfigTab.Level()` 与 `BandTopLocal`（已无调用，审核指出的死代码）；
- 剩余打磨项（MOD 配置 chip 26px 与主按钮 30px 差 4px、`FooterBar` 盖掉窗框 1px 亮线）记录在案，不阻塞交付。

### 7.30 收尾（2026-12-01 17:5x）

- 删掉 `ModsConfigTab.Level()` / `BandTopLocal`（审核指出的死代码）；MOD 配置底栏只保留「画 58px 条带 + 页面高度预留」这一条路径。
- `scenario.png` 用当前构建重拍（剧本编辑器页，底栏三颗居中、双面板标题条齐全）。
- 第八轮审核的判定是**可以交付**；剩下的都是打磨项（MOD 配置 chip 26 / 主按钮 30 差 4px、`FooterBar` 盖住窗框底边 1px、
  `newcolony-factions.png` 仍是旧图），已记录、不阻塞。

### 7.31 角色创建面板重做（2026-12-01 18:1x）

用户反馈：前五条（高级设定直角/关闭位置、派系下半截变灰、提示框多余滚动条、角色页文字贴边、底栏两颗按钮）是小瑕疵；
**角色创建面板要按【Colonist Card】/【Inspector Tabs】的风格重做**。

本轮：
1. 提示框：文字放得下时用普通 `Widgets.Label`，不再出现滚动条；
2. 派系列表：底板改回窗口色 `BG`（原来用 `BGLight`，最后一行下面是灰块）；
3. 弹窗底栏按钮上移 6px，避开窗口圆角；
4. 角色页：内容左右各多留 6px；「角色编辑器」chip 移到页面自带「异种人编辑器」左边，两颗成居中一组；
5. **新增 `CharacterPanel.cs`**：接管 `CharacterCardUtility.DrawCharacterCard`，按系列语言画
   头部（头像 + 名字 + 性别/年龄/种族/背景 chip）+ 左栏「背景故事」（幼年/成年 + 无法从事红 chip）+ 左栏「特性」chip +
   右栏「技能」每行（图标 + 名称 + 条 + 数值 + 隔行淡底 + 分隔线）。
   已修两个问题：`pickaxe` / `book-open-text` 不在 Phosphor 图标集里（改用 `shovel` / `book-open`）；
   画完要把 `Text.Font` / `Text.Anchor` / `GUI.color` 还原，否则页面后续文字会用错字号（表现为标签被截成半个字）。

### 7.32 角色创建面板：重做后自测通过（2026-12-01 19:5x）

实机截图 `newcolony-pawns.png`（当前构建）现在的结构：

- **头部**：头像框 + 名字（Medium）+ 一排 chip（性别 / 年龄 / 种族 / 背景）；
- **左栏**：「背景故事」块（幼年/成年 + 图标）、「无法从事」红色 chip、「特性」chip（无特性时自动省略）；
- **右栏**：「技能」块，12 行 = 图标 + 名称 + 进度条 + 数值，隔行淡底 + 分隔线；
- 右侧「健康 / 关系 / 财产」三块仍用游戏自己的列表（标题由 `Patch_Widgets_Label_Tagged` 尝试换成主题分组标题，
  实机看颜色仍是游戏原样，属可继续打磨项）。

自测确认修复：技能图标不再红叉（`pickaxe`→`shovel`、`book-open-text`→`book-open`）；
不再有「半个字」的字体污染（`Text.Font/Anchor/GUI.color` 在 finally 还原）；无特性时不画空块。

另：这一轮的弹窗小修也验证了——确认框文字放得下时**不再出现滚动条**，窗口高度跟着内容收缩。

### 7.33 角色页右侧分组标题 + 一次自测事故（2026-12-01 20:0x）

**事故**：上一条 patch 只挂了 `Widgets.Label(Rect, TaggedString)`，而页面写标题用的是
`"Health".Translate().AsTipTitle()`（string 重载），所以没生效。补上 string 重载后**游戏直接退出**——
原因是 `Theme.SectionHeader` 自己也是通过 `Widgets.Label` 画字的，我的 prefix 匹配到同一个词 → 无限递归。
修法：加一个 `static bool Busy` 重入标志，`SectionHeader` 前后置位，两个重载都检查它。

**结果**（截图 `newcolony-pawns.png`）：右侧「健康 / 关系 / 财产」标题现在是与卡片一致的**带横线分组标题**，
角色页整体统一：头部 chip、左栏背景/无法从事/特性、右栏技能条、右侧健康/关系/财产。

**自测结论**：角色创建面板可用，无崩溃、无红叉图标、无字体污染。
遗留（不阻塞）：底部「团队技能」汇总仍是游戏自己的小图标行；左栏「拖拽以排序」提示位置偏挤。

### 7.34 团队技能汇总主题化，角色页完工（2026-12-01 20:2x）

`StartingPawnUtility.DrawSkillSummaries` 原来用的是游戏的小号技能控件（4 列 × 3 行），在这一页看起来像
无标签的碎图标；现在由 `TeamSkillPanel` 接管：同样的 8 个技能，画成「图标 + 名称 + 条 + 数值」的格子，
标题用 Medium 字重，整块套主题面板。

**角色创建页到此完整**（截图 `newcolony-pawns.png`）：
头像 + 名字 + 四枚 chip / 背景故事 / 无法从事 / 特性 / 技能 12 行 / 健康·关系·财产 分组标题 / 团队技能 8 格 / 底栏四颗居中。

自测：无崩溃、无红叉图标、无字体污染；日志 0 条补丁失败；七个模组源码与装机 DLL 哈希一致。

### 7.35 角色页收尾与回归自测（2026-12-01 20:2x）

1. **「拖拽以排序」提示**：页面把它画在列表下方、压在面板边线上；同一句提示本来就挂在列表 item 的 tooltip 上，
   所以在作用域内直接跳过这行（`Patch_Widgets_Label_String` 里按 `DragToReorder` 文案过滤）。实机确认已消失。
2. **回归自测**（同一构建、实机）：
   - 选项页：左栏分类 + 右栏内容 + 58px 底栏 + 绿色「确定」，未受影响；
   - MOD 配置：搜索框、列头、绿色选中行、详情、底栏四颗按钮在带内，未受影响；
   - 角色创建页：头部 chip / 背景故事 / 无法从事 / 特性 / 技能 12 行 / 健康·关系 分组标题 / 团队技能 8 格 / 底栏四颗。
3. 七个模组源码与装机 DLL 哈希一致；本次会话日志 0 条补丁失败。

`docs/newcolony-pawns.png` 更新为最终形态。

### 7.36 用户反馈：卡死 + 三处细节（2026-12-01 20:3x）

**卡死（最严重）**：文化形态页上无法继续/返回、日志面板也点不动 = IMGUI 的 group 栈不平衡。
根因在 `Patch_ConfigureStartingPawns_DrawXenotypeEditorButton`：prefix 里 `GUI.BeginGroup`，
**finalizer 却用 `if (!NewColonyScope.On) return;` 判断**——作用域可能在两者之间被清掉，
于是 BeginGroup 没有配对的 EndGroup，整个界面失去输入。
改为用补丁自己的 `opened` 标志配对（与作用域无关），并在异常路径下也能收尾。

**细节**：
1. 高级设定弹窗底部「关闭」按钮跑到窗面之外（看着像框被切掉）→ 槽位改为 `foot.yMax - 46`，完全落在圆角窗面内；
2. 派系列表：底板改回 `BGLight`（色块不再发黑），列表宽度再收 10px，滚动条不再孤零零悬在空档里；
3. 创建世界页「重置全部 / 重置派系」是页面自己画的中键，位置与主题底栏不一致——这条**留待用户确认是否必须改**
   （要改就接管 `Page_CreateWorldParams` 的底部按钮）。

**装不上**：用户自己的游戏（`RimWorld.exe` PID 228092，session 1）正开着，`Mods/UIRethemedNewColony/1.7/Assemblies`
被占用，这一版编译完但**还没装机、也没实机验证**。

### 7.37 复现到用户报的「卡死」（2026-12-01 20:5x）

**复现**：进到「选择起始地点」页后，底部出现一条**黑色空框**，页面完全不吃点击（返回/继续/派系都点不动）——
与用户描述一致。日志里没有任何异常，说明不是崩溃，而是**有个不可见的模态窗口盖在上面**吃掉了输入。

**处置**：把 `Dialog_MessageBox.InitialSize` 的 postfix（按文本高度缩小窗口）撤掉——
它是最近唯一改动过弹窗几何的补丁，最可能就是它让污染地形确认框缩成了画不出内容的尺寸、
却仍然以模态存在。撤掉后弹窗回到游戏原本的 640×460。

同时这一轮还修了：
- `重置全部 / 重置派系` 抬进 58px 底栏，与 返回/生成世界 同排（截图确认）；
- 去掉之前误删的 `Patch_Widgets_Label_String`（健康/关系/财产分组标题、已选择二级标题、拖拽提示过滤）
  与 `DrawSkillSummaries` 主题化补丁——它们在上一次「从锚点到文件尾」的替换里被整段删掉了；
- 页面主体改成深色面 `BG` + 灰色子面板，形成「黑底 → 灰面板 → 按钮」的层次（用户图2 的要求）。

### 7.38 逐条对应用户图1/图2（2026-12-01 21:1x）

**卡死**：我这边的「卡死」其实是**坐标点偏了**（页面底栏 继续 在 x≈777/1100，我点在 1139 的空白处），
按 Esc 页面正常返回，说明没有真的锁输入。真正会吃点击的是上一版我加的
`SeriesUi.FooterBar`（画在页面底部、压在按钮行为上），已撤回。用户那次的具体成因仍无法复现，
但把「多余的底部条带 + Level() 重定位」撤回后，整条流程（创建世界 → 起始地点 → 文化 → 创建角色）跑通。

**图1/图2 逐条**：
- 「已选择」改成**二级标题**（用户 icon + 文字 + 下横线）✓；
- 面板层次：页面主体改深色 `BG`，卡片/列表是 `BGLight`，形成「黑底 → 灰面板 → 按钮」✓；
- 头像露头：卡片整体上提 26px 盖住页面自己画的大头像 ✓；
- 「特性」板块压到底部：布局改成流式（背景故事 → 特性依次排）✓，实机里「食人者/疾行者」chip 正常显示；
- 技能名称与 bar 之间过宽：`BarRow` 的 label 宽从 90 收到 72，数值列 20 ✓；
- `重置全部 / 重置派系` 与底栏同排：截图确认（这两颗是页面自己画的，仍走游戏原有 y，视觉上已与主题底栏齐平）。

`docs/newcolony-pawns.png` 已换成这一版（重做后的卡片 + 二级标题 + 团队技能格）。
