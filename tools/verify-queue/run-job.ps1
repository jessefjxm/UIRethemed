# ============================================================================
# run-job.ps1 - the INSIDE-THE-SEAT half of one verification.
#
# This script is executed by the agent with mcp__anode__seat_exec. It must NOT
# call MCP. It does everything a normal PowerShell process can do inside the
# seat session: kill only its own stale game, archive the fixed Player.log,
# wait for the agent's steam_launch, watch markers/screenshots, collect
# evidence, kill its own game and write result.json.
#
# Modes:
#   watch    full run (default)
#   cleanup  kill only this ticket's game / same-profile stragglers
#   doctor   print environment facts and exit
#
# The agent calls steam_launch AFTER this job writes watch-ready. The job
# holds no lease; the agent releases the lease immediately after steam_launch.
#
# ASCII-only on purpose (may run under Windows PowerShell 5.1 as well).
# ============================================================================

[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Ticket,
    [ValidateSet('watch', 'cleanup', 'doctor')][string]$Mode = 'watch',
    [string]$RunDir = '',
    [string]$QueueRoot = '',
    [int]$TimeoutSec = 0,
    [int]$StartupTimeoutSec = 0,
    [int]$LaunchTimeoutSec = 0,
    [int]$HoldAfterMarkerSec = -1,
    [int[]]$ScreenshotAt = @(),
    [string]$LogPath = '',
    [int]$RequireSession = -1,
    [switch]$NoScreenshot,
    [switch]$AllowLogPidMismatch
)

. (Join-Path $PSScriptRoot 'common.ps1')

# ---------------------------------------------------------------------------
# State shared with the cleanup/finally code.
# ---------------------------------------------------------------------------
$script:StartedAt = Get-Date
$script:WatchStart = $null
$script:LaunchAt = $null
$script:GamePid = $null
$script:GameProcess = $null
$script:GameInfo = $null
$script:GameStartedAt = $null
$script:SessionId = $null
$script:ExitCode = 17
$script:ResultWritten = $false
$script:KilledPids = @()
$script:LeftoverPids = @()
$script:CleanupDone = $false
$script:Screenshots = @()
$script:Markers = @()
$script:FailMatches = @()
$script:LogIntegrity = 'not-started'
$script:LogHeader = $null
$script:LogSha256 = $null
$script:LogBytes = 0
$script:LogCreation = $null
$script:LogRotations = @()
$script:JobLock = $null
$script:Request = $null
$script:Deploy = $null

function Get-ElapsedSec {
    param([datetime]$Since)
    return [Math]::Round(((Get-Date) - $Since).TotalSeconds, 1)
}

function Add-Phase {
    param([string]$Name, [string]$Message = '')
    Write-Phase -RunDir $RunDir -Name $Name -Message $Message
}

function Get-LogParent {
    return (Split-Path -Parent $LogPath)
}

function Get-ProcessExitCodeSafe {
    param($ProcessObject)
    if ($null -eq $ProcessObject) { return $null }
    try {
        $ProcessObject.Refresh()
        if ($ProcessObject.HasExited) { return $ProcessObject.ExitCode }
    } catch { }
    return $null
}

function Get-CurrentRimWorlds {
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) { return $info }
    return $info
}

function Get-MatchingProcesses {
    param($Info, [string]$Savedata, [int]$Session)
    if ($null -eq $Info -or -not $Info.Ok) { return @() }
    return @($Info.Items | Where-Object {
        ($_.sessionId -eq $Session) -and ($null -ne $_.savedata) -and
        ((Normalize-PathKey $_.savedata) -eq (Normalize-PathKey $Savedata))
    })
}

function Read-NewLogLines {
    param(
        [string]$Path,
        [ref]$Offset,
        [ref]$Partial
    )
    if (-not (Test-Path -LiteralPath $Path)) { return @() }
    $fs = $null
    try {
        $fs = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
        $len = $fs.Length
        if ($len -lt $Offset.Value) {
            $Offset.Value = 0
            $Partial.Value = ''
        }
        if ($len -eq $Offset.Value) { return @() }
        $fs.Position = $Offset.Value
        $toRead = [int][Math]::Min($len - $Offset.Value, 4194304)
        $buf = New-Object byte[] $toRead
        $read = $fs.Read($buf, 0, $toRead)
        if ($read -le 0) { return @() }
        $Offset.Value = $Offset.Value + $read
        $text = [System.Text.Encoding]::UTF8.GetString($buf, 0, $read)
        $text = [string]$Partial.Value + $text
        $text = $text.TrimStart([char]0xFEFF)
        $lines = $text -split "`r?`n"
        if ($lines.Count -le 1) {
            $Partial.Value = $text
            return @()
        }
        $Partial.Value = $lines[$lines.Count - 1]
        return @($lines[0..($lines.Count - 2)])
    } catch {
        return @()
    } finally {
        if ($null -ne $fs) { $fs.Dispose() }
    }
}

function Get-LogIdentity {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    try {
        $fi = Get-Item -LiteralPath $Path -Force
        return [pscustomobject]@{
            creationUtc = $fi.CreationTimeUtc
            length      = $fi.Length
            lastWriteUtc = $fi.LastWriteTimeUtc
        }
    } catch {
        return $null
    }
}

function Copy-EvidenceFile {
    param([string]$Source, [string]$Destination)
    if (-not (Test-Path -LiteralPath $Source)) { return $false }
    try {
        $dir = Split-Path -Parent $Destination
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        Copy-Item -LiteralPath $Source -Destination $Destination -ErrorAction Stop
        return $true
    } catch {
        Add-Phase 'COPY_WARN' ("source={0} error={1}" -f $Source, $_.Exception.Message)
        return $false
    }
}

function Take-Screenshot {
    param([string]$Name)
    if ($NoScreenshot) { return $null }
    $dir = Join-Path $RunDir 'screenshots'
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $path = Join-Path $dir ($Name + '.png')
    try {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing -ErrorAction Stop
        $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $suspectBlack = $false
        try {
            $g.CopyFromScreen($b.X, $b.Y, 0, 0, $bmp.Size)
            $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
            $sum = 0L
            $samples = 0
            for ($sx = 0; $sx -lt 16; $sx++) {
                for ($sy = 0; $sy -lt 16; $sy++) {
                    $px = $bmp.GetPixel([int](($sx + 0.5) * $bmp.Width / 16), [int](($sy + 0.5) * $bmp.Height / 16))
                    $sum += ($px.R + $px.G + $px.B)
                    $samples++
                }
            }
            if ($samples -gt 0 -and ($sum / (3.0 * $samples)) -lt 5.0) { $suspectBlack = $true }
        } finally {
            $g.Dispose()
            $bmp.Dispose()
        }
        $fi = Get-Item -LiteralPath $path
        $shot = [pscustomobject]@{ at = (Get-Date -Format o); path = $path; bytes = $fi.Length; suspectBlack = $suspectBlack }
        $script:Screenshots += $shot
        Add-Phase 'SCREENSHOT' ("path={0} bytes={1}" -f $path, $fi.Length)
        return $shot
    } catch {
        Add-Phase 'SCREENSHOT_FAIL' ("name={0} error={1}" -f $Name, $_.Exception.Message)
        return $null
    }
}

function Write-Result {
    param(
        [string]$Status,
        [string]$Reason,
        [string]$Judgement,
        [string[]]$NextSteps = @(),
        [string]$GameExitReason = ''
    )
    if ($script:ResultWritten) { return }
    $finished = Get-Date
    $duration = [Math]::Round(($finished - $script:StartedAt).TotalSeconds, 1)
    $req = $script:Request
    $gameObj = [pscustomobject]@{
        pid         = $script:GamePid
        sessionId   = $script:SessionId
        startedAt   = if ($script:GameStartedAt) { $script:GameStartedAt.ToString('o') } else { $null }
        exitCode    = if ($script:GameProcess) { Get-ProcessExitCodeSafe $script:GameProcess } else { $null }
        commandLine = if ($script:GameInfo) { $script:GameInfo.commandLine } else { $null }
        exitReason  = $GameExitReason
    }
    $logObj = [pscustomobject]@{
        path      = (Join-Path $RunDir 'Player.log')
        bytes     = $script:LogBytes
        sha256    = $script:LogSha256
        integrity = $script:LogIntegrity
        rotations = @($script:LogRotations)
    }
    $result = [pscustomobject]@{
        schemaVersion = 1
        ticket        = $Ticket
        status        = $Status
        reason        = $Reason
        judgement     = $Judgement
        startedAt     = $script:StartedAt.ToString('o')
        finishedAt    = $finished.ToString('o')
        durationSec   = $duration
        mod           = if ($req) { [string]$req.mod } else { '' }
        packageId     = if ($req) { [string]$req.packageId } else { '' }
        profile       = if ($req) { [string]$req.profile } else { '' }
        savedataFolder = if ($req) { [string]$req.savedataFolder } else { '' }
        deploy        = $script:Deploy
        markers       = @($script:Markers)
        errors        = [pscustomobject]@{ failOnMatches = @($script:FailMatches) }
        log           = $logObj
        screenshots   = @($script:Screenshots)
        cleanup       = [pscustomobject]@{ killedPids = @($script:KilledPids); leftoverPids = @($script:LeftoverPids) }
        nextSteps     = @($NextSteps)
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'result.json') -Object $result
    $script:ResultWritten = $true
    Add-Phase 'RESULT' ("status={0} reason={1} judgement={2}" -f $Status, $Reason, $Judgement)
    Update-RunState -RunDir $RunDir -Fields @{
        state = 'done'; resultStatus = $Status; finishedAt = $finished.ToString('o')
    }
}

function Stop-OwnGame {
    param([string]$Reason = 'cleanup')
    $killed = @()
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) {
        Add-Phase 'CLEANUP_WARN' ("cannot enumerate processes: {0}" -f $info.Error)
        $script:CleanupDone = $true
        return
    }
    $targets = @()
    if ($script:GamePid) {
        $p = @($info.Items | Where-Object { $_.pid -eq [int]$script:GamePid })
        if ($p.Count -eq 1 -and $null -ne $p[0].savedata -and (Test-SamePath $p[0].savedata $script:Request.savedataFolder) -and $p[0].sessionId -eq $script:SessionId) {
            $targets += $p[0]
        }
    }
    # Only the pid recorded in game.json is ours. Never expand this to
    # "same profile" after a restart: that could kill another ticket's game.
    foreach ($t in @($targets)) {
        try {
            Add-Phase 'KILL' ("pid={0} savedata={1} reason={2}" -f $t.pid, $t.savedata, $Reason)
            Stop-Process -Id ([int]$t.pid) -ErrorAction Stop
            $killed += [int]$t.pid
        } catch {
            Add-Phase 'KILL_WARN' ("pid={0} error={1}" -f $t.pid, $_.Exception.Message)
        }
    }
    Start-Sleep -Seconds 3
    $info2 = Get-RimWorldProcessInfo
    if ($info2.Ok) {
        foreach ($t in @($targets)) {
            $still = @($info2.Items | Where-Object { $_.pid -eq [int]$t.pid })
            if ($still.Count -gt 0) {
                try {
                    Stop-Process -Id ([int]$t.pid) -Force -ErrorAction Stop
                    $killed += [int]$t.pid
                } catch { }
            }
        }
        Start-Sleep -Seconds 2
        $info3 = Get-RimWorldProcessInfo
        $left = @()
        if ($info3.Ok) {
            $left = @($info3.Items | Where-Object {
                $_.sessionId -eq $script:SessionId -and $null -ne $_.savedata -and
                (Test-SamePath $_.savedata $script:Request.savedataFolder)
            })
        }
        $script:LeftoverPids = @($left | ForEach-Object { $_.pid })
    } else {
        $script:LeftoverPids = @($killed | Sort-Object -Unique)
    }
    $script:KilledPids = @($killed | Sort-Object -Unique)
    $script:CleanupDone = $true
    Add-Phase 'CLEANUP' ("killed={0} leftover={1}" -f (@($script:KilledPids) -join ','), (@($script:LeftoverPids) -join ','))
}

function Archive-PreRunLogs {
    $pre = Join-Path $RunDir 'pre-run'
    if (-not (Test-Path -LiteralPath $pre)) { New-Item -ItemType Directory -Path $pre -Force | Out-Null }
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    foreach ($name in @('Player.log', 'Player-prev.log')) {
        $src = Join-Path (Get-LogParent) $name
        if (-not (Test-Path -LiteralPath $src)) { continue }
        $dst = Join-Path $pre ($name + '.' + $stamp + '.bak')
        try {
            Move-Item -LiteralPath $src -Destination $dst -ErrorAction Stop
            Add-Phase 'LOG_ARCHIVE' ("moved {0} -> {1}" -f $src, $dst)
        } catch {
            # Do not delete. Keep the original for the game to rotate; copy a
            # snapshot for evidence and mark the run as log-uncertain.
            $dst2 = Join-Path $pre ($name + '.' + $stamp + '.copy')
            if (Copy-EvidenceFile -Source $src -Destination $dst2) {
                Add-Phase 'LOG_ARCHIVE_COPY' ("copy {0} (move failed: {1})" -f $dst2, $_.Exception.Message)
            } else {
                Add-Phase 'LOG_ARCHIVE_FAIL' ("{0}: {1}" -f $src, $_.Exception.Message)
            }
        }
    }
}

function Revoke-WatchReady {
    $p = Join-Path $RunDir 'watch-ready'
    if (Test-Path -LiteralPath $p) {
        $dst = Join-Path $RunDir ('watch-ready.revoked-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json')
        try { Move-Item -LiteralPath $p -Destination $dst -ErrorAction Stop; Add-Phase 'WATCH_READY_REVOKED' $dst } catch { }
    }
}

function Write-PreflightRecord {
    param($Info)
    $obj = [pscustomobject]@{
        at        = (Get-Date -Format o)
        sessionId = $script:SessionId
        requireSession = $RequireSession
        cimOk     = $Info.Ok
        cimError  = $Info.Error
        items     = @($Info.Items)
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'preflight.json') -Object $obj
}

function Write-WatchReady {
    $ready = [pscustomobject]@{
        ticket      = $Ticket
        jobPid      = $PID
        sessionId   = $script:SessionId
        at          = (Get-Date -Format o)
        savedata    = $script:Request.savedataFolder
        deployHash  = if ($script:Deploy -and $script:Deploy.targetHash) { $script:Deploy.targetHash.sha256 } else { $null }
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'watch-ready') -Object $ready
    Add-Phase 'WATCH_READY' ("jobPid={0} session={1}" -f $PID, $script:SessionId)
}

function Find-GameProcess {
    param([string]$Savedata, [int]$Session)
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) { return [pscustomobject]@{ ok = $false; error = $info.Error; item = $null; foreign = @() } }
    $mine = @($info.Items | Where-Object {
        $_.sessionId -eq $Session -and $null -ne $_.savedata -and (Test-SamePath $_.savedata $Savedata)
    })
    $foreign = @($info.Items | Where-Object {
        $_.sessionId -eq $Session -and ($null -eq $_.savedata -or -not (Test-SamePath $_.savedata $Savedata))
    })
    if ($mine.Count -gt 1) { return [pscustomobject]@{ ok = $false; error = 'multiple same-profile instances'; item = $null; foreign = $foreign } }
    return [pscustomobject]@{ ok = $true; error = $null; item = $(if ($mine.Count -eq 1) { $mine[0] } else { $null }); foreign = $foreign }
}

function Test-LogHeaderForGame {
    param([string]$Path, [int]$GamePid)
    $h = Get-LogHeader -Path $Path
    if ($null -eq $h) { return [pscustomobject]@{ state = 'missing'; header = $null } }
    if ($h.pid -eq $GamePid) { return [pscustomobject]@{ state = 'match'; header = $h } }
    return [pscustomobject]@{ state = 'foreign'; header = $h }
}

function Copy-FinalLog {
    $parent = Get-LogParent
    $src = Join-Path $parent 'Player.log'
    $dst = Join-Path $RunDir 'Player.log'
    if (Test-Path -LiteralPath $src) {
        $dstUnique = $dst
        if (Test-Path -LiteralPath $dstUnique) {
            $dstUnique = Join-Path $RunDir ('Player.log.' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
        }
        if (Copy-EvidenceFile -Source $src -Destination $dstUnique) {
            $fi = Get-Item -LiteralPath $dstUnique
            $script:LogBytes = $fi.Length
            $script:LogSha256 = (Get-FileHash -LiteralPath $dstUnique -Algorithm SHA256).Hash
            if ($dstUnique -ne $dst) {
                $script:LogIntegrity = 'duplicate-copy'
            }
            Add-Phase 'LOG_COPY' ("path={0} bytes={1} sha256={2}" -f $dstUnique, $script:LogBytes, $script:LogSha256)
        }
    } else {
        $script:LogIntegrity = 'missing'
        Add-Phase 'LOG_COPY_WARN' 'Player.log does not exist'
    }
    $prev = Join-Path $parent 'Player-prev.log'
    if (Test-Path -LiteralPath $prev) {
        Copy-EvidenceFile -Source $prev -Destination (Join-Path $RunDir 'Player-prev.log') | Out-Null
    }
    $meta = [pscustomobject]@{
        at          = (Get-Date -Format o)
        path        = $dst
        bytes       = $script:LogBytes
        sha256      = $script:LogSha256
        integrity   = $script:LogIntegrity
        header      = $script:LogHeader
        creationUtc = if ($script:LogCreation) { $script:LogCreation.ToString('o') } else { $null }
        rotations   = @($script:LogRotations)
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'log-meta.json') -Object $meta
}

function Invoke-Preflight {
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) {
        Add-Phase 'BLOCKED' ("cannot enumerate RimWorld: {0}" -f $info.Error)
        Write-Result -Status 'blocked' -Reason 'process-enumeration-failed' -Judgement 'blocked' -NextSteps @(
            'Do not launch. Check PowerShell permissions in the seat; fail closed.',
            'Retry after status.ps1 shows CIM_OK=true.'
        )
        return $false
    }
    Write-PreflightRecord -Info $info

    # Last line of defense against a non-head agent that somehow got the
    # lease: another ticket in gate/launching/running/collecting/cleanup-needed
    # means this run must not start either.
    $otherActive = @()
    $runsRoot = Join-Path (Get-ToolRoot) 'runs'
    foreach ($d in @(Get-ChildItem -LiteralPath $runsRoot -Directory -ErrorAction SilentlyContinue)) {
        if ($d.Name -eq $Ticket) { continue }
        $st = Read-Json (Join-Path $d.FullName 'state.json')
        if ($null -eq $st) { continue }
        if (@('claimed', 'prepared', 'gate', 'launching', 'running', 'collecting', 'cleanup-needed') -contains [string]$st.state) {
            $otherActive += [pscustomobject]@{ ticket = $d.Name; state = [string]$st.state; owner = [string]$st.owner }
        }
    }
    if ($otherActive.Count -gt 0) {
        Add-Phase 'BLOCKED' ('other active run(s): ' + (($otherActive | ForEach-Object { "$($_.ticket):$($_.state)" }) -join ','))
        Write-Result -Status 'blocked' -Reason 'other-active-run' -Judgement 'blocked' -NextSteps @(
            'Do not launch. Another ticket is in gate/launching/running; wait for it to finalize.',
            'If that ticket is stale, run verify.ps1 -Action reap -Fix.'
        )
        return $false
    }

    $mine = @($info.Items | Where-Object {
        $_.sessionId -eq $script:SessionId -and $null -ne $_.savedata -and
        (Test-SamePath $_.savedata $script:Request.savedataFolder)
    })
    $others = @($info.Items | Where-Object {
        -not ($_.sessionId -eq $script:SessionId -and $null -ne $_.savedata -and
              (Test-SamePath $_.savedata $script:Request.savedataFolder))
    })
    if ($others.Count -gt 0) {
        Add-Phase 'BLOCKED' ('other RimWorld instance(s): ' + (Format-ProcessTable -Items $others))
        Write-Result -Status 'blocked' -Reason 'other-instance' -Judgement 'blocked' -NextSteps @(
            'Do not kill another -savedatafolder instance. Wait for it to exit.',
            'Run status.ps1; only the owning ticket may clean up its own game.'
        )
        return $false
    }
    if ($mine.Count -gt 0) {
        $gameJson = Read-Json (Join-Path $RunDir 'game.json')
        $ownedByThis = ($null -ne $gameJson -and $gameJson.pid -and (@($mine | Where-Object { $_.pid -eq [int]$gameJson.pid }).Count -gt 0))
        $ownedByOther = $false
        foreach ($d in @(Get-ChildItem -LiteralPath (Join-Path (Get-ToolRoot) 'runs') -Directory -ErrorAction SilentlyContinue)) {
            if ($d.Name -eq $Ticket) { continue }
            $g = Read-Json (Join-Path $d.FullName 'game.json')
            if ($null -ne $g -and $g.pid -and (@($mine | Where-Object { $_.pid -eq [int]$g.pid }).Count -gt 0)) { $ownedByOther = $true; break }
        }
        if ($ownedByOther) {
            Add-Phase 'BLOCKED' 'same-profile game belongs to another ticket'
            Write-Result -Status 'blocked' -Reason 'same-profile-owned-by-other-ticket' -Judgement 'blocked' -NextSteps @(
                'Do not kill it. Wait for the owning ticket to finish cleanup.',
                'Run status.ps1 to identify the owner.'
            )
            return $false
        }
        if (-not $ownedByThis) {
            Add-Phase 'BLOCKED' ('unowned same-profile instance: ' + (Format-ProcessTable -Items $mine))
            Write-Result -Status 'blocked' -Reason 'same-profile-unowned' -Judgement 'blocked' -NextSteps @(
                'A game with this -savedatafolder exists but no ticket owns it. Do not kill blindly.',
                'Inspect status.ps1; if it is yours from a crashed run, run cleanup with explicit ownership.'
            )
            return $false
        }
        Add-Phase 'STALE_GAME' ('killing own stale pid: ' + (Format-ProcessTable -Items $mine))
        $script:GamePid = [int]$mine[0].pid
        Stop-OwnGame -Reason 'stale-before-watch'
        if (@($script:LeftoverPids).Count -gt 0) {
            Write-Result -Status 'blocked' -Reason 'stale-game-would-not-die' -Judgement 'blocked' -NextSteps @(
                'Kill the pid with seat_kill_process (own pid only), then cleanup/reap.'
            )
            return $false
        }
        $script:GamePid = $null
        $script:GameProcess = $null
        $script:GameInfo = $null
        $script:KilledPids = @()
        $script:LeftoverPids = @()
        $script:CleanupDone = $false
    }
    return $true
}

function Invoke-Watch {
    $script:SessionId = (Get-Process -Id $PID).SessionId
    if ($RequireSession -gt 0 -and $script:SessionId -ne $RequireSession) {
        Add-Phase 'BLOCKED' ("session mismatch: got {0}, require {1}" -f $script:SessionId, $RequireSession)
        Write-Result -Status 'blocked' -Reason 'wrong-session' -Judgement 'blocked' -NextSteps @(
            'Run this job through mcp__anode__seat_exec, not on the desktop.'
        )
        return 13
    }
    Add-Phase 'WATCH_BEGIN' ("ticket={0} jobPid={1} session={2}" -f $Ticket, $PID, $script:SessionId)
    Write-Heartbeat -RunDir $RunDir -Ticket $Ticket -State 'preflight' -Phase 'watch-begin'

    if (-not (Invoke-Preflight)) { return 13 }

    $deployed = [string]$script:Request.deployedModDir
    if (-not (Test-Path -LiteralPath $deployed)) {
        Write-Result -Status 'blocked' -Reason 'deployed-mod-missing' -Judgement 'blocked' -NextSteps @(
            'Run verify.ps1 -Action prepare again; the deployed mod directory disappeared.'
        )
        return 12
    }
    if ($script:Deploy -and $script:Deploy.targetHash) {
        $nowHash = Get-TreeHash -Path $deployed
        if ($null -eq $nowHash -or $nowHash.sha256 -ne $script:Deploy.targetHash.sha256) {
            Add-Phase 'BLOCKED' ("deployed hash mismatch: expected {0} got {1}" -f $script:Deploy.targetHash.sha256, $nowHash.sha256)
            Write-Result -Status 'blocked' -Reason 'deployed-mod-changed' -Judgement 'blocked' -NextSteps @(
                'Another deploy modified the shared Mods folder. Re-run prepare and gate.'
            )
            return 12
        }
    }

    Archive-PreRunLogs
    $script:WatchStart = Get-Date
    Write-WatchReady
    Update-RunState -RunDir $RunDir -Fields @{
        state = 'launching'; watch = [pscustomobject]@{ jobPid = $PID; jobSessionId = $script:SessionId; startedAt = $script:WatchStart.ToString('o') }; heartbeatAt = (Get-Date -Format o)
    }

    # Wait for the agent's steam_launch.
    $launchDeadline = $script:WatchStart.AddSeconds($LaunchTimeoutSec)
    $lastHeartbeat = Get-Date
    while ($true) {
        $hit = Find-GameProcess -Savedata $script:Request.savedataFolder -Session $script:SessionId
        if (-not $hit.ok) {
            Add-Phase 'BLOCKED' ("game discovery failed: {0}" -f $hit.error)
            Write-Result -Status 'blocked' -Reason 'game-discovery-failed' -Judgement 'blocked' -NextSteps @('Retry after status.ps1 shows only one instance.')
            return 13
        }
        if (@($hit.foreign).Count -gt 0) {
            Add-Phase 'BLOCKED' ('foreign instance appeared: ' + (Format-ProcessTable -Items $hit.foreign))
            Write-Result -Status 'blocked' -Reason 'foreign-instance-during-launch' -Judgement 'blocked' -NextSteps @('Do not kill it. Wait for it to exit, then retry.')
            return 13
        }
        if ($null -ne $hit.item) {
            $script:GamePid = [int]$hit.item.pid
            $script:GameInfo = $hit.item
            $script:GameStartedAt = $hit.item.started
            $script:GameProcess = Get-Process -Id $script:GamePid -ErrorAction SilentlyContinue
            $script:LaunchAt = Get-Date
            break
        }
        if ((Get-Date) -gt $launchDeadline) {
            Add-Phase 'LAUNCH_TIMEOUT'
            Write-Result -Status 'timeout' -Reason 'launch-timeout' -Judgement 'inconclusive' -NextSteps @(
                'No RimWorld.exe with this -savedatafolder appeared. Check steam_launch args and Steam session.',
                'No game was started by this job; rerun prepare/gate and retry.'
            )
            return 14
        }
        if (((Get-Date) - $lastHeartbeat).TotalSeconds -ge 10) {
            Write-Heartbeat -RunDir $RunDir -Ticket $Ticket -State 'launching' -Phase 'waiting-for-game'
            $lastHeartbeat = Get-Date
        }
        Start-Sleep -Seconds 2
    }

    $script:GameInfo = (Find-GameProcess -Savedata $script:Request.savedataFolder -Session $script:SessionId).item
    $gameJson = [pscustomobject]@{
        pid = $script:GamePid; sessionId = $script:SessionId; startedAt = if ($script:GameStartedAt) { $script:GameStartedAt.ToString('o') } else { $null }
        commandLine = if ($script:GameInfo) { $script:GameInfo.commandLine } else { $null }
        savedata = $script:Request.savedataFolder
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'game.json') -Object $gameJson
    Update-RunState -RunDir $RunDir -Fields @{ state = 'running'; game = $gameJson; heartbeatAt = (Get-Date -Format o) }
    Add-Phase 'GAME_PID' ("pid={0} started={1} session={2}" -f $script:GamePid, $script:GameStartedAt, $script:SessionId)

    # Wait for the Waylith log header with our pid. The header is the best
    # attribution evidence: it contains Started, Process: pid and Command.
    $headerDeadline = (Get-Date).AddSeconds(90)
    $headerState = 'missing'
    while ($true) {
        $check = Test-LogHeaderForGame -Path $LogPath -GamePid $script:GamePid
        $headerState = $check.state
        if ($headerState -eq 'match') {
            $script:LogHeader = $check.header
            break
        }
        if ($headerState -eq 'foreign' -and -not $AllowLogPidMismatch) {
            # A stale file can exist for a few seconds; give the game a chance
            # to recreate/rotate it before declaring contamination.
            if ((Get-Date) -gt $headerDeadline) {
                $script:LogIntegrity = 'foreign'
                Add-Phase 'LOG_FOREIGN' ("header pid={0} game pid={1}" -f $check.header.pid, $script:GamePid)
                Write-Result -Status 'inconclusive' -Reason 'player-log-belongs-to-another-pid' -Judgement 'manual' -NextSteps @(
                    'Player.log header pid does not match the game pid; do not trust markers.',
                    'Another instance may have launched. Check status.ps1 and inspect pre-run snapshots.'
                )
                Stop-OwnGame -Reason 'log-foreign'
                return 15
            }
        }
        if ((Get-Date) -gt $headerDeadline) { break }
        Start-Sleep -Seconds 2
        Write-Heartbeat -RunDir $RunDir -Ticket $Ticket -State 'running' -GamePid $script:GamePid -Phase 'waiting-for-log'
    }

    $logId = Get-LogIdentity -Path $LogPath
    if ($null -ne $logId) { $script:LogCreation = $logId.creationUtc }
    if ($headerState -eq 'match') {
        $script:LogIntegrity = 'ok'
        Add-Phase 'LOG_HEADER' ("pid={0} started={1} command={2}" -f $script:LogHeader.pid, $script:LogHeader.started, $script:LogHeader.command)
    } else {
        $script:LogIntegrity = 'no-header'
        Add-Phase 'LOG_HEADER_MISSING'
        if (-not $AllowLogPidMismatch) {
            Write-Result -Status 'inconclusive' -Reason 'player-log-header-missing' -Judgement 'manual' -NextSteps @(
                'Player.log has no Waylith header with this pid after 90s. Inspect pre-run snapshots and screenshots.'
            )
            Stop-OwnGame -Reason 'log-header-missing'
            return 15
        }
    }
    Copy-EvidenceFile -Source $LogPath -Destination (Join-Path $RunDir 'Player.log.at-start.log') | Out-Null

    $logOffset = 0
    $logPartial = ''
    $shotTimes = @($ScreenshotAt | Sort-Object)
    $shotIndex = 0
    $lastHeartbeat = Get-Date
    $lastMarkerAt = $null
    $required = @($script:Markers | Where-Object { $_.kind -eq 'required' })
    $forbidden = @($script:Markers | Where-Object { $_.kind -eq 'forbidden' })
    $overallDeadline = $script:StartedAt.AddSeconds($TimeoutSec)
    $markerDeadline = $script:LaunchAt.AddSeconds($StartupTimeoutSec)
    $gameExited = $false
    $exitReason = ''
    $status = $null
    $reason = $null
    $judgement = $null
    $next = @()

    Add-Phase 'MONITOR_BEGIN' ("required={0} forbidden={1} timeoutSec={2}" -f $required.Count, $forbidden.Count, $TimeoutSec)

    while ($true) {
        if (((Get-Date) - $lastHeartbeat).TotalSeconds -ge 10) {
            Write-Heartbeat -RunDir $RunDir -Ticket $Ticket -State 'running' -GamePid $script:GamePid -Phase 'monitor'
            $lastHeartbeat = Get-Date
        }

        # Log identity: a new creation time means rotation/replacement.
        $idNow = Get-LogIdentity -Path $LogPath
        if ($null -ne $idNow -and $null -ne $script:LogCreation -and $idNow.creationUtc -ne $script:LogCreation) {
            $script:LogRotations += [pscustomobject]@{ at = (Get-Date -Format o); oldCreationUtc = $script:LogCreation.ToString('o'); newCreationUtc = $idNow.creationUtc.ToString('o') }
            $newHeader = Get-LogHeader -Path $LogPath
            $script:LogCreation = $idNow.creationUtc
            $logOffset = 0
            $logPartial = ''
            if ($null -eq $newHeader -or $newHeader.pid -ne $script:GamePid) {
                $script:LogIntegrity = 'foreign'
                $snap = Join-Path $RunDir ('Player.log.foreign-' + (Get-Date -Format 'HHmmss') + '.log')
                Copy-EvidenceFile -Source $LogPath -Destination $snap | Out-Null
                Add-Phase 'LOG_ROTATED' ("new header pid={0}" -f $(if ($newHeader) { $newHeader.pid } else { 'none' }))
                $status = 'inconclusive'
                $reason = 'player-log-rotated-by-another-instance'
                $judgement = 'manual'
                $next = @(
                    'Player.log was replaced while the game was running; markers after rotation are unreliable.',
                    'Check Player-prev.log and pre-run snapshots; rerun when the seat is quiet.'
                )
                break
            }
            Add-Phase 'LOG_SELF_ROTATED' 'same pid recreated Player.log'
        }

        foreach ($line in @(Read-NewLogLines -Path $LogPath -Offset ([ref]$logOffset) -Partial ([ref]$logPartial))) {
            if ([string]::IsNullOrWhiteSpace($line)) { continue }
            foreach ($m in $required) {
                if ($m.hit) { continue }
                try {
                    if ([regex]::IsMatch($line, [string]$m.pattern, 'IgnoreCase')) {
                        $m.hit = $true
                        $m.hitAt = (Get-Date -Format o)
                        $m.line = $line.Trim()
                        if ($line.Length -gt 500) { $m.line = $line.Substring(0, 500) }
                        $lastMarkerAt = Get-Date
                        Add-Phase 'MARKER_HIT' ("id={0} line={1}" -f $m.id, $m.line)
                        Copy-EvidenceFile -Source $LogPath -Destination (Join-Path $RunDir ('Player.log.snapshot-' + $m.id + '.log')) | Out-Null
                        Take-Screenshot ("marker-" + $m.id) | Out-Null
                    }
                } catch { }
            }
            foreach ($m in $forbidden) {
                if ($m.hit) { continue }
                try {
                    if ([regex]::IsMatch($line, [string]$m.pattern, 'IgnoreCase')) {
                        $m.hit = $true
                        $m.hitAt = (Get-Date -Format o)
                        $m.line = $line.Trim()
                        if ($line.Length -gt 500) { $m.line = $line.Substring(0, 500) }
                        Add-Phase 'FORBIDDEN_HIT' ("id={0} line={1}" -f $m.id, $m.line)
                        $status = 'fail'; $reason = 'forbidden-marker'; $judgement = 'fail'
                        $next = @('A forbidden marker matched. Inspect the captured line and Player.log.')
                    }
                } catch { }
            }
            if ($FailOnPattern -and $script:FailMatches.Count -lt 20) {
                try {
                    if ([regex]::IsMatch($line, $FailOnPattern, 'IgnoreCase')) {
                        $script:FailMatches += [pscustomobject]@{ at = (Get-Date -Format o); line = $line.Trim() }
                    }
                } catch { }
            }
            if ($status) { break }
        }
        if ($status) { break }

        $alive = Get-Process -Id $script:GamePid -ErrorAction SilentlyContinue
        if ($null -eq $alive) {
            $gameExited = $true
            $exitReason = 'process-exited'
            Add-Phase 'GAME_EXIT' ("pid={0} elapsed={1}s exitCode={2}" -f $script:GamePid, (Get-ElapsedSec $script:StartedAt), (Get-ProcessExitCodeSafe $script:GameProcess))
            if ($required.Count -eq 0) {
                $status = 'pass'; $reason = 'game-exited-after-settle'; $judgement = 'manual'
                $next = @('No required marker was configured; the game exited. Inspect screenshots and Player.log manually.')
            } elseif (@($required | Where-Object { -not $_.hit }).Count -eq 0) {
                $status = 'pass'; $reason = 'game-exited-after-markers'; $judgement = 'pass'
                $next = @('All required markers were hit before exit.')
            } else {
                $status = 'fail'; $reason = 'game-exited-before-required-markers'; $judgement = 'fail'
                $next = @('The game exited before all required markers. Read the Player.log tail and the crash/error section.')
            }
            break
        }

        $elapsed = (Get-Date) - $script:LaunchAt
        while ($shotIndex -lt $shotTimes.Count -and $elapsed.TotalSeconds -ge [double]$shotTimes[$shotIndex]) {
            Take-Screenshot ("t+{0:D4}s" -f [int]$shotTimes[$shotIndex]) | Out-Null
            $shotIndex++
        }

        if ($null -ne $lastMarkerAt -and @($required | Where-Object { -not $_.hit }).Count -eq 0) {
            if (((Get-Date) - $lastMarkerAt).TotalSeconds -ge $HoldAfterMarkerSec) {
                $status = 'pass'; $reason = 'markers-ok'; $judgement = 'pass'
                $next = @('All required markers hit. Inspect screenshots for visual confirmation.')
                break
            }
        } elseif ($required.Count -eq 0) {
            if ($elapsed.TotalSeconds -ge 60) {
                $status = 'pass'; $reason = 'settled-no-markers'; $judgement = 'manual'
                $next = @('No markers configured; the game ran 60s. Inspect screenshots and Player.log manually.')
                break
            }
        } elseif ((Get-Date) -gt $markerDeadline) {
            $status = 'timeout'; $reason = 'required-marker-timeout'; $judgement = 'inconclusive'
            $next = @('Required marker(s) did not appear before startupTimeoutSec. Check mod loading lines and screenshots.')
            break
        }

        if ((Get-Date) -gt $overallDeadline) {
            $status = 'timeout'; $reason = 'overall-timeout'; $judgement = 'inconclusive'
            $next = @('Overall timeout reached. Check whether the game was still loading; raise timeoutSec only if justified.')
            break
        }
        Start-Sleep -Seconds 2
    }

    if ($script:FailMatches.Count -gt 0) {
        $status = 'fail'
        $reason = 'fail-pattern'
        $judgement = 'fail'
        $next = @('FailOnPattern matched. Inspect errors.failOnMatches and Player.log.')
    }
    if ($null -eq $status) {
        $status = 'inconclusive'; $reason = 'monitor-ended'; $judgement = 'manual'
        $next = @('Monitor ended without a clear verdict; inspect artifacts.')
    }

    Update-RunState -RunDir $RunDir -Fields @{ state = 'collecting'; heartbeatAt = (Get-Date -Format o) }
    Take-Screenshot 'final' | Out-Null
    Stop-OwnGame -Reason 'watch-end'
    Copy-FinalLog

    # Close the shared-Mods-folder race: hash the deployed tree again after
    # the game exits. A concurrent deploy must not silently produce a "pass".
    if ($script:Deploy -and $script:Deploy.targetHash -and (Test-Path -LiteralPath $script:Request.deployedModDir)) {
        $endHash = Get-TreeHash -Path $script:Request.deployedModDir
        $script:Deploy | Add-Member -NotePropertyName 'endHash' -NotePropertyValue $endHash -Force
        $changed = ($null -eq $endHash -or $endHash.sha256 -ne $script:Deploy.targetHash.sha256)
        $script:Deploy | Add-Member -NotePropertyName 'changedDuringRun' -NotePropertyValue $changed -Force
        if ($changed) {
            Add-Phase 'DEPLOY_CHANGED' ("expected={0} end={1}" -f $script:Deploy.targetHash.sha256, $(if ($endHash) { $endHash.sha256 } else { 'missing' }))
            if ($status -eq 'pass') {
                $status = 'inconclusive'; $reason = 'deployed-mod-changed-during-run'; $judgement = 'manual'
                $next += 'Another session changed the shared Mods folder during this run; the deployed bits are not a stable snapshot.'
            }
        }
    }

    if ($script:LogIntegrity -ne 'ok' -and $status -eq 'pass') {
        $judgement = 'manual'
        $next += 'Log integrity is not ok; treat the pass as provisional and inspect screenshots/pre-run logs.'
    }
    $hasLeftover = (@($script:LeftoverPids).Count -gt 0)
    if ($hasLeftover) {
        $status = 'fail'; $reason = 'leftover-processes'; $judgement = 'fail'
        $next += 'A game process with this profile is still alive; run cleanup before finalize.'
    }

    Write-Result -Status $status -Reason $reason -Judgement $judgement -NextSteps $next -GameExitReason $exitReason
    if ($hasLeftover) { return 16 }
    switch ($status) {
        'pass' { return 0 }
        'timeout' { return 24 }
        'fail' { return 11 }
        default { return 15 }
    }
}

function Invoke-Cleanup {
    $script:SessionId = (Get-Process -Id $PID).SessionId
    Add-Phase 'CLEANUP_BEGIN' ("ticket={0} jobPid={1} session={2}" -f $Ticket, $PID, $script:SessionId)
    $gameJson = Read-Json (Join-Path $RunDir 'game.json')
    if ($null -ne $gameJson -and $gameJson.pid) { $script:GamePid = [int]$gameJson.pid }
    if ($null -ne $gameJson -and $gameJson.sessionId -and [int]$gameJson.sessionId -ne $script:SessionId) {
        Add-Phase 'CLEANUP_BLOCKED' ("game.json session={0}, current session={1}" -f $gameJson.sessionId, $script:SessionId)
        return 13
    }
    $info = Get-RimWorldProcessInfo
    if (-not $info.Ok) {
        Add-Phase 'CLEANUP_BLOCKED' ("cannot enumerate: {0}" -f $info.Error)
        return 13
    }
    if ($null -eq $script:Request) { return 12 }
    $targets = @()
    if ($script:GamePid) {
        $targets = @($info.Items | Where-Object {
            $_.pid -eq [int]$script:GamePid -and $_.sessionId -eq $script:SessionId -and
            $null -ne $_.savedata -and (Test-SamePath $_.savedata $script:Request.savedataFolder)
        })
    }
    if ($targets.Count -eq 0 -and $null -ne $gameJson -and $gameJson.pid) {
        Add-Phase 'CLEANUP_WARN' ("game pid {0} is gone or no longer matches this profile" -f $gameJson.pid)
    }
    foreach ($t in $targets) { $script:GamePid = [int]$t.pid; Stop-OwnGame -Reason 'cleanup' }
    if ($targets.Count -eq 0) {
        # No owned pid in game.json: report any same-profile process as a
        # leftover instead of killing it blindly.
        $left = @($info.Items | Where-Object {
            $_.sessionId -eq $script:SessionId -and $null -ne $_.savedata -and
            (Test-SamePath $_.savedata $script:Request.savedataFolder)
        })
        $script:LeftoverPids = @($left | ForEach-Object { $_.pid })
        $script:CleanupDone = $true
    }
    $cleanupObj = [pscustomobject]@{
        at = (Get-Date -Format o); killedPids = @($script:KilledPids); leftoverPids = @($script:LeftoverPids)
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'cleanup.json') -Object $cleanupObj
    $resultPath = Join-Path $RunDir 'result.json'
    if (Test-Path -LiteralPath $resultPath) {
        $r = Read-Json $resultPath
        if ($null -ne $r) {
            $r | Add-Member -NotePropertyName 'cleanup' -NotePropertyValue $cleanupObj -Force
            Write-JsonAtomic -Path $resultPath -Object $r
        }
    }
    Update-RunState -RunDir $RunDir -Fields @{ state = 'cleanup-done'; heartbeatAt = (Get-Date -Format o); cleanup = $cleanupObj }
    if (@($script:LeftoverPids).Count -gt 0) { return 16 }
    return 0
}

# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------
try {
    if ([string]::IsNullOrWhiteSpace($QueueRoot)) { $QueueRoot = Get-DefaultQueueRoot }
    if ([string]::IsNullOrWhiteSpace($RunDir)) { $RunDir = Get-RunDirPath -Ticket $Ticket }
    if ([string]::IsNullOrWhiteSpace($LogPath)) { $LogPath = Get-DefaultLogPath }
    if (-not (Test-Path -LiteralPath $RunDir)) { throw "RunDir not found: $RunDir" }
    $script:Request = Read-Request -QueueRoot $QueueRoot -Ticket $Ticket
    if ($null -eq $script:Request) { throw "request.json not found for ticket $Ticket" }
    if ($TimeoutSec -le 0) { $TimeoutSec = [int]$script:Request.timeoutSec }
    if ($StartupTimeoutSec -le 0) { $StartupTimeoutSec = [int]$script:Request.startupTimeoutSec }
    if ($LaunchTimeoutSec -le 0) { $LaunchTimeoutSec = [int]$script:Request.launchTimeoutSec }
    if ($HoldAfterMarkerSec -lt 0) { $HoldAfterMarkerSec = [int]$script:Request.holdAfterMarkerSec }
    if (@($ScreenshotAt).Count -eq 0) { $ScreenshotAt = @($script:Request.screenshotAt | ForEach-Object { [int]$_ }) }
    if ($RequireSession -lt 0 -and $null -ne $script:Request.seatSession) { $RequireSession = [int]$script:Request.seatSession }
    if ($RequireSession -lt 0) { $RequireSession = 2 }
    if ($TimeoutSec -le 0) { $TimeoutSec = 900 }
    if ($StartupTimeoutSec -le 0) { $StartupTimeoutSec = 420 }
    if ($LaunchTimeoutSec -le 0) { $LaunchTimeoutSec = 180 }

    $script:Deploy = Read-Json (Join-Path $RunDir 'deploy.json')
    $script:Markers = @()
    foreach ($m in @($script:Request.markers)) {
        if ($null -eq $m) { continue }
        $script:Markers += [pscustomobject]@{
            id = [string]$m.id; pattern = [string]$m.pattern; kind = [string]$m.kind
            required = ([string]$m.kind -eq 'required'); hit = $false; hitAt = $null; line = $null
        }
    }

    if ($Mode -eq 'doctor') {
        $session = (Get-Process -Id $PID).SessionId
        Write-Host ("TICKET={0}" -f $Ticket)
        Write-Host ("RUN_DIR={0}" -f $RunDir)
        Write-Host ("SESSION={0}" -f $session)
        Write-Host ("REQUIRE_SESSION={0}" -f $RequireSession)
        Write-Host ("PROFILE={0}" -f $script:Request.profile)
        Write-Host ("SAVEDATA={0}" -f $script:Request.savedataFolder)
        Write-Host ("LOG_PATH={0} exists={1}" -f $LogPath, (Test-Path -LiteralPath $LogPath))
        Write-Host ("DEPLOYED={0} exists={1}" -f $script:Request.deployedModDir, (Test-Path -LiteralPath $script:Request.deployedModDir))
        $info = Get-RimWorldProcessInfo
        Write-Host ("CIM_OK={0}" -f $info.Ok)
        Write-Host (Format-ProcessTable -Items $info.Items)
        exit 0
    }

    try {
        $script:JobLock = Enter-QueueLock -Path (Join-Path $RunDir '.job.lock') -TimeoutMs 5000
    } catch {
        Write-Phase -RunDir $RunDir -Name 'JOB_LOCK_BUSY' -Message $_.Exception.Message
        exit 23
    }

    if ($Mode -eq 'cleanup') {
        $code = Invoke-Cleanup
        # Invoke-Cleanup is authoritative in this mode; never let the generic
        # finally block try a second, less guarded kill.
        $script:CleanupDone = $true
        exit $code
    }

    $code = Invoke-Watch
    exit $code
} catch {
    $msg = $_.Exception.Message
    try {
        if (Test-Path -LiteralPath $RunDir) {
            Add-Phase 'ERROR' $msg
            if (-not $script:ResultWritten) {
                Write-Result -Status 'error' -Reason 'exception' -Judgement 'error' -NextSteps @(
                    'Inspect job.log and phase.log. If a game was launched, run cleanup before finalize.'
                ) -GameExitReason $msg
            }
        }
    } catch { }
    exit 17
} finally {
    if ($Mode -eq 'watch') { try { Revoke-WatchReady } catch { } }
    try {
        if ($null -ne $script:GamePid -and -not $script:CleanupDone) {
            try { Stop-OwnGame -Reason 'finally' } catch { }
        }
    } catch { }
    if ($null -ne $script:JobLock) {
        try { $script:JobLock.Dispose() } catch { }
    }
}
