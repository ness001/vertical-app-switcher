param([int]$Runs = 15, [int]$IdleSeconds = 0)
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices;
public static class W {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static bool Visible(uint pid) {
    bool v = false;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h)) { var s = new StringBuilder(64); GetWindowText(h, s, 64);
        if (s.ToString() == "Vertical App Switcher") { v = true; return false; } } return true; }, IntPtr.Zero);
    return v;
  }
  public static void Chord(byte m, byte k) { keybd_event(m,0,0,UIntPtr.Zero); keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); keybd_event(m,0,2,UIntPtr.Zero); }
  public static void Key(byte k) { keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); }
}
"@
$proc = Get-Process VerticalAppSwitcher -ErrorAction SilentlyContinue
if (-not $proc) { "no running instance"; exit 2 }
$pid32 = [uint32]$proc.Id
if ([W]::Visible($pid32)) { [W]::Key(0x1B); Start-Sleep -Milliseconds 400 }
if ($IdleSeconds -gt 0) {
  $c0 = $proc.TotalProcessorTime; Start-Sleep -Seconds $IdleSeconds; $proc.Refresh()
  $ms = ($proc.TotalProcessorTime - $c0).TotalMilliseconds
  "idle {0}s (switcher hidden): CPU={1:N0} ms ({2:N1}% of one core)" -f $IdleSeconds, $ms, (100 * $ms / ($IdleSeconds * 1000))
}
if ($Runs -le 0) { exit 0 }
[W]::Chord(0x11, 0xC0); Start-Sleep -Milliseconds 600; [W]::Key(0x1B); Start-Sleep -Milliseconds 400
$cpu0 = $proc.TotalProcessorTime; $samples = @(); $timeouts = 0
for ($i = 0; $i -lt $Runs; $i++) {
  $sw = [Diagnostics.Stopwatch]::StartNew()
  [W]::Chord(0x11, 0xC0)
  while (-not [W]::Visible($pid32) -and $sw.ElapsedMilliseconds -lt 3000) { }
  if ($sw.ElapsedMilliseconds -ge 3000) { $timeouts++ } else { $samples += $sw.Elapsed.TotalMilliseconds }
  Start-Sleep -Milliseconds 400; [W]::Key(0x1B); Start-Sleep -Milliseconds 400
}
$s = $samples | Sort-Object
function P($q) { $s[[Math]::Min($s.Count - 1, [int][Math]::Ceiling($q * $s.Count) - 1)] }
$proc.Refresh()
"open runs={0} timeouts={1}  p50={2:N0} ms  p95={3:N0} ms  max={4:N0} ms" -f $samples.Count, $timeouts, (P 0.5), (P 0.95), $s[-1]
"all: " + (($samples | ForEach-Object { "{0:N0}" -f $_ }) -join " ")
"CPU during runs={0:N0} ms  WorkingSet={1:N1} MB  PrivateBytes={2:N1} MB" -f ($proc.TotalProcessorTime - $cpu0).TotalMilliseconds, ($proc.WorkingSet64/1MB), ($proc.PrivateMemorySize64/1MB)
