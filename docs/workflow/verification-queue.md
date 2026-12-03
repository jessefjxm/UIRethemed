# 多会话共用一个座位：验证排队

本机只有一个 Anode 座位（一个 Windows 会话只有一个 child session），多个会话同时要起 RimWorld 时会互相抢桌面。
`tools/verify-queue/` 就是为此写的严格 FIFO 队列。

## 1. 规则

1. 任何要起 RimWorld 的验证，先 `enqueue.ps1` 拿 ticket；**不要**直接 `steam_launch`。
2. 只有「ticket 是队首」且 `verify.ps1 -Action gate` 返回 0 的会话，才能 `seat_lease acquire`；
   gate 之前拿 lease 视为违规。
3. lease 只用于：`seat_exec` 起 `run-job.ps1 -Mode watch` → 等 `watch-ready`（≤20 s）→ `steam_launch`
   → **立刻** `seat_lease release`。**不要**持 lease 编译、装机、读日志、等加载。
4. 同一时刻只允许一个 RimWorld；桌面实例、别人的实例都不杀，只操作自己 ticket 里 `game.json` 的 pid。
5. 每次验证一个 `runs\<ticket>\`；判定先看 `result.json` / `summary.md`，不要只看共享的 `Player.log`
   （启动时会轮转成 `Player-prev.log`，`log.integrity != ok` 时结论只能按 inconclusive）。
6. 失败/超时：先 `status.ps1`，再 `verify.ps1 -Action reap -Fix`；
   清进程走 `verify.ps1 -Action cleanup-plan` 给的 MCP 步骤。
7. 每个会话用自己的 worktree/副本（`D:\工作综合区\rimworld-mod-lab-worktrees\<session>\`），
   不要直接改 `RimWorld\Mods\<mod>`；部署只由 `verify.ps1 -Action prepare` 做。

## 2. 一条验证的最小命令序列

```powershell
$t = pwsh -NoProfile -File tools/verify-queue/enqueue.ps1 -Mod <模组> -Profile testdataUI `
      -RequiredMarker "<日志标记>" -Quiet
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action claim   -Ticket $t -Agent <名>
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action prepare -Ticket $t -Agent <名>
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action gate    -Ticket $t -Agent <名>
# gate 打印 MCP_ORDER：seat_lease acquire → seat_exec(run-job watch) → watch-ready → steam_launch → release
pwsh -NoProfile -File tools/verify-queue/verify.ps1 -Action finalize -Ticket $t -Agent <名>
```

## 3. 已知坑

- **没 finalize 的 ticket 会一直占队首**（`-Action finalize`，或把它挪进 `_attic/queue-abandoned-*/`）。
- `prepare` 会部署 `src/<mod>` 到装机目录（等于自动装机），但会被「live RimWorld」挡住——先杀自己的 pid。
- `run-job watch` 的 marker 偶尔不命中（页面其实已经开了）：自动化时换更可靠的 marker，或直接用 MCP 截图判断。
- 座位分辨率随 lease 重置成 1280×720；要 1920 的截图，在 launch 前 `seat_display 1920x1080`
  （launch 后拿不到 lease，除非重新取）。
- 单会话快速迭代时仍要 `status.ps1` 看有没有别人的游戏在跑（`LIVE RIMWORLD` 一节）。
