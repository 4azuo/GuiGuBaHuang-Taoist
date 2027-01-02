using ModLib.Helper;
using MOD_nE7UL2.Const;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.AutoTest
{
    /// <summary>
    /// The frames of a measure (TP-04) with the time of the mods in each: AutoTestEvent.OnMonoUpdate calls Tick once a frame.
    /// ProfileHelper keeps the time by handler; its own frame list is fed by Dao of Creation only, so the frames are noted
    /// here. The handlers of the test runner are left out. The Harmony patches of the mods are not in the sections: their
    /// time shows in the length of the frames only.
    /// </summary>
    public static class PerfFrames
    {
        private static bool _on;
        private static double _last;
        private static readonly List<double> _frames = new List<double>();
        private static readonly List<double> _mods = new List<double>();
        private static int _gc0;

        /// <summary>A section of the mods: not the game's own work, not the test runner.</summary>
        public static bool IsMod(string name, ProfileHelper.Section s) => !s.Game && !name.StartsWith(ModConst.AUTOTEST_EVENT);

        public static double ModMs() => ProfileHelper.Sections.Where(x => IsMod(x.Key, x.Value)).Sum(x => x.Value.SelfMs);

        public static void Start()
        {
            _frames.Clear();
            _mods.Clear();
            _last = 0;
            _gc0 = GC.CollectionCount(0);
            ProfileHelper.Start();
            _on = true;
        }

        public static void Stop()
        {
            _on = false;
            ProfileHelper.Stop();
        }

        public static void Tick()
        {
            if (!_on) return;
            _frames.Add(UnityEngine.Time.unscaledDeltaTime * 1000.0);
            var now = ModMs();
            _mods.Add(Math.Max(0, now - _last));
            _last = now;
        }

        public static int Count => _frames.Count;
        public static int Collections => GC.CollectionCount(0) - _gc0;
        public static double FrameAvg => _frames.Count == 0 ? 0 : _frames.Average();
        public static double FrameP95 => Pct(_frames, 0.95);
        public static double FrameP99 => Pct(_frames, 0.99);
        public static double FrameMax => _frames.Count == 0 ? 0 : _frames.Max();
        /// <summary>Frames longer than 1/30 s, a visible stutter.</summary>
        public static int Slow => _frames.Count(x => x > 33.4);
        public static double ModAvg => _mods.Count == 0 ? 0 : _mods.Average();
        public static double ModP95 => Pct(_mods, 0.95);
        public static double ModMax => _mods.Count == 0 ? 0 : _mods.Max();

        /// <summary>The value under which the share p of the values is.</summary>
        public static double Pct(List<double> v, double p)
        {
            if (v.Count == 0) return 0;
            var s = v.OrderBy(x => x).ToList();
            return s[Math.Min(s.Count - 1, (int)Math.Floor(p * s.Count))];
        }

        /// <summary>The sections of the mods with the most own time.</summary>
        public static List<(string name, int calls, double selfMs, double maxMs)> Top(int n) =>
            ProfileHelper.Sections.Where(x => IsMod(x.Key, x.Value)).OrderByDescending(x => x.Value.SelfMs).Take(n)
                .Select(x => (x.Key, x.Value.Calls, x.Value.SelfMs, x.Value.MaxMs)).ToList();
    }
}
