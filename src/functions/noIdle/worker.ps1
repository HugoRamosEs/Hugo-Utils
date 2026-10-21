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
using System.ComponentModel;
using System.Runtime.InteropServices;
public static class NoIdleCursor {
    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X; public int Y; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point point);
    // MOUSEINPUT is the largest INPUT union member. Natural alignment gives
    // INPUT its required 28-byte (x86) / 40-byte (x64 and ARM64) layout.
    [StructLayout(LayoutKind.Sequential)]
    public struct MouseInput {
        public int Dx, Dy;
        public uint MouseData, Flags, Time;
        public UIntPtr ExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct Input { public uint Type; public MouseInput Mouse; }
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    public static int NormalizeCoordinate(int coordinate, int origin, int extent) {
        if (extent <= 0) throw new ArgumentOutOfRangeException("extent");
        // Aim at the pixel centre so GetCursorPos returns the exact target Y;
        // rounding to a neighbouring row would trigger manual cancellation.
        long pixel = Math.Max(0L, Math.Min((long)extent - 1, (long)coordinate - origin));
        return (int)Math.Min(65535L, ((pixel * 2 + 1) * 65536) / (extent * 2L));
    }

    public static void MoveMouse(int x, int y) {
        Input input = new Input();
        input.Type = 0; // INPUT_MOUSE
        input.Mouse.Dx = NormalizeCoordinate(x, GetSystemMetrics(76), GetSystemMetrics(78));
        input.Mouse.Dy = NormalizeCoordinate(y, GetSystemMetrics(77), GetSystemMetrics(79));
        input.Mouse.Flags = 0x0001 | 0x8000 | 0x4000; // MOVE | ABSOLUTE | VIRTUALDESK
        // SetCursorPos only repositions the cursor. SendInput restores the
        // Windows input events used by RobotJS, including their system timestamp.
        if (SendInput(1, new Input[] { input }, Marshal.SizeOf(typeof(Input))) != 1) {
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                "Windows rejected mouse input (possibly an elevated window or a locked session).");
        }
    }
}
'@
    if ($ValidateOnly) { Write-Output 'No Idle Windows backend ready'; exit 0 }
    [void][NoIdleCursor]::SetThreadDpiAwarenessContext([IntPtr](-4))
    $parent = Get-Process -Id $config.parentPid -ErrorAction Stop
    if ($parent.HasExited) { exit 0 }
    [NoIdleCursor]::MoveMouse($config.x, $config.y)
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
                [NoIdleCursor]::MoveMouse($config.x, $config.y)
                $point.X = $config.x
            }
        }
        if (-not $paused) {
            $nextX = $point.X + $direction * 10
            if ($nextX -gt $config.x + 100 -or $nextX -lt $config.x - 100) {
                $direction *= -1
                $nextX = $point.X + $direction * 10
            }
            [NoIdleCursor]::MoveMouse($nextX, $config.y)
        }
        Start-Sleep -Milliseconds 30
    }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
