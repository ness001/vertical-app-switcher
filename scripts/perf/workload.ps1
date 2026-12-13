param([string]$Mode, [int]$Count = 15, [int]$Seconds = 20)
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices;
public static class W {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, int d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr h, uint flags);
  public static bool Visible(uint pid) {
    bool v = false;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h)) { var s = new StringBuilder(64); GetWindowText(h, s, 64);
        if (s.ToString() == "Vertical App Switcher") { v = true; return false; } } return true; }, IntPtr.Zero);
    return v;
  }
  public static void Chord(byte m, byte k) { keybd_event(m,0,0,UIntPtr.Zero); keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); keybd_event(m,0,2,UIntPtr.Zero); }
  public static void Key(byte k) { keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); }
  public static void Wheel(int d) { mouse_event(0x0800, 0, 0, d, UIntPtr.Zero); }
}
"@
Add-Type -AssemblyName System.Windows.Forms
$exe = Join-Path (Split-Path (Split-Path $PSScriptRoot)) "bin\dev\win-x64\VerticalAppSwitcher.exe"
$log = Join-Path $env:LOCALAPPDATA "VerticalAppSwitcher\switcher.log"
function App { Get-Process VerticalAppSwitcher -ErrorAction SilentlyContinue | Select-Object -First 1 }
function Pct($v, $q) { $s = @($v | Sort-Object); if ($s.Count -eq 0) { return 0 }; $s[[Math]::Min($s.Count - 1, [int][Math]::Ceiling($q * $s.Count) - 1)] }
function Open([uint32]$id) { $sw = [Diagnostics.Stopwatch]::StartNew(); [W]::Chord(0x11, 0xC0); while (-not [W]::Visible($id) -and $sw.ElapsedMilliseconds -lt 3000) { }; $sw.Elapsed.TotalMilliseconds }
function Hide([uint32]$id) { if ([W]::Visible($id)) { [W]::Key(0x1B) }; $sw = [Diagnostics.Stopwatch]::StartNew(); while ([W]::Visible($id) -and $sw.ElapsedMilliseconds -lt 2000) { Start-Sleep -Milliseconds 20 } }
function Restart([bool]$trace) {
  $p = App
  if ($p) { Start-Process $exe -ArgumentList "--shutdown" -Wait; $p.WaitForExit(10000) | Out-Null }
  if ($trace) { $env:VAS_PERF_TRACE = "1" } else { Remove-Item Env:VAS_PERF_TRACE -ErrorAction SilentlyContinue }
  $t0 = [DateTimeOffset]::Now
  Start-Process $exe -ArgumentList "--background"
  $deadline = (Get-Date).AddSeconds(15)
  while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 50
    foreach ($line in (Get-Content $log -Tail 8)) {
      if ($line -match "Global shortcut registered") {
        $ts = [DateTimeOffset]::Parse($line.Split(" ")[0])
        if ($ts -gt $t0) { "startup_ms={0:F0}" -f ($ts - $t0).TotalMilliseconds; Start-Sleep -Seconds 3; return }
      }
    }
  }
  "startup_ms=timeout"
}
$p = App
switch ($Mode) {
  "restart-trace"  { Restart $true }
  "restart-normal" { Restart $false }
  "idle" {
    Hide ([uint32]$p.Id); $age = ((Get-Date) - $p.StartTime).TotalSeconds; if ($age -lt 45) { Start-Sleep -Seconds ([int](45 - $age)) }; Start-Sleep -Seconds 2
    $c0 = $p.TotalProcessorTime; Start-Sleep -Seconds $Seconds; $p.Refresh()
    "idle_cpu_pct={0:F2}" -f (100 * ($p.TotalProcessorTime - $c0).TotalMilliseconds / ($Seconds * 1000))
  }
  "open" {
    $id = [uint32]$p.Id; Hide $id
    [void](Open $id); Start-Sleep -Milliseconds 400; Hide $id; Start-Sleep -Milliseconds 300
    $s = @(); $c0 = $p.TotalProcessorTime
    for ($i = 0; $i -lt $Count; $i++) { $s += Open $id; Start-Sleep -Milliseconds 300; Hide $id; Start-Sleep -Milliseconds 300 }
    $p.Refresh()
    "open_p50={0:F0}" -f (Pct $s 0.5); "open_p95={0:F0}" -f (Pct $s 0.95); "open_max={0:F0}" -f (Pct $s 1.0)
    "open_cpu_ms_per_open={0:F0}" -f (($p.TotalProcessorTime - $c0).TotalMilliseconds / $Count)
  }
  "growth" {
    $id = [uint32]$p.Id; Hide $id
    for ($i = 0; $i -lt 3; $i++) { [void](Open $id); Start-Sleep -Milliseconds 200; Hide $id }
    Start-Sleep -Seconds 2; $p.Refresh()
    $pb0 = $p.PrivateMemorySize64; $h0 = $p.HandleCount; $g0 = [W]::GetGuiResources($p.Handle, 0); $u0 = [W]::GetGuiResources($p.Handle, 1)
    for ($i = 0; $i -lt $Count; $i++) { [void](Open $id); Start-Sleep -Milliseconds 150; Hide $id; Start-Sleep -Milliseconds 100 }
    Start-Sleep -Seconds 3; $p.Refresh()
    "growth_opens=$Count"
    "growth_private_mb={0:F1}" -f (($p.PrivateMemorySize64 - $pb0) / 1MB)
    "growth_handles={0}" -f ($p.HandleCount - $h0)
    "growth_gdi={0}" -f ([W]::GetGuiResources($p.Handle, 0) - $g0)
    "growth_user={0}" -f ([W]::GetGuiResources($p.Handle, 1) - $u0)
    "private_mb={0:F1}" -f ($p.PrivateMemorySize64 / 1MB)
  }
  "search" {
    $id = [uint32]$p.Id; Hide $id
    [void](Open $id); Start-Sleep -Milliseconds 800
    "search_visible_open=" + [W]::Visible($id)
    [W]::Key(0x53); Start-Sleep -Milliseconds 400
    foreach ($k in 0x45, 0x58, 0x45, 0x08, 0x08, 0x08, 0x43, 0x08) { [W]::Key($k); Start-Sleep -Milliseconds 200 }
    "search_visible_end=" + [W]::Visible($id)
    Hide $id; Start-Sleep -Milliseconds 300
  }
  "interact" {
    $id = [uint32]$p.Id; Hide $id
    $wa = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    [W]::SetCursorPos([int]($wa.Left + $wa.Width / 2), [int]($wa.Top + $wa.Height / 2)) | Out-Null
    [void](Open $id); Start-Sleep -Milliseconds 800
    for ($i = 0; $i -lt 25; $i++) { [W]::Key(0x27); Start-Sleep -Milliseconds 120 }   # Right: tabs
    for ($i = 0; $i -lt 40; $i++) { [W]::Key(0x28); Start-Sleep -Milliseconds 80 }    # Down: rows
    for ($i = 0; $i -lt 20; $i++) { [W]::Key(0x26); Start-Sleep -Milliseconds 80 }    # Up: rows
    for ($i = 0; $i -lt 20; $i++) { [W]::Key(0x28) }                                  # held-key burst
    Start-Sleep -Milliseconds 600
    for ($i = 0; $i -lt 20; $i++) { [W]::Wheel(-120); Start-Sleep -Milliseconds 80 }  # scrolling
    [W]::Key(0x53); Start-Sleep -Milliseconds 300                                     # S: open search
    foreach ($k in 0x45, 0x58, 0x45) { [W]::Key($k); Start-Sleep -Milliseconds 150 }  # type "exe"
    for ($i = 0; $i -lt 3; $i++) { [W]::Key(0x08); Start-Sleep -Milliseconds 150 }   # Backspace
    Start-Sleep -Milliseconds 300; Hide $id; Start-Sleep -Seconds 4                   # hidden polls
    "interact=done"
  }
}
