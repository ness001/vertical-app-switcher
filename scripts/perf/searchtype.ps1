Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices;
public static class S {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr p, EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static IntPtr Top(uint pid) { IntPtr f = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h)) { var s = new StringBuilder(64); GetWindowText(h, s, 64);
        if (s.ToString() == "Vertical App Switcher") { f = h; return false; } } return true; }, IntPtr.Zero); return f; }
  public static IntPtr Edit(IntPtr parent) { IntPtr f = IntPtr.Zero;
    EnumChildWindows(parent, (h, l) => { var c = new StringBuilder(128); GetClassName(h, c, 128);
      if (c.ToString().ToUpperInvariant().Contains("EDIT")) { f = h; return false; } return true; }, IntPtr.Zero); return f; }
  public static void Key(byte k) { keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); }
  public static void Chord(byte m, byte k) { keybd_event(m,0,0,UIntPtr.Zero); keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); keybd_event(m,0,2,UIntPtr.Zero); }
}
"@
$p = Get-Process VerticalAppSwitcher -ErrorAction SilentlyContinue
if (-not $p) { "no running instance"; exit 2 }
"trace env check: started $($p.StartTime)"
for ($run = 0; $run -lt 5; $run++) {
  [S]::Chord(0x11, 0xC0)
  $h = [IntPtr]::Zero; for ($i = 0; $i -lt 30 -and $h -eq [IntPtr]::Zero; $i++) { Start-Sleep -Milliseconds 100; $h = [S]::Top([uint32]$p.Id) }
  if ($h -eq [IntPtr]::Zero) { "run $run : switcher did not open"; continue }
  Start-Sleep -Milliseconds 300
  [S]::Key(0x53); Start-Sleep -Milliseconds 300
  $e = [S]::Edit($h)
  if ($e -eq [IntPtr]::Zero) { "run $run : no search box found"; [S]::Key(0x1B); continue }
  foreach ($ch in "explorer".ToCharArray()) { [void][S]::SendMessage($e, 0x0102, [IntPtr][int]$ch, [IntPtr]1); Start-Sleep -Milliseconds 60 }
  for ($i = 0; $i -lt 8; $i++) { [void][S]::SendMessage($e, 0x0102, [IntPtr]8, [IntPtr]1); Start-Sleep -Milliseconds 60 }
  $t = New-Object System.Text.StringBuilder 64; [void][S]::GetWindowText($e, $t, 64)
  "run $run : search box text after typing and clearing = '$t'"
  [S]::Key(0x1B); Start-Sleep -Milliseconds 200; [S]::Key(0x1B); Start-Sleep -Milliseconds 400
}
