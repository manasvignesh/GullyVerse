param([switch]$Smoke,[int]$Port=27461,[string]$BindAddress='127.0.0.1')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$exe = Join-Path $root 'Builds/Windows/Phase1E-Validation/GullyVerse.exe'
$logs = Join-Path $root 'Logs/Phase1E-Validation/Hosted'
if (!(Test-Path -LiteralPath $exe)) { throw "Build Validation Windows in Unity first. Expected $exe" }
New-Item -ItemType Directory -Force $logs | Out-Null

function Start-LanServer($Address,$ListenPort) {
    $stem = '{0}-{1}' -f (Get-Date -Format 'yyyyMMdd-HHmmss'),[guid]::NewGuid().ToString('N').Substring(0,8)
    $log = Join-Path $logs "$stem.log"
    $stop = Join-Path $logs "$stem.stop"
    $flags = @('-batchmode','-nographics','-job-worker-count','2','-gullyServer','-gullyBind',$Address,
        '-gullyPort',"$ListenPort",'-gullyStopFile',('"' + $stop + '"'),'-logFile',('"' + $log + '"'))
    $process = Start-Process -FilePath $exe -ArgumentList $flags -WindowStyle Hidden -PassThru
    return @{ Process=$process; Log=$log; Stop=$stop }
}

function Read-LanLog($Server) {
    if (Test-Path -LiteralPath $Server.Log) { Get-Content -LiteralPath $Server.Log -Tail 180 }
}

function Stop-LanServer($Server) {
    if ($Server -and !$Server.Process.HasExited) { Set-Content -LiteralPath $Server.Stop -Value 'stop' }
}

if ($Smoke) {
    $server = Start-LanServer $BindAddress $Port
    try {
        $deadline = (Get-Date).AddSeconds(25)
        do {
            Start-Sleep -Milliseconds 250
            if ($server.Process.HasExited) { throw "Server exited before listening. See $($server.Log)" }
            $ready = Read-LanLog $server | Where-Object { $_ -match '^LAN listening ' }
        } until ($ready -or (Get-Date) -gt $deadline)
        if (!$ready) { throw "Server startup timed out. See $($server.Log)" }
        $probe = New-Object Net.Sockets.TcpClient
        try { $probe.Connect($BindAddress,$Port) } finally { $probe.Dispose() }
        Stop-LanServer $server
        if (!$server.Process.WaitForExit(10000) -or $server.Process.ExitCode -ne 0) { throw "Graceful stop failed. See $($server.Log)" }
        if (!(Read-LanLog $server | Where-Object { $_ -eq 'LAN shutdown complete' })) { throw 'Shutdown marker is missing' }
        $scope = if ([Net.IPAddress]::IsLoopback([Net.IPAddress]::Parse($BindAddress))) { 'loopback' } else { 'private IPv4' }
        Write-Output "PASS launcher accepted a TCP connection on its $scope interface and stopped gracefully."
    } finally { Stop-LanServer $server }
    return
}

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()
$form = New-Object Windows.Forms.Form
$form.Text = 'GullyVerse LAN Server'
$form.ClientSize = New-Object Drawing.Size(540,310)
$form.MinimumSize = New-Object Drawing.Size(540,350)
$form.StartPosition = 'CenterScreen'
$form.Font = New-Object Drawing.Font('Segoe UI',10)
$layout = New-Object Windows.Forms.FlowLayoutPanel
$layout.Dock = 'Fill'
$layout.FlowDirection = 'TopDown'
$layout.WrapContents = $false
$layout.Padding = New-Object Windows.Forms.Padding(18,12,18,12)
$form.Controls.Add($layout)

function Add-Label($Text) {
    $label = New-Object Windows.Forms.Label
    $label.AutoSize = $true
    $label.Text = $Text
    $layout.Controls.Add($label)
    return $label
}

$null = Add-Label 'Server interface'
$interfaces = New-Object Windows.Forms.ComboBox
$interfaces.Width = 470
$interfaces.DropDownStyle = 'DropDownList'
$addresses = @('127.0.0.1')
$null = $interfaces.Items.Add('127.0.0.1 - This PC only')
foreach ($adapter in [Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces()) {
    if ($adapter.OperationalStatus -ne 'Up') { continue }
    foreach ($unicast in $adapter.GetIPProperties().UnicastAddresses) {
        $address = $unicast.Address.ToString()
        if ($unicast.Address.AddressFamily -ne 'InterNetwork' -or $address -notmatch '^(10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)') { continue }
        if ($addresses -contains $address) { continue }
        $addresses += $address
        $null = $interfaces.Items.Add("$address - $($adapter.Name)")
    }
}
$interfaces.SelectedIndex = 0
$layout.Controls.Add($interfaces)
$null = Add-Label 'TCP port'
$portBox = New-Object Windows.Forms.NumericUpDown
$portBox.Maximum = 65535
$portBox.Minimum = 1
$portBox.Value = [Math]::Min(65535,[Math]::Max(1,$Port))
$layout.Controls.Add($portBox)
$buttons = New-Object Windows.Forms.FlowLayoutPanel
$buttons.Width = 480
$buttons.Height = 48
$layout.Controls.Add($buttons)

function Add-Action($Text) {
    $button = New-Object Windows.Forms.Button
    $button.Text = $Text
    $button.Size = New-Object Drawing.Size(132,36)
    $buttons.Controls.Add($button)
    return $button
}

$start = Add-Action 'Start server'
$stop = Add-Action 'Stop server'
$viewLogs = Add-Action 'Open log'
$stop.Enabled = $false
$viewLogs.Enabled = $false
$endpoint = Add-Label 'Server stopped'
$players = Add-Label 'Connected players 0 / 4'
$null = Add-Label 'Keep this room on a trusted local network.'
$session = @{ Server=$null; Address=''; Stopping=$false; Closing=$false; Log=$null }
$timer = New-Object Windows.Forms.Timer
$timer.Interval = 750

$start.Add_Click({
    try {
        $address = $addresses[$interfaces.SelectedIndex]
        $session.Address = '{0}:{1}' -f $address,$portBox.Value
        $session.Server = Start-LanServer $address ([int]$portBox.Value)
        $session.Log = $session.Server.Log
        $endpoint.Text = "Starting $($session.Address)"
        $start.Enabled = $interfaces.Enabled = $portBox.Enabled = $false
        $stop.Enabled = $true
    } catch { $endpoint.Text = $_.Exception.Message }
})
$stop.Add_Click({
    try {
        Stop-LanServer $session.Server
        $session.Stopping = $true
        $stop.Enabled = $false
        $endpoint.Text = 'Stopping server...'
    } catch { $endpoint.Text = $_.Exception.Message }
})
$viewLogs.Add_Click({
    if ($session.Log -and (Test-Path -LiteralPath $session.Log)) {
        Start-Process -FilePath notepad.exe -ArgumentList ('"' + $session.Log + '"')
    }
})
$timer.Add_Tick({
    if ($session.Log) { $viewLogs.Enabled = Test-Path -LiteralPath $session.Log }
    if (!$session.Server) { return }
    if ($session.Server.Process.HasExited) {
        $code = $session.Server.Process.ExitCode
        $endpoint.Text = if ($code -eq 0) { 'Server stopped' } else { "Server stopped with exit code $code. Open log." }
        $players.Text = 'Connected players 0 / 4'
        $session.Server = $null
        $session.Stopping = $false
        $start.Enabled = $interfaces.Enabled = $portBox.Enabled = $true
        $stop.Enabled = $false
        if ($session.Closing) { $form.Close() }
        return
    }
    if ($session.Stopping) { return }
    $status = Read-LanLog $session.Server | Where-Object { $_ -match '^LAN status online=' } | Select-Object -Last 1
    if ($status -match 'online=(\d+) reserved=(\d+)') {
        $players.Text = "Connected players $($Matches[1]) / 4  ($($Matches[2]) reconnecting)"
        $endpoint.Text = "Listening on $($session.Address)"
    }
})
$form.Add_FormClosing({
    param($sender,$eventArgs)
    if ($session.Server -and !$session.Server.Process.HasExited) {
        $eventArgs.Cancel = $true
        Stop-LanServer $session.Server
        $session.Closing = $session.Stopping = $true
        $endpoint.Text = 'Stopping server...'
    }
})
$timer.Start()
[void]$form.ShowDialog()
$timer.Dispose()
$form.Dispose()
