# Step 11: the hall sandbox exe in the player, three shots of its client area (1920x1080 windowed): the Knight-Marshal
# chosen, mid-switch (click on the Sorcerer plate, about 0.2 s in) and the Sorcerer chosen. Real mouse clicks on the hero plates.
# Closes only the process it started. Run it through Tools\MachineLock.ps1 (one game window at a time).
param([string]$OutDir = 'Logs\hall_checks\sandbox_shots', [int]$Wait = 45, [int]$MidMs = 200,
      [int[]]$KnightAt = @(1037, 1020), [int[]]$SorcererAt = @(1197, 1020))
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $project 'Builds\HeroSelectSandbox\Gravemarch.exe'
$out = Join-Path $project $OutDir
[void][IO.Directory]::CreateDirectory($out)
$log = Join-Path $out 'sandbox_player.log'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class HallWin {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref P p);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  public struct R { public int L, T, Rr, B; } public struct P { public int X, Y; } }
'@
[void][HallWin]::SetProcessDPIAware()
$p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',('"{0}"' -f $log)) -PassThru
try {
    Start-Sleep -Seconds $Wait
    $p.Refresh(); $h = $p.MainWindowHandle
    function Shot([string]$name) {
        $r = New-Object HallWin+R; [void][HallWin]::GetClientRect($h, [ref]$r)
        $o = New-Object HallWin+P; [void][HallWin]::ClientToScreen($h, [ref]$o)
        $bmp = New-Object Drawing.Bitmap ($r.Rr - $r.L), ($r.B - $r.T)
        $g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($o.X, $o.Y, 0, 0, $bmp.Size)
        $bmp.Save((Join-Path $out ($name + '.png'))); $g.Dispose(); $bmp.Dispose()
        Write-Output "captured $name ($($r.Rr - $r.L)x$($r.B - $r.T))"
    }
    # Click at a client point, then park the cursor in the empty top middle of the hall (no hover on any UI).
    function Click([int[]]$at) {
        [void][HallWin]::SetForegroundWindow($h); Start-Sleep -Milliseconds 300
        $o = New-Object HallWin+P; $o.X = $at[0]; $o.Y = $at[1]; [void][HallWin]::ClientToScreen($h, [ref]$o)
        [void][HallWin]::SetCursorPos($o.X, $o.Y); Start-Sleep -Milliseconds 120
        [HallWin]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 40
        [HallWin]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
        $q = New-Object HallWin+P; $q.X = 960; $q.Y = 300; [void][HallWin]::ClientToScreen($h, [ref]$q)
        [void][HallWin]::SetCursorPos($q.X, $q.Y)
    }
    [void][HallWin]::SetForegroundWindow($h); Start-Sleep -Seconds 2
    Click $KnightAt; Start-Sleep -Seconds 3
    Shot 'sandbox_knight'
    Click $SorcererAt; Start-Sleep -Milliseconds $MidMs
    Shot 'sandbox_mid_switch'
    Start-Sleep -Seconds 3
    Shot 'sandbox_sorcerer'
} finally {
    if (!$p.HasExited) { Stop-Process -Id $p.Id }
}
