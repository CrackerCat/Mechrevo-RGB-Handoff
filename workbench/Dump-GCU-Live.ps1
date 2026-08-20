#Requires -RunAsAdministrator
# Read-only dump of unpacked GCUService.exe (page walk; skip holes).
$ErrorActionPreference = 'Stop'
$src = @'
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

public static class ModDump3 {
  const uint PROCESS_QUERY_INFORMATION = 0x0400;
  const uint PROCESS_VM_READ = 0x0010;
  const uint MEM_COMMIT = 0x1000;

  [StructLayout(LayoutKind.Sequential)]
  struct MEMORY_BASIC_INFORMATION {
    public IntPtr BaseAddress;
    public IntPtr AllocationBase;
    public uint AllocationProtect;
    public UIntPtr RegionSize;
    public uint State;
    public uint Protect;
    public uint Type;
  }

  [DllImport("kernel32.dll", SetLastError=true)]
  static extern IntPtr OpenProcess(uint a, bool b, int pid);
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int n, out int r);
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr addr, out MEMORY_BASIC_INFORMATION m, UIntPtr len);
  [DllImport("kernel32.dll", SetLastError=true)]
  static extern bool CloseHandle(IntPtr h);

  public static string Dump(string outPath) {
    var ps = Process.GetProcessesByName("GCUService");
    if (ps.Length == 0) return "GCUService not running";
    var p = ps[0];
    IntPtr h = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, false, p.Id);
    if (h == IntPtr.Zero) return "OpenProcess fail " + Marshal.GetLastWin32Error();
    try {
      ProcessModule m = null;
      foreach (ProcessModule x in p.Modules) {
        if (x.ModuleName.Equals("GCUService.exe", StringComparison.OrdinalIgnoreCase)) { m = x; break; }
      }
      if (m == null) return "module not found";
      long baseAddr = m.BaseAddress.ToInt64();
      int size = m.ModuleMemorySize;
      byte[] img = new byte[size];
      int ok = 0, hole = 0;
      long end = baseAddr + size;
      long cur = baseAddr;
      var mbiSize = (UIntPtr)Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION));
      while (cur < end) {
        MEMORY_BASIC_INFORMATION mbi;
        if (VirtualQueryEx(h, new IntPtr(cur), out mbi, mbiSize) == IntPtr.Zero)
          return "VQE fail " + Marshal.GetLastWin32Error();
        long region = (long)mbi.RegionSize.ToUInt64();
        long rbase = mbi.BaseAddress.ToInt64();
        long rend = Math.Min(rbase + region, end);
        int off = (int)(Math.Max(rbase, baseAddr) - baseAddr);
        int n = (int)(rend - Math.Max(rbase, baseAddr));
        if (n <= 0) { cur = rend; continue; }
        if (mbi.State == MEM_COMMIT) {
          byte[] buf = new byte[n];
          int got;
          if (ReadProcessMemory(h, new IntPtr(baseAddr + off), buf, n, out got) && got > 0) {
            Buffer.BlockCopy(buf, 0, img, off, got);
            ok += got;
            if (got < n) hole += (n - got);
          } else {
            hole += n;
          }
        } else {
          hole += n;
        }
        cur = rend;
      }
      File.WriteAllBytes(outPath, img);
      bool mz = img.Length >= 2 && img[0] == (byte)'M' && img[1] == (byte)'Z';
      return "ok pid=" + p.Id + " size=" + size + " read=" + ok + " hole=" + hole + " mz=" + mz;
    } finally { CloseHandle(h); }
  }
}
'@
Add-Type -TypeDefinition $src
$out = Join-Path $PSScriptRoot 'GCUService.live.bin'
Write-Host ([ModDump3]::Dump($out))
Write-Host $out
