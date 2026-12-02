# verify-queue（RimWorld 座位验证排队）

这套脚本把「多个 DSH 会话并行改 mod、但同一时刻只能跑一个 RimWorld」变成一条可审计的流水线：

1. `enqueue.ps1`：登记一次验证（ticket）。
2. `verify.ps1`：本地排队、部署、出闸（不碰 MCP）。
3. 由 agent 按输出执行 MCP：`seat_lease acquire` → `seat_exec run-job.ps1` → `steam_launch` → `seat_lease release`。
4. `run-job.ps1`：座位内等启动、盯日志/标记、截图、收 `Player.log`、杀自己的游戏、写 `result.json`。
5. `status.ps1`：只读查看队列、活动 run、座位里的 RimWorld 和告警。

> 状态：脚本骨架。已做语法解析与本地文件队列 selftest，**尚未在 Anode 座位里实机跑过完整游戏验证**。

完整设计、状态机、失败处置与两个会话的排队时间线见：

`D:\工作综合区\rimworld-mod-lab\交接-2026-12-02-排队验证流程.md`

## 最短用法

```powershell
$ticket = & "D:\工作综合区\rimworld-mod-lab\tools\verify-queue\enqueue.ps1" `
  -Mod RimExodusWaves -Profile testdataSeam `
  -RequiredMarker '\[RimExodus\.Compat\] neighbour layers' -Quiet

& "D:\工作综合区\rimworld-mod-lab\tools\verify-queue\verify.ps1" `
  -Action claim -Ticket $ticket -Agent $env:DSH_SESSION_ID

& "D:\工作综合区\rimworld-mod-lab\tools\verify-queue\verify.ps1" `
  -Action prepare -Ticket $ticket -Agent $env:DSH_SESSION_ID

& "D:\工作综合区\rimworld-mod-lab\tools\verify-queue\verify.ps1" `
  -Action gate -Ticket $ticket -Agent $env:DSH_SESSION_ID
```

`gate` 返回 0 后，按它打印的 `MCP_ORDER` 执行；**不要**在 gate 之前拿 lease，也不要拿着 lease 编译/读日志。
每次验证的证据在 `runs\<ticket>\`，先看 `result.json` 和 `summary.md`，不要只看共享的 `Player.log`。

## 退出码（摘要）

| 码 | 含义 |
|---|---|
| 0 | 成功 / 干净 |
| 10 | 日志标记超时（旧版保留） |
| 11 | 游戏在标记前退出，或 fail 判定 |
| 12 | 部署/数据前置条件失败 |
| 13 | 被别的 RimWorld / 活动 run 挡住 |
| 14 | `steam_launch` 后等不到游戏 pid |
| 15 | `Player.log` 归属/完整性失败 |
| 16 | 清理不干净，仍有残留 pid |
| 17 | 脚本内部异常 |
| 20 | 不是队首 |
| 21 | ticket 不存在 / 已被占用 |
| 22 | 不是 owner / gate 过期 / result 缺失 |
| 23 | 同一 ticket 的 job 锁被占 |
| 24 | 整体超时 |

## 边界

- 脚本**从不删除**文件：日志前移是 `Move-Item` 到 `runs\<ticket>\pre-run\`，失败就复制。
- 脚本**不杀别的 `-savedatafolder=` 实例**；只杀本 ticket `game.json` 里的 pid，或本 ticket 启动后同 profile 的残留。
- `Player.log` 是全局固定路径（`-logfile` 无效）。启动前会把它移走归档，启动后用头部 `Process: pid` 校验归属。
- 本目录的 `queue/`、`runs/` 已在 `.gitignore` 中忽略。
