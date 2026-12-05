using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-13 (investigation, a tool: run only with -Scenario TI-13): can the mod read the achievements of the game? The
    /// config table (`g.conf.achievement`: every row and its fields, the texts in the current language), the objects of
    /// the game that keep what is achieved (members of `g`, `g.data` and its global data whose name holds "chiev"), and
    /// for every row whether it is achieved. Written to achievements.json of the evidence (and the mod log).
    /// </summary>
    public class TI13_AchievementsProbe : IScenarioDefinition
    {
        public string Id => "TI-13";

        private const BindingFlags ALL = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

        private static object Get(object o, MemberInfo m)
        {
            try { return m is PropertyInfo p ? (p.GetIndexParameters().Length == 0 ? p.GetValue(o) : null) : m is FieldInfo f ? f.GetValue(o) : null; }
            catch (Exception ex) { return $"<{ex.GetType().Name}>"; }
        }

        private static IEnumerable<MemberInfo> Members(Type t) =>
            t.GetProperties(ALL).Cast<MemberInfo>().Concat(t.GetFields(ALL)).Where(m => !m.Name.StartsWith("NativeFieldInfoPtr") && !m.Name.StartsWith("NativeMethodInfoPtr") && m.Name != "Pointer" && m.Name != "ObjectClass" && m.Name != "WasCollected");

        private static string Text(object v)
        {
            if (v == null) return "null";
            var s = v.ToString();
            // a text key of the game: shown with its text
            if (v is string str && str.Length > 0 && !str.Contains(' '))
            {
                var ls = GameTool.LS(str);
                if (!string.IsNullOrEmpty(ls) && ls != str) s = $"{str} = {ls}";
            }
            return s.Length > 300 ? s.Substring(0, 300) + "..." : s;
        }

        public Scenario Create()
        {
            return new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: achievements of the game", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("where", c =>
                {
                    // the holders of the achievements: members of g, g.data, g.data.globle... named *chiev*
                    var sb = new StringBuilder();
                    var roots = new List<(string name, object obj, Type type)> { ("g", null, typeof(g)) };
                    var data = Get(null, typeof(g).GetProperty("data", ALL) ?? (MemberInfo)typeof(g).GetField("data", ALL));
                    if (data != null) roots.Add(("g.data", data, data.GetType()));
                    // the global data of the game (every save): g.data.globle...
                    foreach (var m in data == null ? Enumerable.Empty<MemberInfo>() : Members(data.GetType()).Where(x => x.Name.IndexOf("glob", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        var v = Get(data, m);
                        if (v != null && !(v is string)) roots.Add(($"g.data.{m.Name}", v, v.GetType()));
                    }
                    foreach (var r in roots)
                        foreach (var m in Members(r.type).Where(x => x.Name.IndexOf("chiev", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            var v = Get(r.obj, m);
                            sb.AppendLine($"{r.name}.{m.Name}: {v?.GetType().Name ?? "null"} = {Text(v)}");
                            if (v != null && !(v is string))
                                foreach (var m2 in Members(v.GetType()).Take(40))
                                    sb.AppendLine($"    .{m2.Name}: {Text(Get(v, m2))}");
                        }
                    c.Info("holders:\n" + sb);
                    DebugHelper.WriteLine("TI-13 holders:\n" + sb);
                })
                .Step("table", c =>
                {
                    var conf = g.conf.GetType().GetProperty("achievement", ALL)?.GetValue(g.conf);
                    if (!c.Assert(conf != null, "g.conf.achievement")) return;
                    var listObj = conf.GetType().GetProperty("_allConfList", ALL)?.GetValue(conf);
                    var items = new List<object>();
                    if (listObj != null)
                    {
                        var count = (int)listObj.GetType().GetProperty("Count").GetValue(listObj);
                        var getItem = listObj.GetType().GetMethod("get_Item");
                        for (var i = 0; i < count; i++) items.Add(getItem.Invoke(listObj, new object[] { i }));
                    }
                    c.Assert(items.Count > 0, $"{items.Count} achievements in the config");
                    // achieved: a method IsAchieved(int) of an object of the game found in "where" (AchievementMgr)
                    var mgr = FindMgr();
                    var isAchieved = mgr?.GetType().GetMethod("IsAchieved", new[] { typeof(int) });
                    c.Info($"AchievementMgr: {(mgr == null ? "not found" : mgr.GetType().FullName)}, IsAchieved {(isAchieved != null ? "found" : "not found")}");
                    var rows = new List<Dictionary<string, string>>();
                    foreach (var it in items)
                    {
                        var row = Members(it.GetType()).ToDictionary(m => m.Name, m => Text(Get(it, m)));
                        if (isAchieved != null && int.TryParse(row.TryGetValue("id", out var id) ? id : "", out var n))
                        {
                            try { row["_achieved"] = isAchieved.Invoke(mgr, new object[] { n }).ToString(); }
                            catch (Exception ex) { row["_achieved"] = $"<{ex.InnerException?.GetType().Name ?? ex.GetType().Name}>"; }
                        }
                        rows.Add(row);
                    }
                    var json = Newtonsoft.Json.JsonConvert.SerializeObject(rows, Newtonsoft.Json.Formatting.Indented);
                    var dir = AutoTestRunner.OutDir;
                    if (!string.IsNullOrEmpty(dir)) File.WriteAllText(Path.Combine(dir, "achievements.json"), json);
                    c.Info($"fields of a row: {string.Join(", ", rows.FirstOrDefault()?.Keys ?? Enumerable.Empty<string>())}");
                    foreach (var r in rows.Take(5)) c.Info(string.Join(" | ", r.Select(x => $"{x.Key}={x.Value}")));
                    c.Info($"achieved: {rows.Count(r => r.TryGetValue("_achieved", out var a) && a == "True")} of {rows.Count}");
                });
        }

        /// <summary>The object of the game with IsAchieved(int): a member of g or g.data, or the static instance of AchievementMgr.</summary>
        private static object FindMgr()
        {
            var data = Get(null, typeof(g).GetProperty("data", ALL) ?? (MemberInfo)typeof(g).GetField("data", ALL));
            foreach (var (o, t) in new[] { ((object)null, typeof(g)), (data, data?.GetType()) })
            {
                if (t == null) continue;
                foreach (var m in Members(t))
                {
                    var v = Get(o, m);
                    if (v != null && v.GetType().GetMethod("IsAchieved", new[] { typeof(int) }) != null) return v;
                }
            }
            var mgrType = typeof(g).Assembly.GetType("AchievementMgr", false);
            var inst = mgrType?.GetProperties(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(p => p.PropertyType == mgrType);
            return inst?.GetValue(null);
        }
    }
}
