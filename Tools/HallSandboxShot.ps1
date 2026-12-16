# Step 11: opens the hall sandbox exe (windowed 1920x1080), waits, captures the screen, closes the process it started.
param([string]$Out = 'Logs\hall_checks\sandbox_open.png', [int]$Wait = 45)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $project 'Builds\HeroSelectSandbox\Gravemarch.exe'
$log = Join-Path $project 'Logs\hall_checks\sandbox_player.log'
$p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',('"{0}"' -f $log)) -PassThru
Start-Sleep -Seconds $Wait
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W { [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r); public struct R { public int L, T, Rr, B; } }
'@
$p.Refresh(); $h = $p.MainWindowHandle
[void][W]::SetForegroundWindow($h); Start-Sleep -Seconds 2
$r = New-Object W+R; [void][W]::GetWindowRect($h, [ref]$r)
$bmp = New-Object Drawing.Bitmap ($r.Rr - $r.L), ($r.B - $r.T)
$g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($r.L, $r.T, 0, 0, $bmp.Size)
$bmp.Save((Join-Path $project $Out)); $g.Dispose(); $bmp.Dispose()
Stop-Process -Id $p.Id
Write-Output "captured $Out"
