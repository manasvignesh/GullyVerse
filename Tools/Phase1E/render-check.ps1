param([int]$Port = 27461, [switch]$Record, [switch]$Validation)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$exe = Join-Path $root $(if ($Validation) { 'Builds/Windows/Phase1E-Validation/GullyVerse.exe' } else { 'Builds/Windows/Phase1E/GullyVerse.exe' })
$logs = Join-Path $root 'Logs/Phase1E'
$evidence = Join-Path $root 'Recordings/Phase1E'
$run = Get-Date -Format 'yyyyMMdd-HHmmss'
$processes = @()
New-Item -ItemType Directory -Force $logs,$evidence | Out-Null

function Start-Player($Label, $Mode) {
    $log = Join-Path $logs "$run-$Label.log"
    $flags = @('-logFile', ('"' + $log + '"')) + $Mode
    if ($Mode -contains '-nographics') {
        $player = Start-Process -FilePath $exe -ArgumentList $flags -PassThru -WindowStyle Hidden
    } else {
        $player = Start-Process -FilePath $exe -ArgumentList $flags -PassThru
    }
    $script:processes += $player
    return @{ Process = $player; Log = $log }
}

function Wait-Player($Player, $Pattern, $Samples = 1) {
    $until = (Get-Date).AddSeconds(75)
    while ((Get-Date) -lt $until) {
        if ((Test-Path $Player.Log) -and @(Select-String -LiteralPath $Player.Log -Pattern $Pattern).Count -ge $Samples) { return }
        if ($Player.Process.HasExited) { throw "Player exited. See $($Player.Log)" }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for $Pattern in $($Player.Log)"
}

function Measure-WorkingSet($Stage, $Entries) {
    foreach ($entry in $Entries) {
        $p = Get-Process -Id $entry.Process.Id
        '{0} {1} PID {2}: {3:F1} MiB working set, {4:F2} CPU seconds since startup' -f
            $Stage,(Split-Path $entry.Log -Leaf),$p.Id,($p.WorkingSet64/1MB),$p.CPU
    }
}

function Measure-Traffic($Server, $Seats) {
    $deadline = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $deadline) {
        $samples = @(Select-String -LiteralPath $Server.Log -Pattern '^LAN metrics ' | Where-Object {
            [regex]::Matches($_.Line, ':tx=').Count -eq $Seats
        })
        if ($samples.Count -ge 2) { return $samples[-2].Line, $samples[-1].Line }
        if ($Server.Process.HasExited) { throw 'Server exited during bandwidth sample' }
        Start-Sleep -Milliseconds 250
    }
    throw "No comparable bandwidth samples for $Seats seats"
}

function Capture($Name, $Roster) {
    $path = Join-Path $evidence "$run-$Name.png"
    return @('-gullyCapture', ('"' + $path + '"'), '-gullyCaptureRoster', "$Roster")
}

$render = @('-screen-width','800','-screen-height','450','-screen-fullscreen','0','-force-d3d11',
    '-job-worker-count','2','-gullyProfile')
$client = $render + @('-gullyObserve','-gullyPort',"$Port")
$roomFile = Join-Path $logs "$run-room.txt"
try {
    $offline = Start-Player offline $render
    Wait-Player $offline 'LAN render roster=0 .* draws=(?!0\.0|unavailable)' 2
    $memory = @(Measure-WorkingSet offline @($offline))
    Stop-Process -Id $offline.Process.Id
    $server = Start-Player server @('-batchmode','-nographics','-job-worker-count','2','-gullyServer','-gullyPort',"$Port")
    Wait-Player $server 'LAN listening'
    $hostPlayer = Start-Player client1 ($client + @('-gullyCreate','-gullyRoomFile',('"' + $roomFile + '"')) + (Capture 'four-host' 4))
    Wait-Player $hostPlayer 'LAN client joined'
    $code = (Get-Content -LiteralPath $roomFile -Raw).Trim()
    $join = $client + @('-gullyJoin',$code)
    $client2 = Start-Player client2 ($join + (Capture 'two' 2))
    Wait-Player $client2 'LAN render roster=2 .* draws=(?!0\.0|unavailable)'
    $memory += Measure-WorkingSet two @($server,$hostPlayer,$client2)
    $traffic = @(Measure-Traffic $server 2)
    $client3 = Start-Player client3 ($join + (Capture 'four-guest3' 4))
    Wait-Player $client3 'LAN client joined'
    $frameFolder = Join-Path $logs "$run-frames"
    $client4Flags = $join + (Capture 'four-guest4' 4)
    if ($Record) { $client4Flags += @('-gullyFrames', ('"' + $frameFolder + '"')) }
    $client4 = Start-Player client4 $client4Flags
    if ($Record) {
        Wait-Player $client4 'LAN client joined'
        $deadline = (Get-Date).AddSeconds(45)
        $lastFrame = Join-Path $frameFolder 'frame-095.png'
        while (!(Test-Path -LiteralPath $lastFrame) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 250 }
        if (!(Test-Path -LiteralPath $lastFrame)) { throw 'Unity did not finish capturing frames' }
        Start-Sleep -Milliseconds 500
        & ffmpeg -hide_banner -loglevel error -framerate 12 -i (Join-Path $frameFolder 'frame-%03d.png') `
            -an -c:v libx264 -preset ultrafast -crf 22 -pix_fmt yuv420p `
            (Join-Path $evidence "$run-four-client.mp4")
        if ($LASTEXITCODE -ne 0) { throw 'Window recording failed' }
    }
    Wait-Player $client4 'LAN render roster=4 .* draws=(?!0\.0|unavailable)'
    Wait-Player $hostPlayer 'LAN render roster=4 .* draws=(?!0\.0|unavailable)'
    $summary = foreach ($entry in @($offline,$hostPlayer,$client2,$client3,$client4)) {
        Select-String -LiteralPath $entry.Log -Pattern '^LAN (render|client joined|client metrics)' | ForEach-Object { $_.Line }
    }
    $memory += Measure-WorkingSet four @($server,$hostPlayer,$client2,$client3,$client4)
    $traffic += Measure-Traffic $server 4
    $summary + $memory + $traffic | Set-Content (Join-Path $evidence "$run-render-metrics.txt")
    Get-ChildItem -LiteralPath $evidence -Filter "$run-*"
} finally {
    foreach ($p in $processes) {
        if (!$p.HasExited) { Stop-Process -Id $p.Id }
    }
}
