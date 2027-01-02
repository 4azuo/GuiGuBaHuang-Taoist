using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TP-03 (performance, a tool: runs only with -Scenario TP-03): the end of a month as the world gets older. At the years of
    /// YEARS: MONTHS months of the normal play (the month run of the game, the month of the mods, the save), from November so
    /// that one of them starts a year (OnYearly); each one's time, the part of the mods and their handlers (ProfileHelper), the
    /// RAM, what the world and the mods hold and the files of the mods. Between them the years are skipped (TimeSkipEvent: 12
    /// months of the mods and 4 month runs of the game whatever the length, so what grows every month grows less than in a real
    /// play). Results: perf-longplay.json of the run. Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TP03_LongPlay : IScenarioDefinition
    {
        public string Id => "TP-03";

        public static readonly int[] YEARS = { 0, 10, 30, 60, 100 };
        public const int MONTHS = 3, START_MONTH = 11;
        private const int SKIP_TIMEOUT_MS = 2400000;

        public class Month
        {
            public int Year, MonthOfYear;
            public bool Yearly;
            public double Seconds, ModSeconds, WrittenMb, PeakWorkingSetMb;
            public List<string> Top = new List<string>();
        }

        public class Point
        {
            public int Years, Npcs, MarketItems, Deals;
            public double WorkingSetMb, PrivateMb, ManagedMb, TaoistSaveMb;
            public List<string> Files = new List<string>();
            public List<Month> Months = new List<Month>();
        }

        private static string SaveFolder => CacheHelper.GetGameCacheFolderName(ModMain.ModObj?.ModId ?? "nE7UL2");

        public Scenario Create()
        {
            var points = new List<Point>();
            Point cur = null;
            PerfProbe.Snap start = null;
            var samples = new List<PerfProbe.Snap>();
            var month = 0;
            var lastSample = DateTime.MinValue;
            var watch = new System.Diagnostics.Stopwatch();

            void Skip(int months)
            {
                month = GameHelper.GetGameTotalMonth() + months;
                TimeSkipEvent.HidePlayer = true;
                TimeSkipEvent.NoInterrupt = true;
                if (months > 0) TimeSkipEvent.Instance.SkipTime(months);
            }
            bool Done() => !TimeSkipEvent.Instance.IsProcessing && GameHelper.GetGameTotalMonth() >= month;

            var s = new Scenario { Id = Id, Feature = "Performance", Title = "Performance: the end of a month over 100 years", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("to November", c =>
                {
                    DismissDramas();
                    Skip((START_MONTH - GameHelper.GetGameMonth() + 12) % 12);
                })
                .Wait("November", c => Done(), SKIP_TIMEOUT_MS, 1000);

            for (var i = 0; i < YEARS.Length; i++)
            {
                var years = YEARS[i];
                // the months measured at the point before are part of the years
                var skip = i == 0 ? 0 : (years - YEARS[i - 1]) * 12 - MONTHS;
                if (skip > 0)
                    s.Step($"to year {years}", c => { ClickButton(CONFIRM); Skip(skip); })
                     .Wait($"year {years}", c => Done(), SKIP_TIMEOUT_MS, 2000)
                     .Step($"year {years}: skipped", c => c.Info(TimeSkipEvent.Instance.LastTiming.ToString()), 3000);
                s.Step($"year {years}: the world", c =>
                {
                    DismissDramas();
                    CacheHelper.FlushWrites();
                    var snap = PerfProbe.Take($"year {years}");
                    cur = new Point
                    {
                        Years = years, Npcs = Npcs.Count(), WorkingSetMb = snap.WorkingSetMb, PrivateMb = snap.PrivateMb, ManagedMb = snap.ManagedMb,
                        MarketItems = RealMarketEvent3.Instance?.MarketStack?.Count ?? 0, Deals = RealMarketEvent3.Instance?.NegotiatingDeals?.Count ?? 0,
                        TaoistSaveMb = PerfProbe.FolderMb(SaveFolder),
                        Files = new DirectoryInfo(SaveFolder).GetFiles("*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).Take(8)
                            .Select(f => $"{f.Name} {f.Length / 1024} KB").ToList(),
                    };
                    points.Add(cur);
                    c.Info($"year {years} ({GameHelper.GetGameYear()}/{GameHelper.GetGameMonth()}): {cur.Npcs} NPCs, market {cur.MarketItems} items / {cur.Deals} deals, Taoist save {cur.TaoistSaveMb:0.0} MB ({string.Join(", ", cur.Files)})");
                    c.Info(PerfProbe.Line(snap));
                }, 2000);
                for (var k = 1; k <= MONTHS; k++)
                {
                    var n = k;
                    s.Step($"year {years}: month {n}", c =>
                    {
                        samples.Clear();
                        start = PerfProbe.Take("start");
                        ProfileHelper.Start();
                        watch.Restart();
                        Skip(1);
                    }, 1000)
                    .Wait($"year {years}: month {n} passes", c =>
                    {
                        if (Done()) { watch.Stop(); return true; }
                        if ((DateTime.Now - lastSample).TotalSeconds >= 2) { lastSample = DateTime.Now; samples.Add(PerfProbe.Take("sample")); }
                        return false;
                    }, 900000, 100)
                    .Step($"year {years}: month {n} measured", c =>
                    {
                        ProfileHelper.Stop();
                        var p = PerfProbe.Between("month", start, PerfProbe.Take("end"), samples);
                        var m = new Month
                        {
                            Year = GameHelper.GetGameYear(), MonthOfYear = GameHelper.GetGameMonth(), Yearly = ProfileHelper.Sections.ContainsKey("game:OnYearly"),
                            Seconds = watch.Elapsed.TotalSeconds, ModSeconds = PerfFrames.ModMs() / 1000, WrittenMb = p.WrittenMb, PeakWorkingSetMb = p.PeakWorkingSetMb,
                            Top = PerfFrames.Top(15).Select(x => $"{x.name} {x.selfMs:0} ms / {x.calls}").ToList(),
                        };
                        cur.Months.Add(m);
                        c.Info($"year {years}, {m.Year}/{m.MonthOfYear}{(m.Yearly ? " (yearly)" : "")}: {m.Seconds:0.0} s, mods {m.ModSeconds:0.0} s, RAM peak {m.PeakWorkingSetMb:0} MB, written {m.WrittenMb:0.0} MB; {string.Join(", ", m.Top)}");
                    }, 0);
                }
                s.Step($"year {years}: results", c =>
                {
                    // after each point: a run that breaks off later keeps what it has
                    if (!string.IsNullOrEmpty(AutoTestRunner.OutDir))
                        File.WriteAllText(Path.Combine(AutoTestRunner.OutDir, "perf-longplay.json"), JsonConvert.SerializeObject(points, Formatting.Indented));
                }, 0);
            }
            return s.Step("restore", c =>
            {
                ProfileHelper.Stop();
                TimeSkipEvent.HidePlayer = false;
                TimeSkipEvent.NoInterrupt = false;
                DismissDramas();
                c.Assert(points.Count == YEARS.Length && points.All(x => x.Months.Count == MONTHS), $"{points.Count} points of {MONTHS} months measured");
            });
        }

        private static int DismissDramas() => ModLib.AutoTest.TownTestHelper.DismissDramas();
    }
}
