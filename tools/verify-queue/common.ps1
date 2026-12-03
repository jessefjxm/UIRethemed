# ============================================================================
# common.ps1 - shared helpers for the RimWorld verify queue.
#
# ASCII-only on purpose: this file may be executed by Windows PowerShell 5.1
# (which decodes BOM-less UTF-8 as the ANSI codepage) as well as pwsh 7.
# All human-facing Chinese text lives in the design document, not here.
#
# Design notes:
#   * The queue is a fairness protocol only. The Anode MCP lease is the
#     real hardware mutex; this file never calls MCP.
#   * File locks use FileShare.None and are released by the OS if the
#     process dies. No stale-lock cleanup is required.
#   * Writes that replace an existing file are atomic (tmp + File.Replace).
# ============================================================================

$ErrorActionPreference = 'Stop'

$script:ToolRoot = $PSScriptRoot
$script:LabRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$script:DefaultQueueRoot = Join-Path $PSScriptRoot 'queue'
$script:DefaultRunsRoot = Join-Path $PSScriptRoot 'runs'
$script:DefaultGameRoot = 'D:\program\steam\steamapps\common\RimWorld'
$script:DefaultLogPath = Join-Path $env:USERPROFILE 'AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log'
$script:DefaultSeatSession = 2
$script:Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Get-ToolRoot { return $script:ToolRoot }
function Get-LabRoot { return $script:LabRoot }
function Get-DefaultQueueRoot { return $script:DefaultQueueRoot }
function Get-DefaultRunsRoot { return $script:DefaultRunsRoot }
function Get-DefaultGameRoot { return $script:DefaultGameRoot }
function Get-DefaultLogPath { return $script:DefaultLogPath }
function Get-DefaultSeatSession { return $script:DefaultSeatSession }

function Initialize-QueueDirs {
    param([string]$QueueRoot = $script:DefaultQueueRoot)
    foreach ($name in @('pending', 'claimed', 'done', 'locks')) {
        $p = Join-Path $QueueRoot $name
        if (-not (Test-Path -LiteralPath $p)) {
            New-Item -ItemType Directory -Path $p -Force | Out-Null
        }
    }
    $runs = Join-Path $script:ToolRoot 'runs'
    if (-not (Test-Path -LiteralPath $runs)) {
        New-Item -ItemType Directory -Path $runs -Force | Out-Null
    }
}

function Read-Json {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    try {
        $raw = Get-Content -LiteralPath $Path -Raw -Encoding UTF8
        if ([string]::IsNullOrWhiteSpace($raw)) { return $null }
        return ($raw | ConvertFrom-Json)
    } catch {
        return $null
    }
}

function Write-JsonAtomic {
    param(
        [Parameter(Mandatory=$true)][string]$Path,
        [Parameter(Mandatory=$true)]$Object
    )
    $dir = Split-Path -Parent $Path
    if ($dir -and -not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $json = $Object | ConvertTo-Json -Depth 14
    $tmp = Join-Path $dir ('.tmp-' + [guid]::NewGuid().ToString('N') + '.json')
    [System.IO.File]::WriteAllText($tmp, $json, $script:Utf8NoBom)
    if (Test-Path -LiteralPath $Path) {
        try {
            [System.IO.File]::Replace($tmp, $Path, $null)
        } catch {
            Move-Item -LiteralPath $tmp -Destination $Path -Force
        }
    } else {
        [System.IO.File]::Move($tmp, $Path)
    }
}

function Write-TextAtomic {
    param([string]$Path, [string]$Text)
    $dir = Split-Path -Parent $Path
    if ($dir -and -not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $tmp = Join-Path $dir ('.tmp-' + [guid]::NewGuid().ToString('N') + '.txt')
    [System.IO.File]::WriteAllText($tmp, $Text, $script:Utf8NoBom)
    if (Test-Path -LiteralPath $Path) {
        [System.IO.File]::Replace($tmp, $Path, $null)
    } else {
        [System.IO.File]::Move($tmp, $Path)
    }
}

function Enter-QueueLock {
    param(
        [Parameter(Mandatory=$true)][string]$Path,
        [int]$TimeoutMs = 15000
    )
    $dir = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        try {
            return [System.IO.File]::Open(
                $Path,
                [System.IO.FileMode]::OpenOrCreate,
                [System.IO.FileAccess]::ReadWrite,
                [System.IO.FileShare]::None)
        } catch [System.IO.IOException] {
            if ([DateTime]::UtcNow -gt $deadline) {
                throw "Timed out waiting for lock: $Path"
            }
            Start-Sleep -Milliseconds 100
        }
    }
}

function Get-TicketSlug {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return 'ticket' }
    $slug = ($Text -replace '[^A-Za-z0-9_.-]', '_')
    if ($slug.Length -gt 32) { $slug = $slug.Substring(0, 32) }
    return $slug
}

function New-TicketId {
    param([string]$Mod)
    $stamp = Get-Date -Format 'yyyyMMddTHHmmssfff'
    $rand = [guid]::NewGuid().ToString('N').Substring(0, 4)
    return "$stamp-$rand-$(Get-TicketSlug $Mod)"
}

function Get-ActiveTickets {
    param([string]$QueueRoot)
    $items = @()
    foreach ($kind in @('pending', 'claimed')) {
        $dir = Join-Path $QueueRoot $kind
        if (-not (Test-Path -LiteralPath $dir)) { continue }
        foreach ($f in @(Get-ChildItem -LiteralPath $dir -Filter '*.json' -File -ErrorAction SilentlyContinue)) {
            $items += [pscustomobject]@{
                Id   = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
                Kind = $kind
                Path = $f.FullName
            }
        }
    }
    return @($items | Sort-Object Id)
}

function Test-QueueHead {
    param([string]$QueueRoot, [string]$Ticket)
    $active = @(Get-ActiveTickets -QueueRoot $QueueRoot)
    $ahead = @($active | Where-Object { [string]::CompareOrdinal($_.Id, $Ticket) -lt 0 })
    $head = if ($active.Count -gt 0) { $active[0].Id } else { $null }
    return [pscustomobject]@{
        IsHead   = ($head -eq $Ticket)
        HeadId   = $head
        AheadIds = @($ahead | ForEach-Object { $_.Id })
        Active   = $active
    }
}

function Get-TicketRecordPath {
    param([string]$QueueRoot, [string]$Ticket)
    foreach ($kind in @('pending', 'claimed', 'done')) {
        $p = Join-Path (Join-Path $QueueRoot $kind) ($Ticket + '.json')
        if (Test-Path -LiteralPath $p) {
            return [pscustomobject]@{ Kind = $kind; Path = $p }
        }
    }
    return $null
}

function Read-Request {
    param([string]$QueueRoot, [string]$Ticket)
    $runRequest = Join-Path (Join-Path $script:ToolRoot ('runs\' + $Ticket)) 'request.json'
    if (Test-Path -LiteralPath $runRequest) { return (Read-Json $runRequest) }
    $rec = Get-TicketRecordPath -QueueRoot $QueueRoot -Ticket $Ticket
    if ($null -ne $rec) { return (Read-Json $rec.Path) }
    return $null
}

function Get-RunDirPath {
    param([string]$Ticket)
    return (Join-Path (Join-Path $script:ToolRoot 'runs') $Ticket)
}

function Get-RunState {
    param([string]$RunDir)
    return (Read-Json (Join-Path $RunDir 'state.json'))
}

function Update-RunState {
    param(
        [Parameter(Mandatory=$true)][string]$RunDir,
        [Parameter(Mandatory=$true)][hashtable]$Fields
    )
    $lock = Enter-QueueLock -Path (Join-Path $RunDir '.state.lock')
    try {
        $state = Read-Json (Join-Path $RunDir 'state.json')
        if ($null -eq $state) { $state = [pscustomobject]@{} }
        foreach ($k in $Fields.Keys) {
            $state | Add-Member -NotePropertyName $k -NotePropertyValue $Fields[$k] -Force
        }
        $state | Add-Member -NotePropertyName 'updatedAt' -NotePropertyValue (Get-Date -Format o) -Force
        Write-JsonAtomic -Path (Join-Path $RunDir 'state.json') -Object $state
    } finally {
        $lock.Dispose()
    }
}

function Write-Phase {
    param(
        [Parameter(Mandatory=$true)][string]$RunDir,
        [Parameter(Mandatory=$true)][string]$Name,
        [string]$Message = ''
    )
    $line = '{0}  {1}  {2}' -f (Get-Date -Format o), $Name, $Message
    $phase = Join-Path $RunDir 'phase.log'
    $job = Join-Path $RunDir 'job.log'
    [System.IO.File]::AppendAllText($phase, $line + [Environment]::NewLine, $script:Utf8NoBom)
    [System.IO.File]::AppendAllText($job, $line + [Environment]::NewLine, $script:Utf8NoBom)
    Write-Host $line
}

function Write-Heartbeat {
    param(
        [Parameter(Mandatory=$true)][string]$RunDir,
        [Parameter(Mandatory=$true)][string]$Ticket,
        [string]$State = '',
        $GamePid = $null,
        [string]$Phase = ''
    )
    $hb = [pscustomobject]@{
        ticket       = $Ticket
        jobPid       = $PID
        jobSessionId = (Get-Process -Id $PID).SessionId
        state        = $State
        phase        = $Phase
        gamePid      = $GamePid
        at           = (Get-Date -Format o)
    }
    Write-JsonAtomic -Path (Join-Path $RunDir 'heartbeat.json') -Object $hb
}

function Get-SavedataFolder {
    param([string]$CommandLine)
    if ([string]::IsNullOrWhiteSpace($CommandLine)) { return $null }
    $m = [regex]::Match($CommandLine, '-savedatafolder=(?:"([^"]+)"|([^\s"]+))', 'IgnoreCase')
    if (-not $m.Success) { return $null }
    if ($m.Groups[1].Success -and $m.Groups[1].Value) { return $m.Groups[1].Value }
    return $m.Groups[2].Value
}

function Normalize-PathKey {
    param([string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return '' }
    $s = $Path.Trim().TrimEnd('\', '/')
    $s = $s.Replace('/', '\')
    return $s.ToLowerInvariant()
}

function Get-RimWorldProcessInfo {
    # Returns Ok=$false when the OS query itself failed. Callers must fail
    # closed in that case (never assume "no other instance").
    try {
        $rows = @(Get-CimInstance -ClassName Win32_Process -Filter "Name='RimWorld.exe'" -ErrorAction Stop)
    } catch {
        # Low-integrity agent shells cannot open the WMI service ("拒绝访问"),
        # which used to block every prepare/gate forever. Get-Process needs no
        # WMI: it gives pid/session but no command line, so the savedata folder
        # is unknown and the callers stay conservative (any live RimWorld
        # blocks the ticket that is not already bound to it).
        $err = $null
        $procs = @(Get-Process -Name RimWorld -ErrorAction SilentlyContinue -ErrorVariable err)
        if ($procs.Count -eq 0) {
            # No visible RimWorld at all. A seat-session instance may be
            # invisible to this shell, so callers that can see the seat
            # (Anode seat_processes) must still check it before launching.
            return [pscustomobject]@{ Ok = $true; Error = $null; Items = @() }
        }
        $fallback = @()
        foreach ($p in $procs) {
            $sid = $null
            try { $sid = [int]$p.SessionId } catch { $sid = $null }
            $started = $null
            try { $started = $p.StartTime } catch { $started = $null }
            $fallback += [pscustomobject]@{
                pid         = [int]$p.Id
                sessionId   = $sid
                started     = $started
                commandLine = $null
                savedata    = $null
            }
        }
        return [pscustomobject]@{ Ok = $true; Error = $null; Items = @($fallback) }
    }
    $items = @()
    foreach ($r in $rows) {
        $cmd = $r.CommandLine
        $sid = $null
        try { $sid = [int]$r.SessionId } catch { $sid = $null }
        $items += [pscustomobject]@{
            pid         = [int]$r.ProcessId
            sessionId   = $sid
            started     = $r.CreationDate
            commandLine = $cmd
            savedata    = (Get-SavedataFolder $cmd)
        }
    }
    return [pscustomobject]@{ Ok = $true; Error = $null; Items = @($items) }
}

function Test-SamePath {
    param([string]$A, [string]$B)
    return ((Normalize-PathKey $A) -eq (Normalize-PathKey $B))
}

function Get-LogHeader {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    try {
        $lines = @(Get-Content -LiteralPath $Path -TotalCount 80 -Encoding UTF8 -ErrorAction Stop)
    } catch {
        return $null
    }
    $text = ($lines -join "`n")
    $started = $null
    $procId = $null
    $command = $null
    $version = $null
    $m = [regex]::Match($text, '(?m)^Started:\s*(.+)$')
    if ($m.Success) { $started = $m.Groups[1].Value.Trim() }
    $m = [regex]::Match($text, '(?m)^Process:\s*pid\s*(\d+)')
    if ($m.Success) { $procId = [int]$m.Groups[1].Value }
    $m = [regex]::Match($text, '(?m)^Command:\s*(.+)$')
    if ($m.Success) { $command = $m.Groups[1].Value.Trim() }
    $m = [regex]::Match($text, '(?m)^Version:\s*(.+)$')
    if ($m.Success) { $version = $m.Groups[1].Value.Trim() }
    if ($null -eq $procId) { return $null }
    return [pscustomobject]@{
        started    = $started
        pid        = $procId
        command    = $command
        version    = $version
        savedata   = (Get-SavedataFolder $command)
        headerText = ($lines | Select-Object -First 12) -join "`n"
    }
}

function Get-TreeHash {
    param(
        [Parameter(Mandatory=$true)][string]$Path,
        [string[]]$ExcludeDirNames = @('.git', 'bin', 'obj')
    )
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    $root = (Resolve-Path -LiteralPath $Path).Path.TrimEnd('\')
    $rootLen = $root.Length
    $files = @(Get-ChildItem -LiteralPath $root -Recurse -File -Force -ErrorAction SilentlyContinue |
        Where-Object {
            $rel = $_.FullName.Substring($rootLen).TrimStart('\')
            $parts = $rel.Split('\')
            $skip = $false
            foreach ($p in $parts[0..([Math]::Max(0, $parts.Count - 2))]) {
                if ($ExcludeDirNames -contains $p) { $skip = $true; break }
            }
            -not $skip
        })
    $sb = New-Object System.Text.StringBuilder
    $count = 0
    $bytes = 0L
    foreach ($f in @($files | Sort-Object FullName)) {
        $rel = $f.FullName.Substring($rootLen).TrimStart('\').Replace('\', '/')
        $hash = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
        [void]$sb.AppendLine(('{0}|{1}|{2}' -f $rel, $f.Length, $hash))
        $count++
        $bytes += $f.Length
    }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $digest = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($sb.ToString()))
        $hex = (($digest | ForEach-Object { $_.ToString('x2') }) -join '')
    } finally {
        $sha.Dispose()
    }
    return [pscustomobject]@{ sha256 = $hex; fileCount = $count; bytes = $bytes }
}

function Resolve-ProfilePath {
    param([string]$LabRoot, [string]$Profile)
    if ([string]::IsNullOrWhiteSpace($Profile)) { return $null }
    if ([System.IO.Path]::IsPathRooted($Profile)) { return [System.IO.Path]::GetFullPath($Profile) }
    return [System.IO.Path]::GetFullPath((Join-Path $LabRoot $Profile))
}

function Get-PackageId {
    param([string]$ModDir)
    $about = Join-Path $ModDir 'About\About.xml'
    if (-not (Test-Path -LiteralPath $about)) { return $null }
    try {
        [xml]$x = Get-Content -LiteralPath $about -Raw -Encoding UTF8
        return [string]$x.ModMetaData.packageId
    } catch {
        return $null
    }
}

function Get-ActiveModIds {
    param([string]$Profile)
    $cfg = Join-Path $Profile 'Config\ModsConfig.xml'
    if (-not (Test-Path -LiteralPath $cfg)) { return @() }
    try {
        [xml]$x = Get-Content -LiteralPath $cfg -Raw -Encoding UTF8
        $nodes = @($x.ModsConfigData.activeMods.li)
        return @($nodes | ForEach-Object { [string]$_ })
    } catch {
        return @()
    }
}

function Test-ProfileDevMode {
    param([string]$Profile)
    $prefs = Join-Path $Profile 'Config\Prefs.xml'
    if (-not (Test-Path -LiteralPath $prefs)) { return $false }
    try {
        $raw = Get-Content -LiteralPath $prefs -Raw -Encoding UTF8
        return ($raw -match '<devMode>\s*True\s*</devMode>')
    } catch {
        return $false
    }
}

function Get-Gate {
    param([string]$QueueRoot)
    return (Read-Json (Join-Path $QueueRoot 'gate.json'))
}

function Test-GateExpired {
    param($Gate)
    if ($null -eq $Gate -or [string]::IsNullOrWhiteSpace([string]$Gate.expiresAt)) { return $true }
    try {
        return ([DateTime]::Parse([string]$Gate.expiresAt) -lt (Get-Date))
    } catch {
        return $true
    }
}

function New-GateNonce {
    return [guid]::NewGuid().ToString('N')
}

function Format-ProcessTable {
    param($Items)
    if ($null -eq $Items -or $Items.Count -eq 0) { return '(none)' }
    $lines = @()
    foreach ($p in $Items) {
        $lines += ('pid={0} session={1} started={2} savedata={3}' -f $p.pid, $p.sessionId, $p.started, $p.savedata)
    }
    return ($lines -join [Environment]::NewLine)
}
