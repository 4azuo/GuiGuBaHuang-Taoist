using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace MOD_nE7UL2.AutoTest
{
    /// <summary>
    /// Performance probe of the autotests (TP-02): the resources of the game process at a moment (RAM, CPU time, disk I/O,
    /// GPU) and of a phase between two moments (CPU %, read / written bytes, frames a second, the peaks sampled during
    /// it). In the process: GetProcessMemoryInfo (working set, private bytes; Windows), Process (CPU time), Unity's profiler (heap of the game), the GC
    /// (managed heap of the mods), GetProcessIoCounters (Windows), frames; the GPU load and its memory from nvidia-smi when
    /// the machine has it (else "n/a": a GPU of another brand has no such tool).
    /// </summary>
    public static class PerfProbe
    {
        public class Snap
        {
            public string Name;
            public DateTime At;
            public double WorkingSetMb, PrivateMb, UnityAllocatedMb, UnityReservedMb, ManagedMb, CpuSeconds, ReadMb, WrittenMb, GpuPercent = -1, GpuMemMb = -1;
            public int Frame;
        }

        public class Phase
        {
            public string Name;
            public double Seconds, CpuPercent, ReadMb, WrittenMb, Fps, PeakWorkingSetMb, PeakPrivateMb, PeakGpuPercent = -1, PeakGpuMemMb = -1, StartWorkingSetMb, EndWorkingSetMb;
            public int Samples;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IoCounters
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetProcessIoCounters(IntPtr hProcess, out IoCounters counters);

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryCounters
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage;
        }

        // PROCESS_MEMORY_COUNTERS_EX; Process.WorkingSet64 / PrivateMemorySize64 read 0 in the game (its runtime)
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool K32GetProcessMemoryInfo(IntPtr hProcess, ref MemoryCounters counters, uint cb);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        private const double MB = 1024d * 1024d;

        /// <summary>Working set and private bytes (MB) of the game process (Windows), 0 when unknown.</summary>
        private static (double workingSet, double priv) Memory()
        {
            try
            {
                var m = new MemoryCounters { cb = (uint)Marshal.SizeOf(typeof(MemoryCounters)) };
                if (K32GetProcessMemoryInfo(GetCurrentProcess(), ref m, m.cb))
                    return (m.WorkingSetSize.ToUInt64() / MB, m.PrivateUsage.ToUInt64() / MB);
            }
            catch { }
            return (0, 0);
        }

        /// <summary>The resources now.</summary>
        public static Snap Take(string name)
        {
            var p = Process.GetCurrentProcess();
            p.Refresh();
            var mem = Memory();
            var s = new Snap { Name = name, At = DateTime.Now, WorkingSetMb = mem.workingSet, PrivateMb = mem.priv, CpuSeconds = p.TotalProcessorTime.TotalSeconds };
            try { s.ManagedMb = GC.GetTotalMemory(false) / MB; } catch { }
            try
            {
                s.UnityAllocatedMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / MB;
                s.UnityReservedMb = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / MB;
            }
            catch { }
            try { if (GetProcessIoCounters(p.Handle, out var io)) { s.ReadMb = io.ReadTransferCount / MB; s.WrittenMb = io.WriteTransferCount / MB; } } catch { }
            try { s.Frame = UnityEngine.Time.frameCount; } catch { }
            var gpu = Gpu();
            s.GpuPercent = gpu.percent;
            s.GpuMemMb = gpu.memMb;
            return s;
        }

        private static bool? _hasSmi;

        /// <summary>GPU load (%) and its used memory (MB) from nvidia-smi; -1 when there is none.</summary>
        public static (double percent, double memMb) Gpu()
        {
            if (_hasSmi == false) return (-1, -1);
            try
            {
                var psi = new ProcessStartInfo("nvidia-smi", "--query-gpu=utilization.gpu,memory.used --format=csv,noheader,nounits")
                { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                using (var proc = Process.Start(psi))
                {
                    var line = proc.StandardOutput.ReadLine();
                    proc.WaitForExit(2000);
                    var parts = (line ?? "").Split(',');
                    if (parts.Length >= 2)
                    {
                        _hasSmi = true;
                        return (double.Parse(parts[0].Trim(), CultureInfo.InvariantCulture), double.Parse(parts[1].Trim(), CultureInfo.InvariantCulture));
                    }
                }
            }
            catch { }
            _hasSmi = false;
            return (-1, -1);
        }

        /// <summary>A phase between two moments, with the peaks of the samples taken during it.</summary>
        public static Phase Between(string name, Snap a, Snap b, IEnumerable<Snap> samples = null)
        {
            var all = new List<Snap> { a, b };
            if (samples != null) all.AddRange(samples);
            var secs = Math.Max(0.001, (b.At - a.At).TotalSeconds);
            return new Phase
            {
                Name = name,
                Seconds = secs,
                CpuPercent = (b.CpuSeconds - a.CpuSeconds) / secs / Math.Max(1, Environment.ProcessorCount) * 100d,
                ReadMb = b.ReadMb - a.ReadMb,
                WrittenMb = b.WrittenMb - a.WrittenMb,
                Fps = (b.Frame - a.Frame) / secs,
                PeakWorkingSetMb = all.Max(x => x.WorkingSetMb),
                PeakPrivateMb = all.Max(x => x.PrivateMb),
                PeakGpuPercent = all.Max(x => x.GpuPercent),
                PeakGpuMemMb = all.Max(x => x.GpuMemMb),
                StartWorkingSetMb = a.WorkingSetMb,
                EndWorkingSetMb = b.WorkingSetMb,
                Samples = all.Count,
            };
        }

        /// <summary>Size (MB) of a folder and its files (0 when missing).</summary>
        public static double FolderMb(string dir)
        {
            try { return Directory.Exists(dir) ? new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) / MB : 0; }
            catch { return 0; }
        }

        public static string Line(Snap s) => string.Format(CultureInfo.InvariantCulture,
            "{0}: RAM working set {1:0} MB, private {2:0} MB, Unity heap {3:0} / {4:0} MB, managed {5:0} MB; disk read {6:0} MB, written {7:0} MB (since start); GPU {8}",
            s.Name, s.WorkingSetMb, s.PrivateMb, s.UnityAllocatedMb, s.UnityReservedMb, s.ManagedMb, s.ReadMb, s.WrittenMb, s.GpuPercent < 0 ? "n/a" : $"{s.GpuPercent:0} %, {s.GpuMemMb:0} MB");

        public static string Line(Phase p) => string.Format(CultureInfo.InvariantCulture,
            "{0}: {1:0.0} s, CPU {2:0.0} % of the machine, disk read {3:0.0} MB / written {4:0.0} MB, {5:0.0} fps, RAM {6:0} -> {7:0} MB (peak {8:0}, private peak {9:0}), GPU peak {10}",
            p.Name, p.Seconds, p.CpuPercent, p.ReadMb, p.WrittenMb, p.Fps, p.StartWorkingSetMb, p.EndWorkingSetMb, p.PeakWorkingSetMb, p.PeakPrivateMb,
            p.PeakGpuPercent < 0 ? "n/a" : $"{p.PeakGpuPercent:0} %, {p.PeakGpuMemMb:0} MB");
    }
}
