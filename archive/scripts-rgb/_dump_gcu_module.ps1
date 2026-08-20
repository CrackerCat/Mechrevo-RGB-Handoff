$ErrorActionPreference = 'Stop'
$src = @'
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
public static class ModDump {
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern IntPtr OpenProcess(uint a, bool b, int pid);
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int n, out int r);
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern bool CloseHandle(IntPtr h);
  public static string Dump(string procName, string outPath) {
    var ps = Process.GetProcessesByName(procName);
    if (ps.Length == 0) return "no process";
    var p = ps[0];
    IntPtr h = OpenProcess(0x0410, false, p.Id); // QUERY_INFO|VM_READ
    if (h == IntPtr.Zero) return "OpenProcess fail " + Marshal.GetLastWin32Error();
    try {
      ProcessModule m = null;
      foreach (ProcessModule x in p.Modules) {
        if (x.ModuleName.Equals("GCUService.exe", StringComparison.OrdinalIgnoreCase)) { m = x; break; }
      }
      if (m == null) return "module not found";
      int size = m.ModuleMemorySize;
      byte[] buf = new byte[size];
      int got;
      if (!ReadProcessMemory(h, m.BaseAddress, buf, size, out got))
        return "RPM fail " + Marshal.GetLastWin32Error() + " got=" + got;
      File.WriteAllBytes(outPath, buf);
      return "pid=" + p.Id + " base=" + m.BaseAddress.ToString("X") + " size=" + size + " wrote=" + got;
    } finally { CloseHandle(h); }
  }
}
'@
Add-Type -TypeDefinition $src
$out = 'D:\Mechrevo-RGB-Handoff\GCUService.live.bin'
Write-Host ([ModDump]::Dump('GCUService', $out))
Write-Host ("file={0} len={1}" -f $out, (Get-Item $out).Length)
