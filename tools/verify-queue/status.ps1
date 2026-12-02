# ============================================================================
# status.ps1 - read-only view of the verify queue and the seat.
#
# This script never writes, never kills and never calls MCP. It exists so an
# agent can answer "whose turn is it, is a game running, and is anything
# stuck?" before touching the lease.
#
# Exit codes: 0 = clean, 3 = attention needed (stale/ambiguous), 2 = bad args.
# ============================================================================

[CmdletBinding()]
param(
    [string]$QueueRoot = '',
    [string]$Ticket = '',
    [switch]$Json,
    [int]$StaleClaimSec = 600,
    [int]$StaleRunSec = 120
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Get-AgeSec {
    param($TimeValue)
    if ($null -eq $TimeValue -or [string]::IsNullOrWhiteSpace([string]$TimeValue)) { return $null }
    try { return [Math]::Round(((Get-Date) - [DateTime]::Parse([string]$TimeValue)).TotalSeconds, 0) } catch { return $null }
}

function Get-RequestSummary {
    param([string]$RunDir)
    $r = Read-Json (Join-Path $RunDir 'request.json')
    if ($null -eq $r) { return $null }
    return [pscustomobject]@{
        mod        = [string]$r.mod
        profile    = [string]$r.profile
        timeoutSec = [int]$r.timeoutSec
        markers    = @($r.markers).Count
    }
}

function Get-TicketRow {
    param([string]$Id, [string]$Kind)
    $runDir = Get-RunDirPath -Ticket $Id
    $st = Get-RunState -RunDir $runDir
    $req = Get-RequestSummary -RunDir $runDir
    $hb = Read-Json (Join-Path $runDir 'heartbeat.json')
    $row = [pscustomobject]@{
        ticket       = $Id
        queue        = $Kind
        state        = if ($null -ne $st) { [string]$st.state } else { 'unknown' }
        owner        = if ($null -ne $st) { [string]$st.owner } else { '' }
        ageSec       = Get-AgeSec $(if ($null -ne $st) { $st.updatedAt } else { $null })
        heartbeatSec = Get-AgeSec $(if ($null -ne $hb) { $hb.at } else { $null })
        jobPid       = if ($null -ne $hb) { $hb.jobPid } else { $null }
        mod          = if ($null -ne $req) { $req.mod } else { '' }
        profile      = if ($null -ne $req) { $req.profile } else { '' }
        runDir       = $runDir
    }
    return $row
}

function Get-GameRows {
    param([string]$RunsRoot)
    $map = @{}
    if (Test-Path -LiteralPath $RunsRoot) {
        foreach ($d in @(Get-ChildItem -LiteralPath $RunsRoot -Directory -ErrorAction SilentlyContinue)) {
            $g = Read-Json (Join-Path $d.FullName 'game.json')
            if ($null -ne $g -and $g.pid) { $map[[int]$g.pid] = $d.Name }
        }
    }
    $info = Get-RimWorldProcessInfo
    $rows = @()
    foreach ($p in @($info.Items)) {
        $rows += [pscustomobject]@{
            pid        = $p.pid
            sessionId  = $p.sessionId
            started    = $p.started
            savedata   = $p.savedata
            commandLine = $p.commandLine
            ownerTicket = if ($map.ContainsKey([int]$p.pid)) { $map[[int]$p.pid] } else { $null }
        }
    }
    return [pscustomobject]@{ ok = $info.Ok; error = $info.Error; rows = $rows }
}

try {
    if ([string]::IsNullOrWhiteSpace($QueueRoot)) { $QueueRoot = Get-DefaultQueueRoot }
    $runsRoot = Join-Path (Get-ToolRoot) 'runs'
    $warnings = @()

    if (-not (Test-Path -LiteralPath $QueueRoot)) {
        Write-Host ("QUEUE_MISSING={0}" -f $QueueRoot)
        exit 3
    }

    $pending = @(Get-ChildItem -LiteralPath (Join-Path $QueueRoot 'pending') -Filter '*.json' -File -ErrorAction SilentlyContinue | Sort-Object Name)
    $claimed = @(Get-ChildItem -LiteralPath (Join-Path $QueueRoot 'claimed') -Filter '*.json' -File -ErrorAction SilentlyContinue | Sort-Object Name)
    $done = @(Get-ChildItem -LiteralPath (Join-Path $QueueRoot 'done') -Filter '*.json' -File -ErrorAction SilentlyContinue | Sort-Object Name)

    $queueRows = @()
    $pos = 0
    foreach ($f in $pending) {
        $pos++
        $id = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
        $row = Get-TicketRow -Id $id -Kind 'pending'
        $row | Add-Member -NotePropertyName 'position' -NotePropertyValue $pos -Force
        $queueRows += $row
    }
    foreach ($f in $claimed) {
        $id = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
        $row = Get-TicketRow -Id $id -Kind 'claimed'
        $row | Add-Member -NotePropertyName 'position' -NotePropertyValue $null -Force
        $queueRows += $row
    }

    $activeRows = @()
    if (Test-Path -LiteralPath $runsRoot) {
        foreach ($d in @(Get-ChildItem -LiteralPath $runsRoot -Directory -ErrorAction SilentlyContinue)) {
            $st = Get-RunState -RunDir $d.FullName
            if ($null -eq $st) { continue }
            if (@('gate', 'launching', 'running', 'collecting', 'cleanup-needed') -notcontains [string]$st.state) { continue }
            if ($d.Name -eq $Ticket) { continue }
            $hb = Read-Json (Join-Path $d.FullName 'heartbeat.json')
            $activeRows += [pscustomobject]@{
                ticket = $d.Name; state = [string]$st.state; owner = [string]$st.owner
                heartbeatSec = Get-AgeSec $(if ($null -ne $hb) { $hb.at } else { $null })
                jobPid = if ($null -ne $hb) { $hb.jobPid } else { $null }
            }
        }
    }

    $games = Get-GameRows -RunsRoot $runsRoot

    foreach ($r in $queueRows) {
        if ($r.queue -eq 'claimed' -and $null -ne $r.ageSec -and $r.ageSec -gt $StaleClaimSec) {
            $jobAlive = $false
            if ($r.jobPid) { $jobAlive = $null -ne (Get-Process -Id ([int]$r.jobPid) -ErrorAction SilentlyContinue) }
            if (-not $jobAlive) {
                $warnings += "STALE_CLAIM ticket=$($r.ticket) ageSec=$($r.ageSec) state=$($r.state)"
            }
        }
    }
    foreach ($r in $activeRows) {
        if ($null -ne $r.heartbeatSec -and $r.heartbeatSec -gt $StaleRunSec) {
            $warnings += "STALE_RUN ticket=$($r.ticket) heartbeatSec=$($r.heartbeatSec) state=$($r.state)"
        }
    }
    foreach ($g in @($games.rows)) {
        if ($null -eq $g.ownerTicket) {
            $warnings += "UNOWNED_GAME pid=$($g.pid) session=$($g.sessionId) savedata=$($g.savedata)"
        }
    }
    if (-not $games.ok) { $warnings += "CIM_FAILED $($games.error)" }

    $gate = Get-Gate -QueueRoot $QueueRoot
    $gateActive = ($null -ne $gate -and -not (Test-GateExpired $gate))
    if ($gateActive -and $null -eq $gate.ticket) { $warnings += 'GATE_UNREADABLE' }

    if ($Json) {
        [pscustomobject]@{
            queueRoot = $QueueRoot
            pending   = @($pending | ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Name) })
            claimed   = @($claimed | ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Name) })
            doneCount = $done.Count
            rows      = @($queueRows)
            activeRuns = @($activeRows)
            gate      = $gate
            games     = $games
            warnings  = @($warnings)
        } | ConvertTo-Json -Depth 14
        if ($warnings.Count -gt 0) { exit 3 }
        exit 0
    }

    Write-Host '=== QUEUE (strict FIFO: pending + claimed) ==='
    if ($queueRows.Count -eq 0) {
        Write-Host '(empty)'
    } else {
        foreach ($r in $queueRows) {
            $tag = if ($r.queue -eq 'pending') { ('#{0}' -f $r.position) } else { 'CLAIMED' }
            Write-Host ("{0,-8} {1,-45} {2,-10} owner={3,-20} ageSec={4,-6} mod={5}" -f $tag, $r.ticket, $r.state, $r.owner, $r.ageSec, $r.mod)
        }
    }

    Write-Host ''
    Write-Host '=== ACTIVE RUNS (other tickets) ==='
    if ($activeRows.Count -eq 0) { Write-Host '(none)' }
    else { foreach ($r in $activeRows) { Write-Host ("{0} state={1} owner={2} heartbeatSec={3} jobPid={4}" -f $r.ticket, $r.state, $r.owner, $r.heartbeatSec, $r.jobPid) } }

    Write-Host ''
    Write-Host '=== LIVE RIMWORLD (all sessions) ==='
    if (-not $games.ok) { Write-Host ("CIM_FAILED: {0}" -f $games.error) }
    elseif (@($games.rows).Count -eq 0) { Write-Host '(none)' }
    else {
        foreach ($g in @($games.rows)) {
            $tag = if ($g.sessionId -eq 1) { 'DESKTOP_DO_NOT_KILL' } else { 'SEAT' }
            Write-Host ("pid={0} session={1} owner={2} savedata={3} [{4}]" -f $g.pid, $g.sessionId, $g.ownerTicket, $g.savedata, $tag)
        }
    }

    Write-Host ''
    Write-Host '=== GATE ==='
    if ($null -eq $gate) { Write-Host '(none)' }
    else { Write-Host ("ticket={0} owner={1} expiresAt={2} active={3}" -f $gate.ticket, $gate.owner, $gate.expiresAt, $gateActive) }

    Write-Host ''
    Write-Host '=== PLAYER.LOG ==='
    $logPath = Get-DefaultLogPath
    if (Test-Path -LiteralPath $logPath) {
        $fi = Get-Item -LiteralPath $logPath
        $h = Get-LogHeader -Path $logPath
        Write-Host ("path={0} bytes={1} lastWrite={2} headerPid={3} headerSavedata={4}" -f $logPath, $fi.Length, $fi.LastWriteTime, $(if ($h) { $h.pid } else { 'none' }), $(if ($h) { $h.savedata } else { '' }))
    } else {
        Write-Host ("path={0} (missing)" -f $logPath)
    }

    if ($Ticket) {
        Write-Host ''
        Write-Host ("=== TICKET {0} ===" -f $Ticket)
        $rec = Get-TicketRecordPath -QueueRoot $QueueRoot -Ticket $Ticket
        if ($null -eq $rec) { Write-Host '(not in queue)' }
        else { Write-Host ("queue={0} path={1}" -f $rec.Kind, $rec.Path) }
        $runDir = Get-RunDirPath -Ticket $Ticket
        $st = Get-RunState -RunDir $runDir
        if ($null -ne $st) { $st | ConvertTo-Json -Depth 10 }
        $res = Read-Json (Join-Path $runDir 'result.json')
        if ($null -ne $res) {
            Write-Host ("result.status={0} judgement={1} reason={2}" -f $res.status, $res.judgement, $res.reason)
        }
        $phase = Join-Path $runDir 'phase.log'
        if (Test-Path -LiteralPath $phase) {
            Write-Host '--- phase.log (tail 20) ---'
            Get-Content -LiteralPath $phase -Tail 20
        }
    }

    Write-Host ''
    Write-Host '=== WARNINGS ==='
    if ($warnings.Count -eq 0) { Write-Host '(none)' }
    else { foreach ($w in $warnings) { Write-Host $w } }
    if ($warnings.Count -gt 0) { exit 3 }
    exit 0
} catch {
    [Console]::Error.WriteLine("status.ps1 failed: " + $_.Exception.Message)
    exit 17
}
