<#
.SYNOPSIS
  Hands-off demo of a Fanatec Podium DD1: lights, display, turns and vibration.
.EXAMPLE
  .\demo.ps1          run the demo
  .\demo.ps1 -Check   check the wheel is found, no force
  .\demo.ps1 -Leds    lights and display only, no force
  .\demo.ps1 -Sim     test the controller on simulated wheels, no hardware needed
#>
param([switch]$Check, [switch]$Leds, [switch]$Sim)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Add-Type -Path (Get-ChildItem "$PSScriptRoot\Settings.cs", "$PSScriptRoot\src\*.cs").FullName

if ($Sim) { exit [int](-not [SimWheel]::TestAll()) }

if (-not $Check -and -not $Leds) {
    Clear-Host
    Write-Host "`n  FANATEC PODIUM DD1`n"
    Write-Host '  Press Enter to start (Ctrl+C to stop) ' -NoNewline
    [Console]::ReadLine() | Out-Null
    Write-Host
}

# The wheel shows up as several devices: COL01 is the steering input and display, COL03 the rim lights.
function Find-Wheel($collection) {
    Get-PnpDevice -PresentOnly |
        Where-Object InstanceId -match "^HID.VID_0EB7&PID_$([Settings]::ProductId)&$collection" |
        Select-Object -First 1 |
        ForEach-Object { '\\?\' + $_.InstanceId.Replace('\', '#') + '#{4d1e55b2-f16f-11cf-88cb-001111000030}' }
}
$wheel = Find-Wheel 'COL01'
$lights = Find-Wheel 'COL03'
if (-not $wheel -or -not $lights) { Write-Host 'Wheel not found: is it on and plugged in?'; exit 1 }

if ($Leds) { $ok = [Demo]::LightsOnly($wheel, $lights) }
else { $ok = [Demo]::Real("$PSScriptRoot\SDL2.dll", $wheel, $lights, $Check) }
exit [int](-not $ok)
