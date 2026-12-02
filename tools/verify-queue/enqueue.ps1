# ============================================================================
# enqueue.ps1 - write one verification request into the queue.
#
# This script is SHELL ONLY. It does not acquire the Anode lease, does not
# start the game and does not call MCP. It creates a ticket and prints its id.
#
# Example:
#   pwsh -NoProfile -File .\enqueue.ps1 `
#     -Mod RimExodusWaves `
#     -Profile testdataSeam `
#     -RequiredMarker '\[RimExodus\.Compat\] neighbour layers' `
#     -TimeoutSec 900
# ============================================================================

[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Mod,
    [string]$ModSource = '',
    [Parameter(Mandatory=$true)][string]$Profile,
    [string]$SavedataFolder = '',
    [string]$DeployedModDir = '',
    [string]$QueueRoot = '',
    [string[]]$LaunchArg = @(),
    [int]$TimeoutSec = 900,
    [int]$StartupTimeoutSec = 420,
    [int]$LaunchTimeoutSec = 180,
    [int]$HoldAfterMarkerSec = 15,
    [int[]]$ScreenshotAt = @(30, 90, 180),
    [string[]]$RequiredMarker = @(),
    [string[]]$ForbiddenMarker = @(),
    [string]$FailOnPattern = '',
    [switch]$NoAutostart,
    [switch]$AllowInactiveMod,
    [string]$RequestedBy = '',
    [string]$Note = '',
    [switch]$Quiet
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Fail-Enqueue {
    param([int]$Code, [string]$Message)
    [Console]::Error.WriteLine($Message)
    exit $Code
}

try {
    if ([string]::IsNullOrWhiteSpace($QueueRoot)) { $QueueRoot = Get-DefaultQueueRoot }
    if ([string]::IsNullOrWhiteSpace($RequestedBy)) {
        $RequestedBy = if ($env:DSH_SESSION_ID) { [string]$env:DSH_SESSION_ID } else { "$env:USERNAME@$env:COMPUTERNAME" }
    }

    $labRoot = Get-LabRoot
    $modSourcePath = if ([string]::IsNullOrWhiteSpace($ModSource)) {
        Join-Path (Join-Path $labRoot 'src') $Mod
    } else { $ModSource }
    if (-not [System.IO.Path]::IsPathRooted($modSourcePath)) { $modSourcePath = Join-Path $labRoot $modSourcePath }
    $modSourcePath = [System.IO.Path]::GetFullPath($modSourcePath)

    $profilePath = Resolve-ProfilePath -LabRoot $labRoot -Profile $Profile
    if ([string]::IsNullOrWhiteSpace($SavedataFolder)) { $SavedataFolder = $profilePath }
    $savedataFolderPath = [System.IO.Path]::GetFullPath($SavedataFolder)

    $gameRoot = Get-DefaultGameRoot
    $deployedPath = if ([string]::IsNullOrWhiteSpace($DeployedModDir)) {
        Join-Path (Join-Path $gameRoot 'Mods') $Mod
    } else { $DeployedModDir }
    $deployedPath = [System.IO.Path]::GetFullPath($deployedPath)

    if (-not (Test-Path -LiteralPath $modSourcePath)) { Fail-Enqueue 2 "ModSource not found: $modSourcePath" }
    if (-not (Test-Path -LiteralPath $profilePath)) { Fail-Enqueue 2 "Profile not found: $profilePath" }
    if (-not (Test-Path -LiteralPath (Join-Path $profilePath 'Config\ModsConfig.xml'))) {
        Fail-Enqueue 2 "ModsConfig.xml not found under profile: $profilePath"
    }
    if ($TimeoutSec -lt 60 -or $TimeoutSec -gt 1500) { Fail-Enqueue 2 "TimeoutSec must be 60..1500 (got $TimeoutSec)" }
    if ($StartupTimeoutSec -lt 30 -or $StartupTimeoutSec -gt 1200) { Fail-Enqueue 2 "StartupTimeoutSec must be 30..1200" }
    if ($LaunchTimeoutSec -lt 30 -or $LaunchTimeoutSec -gt 600) { Fail-Enqueue 2 "LaunchTimeoutSec must be 30..600" }
    if ($HoldAfterMarkerSec -lt 0 -or $HoldAfterMarkerSec -gt 300) { Fail-Enqueue 2 "HoldAfterMarkerSec must be 0..300" }

    $packageId = Get-PackageId -ModDir $modSourcePath
    if ([string]::IsNullOrWhiteSpace($packageId)) { Fail-Enqueue 2 "packageId missing in $modSourcePath\About\About.xml" }

    $activeMods = @(Get-ActiveModIds -Profile $profilePath)
    $isActive = @($activeMods | Where-Object { $_.Trim() -ieq $packageId.Trim() }).Count -gt 0
    if (-not $isActive -and -not $AllowInactiveMod) {
        Fail-Enqueue 2 "packageId '$packageId' is not in $profilePath\Config\ModsConfig.xml activeMods. Add it or pass -AllowInactiveMod."
    }

    $markers = @()
    $i = 0
    foreach ($pattern in @($RequiredMarker)) {
        if ([string]::IsNullOrWhiteSpace($pattern)) { continue }
        $i++
        $markers += [pscustomobject]@{ id = "req-$i"; pattern = $pattern; kind = 'required'; timeoutSec = $StartupTimeoutSec }
    }
    $i = 0
    foreach ($pattern in @($ForbiddenMarker)) {
        if ([string]::IsNullOrWhiteSpace($pattern)) { continue }
        $i++
        $markers += [pscustomobject]@{ id = "forb-$i"; pattern = $pattern; kind = 'forbidden'; timeoutSec = 0 }
    }

    $launchArgs = @("-savedatafolder=$savedataFolderPath")
    foreach ($a in @($LaunchArg)) {
        if (-not [string]::IsNullOrWhiteSpace($a)) { $launchArgs += [string]$a }
    }

    $ticket = New-TicketId -Mod $Mod
    $createdAt = Get-Date -Format o
    $request = [pscustomobject]@{
        schemaVersion       = 1
        ticket              = $ticket
        createdAt           = $createdAt
        requestedBy         = $RequestedBy
        note                = $Note
        mod                 = $Mod
        packageId           = $packageId
        modSource           = $modSourcePath
        deployedModDir      = $deployedPath
        profile             = $profilePath
        savedataFolder      = $savedataFolderPath
        gameRoot            = $gameRoot
        gameAppId           = 294100
        launchArgs          = $launchArgs
        requiresAutostart   = (-not $NoAutostart)
        timeoutSec          = $TimeoutSec
        startupTimeoutSec   = $StartupTimeoutSec
        launchTimeoutSec    = $LaunchTimeoutSec
        holdAfterMarkerSec  = $HoldAfterMarkerSec
        screenshotAt        = @($ScreenshotAt)
        markers             = @($markers)
        failOnPattern       = $FailOnPattern
        seatSession         = (Get-DefaultSeatSession)
        queueRoot           = $QueueRoot
    }

    Initialize-QueueDirs -QueueRoot $QueueRoot
    $runDir = Get-RunDirPath -Ticket $ticket
    if (-not (Test-Path -LiteralPath $runDir)) { New-Item -ItemType Directory -Path $runDir -Force | Out-Null }
    Write-JsonAtomic -Path (Join-Path $runDir 'request.json') -Object $request

    $state = [pscustomobject]@{
        ticket    = $ticket
        state     = 'queued'
        owner     = $null
        createdAt = $createdAt
        updatedAt = $createdAt
        attempt   = 1
    }
    Write-JsonAtomic -Path (Join-Path $runDir 'state.json') -Object $state
    Write-Phase -RunDir $runDir -Name 'ENQUEUE' -Message ("mod=$Mod profile=$profilePath by=$RequestedBy")

    # Atomic create: never overwrite an existing ticket file.
    $pendingDir = Join-Path $QueueRoot 'pending'
    $pendingPath = Join-Path $pendingDir ($ticket + '.json')
    $tmp = Join-Path $pendingDir ('.tmp-' + [guid]::NewGuid().ToString('N') + '.json')
    [System.IO.File]::WriteAllText($tmp, ($request | ConvertTo-Json -Depth 14), $script:Utf8NoBom)
    try {
        [System.IO.File]::Move($tmp, $pendingPath)
    } catch {
        Fail-Enqueue 3 "Could not create ticket file (collision or IO error): $pendingPath"
    }

    $active = @(Get-ActiveTickets -QueueRoot $QueueRoot)
    $position = 1
    foreach ($t in $active) {
        if ([string]::CompareOrdinal($t.Id, $ticket) -lt 0) { $position++ }
    }

    if ($Quiet) {
        Write-Output $ticket
    } else {
        Write-Output ("TICKET={0}" -f $ticket)
        Write-Output ("POSITION={0}" -f $position)
        Write-Output ("RUN_DIR={0}" -f $runDir)
        Write-Output ("PROFILE={0}" -f $profilePath)
        Write-Output ("PACKAGE_ID={0}" -f $packageId)
        Write-Output ("REQUIRED_MARKERS={0}" -f (@($RequiredMarker).Count))
        Write-Output ("TIMEOUT_SEC={0}" -f $TimeoutSec)
    }
    exit 0
} catch {
    [Console]::Error.WriteLine("enqueue.ps1 failed: " + $_.Exception.Message)
    exit 17
}
