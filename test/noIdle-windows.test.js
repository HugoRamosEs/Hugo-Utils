const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const workerSource = fs.readFileSync(path.join(__dirname, '../src/functions/noIdle/worker.ps1'), 'utf8');
const nativeSource = workerSource.match(/Add-Type -TypeDefinition @'\r?\n([\s\S]*?)\r?\n'@/)[1];

function runNativeTest(executable, script) {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'hugo-noidle-test-'));
    try {
        const file = path.join(directory, 'check.ps1');
        fs.writeFileSync(file, `$ErrorActionPreference = 'Stop'\nAdd-Type -TypeDefinition @'\n${nativeSource}\n'@\n${script}`);
        const result = spawnSync(executable, ['-NoLogo', '-NoProfile', '-NonInteractive',
            '-ExecutionPolicy', 'Bypass', '-File', file], { encoding: 'utf8', windowsHide: true, timeout: 15000 });
        assert.ifError(result.error);
        assert.equal(result.status, 0, result.stderr || result.stdout);
        return result.stdout.trim();
    } finally {
        fs.rmSync(directory, { recursive: true, force: true });
    }
}

for (const architecture of ['System32', 'SysWOW64']) {
    const executable = path.join(process.env.SystemRoot || 'C:\\Windows', architecture,
        'WindowsPowerShell', 'v1.0', 'powershell.exe');
    test(`Windows backend compiles with correct INPUT layout and pixel mapping (${architecture})`, {
        skip: process.platform !== 'win32' || !fs.existsSync(executable)
    }, () => {
        runNativeTest(executable, `
$expected = if ([IntPtr]::Size -eq 8) { 40 } else { 28 }
if ([Runtime.InteropServices.Marshal]::SizeOf([type][NoIdleCursor+Input]) -ne $expected) { throw 'Invalid INPUT size' }
foreach ($extent in @(1080, 1920, 3840, 7680)) {
    foreach ($origin in @(-1920, 0, 1080)) {
        foreach ($pixel in @(0, 1, 480, ($extent - 1))) {
            $absolute = [NoIdleCursor]::NormalizeCoordinate(($origin + $pixel), $origin, $extent)
            $actual = [Math]::Floor($absolute * $extent / 65536.0)
            if ($actual -ne $pixel) { throw "Pixel mapping failed: $actual != $pixel" }
        }
    }
}
if ([NoIdleCursor]::NormalizeCoordinate(-2000, -1920, 1920) -lt 0) { throw 'Lower bound' }
if ([NoIdleCursor]::NormalizeCoordinate(5000, 0, 1920) -gt 65535) { throw 'Upper bound' }
Write-Output 'Native layout and multi-monitor pixel mapping passed'
`);
    });
}

test('SendInput moves the cursor and updates Windows last-input time', {
    skip: process.platform !== 'win32' || process.env.HUGO_UTILS_TEST_MOUSE_INPUT !== '1'
}, () => {
    // Opt-in: this briefly moves the real cursor by one pixel, then restores it.
    const executable = path.join(process.env.SystemRoot || 'C:\\Windows', 'System32',
        'WindowsPowerShell', 'v1.0', 'powershell.exe');
    const output = runNativeTest(executable, `
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class IdleProbe {
    [StructLayout(LayoutKind.Sequential)]
    public struct LastInput { public uint Size, Time; }
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LastInput input);
    public static uint Read() {
        LastInput input = new LastInput();
        input.Size = (uint)Marshal.SizeOf(typeof(LastInput));
        if (!GetLastInputInfo(ref input)) throw new Exception("Cannot read last input");
        return input.Time;
    }
}
'@
[void][NoIdleCursor]::SetThreadDpiAwarenessContext([IntPtr](-4))
$original = New-Object NoIdleCursor+Point
if (-not [NoIdleCursor]::GetCursorPos([ref]$original)) { throw 'Cannot read cursor' }
$before = [IdleProbe]::Read()
Start-Sleep -Milliseconds 80
try {
    [NoIdleCursor]::MoveMouse(($original.X + 1), $original.Y)
    Start-Sleep -Milliseconds 40
    $after = [IdleProbe]::Read()
    $actual = New-Object NoIdleCursor+Point
    if (-not [NoIdleCursor]::GetCursorPos([ref]$actual)) { throw 'Cannot read moved cursor' }
    if ($actual.X -ne ($original.X + 1) -or $actual.Y -ne $original.Y) { throw 'Unexpected cursor position' }
    if ($before -eq $after) { throw 'Mouse movement did not update Windows input activity' }
    Write-Output "Windows last-input timestamp updated: $before -> $after"
} finally {
    [NoIdleCursor]::MoveMouse($original.X, $original.Y)
}
`);
    assert.match(output, /Windows last-input timestamp updated/);
});
