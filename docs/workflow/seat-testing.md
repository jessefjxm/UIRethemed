# 座位实机测试循环

RimWorld 的 UI 只能实机验证。所有测试都在 **Anode 座位**（第二个 Windows 会话）里跑，不要在桌面会话起游戏。

## 1. 一次循环

```text
改源码 → dotnet build → 核对 sha256 → 替换 Mods\<模组>\1.7\Assemblies\<模组>.dll → 重启游戏 → 截图 → 量像素/比对
```

- 构建：`cd src/<模组>/Source && dotnet build <模组>.csproj -c Release -p:NuGetAudit=false`
- 装机：游戏运行时 DLL 被锁，`mv` 成 `.locked.<时间戳>` 再 `cp`；**改完必须重启**（不会热加载）。
- 起游戏：`steam_launch appId=294100 args=["-savedatafolder=D:\\工作综合区\\rimworld-mod-lab\\<profile>"]`；
  Steam 留在桌面会话，座位里的游戏连它，不要在座位里再起 Steam。
- 自动进档：把要测的 `.rws` 复制成 `<profile>\Saves\autostart.rws`，`Prefs.xml` 里 `devMode=True` 时
  启动即读档，约 90–120 秒到局内。

## 2. 测试档

| profile | 内容 | 用途 |
|---|---|---|
| `testdataUI` | 134 个 mod（作者系列 + 本仓库七个附属 + RimSaves） | 读档/存档/方案等页面的综合验证 |
| `testdataAssign` | 精简（核心 + DLC，可再加本仓库模组） | 快速起、单页验证 |
| `testdataMainMenu` | 只有 `Config/`（不带 autostart） | 主菜单 |
| `testdataNoRimSaves` | 不含 RimSaves | 没装 RimSaves 时的原版窗口 |
| `testdata19/20` | 作者的完整系列（116 个 mod） | 对照作者的实现 |

新 profile = 从模板拷 `Config/` + 需要的 `Saves/autostart.rws`，再改 `Config/ModsConfig.xml` 的 `<activeMods>`。

## 3. 判据与证据

- **先截图再量**：座位分辨率会变（见过 1280×720 / 1920×1080），每次截图按当次坐标点击。
- 判「谁画的」：改一个开关值再截同一处；对照 `tools/*-layout.html` 的设计坐标；
  日志里看作用域标志（如 `LoadGameLayout.SaveMode`）。
- 像素级比对（如「读档窗口不能变」）：同一窗口位置的两张 PNG 做差分，窗口区域应为 0 差异
  （参考 `_tmp/` 里的脚本；背景地图会动，只比窗口内部）。
- 证据图放 `UIRethemed/<模组>/docs/`，**截图时间晚于 DLL 时间**。

## 4. 日志

- 路径 `%LocalAppDataLow%\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`。
- **桌面游戏与座位游戏共用这个文件**，后启动的实例会截断它；两个实例同时跑时日志会混/被覆盖。
- 判据优先用**座位截图 A/B**；需要日志时先在座位里确认 pid 与 `-savedatafolder`（`status.ps1` 会列）。
- 自己加的诊断日志优先写**文件**（如 `_tmp/<topic>/diag.log`），不要用 `Log.Error`——它会拉起 Debug log 窗口。

## 5. 收尾

杀掉自己起的 pid（`seat_kill_process`），`seat_lease release`；不要 `anode quit` / `seat_stop`。
