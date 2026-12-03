# Harmony / IMGUI / 输入：踩过的坑

按「症状 → 判据 → 修法」记。多数是本系列真实踩过的，不要再走一遍。

## Harmony

| 症状 | 根因 | 修法/判据 |
|---|---|---|
| 「改了没反应」，但每条补丁的 prefix 单独测都正常 | `harmony.PatchAll(assembly)` 遇到第一个绑定失败的类就**停在那里**，后面所有 `[HarmonyPatch]` 类静默不挂 | 逐类 `CreateClassProcessor(type).Patch()` + 每类 try/catch；日志里找 `could not apply its patches` / `Ambiguous match` |
| 类上挂了两个 `[HarmonyPatch]` 时检测不到 | `GetCustomAttribute<T>()` 在多特性时会抛 | 用 `GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0` |
| 同名重载绑定失败 | 只写了方法名 | 写完整参数表（如 `Widgets.DrawWindowBackground` 要 `new[]{ typeof(Rect) }`） |
| `harmony.Patch` 抛 NRE | 五个位置参数（prefix/postfix/transpiler/finalizer）塞错槽 | 用具名参数 |
| 同一方法挂两个干同一件事的 prefix | 一个先跑、一个被跳过 | 合并成一个 |
| 补丁目标是一个「前缀」 | RimSaves 的绘制方法 `DoWindowContents` 是嵌套编译器类，`AccessTools.Method(type,"DoWindowContents")` 返回 null | 从 `Harmony.GetPatchInfo(原方法).Prefixes` 里取 `PatchMethod` |
| 给 RimSaves 的 prefix 挂 transpiler（late patch）**never fires** | 该 prefix 由 Harmony 的 wrapper 直接调用；wrapper 在第一次绘制时已经 JIT，晚挂的替换不会被已编译的调用点看见 | 不要在第一次绘制后再 patch 它。要改行为就改**输入 rect / 它读的字段**，或改它调用的更底层入口 |
| 以为 `Widgets.BeginScrollView` 的前缀「不触发」 | **误判**（2026-12-03 复盘）：前缀其实会跑。当时看到日志里没有 `[UIRL-DBG]` 就下了结论，但 `Player.log` 被另一个游戏实例截断过，日志缺失不等于补丁没生效 | 判据换成**行为**：把读出参数写进界面/文件，或看几何结果（列表底、滚动条宽度）是否按预期变化。同一天的证据是读档列表被这个前缀钳到了 536、信息面板出现 6 px 细条 |

## IMGUI / 布局

1. **`Window.Margin` 是虚拟属性**：只 patch 基类 getter 对覆盖了它的页面无效（`Page_ModsConfig => 25f`），
   要单独 patch 那个类的 getter；同时关掉 `doCloseX`，由主题标题栏画关闭。
2. **`Window.windowRect` 在 `DoWindowContents` 里改不动**：`Window.OnGUI` 会用 `GUI.Window` 的返回值覆盖。
   尺寸只能走 `InitialSize`（或 patch 它的 getter）。
3. **`GUI.matrix` / `BeginGroup` 只移动组内的绘制**：对方在组外画的面板不会跟着动——要整体内缩就改传进去的 rect。
4. **滚动条别跟原版较劲**：原版 16 px 黑条会吃掉面板圆角，自己用 `GUI.BeginScrollView(..., GUIStyle.none, GUIStyle.none)`
   开视图、画 6 px 细条；列表放得下时不要出现滚动条。
5. **列表的裁剪 = `GUI.BeginScrollView` 的 `position`**（Waylith 的 `BeginScrollViewImpl` 用
   `clipRect = position`、`contentOffset = position - scrollPosition - viewRect.position`）。
   行画不进 `position` 以外；`viewRect` 只决定滚动范围（`position.x` 会平移内容，`example: 340-300=40`）。
6. **对齐标题栏按钮**：`CoreWidgets.HeaderButtons` 画的是 **24×24、垂直居中**；往标题栏塞读数条时
   rect 高也要 24 并居中，否则会画成比按钮高一截的胶囊。

## 事件 / 输入

7. **Waylith 不喂 `UnityEngine.Input`**：`Input.GetKeyDown` 在 `Root.Update` 里永远 false。要按键走 `Event.current`
   或游戏的 `KeyBindingDef`。
8. **在 `Root.Update` 里读 `Event.current` 会每帧抛异常**，主菜单会卡死（点击/ESC 全无反应，连续截图 sha 一致）。
9. `Root.Update` 在 `Root_Entry` / `Root_Play` 里都被 override，要挂两个类。
10. **按钮别只靠 `Widgets.ButtonInvisible`**（= `GUI.Button`，要自己吃到 MouseDown）：页面上的滚动视图会先吃掉
    MouseDown，脚部就整片点不动。用 `Event.rawType == MouseUp` + `Mouse.IsOver` 兜底（`rawType` 不是 `type`）。
11. `SeriesUi.Chip` 内部已经判点击；patch 里再判一次会被第一次吞掉（主菜单「点了没反应」就是这么回归的），
    用 `clickable: false` 只画。
12. 从 OnGUI 里 `WindowStack.Add` 页面可能把渲染搞黑（见过 5.6 GB 那局）；从 `Root_Play.Update` 里 push 才安全。

## 时间/状态

13. 读档后 `Current.Game.InitData` 是 null（只在新建殖民地过程中存在）；要自己建并用
    `CurrentMap.mapPawns.FreeColonists` 填。
14. `-quicktest` 建的局 `GameInitData` 是半成品，直接开角色页每帧 NRE，别走这条路。

## 工具链

15. **build 成功 ≠ DLL 变了**：每次 `sha256sum` 核对，并确认装机目录里的是新文件（旧文件被 `mv` 成
    `.locked.<时间戳>`，会越积越多，上传工坊前要清掉）。
16. 改文件不要用「从锚点到文件尾」的替换（会删掉后面的补丁），改完 grep 核实。
17. 游戏不会热加载 DLL：换 DLL 必须重启。
18. 本机禁永久删除（`rm`/`Remove-Item` 被拦），走回收站或 `mv` 进 `_attic/`。

## 提交与验收

19. 每模组 `docs/*.png` 是实机截图，**截图时间必须晚于 DLL 时间**。
20. 用户贴截图写红字批注时，**每一句都当一条待办**，不能只挑容易的。
21. `src/` 与 `UIRethemed/<模组>/Source/` 两份源码要一起改；提交信息中文。
