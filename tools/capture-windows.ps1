param([string]$out, [string]$titleLike = "", [string]$method = "print", [string]$processName = "ADempiere.Client.WinForms")
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class WinCap {
    public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    public struct RECT { public int Left, Top, Right, Bottom; }
    public static bool MakeDpiAware() {
        try { return SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { return false; }
    }
}
"@
[void][WinCap]::MakeDpiAware()

$targets = @(Get-Process $processName -ErrorAction SilentlyContinue | ForEach-Object { $_.Id })
$found = New-Object System.Collections.ArrayList
$cb = [WinCap+EnumProc]{ param($h,$l)
    $pid2 = 0; [void][WinCap]::GetWindowThreadProcessId($h, [ref]$pid2)
    if ($targets -contains $pid2 -and [WinCap]::IsWindowVisible($h)) {
        $sb = New-Object System.Text.StringBuilder 512
        [void][WinCap]::GetWindowText($h, $sb, 512)
        $t = $sb.ToString()
        if ($t.Length -gt 0 -and ($titleLike -eq "" -or $t -like "*$titleLike*")) { [void]$found.Add(@($h, $t)) }
    }
    return $true
}
[void][WinCap]::EnumWindows($cb, [IntPtr]::Zero)

$i = 0
foreach ($f in $found) {
    $i++
    $hwnd = [IntPtr]$f[0]
    [void][WinCap]::SetForegroundWindow($hwnd)
    Start-Sleep -Milliseconds 600
    $r = New-Object WinCap+RECT
    [void][WinCap]::GetWindowRect($hwnd, [ref]$r)
    $w = $r.Right - $r.Left; $h = $r.Bottom - $r.Top
    if ($w -le 0 -or $h -le 0) { continue }
    $name = ($f[1] -replace '[^A-Za-z0-9]+','_')
    $path = Join-Path $out ("win_{0:D2}_{1}.png" -f $i, $name)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    if ($method -eq "screen") {
        #	Copy the desktop pixels (works for toolkits whose PrintWindow leaves the client area blank, e.g. Skia-rendered windows).
        [void][WinCap]::SetForegroundWindow($hwnd)
        Start-Sleep -Milliseconds 400
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen($r.Left, $r.Top, 0, 0, (New-Object System.Drawing.Size $w, $h))
        $g.Dispose()
    }
    else {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $hdc = $g.GetHdc()
        [void][WinCap]::PrintWindow($hwnd, $hdc, 2)
        $g.ReleaseHdc($hdc)
        $g.Dispose()
    }
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "$path  <-  $($f[1])  ($w x $h)"
}
