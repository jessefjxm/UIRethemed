# UI Rethemed 家具与版式规范

以作者 Core 的 `MenuWindow` 为准（2026-12-01 重做）。任何页面改外观都先对照这张表，
不要凭感觉调数值；改完用实机截图对照 `tools/*-layout.html` 工作台。

## 1. 色板（Core `Theme`）

| 名字 | 值 | 用途 |
|---|---|---|
| `Theme.BG` | `#15171D` (21,23,29) | 窗口底、chip 面、列表底板基色 |
| `Theme.BGLight` | `#2F3337` (47,51,55) | 面板底 |
| `Theme.BGDark` | `#0E1013` (14,16,19) | 面板描边、输入框底 |
| `Theme.BGGray` | `#3A3A3A` | 中性强调 |
| `Theme.HighlightGray` | `#8A8A8A` (138) | 按钮描边、滚动条 thumb |
| `Theme.HighlightGreen` | `#2CAC41` | 主行动、选中行 |
| `Theme.HighlightYellow` / `Blue` / `Red` | — | 食物 / 用药 / 危险 |
| `SeriesUi.PanelEdge` | `Lerp(BGLight, 138灰, 0.45)` | **面板边**（不要用 BGDark：在 BG 上只差 7 点色阶，等于没有边） |

## 2. 家具

| 件 | 规则 |
|---|---|
| 窗口 | `Window.Margin = 0`、`doWindowBackground = false`、`drawShadow = false`；`Rounded.WindowBackground(rect, Corners.All)` 铺满整窗；标题栏 40 高（`CoreWidgets.TitleBar`），左侧 24×24 图标 + 标题，右侧齿轮 + 关闭（`HeaderButtons` 画 **24×24、垂直居中**） |
| 面板 | `Theme.BGLight` + `PanelEdge`，圆角 6；内容内缩 12；需要标题条时用 `CoreWidgets.Panel(rect, title, icon, out bar, 0)` 的 30 px 条 |
| 按钮 chip | 面 `Lerp(BG, 138灰, 0.14)`、边 `HighlightGray`、圆角 4；悬停面再亮 6%、叠 5% 白；高 38–40（脚部）/ 24（标题栏内侧）；文字居中（`SeriesUi.Chip`） |
| 主行动 | `SeriesUi.Primary(...)`（`HighlightGreen`、raised） |
| 列表行 | 高 26–40，隔行 4.5% 白；选中绿底 + 亮绿边；悬停 5% 白 |
| 脚部 | 一条 58 px 的 `BGLight` 底栏 + 38 px 的 chip；无底栏时 chip 与内容同线 |
| 滚动条 | **自己画 6 px 细条**（轨迹 `Lerp(BG,BGLight,0.55)`、thumb `HighlightGray`），不要沿用原版 16 px 黑条 |
| 标题栏右侧读数 | `CoreWidgets.SummaryStrip(room, stats)`；**传进去的 rect 高度要等于标题栏按钮的 24 px 并垂直居中**，给整条 40 px 会画成比按钮高一截的胶囊（2026-12-03 修过：方案页的「X 名殖民者」就是这么高出来的） |

## 3. 版式

- 左栏动作 = 等宽 chip 竖排；列表行 = 面板上的一张张卡；底栏 = 返回（左）+ 主行动（右）。
- 页面内容 `GetMainRect` 内缩 12；两栏之间 12；底栏 38 高、左右各 150、距边 12。
- 窗口尺寸走 `InitialSize`（或 `PageSize` 这样的 getter patch），**不要**在 `DoWindowContents` 里改
  `Window.windowRect`（会被 `Window.OnGUI` 返回值覆盖）。

## 4. 已知不可控

- 1.7 的 `Window.drawShadow` 没有读取点，窗口那圈方影来自渲染层，接受。
- `Page_ModsConfig` 覆盖了 `Margin => 25f`，只 patch `Window.Margin` 无效。
- 主菜单在 `BeginGroup(paneRect)` 里画，面板超出 group 左上会被裁：面板从列原点开始画，内容自己内缩。
