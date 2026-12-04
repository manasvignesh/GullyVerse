param([int]$Port = 27461)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$exe = Join-Path $root 'Builds/Windows/Phase1E/GullyVerse.exe'
$logs = Join-Path $root 'Logs/Phase1E'
$evidence = Join-Path $root 'Recordings/Phase1E'
$run = Get-Date -Format 'yyyyMMdd-HHmmss'
$processes = @()
New-Item -ItemType Directory -Force $logs,$evidence | Out-Null

function Start-Player($Label, $Mode) {
    $log = Join-Path $logs "$run-$Label.log"
    $flags = @('-logFile', ('"' + $log + '"')) + $Mode
    $player = Start-Process -FilePath $exe -ArgumentList $flags -PassThru -WindowStyle Hidden
    $script:processes += $player
    return @{ Process = $player; Log = $log }
}

function Wait-Player($Player, $Pattern) {
    $until = (Get-Date).AddSeconds(75)
    while ((Get-Date) -lt $until) {
        if ((Test-Path $Player.Log) -and (Select-String -LiteralPath $Player.Log -Pattern $Pattern -Quiet)) { return }
        if ($Player.Process.HasExited) { throw "Player exited. See $($Player.Log)" }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for $Pattern in $($Player.Log)"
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
    Wait-Player $offline 'LAN render roster=0'
    Stop-Process -Id $offline.Process.Id
    $server = Start-Player server @('-batchmode','-nographics','-job-worker-count','2','-gullyServer','-gullyPort',"$Port")
    Wait-Player $server 'LAN listening'
    $hostPlayer = Start-Player client1 ($client + @('-gullyCreate','-gullyRoomFile',('"' + $roomFile + '"')) + (Capture 'four-host' 4))
    Wait-Player $hostPlayer 'LAN client joined'
    $code = (Get-Content -LiteralPath $roomFile -Raw).Trim()
    $join = $client + @('-gullyJoin',$code)
    $client2 = Start-Player client2 ($join + (Capture 'two' 2))
    Wait-Player $client2 'LAN render roster=2'
    $client3 = Start-Player client3 ($join + (Capture 'four-guest3' 4))
    Wait-Player $client3 'LAN client joined'
    $client4 = Start-Player client4 ($join + (Capture 'four-guest4' 4))
    Wait-Player $client4 'LAN render roster=4'
    Wait-Player $hostPlayer 'LAN render roster=4'
    $summary = foreach ($entry in @($offline,$hostPlayer,$client2,$client3,$client4)) {
        Select-String -LiteralPath $entry.Log -Pattern '^LAN (render|client joined)' | ForEach-Object { $_.Line }
    }
    $memory = foreach ($entry in @($server,$hostPlayer,$client2,$client3,$client4)) {
        $p = Get-Process -Id $entry.Process.Id
        '{0} PID {1}: {2:F1} MiB working set, {3:F2} CPU seconds since startup' -f
            (Split-Path $entry.Log -Leaf),$p.Id,($p.WorkingSet64/1MB),$p.CPU
    }
    $summary + $memory | Set-Content (Join-Path $evidence "$run-render-metrics.txt")
    Get-ChildItem -LiteralPath $evidence -Filter "$run-*"
} finally {
    foreach ($p in $processes) {
        if (!$p.HasExited) { Stop-Process -Id $p.Id }
    }
}
