# ============================================================================
# verify.ps1 - agent-side local state machine for the verify queue.
#
# This script is SHELL ONLY. It never calls Anode MCP, never acquires the
# lease and never launches the game. It performs the local half of one
# verification and prints the exact MCP calls the agent must make next.
#
# Actions:
#   claim        pending -> claimed (strict FIFO, atomic rename)
#   prepare      preflight + deploy mod source to RimWorld\Mods + hashes
#   gate         final local check; writes queue\gate.json and prints the
#                MCP plan (lease -> seat_exec watch -> steam_launch -> release)
#   heartbeat    refresh the claim heartbeat while the agent is alive
#   finalize     read result.json, validate artifacts, claimed -> done
#   abort        give up a ticket that never launched (claimed -> done)
#   reap         find/fix stale claims and interrupted runs (never kills)
#   cleanup-plan print the MCP calls for run-job.ps1 -Mode cleanup
#   doctor       read-only environment check
#
# Exit codes: see design document section 8.3.
# ============================================================================

[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('claim', 'prepare', 'gate', 'heartbeat', 'finalize', 'abort', 'reap', 'cleanup-plan', 'doctor')]
    [string]$Action,
    [string]$Ticket = '',
    [string]$Agent = '',
    [string]$QueueRoot = '',
    [switch]$Fix,
    [switch]$NoDeploy,
    [switch]$Json,
    [int]$GateTtlSec = 180,
    [int]$StaleClaimSec = 600,
    [int]$StaleRunSec = 120
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Exit-With {
    param([int]$Code, [string]$Message = '')
    if ($Message) { Write-Host $Message }
    exit $Code
}

function Get-RequiredTicket {
    if ([string]::IsNullOrWhiteSpace($Ticket)) { Exit-With 2 'Ticket is required for this action.' }
}

function Get-RunContext {
    Get-RequiredTicket
    if ([string]::IsNullOrWhiteSpace($QueueRoot)) { $QueueRoot = Get-DefaultQueueRoot }
    $runDir = Get-RunDirPath -Ticket $Ticket
    if (-not (Test-Path -LiteralPath $runDir)) { Exit-With 21 "RunDir not found for ticket: $Ticket" }
    $state = Get-RunState -RunDir $runDir
    if ($null -eq $state) { Exit-With 21 "state.json missing for ticket: $Ticket" }
    return [pscustomobject]@{ QueueRoot = $QueueRoot; RunDir = $runDir; State = $state; Request = (Read-Request -QueueRoot $QueueRoot -Ticket $Ticket) }
}

function Assert-Owner {
    param($Context)
    if ([string]::IsNullOrWhiteSpace($Agent)) { Exit-With 2 'Agent is required (-Agent).' }
    if ([string]$Context.State.owner -ne $Agent) {
        Exit-With 22 ("Ticket {0} is owned by '{1}', not '{2}'." -f $Ticket, $Context.State.owner, $Agent)
    }
}

function Get-OtherActiveRuns {
    param([string]$RunsRoot, [string]$ExceptTicket)
    $items = @()
    if (-not (Test-Path -LiteralPath $RunsRoot)) { return @() }
    foreach ($d in @(Get-ChildItem -LiteralPath $RunsRoot -Directory -ErrorAction SilentlyContinue)) {
        if ($d.Name -eq $ExceptTicket) { continue }
        $st = Read-Json (Join-Path $d.FullName 'state.json')
        if ($null -eq $st) { continue }
        if (@('gate', 'launching', 'running', 'collecting', 'cleanup-needed') -contains [string]$st.state) {
            $items += [pscustomobject]@{ ticket = $d.Name; state = [string]$st.state; owner = [string]$st.owner }
        }
    }
    return @($items)
}

function Assert-NoLiveGame {
    param([string]$Purpose)
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) {
        Exit-With 13 ("Cannot enumerate RimWorld.exe processes ({0}). Refusing {1}: fail closed." -f $info.Error, $Purpose)
    }
    if (@($info.Items).Count -gt 0) {
        Write-Host 'Live RimWorld.exe processes (do not kill other profiles):'
        Write-Host (Format-ProcessTable -Items $info.Items)
        Exit-With 13 ("Blocked by {0} live RimWorld instance(s). Wait for them to exit or use another queue slot." -f @($info.Items).Count)
    }
}

function Deploy-Mod {
    param([string]$Source, [string]$Target)
    $robocopyArgs = @(
        $Source, $Target,
        '/E', '/R:2', '/W:2',
        '/NFL', '/NDL', '/NJH', '/NJS', '/NP',
        '/XD', '.git', 'bin', 'obj'
    )
    & robocopy @robocopyArgs | Out-Null
    $code = $LASTEXITCODE
    if ($code -ge 8) { throw "robocopy failed with exit code $code ($Source -> $Target)" }
}

function Write-DeployRecord {
    param($Context, $Deploy)
    Write-JsonAtomic -Path (Join-Path $Context.RunDir 'deploy.json') -Object $Deploy
}

function Build-WatchArgs {
    param($Context)
    $runJob = Join-Path $PSScriptRoot 'run-job.ps1'
    $session = Get-DefaultSeatSession
    if ($null -ne $Context.Request -and $null -ne $Context.Request.seatSession) { $session = [int]$Context.Request.seatSession }
    return @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass',
        '-File', $runJob,
        '-Ticket', $Ticket,
        '-Mode', 'watch',
        '-RunDir', $Context.RunDir,
        '-QueueRoot', $Context.QueueRoot,
        '-RequireSession', [string]$session
    )
}

function Move-TicketToDone {
    param([string]$QueueRoot, [string]$Ticket, [string]$Status)
    $claimed = Join-Path (Join-Path $QueueRoot 'claimed') ($Ticket + '.json')
    $done = Join-Path (Join-Path $QueueRoot 'done') ($Ticket + '.json')
    if (Test-Path -LiteralPath $claimed) {
        if (Test-Path -LiteralPath $done) {
            # A previous finalize already created the done record. Move the
            # claimed record aside (never delete) so the queue advances.
            $dup = $done + '.claimed-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json'
            try { [System.IO.File]::Move($claimed, $dup) } catch { }
            $doneObj = Read-Json $done
            if ($null -eq $doneObj) { $doneObj = [pscustomobject]@{} }
            $doneObj | Add-Member -NotePropertyName 'finishedAt' -NotePropertyValue (Get-Date -Format o) -Force
            $doneObj | Add-Member -NotePropertyName 'resultStatus' -NotePropertyValue $Status -Force
            Write-JsonAtomic -Path $done -Object $doneObj
        } else {
            [System.IO.File]::Move($claimed, $done)
            $doneObj = Read-Json $done
            if ($null -eq $doneObj) { $doneObj = [pscustomobject]@{} }
            $doneObj | Add-Member -NotePropertyName 'finishedAt' -NotePropertyValue (Get-Date -Format o) -Force
            $doneObj | Add-Member -NotePropertyName 'resultStatus' -NotePropertyValue $Status -Force
            Write-JsonAtomic -Path $done -Object $doneObj
        }
    }
}

function Clear-GateIfMine {
    param([string]$QueueRoot, [string]$Ticket)
    $g = Get-Gate -QueueRoot $QueueRoot
    if ($null -ne $g -and [string]$g.ticket -eq $Ticket) {
        $g | Add-Member -NotePropertyName 'expiresAt' -NotePropertyValue ((Get-Date).AddSeconds(-1).ToString('o')) -Force
        $g | Add-Member -NotePropertyName 'clearedAt' -NotePropertyValue (Get-Date -Format o) -Force
        Write-JsonAtomic -Path (Join-Path $QueueRoot 'gate.json') -Object $g
    }
}

function New-InterruptedResult {
    param([string]$Id, $State, [string]$Reason)
    return [pscustomobject]@{
        schemaVersion = 1
        ticket        = $Id
        status        = 'interrupted'
        reason        = $Reason
        startedAt     = if ($State) { [string]$State.createdAt } else { $null }
        finishedAt    = (Get-Date -Format o)
        durationSec   = 0
        mod           = ''
        profile       = ''
        game          = [pscustomobject]@{ pid = $null; exitCode = $null; sessionId = $null; commandLine = $null }
        markers       = @()
        errors        = [pscustomobject]@{ failOnMatches = @() }
        log           = [pscustomobject]@{ path = $null; bytes = 0; sha256 = $null; integrity = 'missing' }
        screenshots   = @()
        cleanup       = [pscustomobject]@{ killedPids = @(); leftoverPids = @() }
        judgement     = 'interrupted'
        nextSteps     = @('Ticket state was done/cleanup-done without a result. Re-enqueue after checking status.ps1.')
    }
}

function Write-Summary {
    param($Context, $Result)
    $lines = @()
    $lines += "# Verify $Ticket"
    $lines += ''
    $lines += "- status: $($Result.status)"
    $lines += "- judgement: $($Result.judgement)"
    $lines += "- reason: $($Result.reason)"
    $lines += "- mod: $($Context.Request.mod) ($($Context.Request.packageId))"
    $lines += "- profile: $($Context.Request.profile)"
    $lines += "- started: $($Result.startedAt)"
    $lines += "- finished: $($Result.finishedAt)"
    $lines += "- durationSec: $($Result.durationSec)"
    $lines += ''
    $lines += '## Artifacts'
    $lines += ''
    $lines += "- Player.log: $($Result.log.path) sha256=$($Result.log.sha256) integrity=$($Result.log.integrity)"
    $lines += "- screenshots: $(@($Result.screenshots).Count)"
    $lines += "- game pid: $($Result.game.pid) exitCode=$($Result.game.exitCode)"
    $lines += ''
    $lines += '## Markers'
    $lines += ''
    foreach ($m in @($Result.markers)) {
        $lines += ("- {0} hit={1} kind={2} pattern={3}" -f $m.id, $m.hit, $m.kind, $m.pattern)
    }
    $lines += ''
    $lines += '## Next'
    $lines += ''
    foreach ($n in @($Result.nextSteps)) { $lines += "- $n" }
    Write-TextAtomic -Path (Join-Path $Context.RunDir 'summary.md') -Text (($lines -join [Environment]::NewLine) + [Environment]::NewLine)
}

try {
    if ([string]::IsNullOrWhiteSpace($QueueRoot)) { $QueueRoot = Get-DefaultQueueRoot }
    if ([string]::IsNullOrWhiteSpace($Agent)) {
        $Agent = if ($env:DSH_SESSION_ID) { [string]$env:DSH_SESSION_ID } else { "$env:USERNAME@$env:COMPUTERNAME" }
    }

    switch ($Action) {
        'claim' {
            Get-RequiredTicket
            Initialize-QueueDirs -QueueRoot $QueueRoot
            $pending = Join-Path (Join-Path $QueueRoot 'pending') ($Ticket + '.json')
            $claimed = Join-Path (Join-Path $QueueRoot 'claimed') ($Ticket + '.json')
            $runDir = Get-RunDirPath -Ticket $Ticket
            if (-not (Test-Path -LiteralPath $runDir)) { Exit-With 21 "RunDir not found for ticket: $Ticket (enqueue first)" }

            $lock = Enter-QueueLock -Path (Join-Path (Join-Path $QueueRoot 'locks') 'queue.lock')
            try {
                if (Test-Path -LiteralPath $claimed) {
                    $st = Get-RunState -RunDir $runDir
                    if ($null -ne $st -and [string]$st.owner -eq $Agent) {
                        Write-Host "ALREADY_CLAIMED ticket=$Ticket owner=$Agent"
                        exit 0
                    }
                    Exit-With 21 ("Ticket {0} is already claimed by '{1}'." -f $Ticket, $(if ($null -ne $st) { $st.owner } else { 'unknown' }))
                }
                if (Test-Path -LiteralPath (Join-Path (Join-Path $QueueRoot 'done') ($Ticket + '.json'))) {
                    Exit-With 21 "Ticket $Ticket is already done."
                }
                if (-not (Test-Path -LiteralPath $pending)) { Exit-With 21 "Pending ticket not found: $pending" }

                $head = Test-QueueHead -QueueRoot $QueueRoot -Ticket $Ticket
                if (-not $head.IsHead) {
                    Exit-With 20 ("NOT_HEAD ticket={0} head={1} ahead={2}" -f $Ticket, $head.HeadId, ($head.AheadIds -join ','))
                }

                try {
                    [System.IO.File]::Move($pending, $claimed)
                } catch {
                    Exit-With 21 "Could not claim ticket atomically: $($_.Exception.Message)"
                }

                # Re-check after the atomic move. Two agents may have both
                # observed the same head; only one move can succeed, but a
                # third ticket might have appeared in between.
                $head2 = Test-QueueHead -QueueRoot $QueueRoot -Ticket $Ticket
                if (-not $head2.IsHead) {
                    try { [System.IO.File]::Move($claimed, $pending) } catch { }
                    Exit-With 20 ("LOST_RACE ticket={0} head={1} ahead={2}" -f $Ticket, $head2.HeadId, ($head2.AheadIds -join ','))
                }

                $obj = Read-Json $claimed
                if ($null -eq $obj) { Exit-With 17 "Claimed record is unreadable: $claimed" }
                $obj | Add-Member -NotePropertyName 'claimedBy' -NotePropertyValue $Agent -Force
                $obj | Add-Member -NotePropertyName 'claimedAt' -NotePropertyValue (Get-Date -Format o) -Force
                Write-JsonAtomic -Path $claimed -Object $obj

                $st = Update-RunState -RunDir $runDir -Fields @{
                    state = 'claimed'; owner = $Agent; claimedAt = (Get-Date -Format o); heartbeatAt = (Get-Date -Format o)
                }
                Write-Phase -RunDir $runDir -Name 'CLAIM' -Message "owner=$Agent"
                Write-Host "CLAIMED ticket=$Ticket owner=$Agent"
                Write-Host "NEXT: verify.ps1 -Action prepare -Ticket $Ticket -Agent $Agent"
                exit 0
            } finally {
                $lock.Dispose()
            }
        }

        'prepare' {
            $ctx = Get-RunContext
            Assert-Owner $ctx
            if (@('claimed', 'prepared', 'gate', 'blocked') -notcontains [string]$ctx.State.state) {
                Exit-With 22 ("prepare requires state claimed/prepared/gate/blocked, got '{0}'" -f $ctx.State.state)
            }
            Assert-NoLiveGame -Purpose 'prepare/deploy'
            $other = @(Get-OtherActiveRuns -RunsRoot (Join-Path (Get-ToolRoot) 'runs') -ExceptTicket $Ticket)
            if ($other.Count -gt 0) {
                Write-Host 'Other active runs:'
                foreach ($o in $other) { Write-Host ("  {0} state={1} owner={2}" -f $o.ticket, $o.state, $o.owner) }
                Exit-With 13 'Another verification is active. Wait for it to finish.'
            }

            $req = $ctx.Request
            if ($null -eq $req) { Exit-With 12 'request.json is missing.' }
            if (-not (Test-Path -LiteralPath $req.modSource)) { Exit-With 12 "modSource not found: $($req.modSource)" }
            if (-not (Test-Path -LiteralPath $req.profile)) { Exit-With 12 "profile not found: $($req.profile)" }
            if (-not (Test-Path -LiteralPath (Join-Path $req.profile 'Config\ModsConfig.xml'))) { Exit-With 12 'ModsConfig.xml missing.' }

            $packageId = Get-PackageId -ModDir $req.modSource
            if ([string]::IsNullOrWhiteSpace($packageId)) { Exit-With 12 'packageId missing in source About\About.xml' }
            $active = @(Get-ActiveModIds -Profile $req.profile)
            if (@($active | Where-Object { $_.Trim() -ieq $packageId.Trim() }).Count -eq 0) {
                Exit-With 12 "packageId '$packageId' is not active in $($req.profile)\Config\ModsConfig.xml"
            }
            if ([bool]$req.requiresAutostart) {
                if (-not (Test-Path -LiteralPath (Join-Path $req.profile 'Saves\autostart.rws'))) {
                    Exit-With 12 "requiresAutostart=true but $($req.profile)\Saves\autostart.rws is missing."
                }
                if (-not (Test-Path -LiteralPath (Join-Path $req.profile 'Config\Prefs.xml'))) {
                    Exit-With 12 "Prefs.xml missing; devMode cannot be checked."
                }
                if (-not (Test-ProfileDevMode -Profile $req.profile)) {
                    Exit-With 12 "devMode is not True in $($req.profile)\Config\Prefs.xml; autostart would not load."
                }
            }

            $sourceHashBefore = Get-TreeHash -Path $req.modSource
            $deployed = [string]$req.deployedModDir
            if (-not $NoDeploy) {
                Write-Host "DEPLOY $($req.modSource) -> $deployed"
                Deploy-Mod -Source $req.modSource -Target $deployed
            } else {
                Write-Host 'DEPLOY skipped (-NoDeploy).'
            }
            $sourceHashAfter = Get-TreeHash -Path $req.modSource
            $targetHash = Get-TreeHash -Path $deployed
            $sourceChanged = ($null -ne $sourceHashBefore -and $null -ne $sourceHashAfter -and
                $sourceHashBefore.sha256 -ne $sourceHashAfter.sha256)

            $gitCommit = $null
            $gitDirty = $null
            try {
                $gitCommit = (& git -C $req.modSource rev-parse HEAD 2>$null)
                $gitStatus = @(& git -C $req.modSource status --porcelain 2>$null)
                $gitDirty = ($gitStatus.Count -gt 0)
            } catch { }

            $deploy = [pscustomobject]@{
                at               = (Get-Date -Format o)
                source           = [string]$req.modSource
                target           = $deployed
                packageId        = $packageId
                gitCommit        = if ($gitCommit) { ([string]$gitCommit).Trim() } else { $null }
                gitDirty         = $gitDirty
                sourceHashBefore = $sourceHashBefore
                sourceHashAfter  = $sourceHashAfter
                sourceChanged    = $sourceChanged
                targetHash       = $targetHash
                skipped          = [bool]$NoDeploy
            }
            Write-DeployRecord -Context $ctx -Deploy $deploy

            if ($sourceChanged) {
                Update-RunState -RunDir $ctx.RunDir -Fields @{ state = 'blocked'; blockedReason = 'source-changed-during-deploy' }
                Exit-With 12 'modSource changed while it was being copied. Stop editing, wait for the copy, then retry prepare.'
            }
            if ($null -eq $targetHash -and -not $NoDeploy) {
                Exit-With 12 "deployedModDir is missing or empty after deploy: $deployed"
            }

            Update-RunState -RunDir $ctx.RunDir -Fields @{
                state = 'prepared'; deploy = $deploy; heartbeatAt = (Get-Date -Format o)
            }
            Write-Phase -RunDir $ctx.RunDir -Name 'PREPARE_OK' -Message ("targetHash={0} files={1}" -f $targetHash.sha256, $targetHash.fileCount)
            Write-Host ("PREPARED ticket={0} targetHash={1}" -f $Ticket, $targetHash.sha256)
            Write-Host "NEXT: verify.ps1 -Action gate -Ticket $Ticket -Agent $Agent"
            exit 0
        }

        'gate' {
            $ctx = Get-RunContext
            Assert-Owner $ctx
            if ([string]$ctx.State.state -ne 'prepared') {
                Exit-With 22 ("gate requires state prepared, got '{0}'" -f $ctx.State.state)
            }
            $head = Test-QueueHead -QueueRoot $QueueRoot -Ticket $Ticket
            if (-not $head.IsHead) {
                Exit-With 20 ("NOT_HEAD ticket={0} head={1} ahead={2}" -f $Ticket, $head.HeadId, ($head.AheadIds -join ','))
            }
            Assert-NoLiveGame -Purpose 'gate'
            $other = @(Get-OtherActiveRuns -RunsRoot (Join-Path (Get-ToolRoot) 'runs') -ExceptTicket $Ticket)
            if ($other.Count -gt 0) {
                Write-Host 'Other active runs:'
                foreach ($o in $other) { Write-Host ("  {0} state={1} owner={2}" -f $o.ticket, $o.state, $o.owner) }
                Exit-With 13 'Another verification is active. Wait for it to finish.'
            }

            $lock = Enter-QueueLock -Path (Join-Path (Join-Path $QueueRoot 'locks') 'queue.lock')
            try {
                $existing = Get-Gate -QueueRoot $QueueRoot
                if ($null -ne $existing -and -not (Test-GateExpired $existing) -and [string]$existing.ticket -ne $Ticket) {
                    $existingRec = Get-TicketRecordPath -QueueRoot $QueueRoot -Ticket ([string]$existing.ticket)
                    if ($null -ne $existingRec -and $existingRec.Kind -ne 'done') {
                        Exit-With 22 ("Another gate is active: ticket={0} owner={1} expiresAt={2}" -f $existing.ticket, $existing.owner, $existing.expiresAt)
                    }
                }
                $req = $ctx.Request
                $ttl = [Math]::Max(60, [Math]::Min($GateTtlSec, 600))
                $gate = [pscustomobject]@{
                    ticket     = $Ticket
                    owner      = $Agent
                    nonce      = New-GateNonce
                    createdAt  = (Get-Date -Format o)
                    expiresAt  = (Get-Date).AddSeconds($ttl).ToString('o')
                    seatSession = if ($null -ne $req) { [int]$req.seatSession } else { Get-DefaultSeatSession }
                    watchArgs  = @(Build-WatchArgs -Context $ctx)
                }
                Write-JsonAtomic -Path (Join-Path $QueueRoot 'gate.json') -Object $gate
                Update-RunState -RunDir $ctx.RunDir -Fields @{
                    state = 'gate'; gate = $gate; heartbeatAt = (Get-Date -Format o)
                }
                Write-Phase -RunDir $ctx.RunDir -Name 'GATE_OK' -Message ("expiresAt={0}" -f $gate.expiresAt)

                $timeoutSec = 900
                if ($null -ne $req -and $req.timeoutSec) { $timeoutSec = [int]$req.timeoutSec }
                $hardMs = [Math]::Min(1800000, ($timeoutSec + 180) * 1000)
                $watchArgsJson = ($gate.watchArgs | ConvertTo-Json -Compress)
                $launchArgsNormalized = [string[]]@()
                if ($null -ne $req) { $launchArgsNormalized = [string[]]@($req.launchArgs) }
                $launchArgsJson = (ConvertTo-Json -InputObject $launchArgsNormalized -Compress)

                if ($Json) {
                    [pscustomobject]@{
                        proceed          = $true
                        ticket           = $Ticket
                        gate             = $gate
                        leaseTtlSec      = 180
                        seatExecTimeoutMs = $hardMs
                        watchArgs        = $gate.watchArgs
                        launchArgs       = $launchArgsNormalized
                        steps            = @(
                            'seat_lease acquire (ttlSeconds=180, waitSeconds=0)',
                            ('seat_exec watch args (see watchArgs), executionTimeoutMs=' + $hardMs),
                            'wait for runs\<ticket>\watch-ready (<=20s)',
                            'steam_launch appId=294100 args=launchArgs',
                            'seat_lease release'
                        )
                    } | ConvertTo-Json -Depth 14
                } else {
                    Write-Host 'PROCEED'
                    Write-Host ("TICKET={0}" -f $Ticket)
                    Write-Host ("GATE_EXPIRES={0}" -f $gate.expiresAt)
                    Write-Host ("LEASE_TTL_SEC=180")
                    Write-Host ("SEAT_EXEC_TIMEOUT_MS={0}" -f $hardMs)
                    Write-Host ("WATCH_ARGS_JSON={0}" -f $watchArgsJson)
                    Write-Host ("STEAM_LAUNCH_ARGS_JSON={0}" -f $launchArgsJson)
                    Write-Host 'MCP_ORDER=seat_lease:acquire -> seat_exec:watch -> wait watch-ready -> steam_launch -> seat_lease:release'
                }
                exit 0
            } finally {
                $lock.Dispose()
            }
        }

        'heartbeat' {
            $ctx = Get-RunContext
            Assert-Owner $ctx
            Update-RunState -RunDir $ctx.RunDir -Fields @{ heartbeatAt = (Get-Date -Format o) }
            Write-Host ("HEARTBEAT ticket={0} owner={1}" -f $Ticket, $Agent)
            exit 0
        }

        'finalize' {
            $ctx = Get-RunContext
            Assert-Owner $ctx
            $resultPath = Join-Path $ctx.RunDir 'result.json'
            if (-not (Test-Path -LiteralPath $resultPath)) {
                Exit-With 22 "result.json missing. If the job was interrupted, run cleanup and reap first."
            }
            $result = Read-Json $resultPath
            if ($null -eq $result) { Exit-With 17 'result.json is unreadable.' }
            if ([string]::IsNullOrWhiteSpace([string]$result.status)) { Exit-With 17 'result.json has no status field.' }
            if ($result.ticket -and [string]$result.ticket -ne $Ticket) { Exit-With 17 'result.json ticket does not match.' }

            if ($null -ne $result.cleanup -and @($result.cleanup.leftoverPids).Count -gt 0) {
                Update-RunState -RunDir $ctx.RunDir -Fields @{ state = 'cleanup-needed'; heartbeatAt = (Get-Date -Format o) }
                Write-Host ("LEFTOVER_PIDS={0}" -f (@($result.cleanup.leftoverPids) -join ','))
                Exit-With 16 'Game/child processes are still alive. Run cleanup-plan, then finalize again.'
            }

            $req = $ctx.Request
            if ($null -ne $req -and [bool]$req.requiresAutostart) {
                if (-not (Test-Path -LiteralPath (Join-Path $ctx.RunDir 'Player.log'))) {
                    Write-Host 'WARN: Player.log was not collected; result is still recorded.'
                }
            }

            Update-RunState -RunDir $ctx.RunDir -Fields @{
                state = 'done'; finishedAt = (Get-Date -Format o); resultStatus = [string]$result.status
            }
            Move-TicketToDone -QueueRoot $QueueRoot -Ticket $Ticket -Status ([string]$result.status)
            Clear-GateIfMine -QueueRoot $QueueRoot -Ticket $Ticket
            Write-Summary -Context $ctx -Result $result
            Write-Phase -RunDir $ctx.RunDir -Name 'FINALIZE' -Message ("status={0} judgement={1}" -f $result.status, $result.judgement)
            Write-Host ("DONE ticket={0} status={1} judgement={2}" -f $Ticket, $result.status, $result.judgement)
            Write-Host ("RESULT={0}" -f $resultPath)
            exit 0
        }

        'abort' {
            $ctx = Get-RunContext
            Assert-Owner $ctx
            $gameJson = Read-Json (Join-Path $ctx.RunDir 'game.json')
            if ($null -ne $gameJson -and $gameJson.pid) {
                $p = Get-Process -Id ([int]$gameJson.pid) -ErrorAction SilentlyContinue
                if ($null -ne $p) {
                    Exit-With 16 ("Refusing abort: game pid {0} is still alive. Run cleanup first." -f $gameJson.pid)
                }
            }
            $resultPath = Join-Path $ctx.RunDir 'result.json'
            if (-not (Test-Path -LiteralPath $resultPath)) {
                $req = $ctx.Request
                $result = [pscustomobject]@{
                    schemaVersion = 1
                    ticket        = $Ticket
                    status        = 'aborted'
                    reason        = 'agent-aborted-before-launch'
                    startedAt     = [string]$ctx.State.createdAt
                    finishedAt    = (Get-Date -Format o)
                    durationSec   = 0
                    mod           = if ($null -ne $req) { [string]$req.mod } else { '' }
                    profile       = if ($null -ne $req) { [string]$req.profile } else { '' }
                    game          = [pscustomobject]@{ pid = $null; exitCode = $null; sessionId = $null; commandLine = $null }
                    markers       = @()
                    errors        = [pscustomobject]@{ failOnMatches = @() }
                    log           = [pscustomobject]@{ path = $null; bytes = 0; sha256 = $null; integrity = 'not-started' }
                    screenshots   = @()
                    cleanup       = [pscustomobject]@{ killedPids = @(); leftoverPids = @() }
                    judgement     = 'aborted'
                    nextSteps     = @('Re-enqueue when ready.')
                }
                Write-JsonAtomic -Path $resultPath -Object $result
            } else {
                $result = Read-Json $resultPath
                if ($null -eq $result) { $result = [pscustomobject]@{ status = 'aborted'; judgement = 'aborted' } }
            }
            Update-RunState -RunDir $ctx.RunDir -Fields @{ state = 'done'; finishedAt = (Get-Date -Format o); resultStatus = 'aborted' }
            Move-TicketToDone -QueueRoot $QueueRoot -Ticket $Ticket -Status 'aborted'
            Clear-GateIfMine -QueueRoot $QueueRoot -Ticket $Ticket
            Write-Phase -RunDir $ctx.RunDir -Name 'ABORT' -Message "owner=$Agent"
            Write-Host "ABORTED ticket=$Ticket"
            exit 0
        }

        'reap' {
            Initialize-QueueDirs -QueueRoot $QueueRoot
            $runsRoot = Join-Path (Get-ToolRoot) 'runs'
            $actions = @()
            $claimedDir = Join-Path $QueueRoot 'claimed'
            foreach ($f in @(Get-ChildItem -LiteralPath $claimedDir -Filter '*.json' -File -ErrorAction SilentlyContinue)) {
                $id = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
                $runDir = Get-RunDirPath -Ticket $id
                $st = Get-RunState -RunDir $runDir
                if ($null -eq $st) {
                    $actions += [pscustomobject]@{ ticket = $id; action = 'missing-state'; detail = 'claimed file without run state' }
                    continue
                }
                $stateName = [string]$st.state
                $hb = Read-Json (Join-Path $runDir 'heartbeat.json')
                $hbAge = 999999
                if ($null -ne $hb -and $hb.at) {
                    try { $hbAge = ((Get-Date) - [DateTime]::Parse([string]$hb.at)).TotalSeconds } catch { }
                }
                $jobAlive = $false
                if ($null -ne $hb -and $hb.jobPid) {
                    $jobAlive = $null -ne (Get-Process -Id ([int]$hb.jobPid) -ErrorAction SilentlyContinue)
                }
                $gamePid = $null
                $gameJson = Read-Json (Join-Path $runDir 'game.json')
                if ($null -ne $gameJson -and $gameJson.pid) { $gamePid = [int]$gameJson.pid }
                $gameAlive = $false
                if ($gamePid) { $gameAlive = $null -ne (Get-Process -Id $gamePid -ErrorAction SilentlyContinue) }
                $updatedAge = 999999
                if ($st.updatedAt) {
                    try { $updatedAge = ((Get-Date) - [DateTime]::Parse([string]$st.updatedAt)).TotalSeconds } catch { }
                }

                if (@('claimed', 'prepared', 'gate', 'blocked') -contains $stateName) {
                    if (-not $jobAlive -and $updatedAge -gt $StaleClaimSec) {
                        $actions += [pscustomobject]@{ ticket = $id; action = 'requeue-stale-claim'; detail = "state=$stateName ageSec=$([int]$updatedAge)" }
                        if ($Fix) {
                            $pending = Join-Path (Join-Path $QueueRoot 'pending') ($id + '.json')
                            $claimed = $f.FullName
                            if (-not (Test-Path -LiteralPath $pending)) {
                                try {
                                    [System.IO.File]::Move($claimed, $pending)
                                    Update-RunState -RunDir $runDir -Fields @{
                                        state = 'queued'; owner = $null; requeuedAt = (Get-Date -Format o); attempt = ([int]$st.attempt + 1)
                                    }
                                    Write-Phase -RunDir $runDir -Name 'REAP_REQUEUE' -Message 'stale claim returned to pending'
                                } catch {
                                    $actions += [pscustomobject]@{ ticket = $id; action = 'requeue-failed'; detail = $_.Exception.Message }
                                }
                            }
                        }
                    }
                    continue
                }

                if (@('launching', 'running', 'collecting') -contains $stateName) {
                    if (-not $jobAlive -and $hbAge -gt $StaleRunSec) {
                        if ($gameAlive) {
                            $actions += [pscustomobject]@{ ticket = $id; action = 'cleanup-needed'; detail = "job dead, game pid $gamePid alive" }
                            if ($Fix) {
                                Update-RunState -RunDir $runDir -Fields @{ state = 'cleanup-needed'; heartbeatAt = (Get-Date -Format o) }
                            }
                        } else {
                            $actions += [pscustomobject]@{ ticket = $id; action = 'finalize-interrupted'; detail = 'job and game both gone' }
                            if ($Fix) {
                                $resultPath = Join-Path $runDir 'result.json'
                                if (-not (Test-Path -LiteralPath $resultPath)) {
                                    $result = [pscustomobject]@{
                                        schemaVersion = 1
                                        ticket        = $id
                                        status        = 'interrupted'
                                        reason        = 'job-vanished'
                                        startedAt     = [string]$st.createdAt
                                        finishedAt    = (Get-Date -Format o)
                                        durationSec   = 0
                                        mod           = ''
                                        profile       = ''
                                        game          = [pscustomobject]@{ pid = $null; exitCode = $null; sessionId = $null; commandLine = $null }
                                        markers       = @()
                                        errors        = [pscustomobject]@{ failOnMatches = @() }
                                        log           = [pscustomobject]@{ path = $null; bytes = 0; sha256 = $null; integrity = 'missing' }
                                        screenshots   = @()
                                        cleanup       = [pscustomobject]@{ killedPids = @(); leftoverPids = @() }
                                        judgement     = 'interrupted'
                                        nextSteps     = @('Job heartbeat vanished. Re-enqueue after checking status.ps1.')
                                    }
                                    Write-JsonAtomic -Path $resultPath -Object $result
                                }
                                Update-RunState -RunDir $runDir -Fields @{ state = 'done'; resultStatus = 'interrupted'; finishedAt = (Get-Date -Format o) }
                                Move-TicketToDone -QueueRoot $QueueRoot -Ticket $id -Status 'interrupted'
                                Write-Phase -RunDir $runDir -Name 'REAP_INTERRUPTED' -Message 'job heartbeat stale; ticket closed'
                            }
                        }
                    } else {
                        $actions += [pscustomobject]@{ ticket = $id; action = 'active'; detail = "state=$stateName jobAlive=$jobAlive gameAlive=$gameAlive hbAgeSec=$([int]$hbAge)" }
                    }
                    continue
                }

                if ($stateName -eq 'cleanup-needed') {
                    $actions += [pscustomobject]@{ ticket = $id; action = 'cleanup-needed'; detail = "gameAlive=$gameAlive" }
                    continue
                }

                if (@('done', 'cleanup-done') -contains $stateName) {
                    $resultPath = Join-Path $runDir 'result.json'
                    if (Test-Path -LiteralPath $resultPath) {
                        $actions += [pscustomobject]@{ ticket = $id; action = 'auto-finalize'; detail = "state=$stateName" }
                        if ($Fix) {
                            $r = Read-Json $resultPath
                            $stt = if ($r -and $r.status) { [string]$r.status } else { 'interrupted' }
                            Move-TicketToDone -QueueRoot $QueueRoot -Ticket $id -Status $stt
                            Clear-GateIfMine -QueueRoot $QueueRoot -Ticket $id
                            Write-Phase -RunDir $runDir -Name 'REAP_FINALIZE' -Message ("status={0}" -f $stt)
                        }
                    } else {
                        $actions += [pscustomobject]@{ ticket = $id; action = 'finalize-interrupted'; detail = "state=$stateName no result" }
                        if ($Fix) {
                            $result = New-InterruptedResult -Id $id -State $st -Reason 'state-done-without-result'
                            Write-JsonAtomic -Path $resultPath -Object $result
                            Update-RunState -RunDir $runDir -Fields @{ state = 'done'; resultStatus = 'interrupted'; finishedAt = (Get-Date -Format o) }
                            Move-TicketToDone -QueueRoot $QueueRoot -Ticket $id -Status 'interrupted'
                            Clear-GateIfMine -QueueRoot $QueueRoot -Ticket $id
                            Write-Phase -RunDir $runDir -Name 'REAP_INTERRUPTED' -Message 'state done/cleanup-done without result'
                        }
                    }
                }
            }

            if ($actions.Count -eq 0) { Write-Host 'REAP: nothing to do' }
            else {
                foreach ($a in $actions) { Write-Host ("REAP {0} {1} {2}" -f $a.action, $a.ticket, $a.detail) }
            }
            exit 0
        }

        'cleanup-plan' {
            $ctx = Get-RunContext
            $runJob = Join-Path $PSScriptRoot 'run-job.ps1'
            $session = if ($null -ne $ctx.Request -and $ctx.Request.seatSession) { [int]$ctx.Request.seatSession } else { Get-DefaultSeatSession }
            $cleanupArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $runJob, '-Ticket', $Ticket, '-Mode', 'cleanup', '-RunDir', $ctx.RunDir, '-QueueRoot', $QueueRoot, '-RequireSession', [string]$session)
            Write-Host 'MCP_CLEANUP_PLAN=seat_lease:acquire -> seat_exec:cleanup -> seat_lease:release'
            Write-Host ("CLEANUP_ARGS_JSON={0}" -f ($cleanupArgs | ConvertTo-Json -Compress))
            Write-Host 'After cleanup: verify.ps1 -Action finalize (or reap -Fix)'
            exit 0
        }

        'doctor' {
            $ok = $true
            Write-Host ("TOOL_ROOT={0}" -f (Get-ToolRoot))
            Write-Host ("LAB_ROOT={0}" -f (Get-LabRoot))
            Write-Host ("QUEUE_ROOT={0}" -f $QueueRoot)
            Write-Host ("QUEUE_EXISTS={0}" -f (Test-Path -LiteralPath $QueueRoot))
            foreach ($n in @('pending', 'claimed', 'done', 'locks')) {
                $p = Join-Path $QueueRoot $n
                Write-Host ("DIR_{0}={1}" -f $n.ToUpperInvariant(), (Test-Path -LiteralPath $p))
            }
            foreach ($n in @('enqueue.ps1', 'verify.ps1', 'run-job.ps1', 'status.ps1', 'common.ps1')) {
                $p = Join-Path $PSScriptRoot $n
                $exists = Test-Path -LiteralPath $p
                if (-not $exists) { $ok = $false }
                Write-Host ("SCRIPT_{0}={1}" -f $n, $exists)
            }
            $gameRoot = Get-DefaultGameRoot
            Write-Host ("GAME_ROOT={0} exists={1}" -f $gameRoot, (Test-Path -LiteralPath $gameRoot))
            Write-Host ("LOG_PATH={0} exists={1}" -f (Get-DefaultLogPath), (Test-Path -LiteralPath (Get-DefaultLogPath)))
            $info = Get-RimWorldProcessInfo
            Write-Host ("CIM_OK={0}" -f $info.Ok)
            if (-not $info.Ok) { $ok = $false; Write-Host ("CIM_ERROR={0}" -f $info.Error) }
            Write-Host 'LIVE_RIMWORLD:'
            Write-Host (Format-ProcessTable -Items $info.Items)
            if (-not $ok) { exit 3 }
            exit 0
        }
    }
} catch {
    [Console]::Error.WriteLine("verify.ps1 failed: " + $_.Exception.Message)
    exit 17
}
