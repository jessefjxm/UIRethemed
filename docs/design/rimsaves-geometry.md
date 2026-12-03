# RimSaves 兼容：窗口几何与列表

`UIRethemedLoadGame`（读档/存档窗口）要兼容 RimSaves 1.6（工坊 `1713367505`）。这一页记录它的绘制方式、
主题能改什么、以及保存/读档两套几何。

## 1. RimSaves 怎么画

- 它给 `Dialog_FileList.DoWindowContents` 挂一个 **prefix**（`aRandomKiwi.ARS.Dialog_FileList_Patch.DoWindowContents.Listener`），
  对自己的三个子类（`Dialog_SaveFileList` / `_Load` / `_Save`）**整幅自绘后 return false**。
- 它的 `InitialSize` 固定 `(1036, 700)`；窗口居中，`Margin` 被主题 patch 成 0。
- RimSaves 先 `inRect.height -= 45`，然后：
  - 列表 `outRect`：`(340, 70, inRect.width - 340, inRect.height - (bottomAreaHeight + 70))`，保存模式再 `-45`；
  - 信息面板：`(0, 230, 335, 400 - bottomAreaHeight)`，保存模式再 `-50`；
  - 名字/保存行：`inRect.height - 35`（`DoTypeInField`，在 `inRect - 45` 之后）；
  - 底部（开文件夹/计数/设置齿轮）：`inRect.height + 15`。
- 列表的行、预览图、文件夹行、行内按钮（覆盖/齿轮/箭头/叉）都是它自己画的。

## 2. 主题给的 rect（`SaveFrame.cs`）

```text
window  = inRect                       // 1036×700
content = (0, 0, window.width - 16, window.height - 46 - 60 + 45)   // 高 639
传入 RimSaves 的 inRect = content，保存模式再 +8（高 647）
LoadGameLayout.Begin(window, content, saveMode)   // ← SaveMode 必须在这里赋值
```

- `ContentTop = 46`（标题栏 40 + 6）：RimSaves 在 `GUI.BeginGroup` + `matrix(8,46)` 里画，
  所以主题自己的 rect 也是内容坐标（x 要 +8、y 要 +46）。
- 保存模式 +8 让 RimSaves 的名字行落在 **613**（`647 - 45 - 35 + 46`）。

## 3. 两套几何（窗口坐标）

| 元素 | 读档 | 存档 |
|---|---|---|
| 列表底板 | `(348,116) – (1028,652)` | `(348,116) – (1028,604)` |
| 列表 scroll view | 670→652（高 536） | 高 488，底 604 |
| 信息面板 | `(8,276) – (343,652)`（376） | `(8,276) – (343,606)`（330） |
| 名字/保存行 | — | `613..648`（框 9/412、按钮 432/592） |
| 脚部 | `655..695` | `655..695` |

设计基准：`tools/save-layout.html?mode=save|load`。改数值前后都用它对照。

## 4. 关键实现

- **列表钳制**：RimSaves 自己算的列表高度和主题底板不一致（读档 500 vs 536，存档 467 vs 488）。
  主题在 `Widgets.BeginScrollView` 的 prefix（`LoadGameLayout.BeginScrollPrefix`）里按
  「x≈340、y≈70、宽≈ListRect().width」认出列表，把 `outRect.height` 改成 `ListRect().height`，
  并顺手用 `GUI.BeginScrollView(..., GUIStyle.none, GUIStyle.none)` 自己开滚动视图、画 6 px 细条。
  这个 prefix 确实会跑（2026-12-03 复盘确认过，别再被旧交接里「不触发」的说法带偏）。
- **保存行的控件**：不用自己重画。RimSaves 的名字框/保存按钮本来就在 613，按钮文字走
  `Widgets.ButtonText` 补丁变成主题 chip；自己再画一个 TextField 只会把光标留在被盖住的那一个里。
- **信息面板边**：`Widgets.DrawLightHighlight` 的补丁给大 rect 画「填充 + 边」，主题的
  `DrawInfoBorder` 在 finalizer 里再描一次同样的 rect；两者高度都由 `SaveMode` 决定，必须一致。
- **脚部**：RimSaves 的开文件夹/计数/设置齿轮用 `LoadGameLayout.FolderRect/SettingsRect` 移到主题的
  脚部线；`Widgets.Label` 的补丁把计数标签移到 `FootY`。
- **标题栏**：RimSaves 从窗口原点画，标题栏会压住搜索框——所以主题把内容整体下移 46 px
  （`matrix`），标题栏画在之上。早期版本「装 RimSaves 就不画标题栏」的说法已经作废。

## 5. 不要做

- 不要给 RimSaves 的窗口加第二个 prefix 抢绘制（会和它的 return false 打架）。
- 不要用 late transpiler 改它的 `BeginScrollView` 调用：那个方法是被 Harmony wrapper 调用的，
  第一次绘制后再 patch 不会生效（`problems/harmony-imgui-pitfalls.md` 有分析）。
- 不要靠 `AccessTools.Method(type, "DoWindowContents")` 找它的绘制方法（那是嵌套类）。
  找法：`Harmony.GetPatchInfo(typeof(Dialog_FileList).GetMethod("DoWindowContents"))` 里取
  `owner != 自己 && 命名空间以 aRandomKiwi 开头` 的 `PatchMethod`。
