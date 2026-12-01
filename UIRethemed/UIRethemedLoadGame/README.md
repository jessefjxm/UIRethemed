# UI Rethemed - Load Game（读档）

读档 / 存档窗口的 UI Rethemed 风格重制，**兼容 RimSaves**，附属模组。

## 两条路径

| 场景 | 画成什么样 | 图 |
|---|---|---|
| **没有装 RimSaves**（游戏原版 `Dialog_FileList`） | 完整主题：蜂窝标题条（图标 + 齿轮 + 关闭）、主题窗口底、底部主题「取消」、行与按钮主题化 | `docs/loadgame-vanilla.png` |
| **装了 RimSaves** | 只框住：主题窗口底 + 底部「取消」+ 选中行绿底 + 行内按钮主题化；标题栏与面板层做不进去（它从窗口原点 (0,0) 自绘搜索/文件夹/预览，标题栏会压住搜索框） | `docs/loadgame.png` |

![原版读档窗口（完整主题）](docs/loadgame-vanilla.png)

![RimSaves 的读档窗口（只框住）](docs/loadgame.png)

## 做了什么

- 窗口：换成主题圆角窗口（不再画原版窗口底与阴影），页面自己那个 25px 的边距也清掉。
- 存档行：游戏/RimSaves 自己的行高亮换成主题的绿（选中）与淡色（隔行）。
- 按钮：每行的「载入」、以及原版窗口的关闭按钮、对话框里的 `Widgets.ButtonText` 全部换成主题 chip。
- 底部：一条主题底栏，右侧一个「取消」chip 关掉窗口（原来那个原版关闭按钮不再画）。

## 与 RimSaves 的关系（重点）

装 RimSaves 时，这个窗口**整幅都由 RimSaves 自己画**（文件夹选择、预览图、搜索、分栏、Lite 模式、图标按钮…），
它的写法是给 `Dialog_FileList.DoWindowContents` 挂一个 prefix、画完返回 false。本模组的做法是：

- prefix 优先级 800（比 RimSaves 默认的 400 先跑）：先画主题窗口底、再设作用域，然后**返回 true**，
  让 RimSaves 的 prefix 照常接管绘制；它的每一个控件、每一行、每个图标都仍在它手里。
- 作用域里只换「能认出来」的东西：`Widgets.ButtonText`（载入/取消等）、`DrawHighlightSelected`/`DrawLightHighlight`
  （行高亮）、`DrawAltRect`（隔行）、`DrawHighlightIfMouseover`（悬停）、`DrawWindowBackground`/`DrawMenuSection`（面板）。
  它的 `ButtonImage`（齿轮/复制/改名/删除/勾/叉等图标按钮）保持原样。
- **不给 RimSaves 的窗口加标题栏**：它从窗口左上角 (0,0) 开始画（`inRect.AtZero()`），标题栏会盖住它的搜索框与文件夹栏；
  试过用 `GUI.BeginGroup` 整体下移，但它的绘制锚点仍落在窗口原点，压不住。所以对它只画窗口底 + 底栏，
  标题栏只出现在游戏原版窗口上（没有安装 RimSaves 时）。

## 已知

- 没有安装 RimSaves 时，原版读档窗口会有主题标题栏；装了 RimSaves 时只有窗口底与底栏（如上所述）。
- RimSaves 的图标按钮（`Widgets.ButtonImage`）仍是原版图标与底色。
- 只支持 1.7。
