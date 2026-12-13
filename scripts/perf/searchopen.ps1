Add-Type @"
using System; using System.Runtime.InteropServices;
public static class K { [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static void Key(byte k) { keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); }
  public static void Chord(byte m, byte k) { keybd_event(m,0,0,UIntPtr.Zero); keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero); keybd_event(m,0,2,UIntPtr.Zero); } }
"@
for ($i = 0; $i -lt 10; $i++) { [K]::Chord(0x11,0xC0); Start-Sleep -Milliseconds 600; [K]::Key(0x53); Start-Sleep -Milliseconds 400; [K]::Key(0x1B); Start-Sleep -Milliseconds 200; [K]::Key(0x1B); Start-Sleep -Milliseconds 400 }
"searchopen=done"
