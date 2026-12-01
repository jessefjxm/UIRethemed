# UI Rethemed - Assign（方案）

「方案」（Assign）页的 UI Rethemed 风格重制，作为一个**附属模组**接在 LazyFridayStudio 的
UI Rethemed 系列后面。它不修改系列里的任何文件，只依赖 `UI Rethemed - Core` 的公开 API，
和 Work / Schedule / Animals 那几页长成一套。

## 做了什么

原版的「方案」页是一张 PawnTable：几列下拉框，表头里塞着「管理…方案」按钮。这个模组把同一张表
画成系列的样子：

- 窗口：Core 的窗口底、蜂巢标题栏、主题齿轮、关闭键；标题栏右侧是殖民者数量。
- 顶部一排管理按钮：着装 / 食物 / 用药 / 阅读，各自带 Core 图标和系列配色；右侧是操作提示。
- 表头：Core 的 heading strip，点列头排序（升 / 降 / 取消，和原版一致）。
- 行：行首勾选框、殖民者头像（Core Portrait）、名字（点名字跳过去并关页，和原版一致）、
  四个图标列（意识形态 / 异种 / 敌对反应 / 医疗），四个方案格（着装 / 食物 / 用药 / 阅读），
  随身药品（药品图标 + 数量）。
- 方案格点开是 Core 的 `ChoiceMenu` 卡片：每个方案旁边写着「有几个殖民者在用 / 共几个」，
  当前都用的高亮打勾，底部有「编辑…」打开游戏自己的管理窗口。
- 底栏：勾上若干殖民者后，点任意方案格，选中的殖民者一起改；「选中全部 N 人」「清空」。
- 设置页：主题化开关、底栏开关、管理按钮开关、鼠标标出殖民者、高度贴合人数、窗口尺寸
  （Core 的 `TabSize`）。设置本身也是主题化的。

## 关键设计：不抢别人的补丁

系列的 Work / Schedule 是 Harmony patch 自己那一页的 `DoWindowContents`。方案页没有自己的
窗口类（`MainTabWindow_Assign` 只有表定义），patch 基类 `MainTabWindow_PawnTable` 会连带
Work / Schedule 一起被算成「别的模组改了这一页」，两个模组启动时都会报警。

所以本模组改用 **XML patch 换掉 `MainButtonDef` 的 `tabWindowClass`**：

```xml
<Operation Class="PatchOperationReplace">
  <xpath>/Defs/MainButtonDef[defName="Assign"]/tabWindowClass</xpath>
  <value>
    <tabWindowClass>UIRethemedAssign.MainTabWindow_AssignThemed</tabWindowClass>
  </value>
</Operation>
```

`MainTabWindow_AssignThemed : MainTabWindow_PawnTable` 自己重写 `DoWindowContents` /
`RequestedTabSize` / `Margin` / `PostOpen`，表仍然是游戏自己的 `PawnTableDefOf.Assign`，
所以：

- 别的模组往这张表加的列照样显示（不认识的列交给它的 `PawnColumnWorker.DoCell` 原样画）。
- Work / Schedule 的补丁报告里看不到本模组。
- 关掉主题时窗口自己退回 `base.DoWindowContents`、`base.Margin`、`base.RequestedTabSize`，
  和原版一模一样（实机 A/B 见过）。

唯一的 Harmony 补丁是 `Window.WindowUpdate` 的 Postfix，用来让窗口跟着设置和人数改大小
（和 Work 模组同一个手法）。

## 构建与装机

```text
cd D:\工作综合区\rimworld-mod-lab\src\UIRethemedAssign\Source
dotnet build UIRethemedAssign.csproj -c Release -p:NuGetAudit=false
```

产物直接落到 `..\1.7\Assemblies\UIRethemedAssign.dll`。装机：把 `About/`、`Common/`、
`1.7/`、`LoadFolders.xml` 复制到 `Mods/UIRethemedAssign/`。

引用路径（可由 `-p:` 覆盖）：

- 游戏 `D:\program\steam\steamapps\common\RimWorld`（`Assembly-CSharp.dll` + `UnityStubs.dll`）
- Harmony `…\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll`
- Core `…\294100\3832843406\Versions\1.7\Assemblies\UIRethemedCore.dll`

## 已知未做 / 可继续

1. **管理窗口还是原版**（着装 / 食物 / 用药 / 阅读的管理对话框）。系列里 Animals 把管理窗口
   也主题化了，这里没做；内容多、且换掉等于重写四个列表编辑器。
2. 原版列头里的「管理…」按钮在主题化时移到了顶部工具条；如果别的模组往表头塞按钮，
   它仍会画在表头里（走 `DoCell/DoHeader` 的列不受影响）。
3. 只支持 1.7（本机游戏 1.7.5021 rev1365）。1.6 没测。
4. 还没做：方案格右键直接开管理窗口、表头列显隐、搜索过滤。
