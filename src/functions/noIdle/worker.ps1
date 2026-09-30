param(
    [Parameter(Mandatory=$true)][string]$ConfigJson,
    [switch]$ValidateOnly
)
$ErrorActionPreference = 'Stop'
try {
    $config = $ConfigJson | ConvertFrom-Json
    # Add-Type uses the .NET compiler shipped with Windows, not Visual Studio.
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NoIdleCursor {
    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X; public int Y; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
}
'@
    if ($ValidateOnly) { Write-Output 'No Idle Windows backend ready'; exit 0 }
    [void][NoIdleCursor]::SetThreadDpiAwarenessContext([IntPtr](-4))
    $parent = Get-Process -Id $config.parentPid -ErrorAction Stop
    if ($parent.HasExited) { exit 0 }
    if (-not [NoIdleCursor]::SetCursorPos($config.x, $config.y)) { throw 'Cannot move the cursor.' }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $direction = 1
    $paused = $false
    $phaseEnd = $config.activeDuration * 60000
    while (-not $parent.HasExited) {
        $elapsed = $clock.Elapsed.TotalMilliseconds
        if ($config.mode -eq 'timed' -and $elapsed -ge $config.duration * 60000) { break }
        $point = New-Object NoIdleCursor+Point
        if (-not [NoIdleCursor]::GetCursorPos([ref]$point)) { throw 'Cannot read the cursor.' }
        # Preserve manual cancellation, including during interval pauses.
        if ($point.Y -ne $config.y) { break }
        if ($config.mode -eq 'interval' -and $elapsed -ge $phaseEnd) {
            $paused = -not $paused
            if ($paused) {
                $phaseEnd = $elapsed + $config.pauseDuration * 60000
            } else {
                $phaseEnd = $elapsed + $config.activeDuration * 60000
                if (-not [NoIdleCursor]::SetCursorPos($config.x, $config.y)) { throw 'Cannot reset the cursor.' }
                $point.X = $config.x
            }
        }
        if (-not $paused) {
            $nextX = $point.X + $direction * 10
            if ($nextX -gt $config.x + 100 -or $nextX -lt $config.x - 100) {
                $direction *= -1
                $nextX = $point.X + $direction * 10
            }
            if (-not [NoIdleCursor]::SetCursorPos($nextX, $config.y)) { throw 'Cannot move the cursor.' }
        }
        Start-Sleep -Milliseconds 30
    }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
