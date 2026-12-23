using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TT-06 (CrashReportHelper + ModTitleEvent, ModLib): error reports to the Endpoint of the mod of the error
    /// (Taoist: ModConf/crash_reports.json, https://fpage.site/api/public/crash; no BugSplat since 6.6.4), only with
    /// the player's consent for the current consent key. A local stand-in server (MockBugSplatServer, its endpoint path,
    /// CrashReportHelper.EndpointOverride: the consent still names fpage.site) records what the game sends: nothing before the answer or after "No"; after "Yes" one
    /// POST of the JSON report (BuildEndpointPayload: callstack, log sanitized, attributes), and the same error only
    /// once. Evidence: screenshots (consent dialog, captured request, ModCreator window) and &lt;run folder&gt;\crash-reports\.
    /// Optional real upload: environment variable CRASH_TEST_ENDPOINT (an https address) when the game is started.
    /// Everything changed (consent, consent key, anonymous id, mods sending reports, debug dialogs) is restored.
    /// </summary>
    public class TT06_CrashReports : IScenarioDefinition
    {
        /// <summary>The path of the endpoint on the stand-in server (as fpage.site).</summary>
        private const string ENDPOINT_PATH = MockBugSplatServer.ENDPOINT_PATH;
        private const string REAL_ENDPOINT = "https://fpage.site/api/public/crash";
        private const string MOD_NAME = "Taoist (autotest)";
        private const string TaoistId = "nE7UL2";
        private const string ERROR_MSG = "AUTOTEST TT-06: error report test";

        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TT-06";

        private static Exception MakeError(string message)
        {
            try { throw new InvalidOperationException(message); }
            catch (Exception e) { return e; }
        }

        private static MockBugSplatServer Mock(AutoTestContext c) => c.Bag.TryGetValue("mock", out var m) ? (MockBugSplatServer)m : null;

        /// <summary>The consent window of ModLib (2.2.40: a window of its own, UITextInfoLong), null when closed.</summary>
        private static ModLib.Object.UICustom1 Window() => ModTitleEvent.ConsentWindow != null && g.ui.HasUI(UIType.TextInfoLong) ? ModTitleEvent.ConsentWindow : null;

        private static string EvidenceDir => Path.Combine(AutoTestEvent.OutDir ?? Path.GetTempPath(), "crash-reports");

        /// <summary>The requests of the stand-in server to the endpoint.</summary>
        private static List<MockBugSplatServer.Request> Posts(AutoTestContext c) =>
            Mock(c)?.Requests.Where(r => r.Method == "POST" && r.Path == ENDPOINT_PATH).ToList() ?? new List<MockBugSplatServer.Request>();

        /// <summary>The error of the game (and no other) reached the endpoint of Taoist.</summary>
        private static void CheckGameError(AutoTestContext c, string text)
        {
            c.AssertEqual("sent", CrashReportHelper.LastResult, "result of the upload");
            var posts = Posts(c).Skip((int)c.Bag["posts"]).Select(r => { try { return JObject.Parse(Encoding.UTF8.GetString(r.Body)); } catch { return new JObject(); } }).ToList();
            c.Assert(posts.Count > 0 && posts.All(b => (b.Value<string>("callstack") ?? string.Empty).Contains(text)), $"only the error of the scene load sent: {string.Join("; ", posts.Select(b => b.Value<string>("description")))}");
            c.Assert(posts.All(b => b.Value<string>("modId") == TaoistId), "to Taoist (GameErrors)");
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TT-06", Feature = "CrashReportHelper (ModLib)", Title = "Error reports to the mod's endpoint only with the player's consent", Scope = ScenarioScope.Title }
                .Step("setup", c =>
                {
                    var title = ModTitleEvent.Instance;
                    c.Bag["consent"] = title.CrashReportConsent;
                    c.Bag["consentKey"] = title.CrashReportConsentKey;
                    c.Bag["userId"] = title.CrashReportUserId;
                    c.Bag["mods"] = CrashReportHelper.Mods.ToList();
                    c.Bag["debugMode"] = DebugHelper.IsDebugMode;
                    c.Bag["endpointOverride"] = CrashReportHelper.EndpointOverride;   // the runner's own (if any) is given back
                    CrashReportHelper.Mods.TryGetValue(TaoistId, out var real);
                    c.Info($"Taoist {CrashReportHelper.CONF_FILE}: {(real == null ? "none" : $"endpoint {real.Endpoint}, database {real.Database ?? "-"} ({real.ModName}, {real.LogLines} log lines)")}; mods sending reports: {string.Join(", ", CrashReportHelper.Mods.Keys)}");
                    c.AssertEqual(REAL_ENDPOINT, real?.Endpoint, "Taoist sends to fpage.site");
                    c.Assert(real != null && string.IsNullOrEmpty(real.Database), "no BugSplat database any more");
                    // only Taoist sends, to the stand-in server
                    var mock = new MockBugSplatServer();
                    c.Bag["mock"] = mock;
                    CrashReportHelper.Mods.Clear();
                    CrashReportHelper.Mods[TaoistId] = new CrashReportHelper.ModSettings { Endpoint = REAL_ENDPOINT, ModName = MOD_NAME, LogLines = 100, GameErrors = true };
                    CrashReportHelper.EndpointOverride = mock.EndpointUrl;   // sent to the stand-in, never to fpage.site
                    CrashReportHelper.ResetSession();
                    DebugHelper.IsDebugMode = false;   // no exception dialog over the evidence
                    c.Info($"stand-in server: {mock.EndpointUrl} (in place of {REAL_ENDPOINT})");
                    c.Assert(CrashReportHelper.IsEnabled, "reports enabled when a mod has an endpoint");

                    // an answer given for an older consent text / other mods is not used: asked again
                    title.CrashReportConsent = CrashReportConsentEnum.Allowed;
                    title.CrashReportConsentKey = "v1:flqrxq";
                    c.Assert(!CrashReportHelper.IsAllowed && CrashReportHelper.NeedsAsking, $"'Yes' given for another consent ({title.CrashReportConsentKey}) not used, asked again ({CrashReportHelper.ConsentKey})");
                    title.CrashReportConsent = CrashReportConsentEnum.NotAsked;
                    title.CrashReportConsentKey = null;
                    c.Assert(!CrashReportHelper.IsAllowed, "not allowed while the player was not asked");
                })
                .Step("error before the answer", c =>
                {
                    DebugHelper.WriteLine(MakeError(ERROR_MSG + " (not asked)"));
                    c.Info("an error logged before the player answered");
                })
                .Step("consent dialog", c =>
                {
                    // a window of its type may still be closing: the consent waits for it (UICustom1.WhenFree)
                    ModTitleEvent.Instance.AskCrashReportConsent(null);
                }, delayMs: 500)
                .Wait("consent window", c => Window() != null, 10000)
                .Step("consent window texts", c =>
                {
                    var text = ModTitleEvent.ConsentText ?? string.Empty;
                    c.Info($"dialog: {text}");
                    c.Assert(text.Contains("fpage.site"), "the dialog names where the reports go (fpage.site)");
                    c.Assert(text.Contains(GameTool.LS("libtxt999990009")), "the dialog says where to change the answer (ModCreator)");
                    c.Assert(text.Contains(MOD_NAME), $"the dialog lists the mods sending reports ({MOD_NAME})");
                }, delayMs: 1000)
                .Step("Taoist notice waits", c =>
                {
                    // the [INFO] Taoist window of the title screen opened while the consent is shown: it waits (the
                    // game keeps one UITextInfoLong: it was drawn over the consent)
                    var consent = ModTitleEvent.ConsentText;
                    c.Assert(!UITitleScreenEvent.ShowWorkshopInfo(), "the Taoist notice waits for the consent window");
                    c.Assert(Window() != null && ModTitleEvent.ConsentText == consent, "the consent window is still shown, unchanged");
                    c.AssertEqual(1, ModLib.Object.UICustomQueue.CountOf(UIType.TextInfoLong.uiName), "one window waiting");
                }, 1000)
                .Step("answer No", c =>
                {
                    c.Assert(ModTitleEvent.AnswerConsent(false), "'Do not send' clicked");
                    c.AssertEqual(CrashReportConsentEnum.Denied, ModTitleEvent.Instance.CrashReportConsent, "answer saved");
                    DebugHelper.WriteLine(MakeError(ERROR_MSG + " (denied)"));
                    c.Info("an error logged after 'No'");
                })
                // the waiting notice leaves the queue once the consent is answered; it opens when the Workshop page gives its
                // description (no window offline: Steam Community not reachable, as on the test machine on 2026-12-06)
                .Wait("Taoist notice after the consent", c => ModTitleEvent.ConsentWindow == null && ModLib.Object.UICustomQueue.Count == 0
                    && (g.ui.HasUI(UIType.TextInfoLong) || !c.Bag.ContainsKey("noticeWait") && (c.Bag["noticeWait"] = UnityEngine.Time.realtimeSinceStartup) == null
                        || UnityEngine.Time.realtimeSinceStartup - (float)c.Bag["noticeWait"] > 5f), 15000)
                .Step("close the Taoist notice", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfoLong))
                    {
                        c.Info("the Taoist notice opened once the consent was answered (screenshot)");
                        g.ui.CloseUI(UIType.TextInfoLong);
                        return;
                    }
                    var desc = UITitleScreenEvent.Title.WorkshopDescription();
                    c.Assert(string.IsNullOrWhiteSpace(desc), "no notice: the Workshop page gave no description (offline)");
                    c.Info("Steam Community not reachable: the notice left the queue and opened nothing");
                }, 1500)
                .Step("nothing sent", c =>
                {
                    var n = Mock(c).Requests.Count;
                    c.AssertEqual(0, n, "requests received before the answer and after 'No'");
                    c.AssertEqual(string.Empty, CrashReportHelper.LastResult, "no upload tried");
                }, delayMs: 3000)
                .Step("consent dialog again", c => ModTitleEvent.Instance.AskCrashReportConsent(null), delayMs: 500)
                .Wait("consent window again", c => Window() != null, 10000)
                .Step("answer Yes", c =>
                {
                    c.Assert(ModTitleEvent.AnswerConsent(true), "'Allow' clicked");
                    c.AssertEqual(CrashReportConsentEnum.Allowed, ModTitleEvent.Instance.CrashReportConsent, "answer saved");
                    c.Assert(CrashReportHelper.IsAllowed, "reports allowed");
                })
                .Step("error after Yes", c =>
                {
                    DebugHelper.WriteLine(MakeError(ERROR_MSG));
                    c.Info("an error logged after 'Yes'");
                })
                .Wait("uploaded", c => CrashReportHelper.LastResult != string.Empty, timeoutMs: 20000)
                .Step("requests", c =>
                {
                    var mock = Mock(c);
                    var posts = Posts(c);
                    mock.SaveEvidence(EvidenceDir);
                    c.Info($"evidence: {EvidenceDir}");
                    c.AssertEqual("sent", CrashReportHelper.LastResult, "result of the upload");
                    c.Bag["count"] = mock.Requests.Count;
                    if (!c.Assert(posts.Count >= 1, $"POST {ENDPOINT_PATH}: {posts.Count}")) return;
                    if (posts.Count > 1) c.Info($"{posts.Count - 1} request(s) of a first try (retried): the last is checked. First try: {CrashReportHelper.LastFirstTryError}");
                    c.AssertEqual(posts.Count, mock.Requests.Count, "nothing else sent (no BugSplat)");
                    var post = posts.Last();
                    c.Info($"request: {post.Method} {post.Path} {post.Time} type={(post.Headers.TryGetValue("content-type", out var ct) ? ct : "-")} agent={(post.Headers.TryGetValue("user-agent", out var ua) ? ua : "-")} length={post.BodyLength}");
                    c.Assert((ct ?? string.Empty).StartsWith("application/json"), "Content-Type: application/json");
                    JObject body = null;
                    try { body = JObject.Parse(Encoding.UTF8.GetString(post.Body)); } catch { }
                    if (!c.Assert(body != null, "the body is JSON")) return;
                    string B(string k) => body.Value<string>(k) ?? string.Empty;
                    c.AssertEqual("1", B("v"), "v = payload version 1");
                    c.AssertEqual(TaoistId, B("modId"), "modId = the mod of the error (MOD_nE7UL2 in the stack)");
                    c.AssertEqual(MOD_NAME, B("appName"), "appName = name of the mod (crash_reports.json ModName)");
                    c.AssertEqual(ModConst.TAOIST_VERSION, B("appVersion"), "appVersion = Taoist version (SetModVersion)");
                    var user = B("user");
                    c.Assert(user.Length == 32 && user == ModTitleEvent.Instance.CrashReportUserId, $"user = anonymous random id ({user})");
                    c.Assert(B("description").Contains(ERROR_MSG), "description = exception type and message");
                    var callstack = B("callstack");
                    c.Assert(callstack.Contains("InvalidOperationException") && callstack.Contains(ERROR_MSG), "callstack has the exception and its message");
                    c.Assert(callstack.Contains(" at "), "callstack has the stack trace");
                    var log = B("log");
                    var logLines = log.Split('\n').Length;
                    c.Assert(log.Contains(ERROR_MSG), $"log has the lines of the error ({logLines} lines, {log.Length} chars)");
                    c.Assert(logLines <= 100 && log.Length <= CrashReportHelper.MAX_LOG_CHARS, "log cut to LogLines (100) / MAX_LOG_CHARS");
                    var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    c.Assert(!log.ToLower().Contains(profile.ToLower()) && !log.ToLower().Contains(profile.Replace('\\', '/').ToLower()), "log: user folder removed");
                    var attrs = body["attributes"] as JObject;
                    c.Assert(attrs != null && new[] { "modId", "modLibVersion", "caller", "gameVersion", "mods", "language" }.All(k => attrs[k] != null), $"attributes: {attrs?.ToString(Newtonsoft.Json.Formatting.None)}");
                    c.Assert((attrs?.Value<string>("caller") ?? string.Empty).Contains("TT06_CrashReports"), "caller = where the error was logged");
                    c.Assert(body.Value<long?>("time") > 0, "time");

                    // privacy: neither the Windows account nor the game data folder (saves, logs) is in what is sent
                    var all = Encoding.UTF8.GetString(post.Body).ToLower();
                    c.Assert(string.IsNullOrEmpty(Environment.UserName) || !all.Contains(Environment.UserName.ToLower()), "nothing sent contains the Windows account name");
                    c.Assert(!all.Contains(SaveCleanupHelper.GameDataPath.ToLower()) && !all.Contains(SaveCleanupHelper.GameDataPath.Replace('\\', '/').ToLower()), "nothing sent contains the game data path (saves, logs)");
                    c.Assert(File.Exists(Path.Combine(EvidenceDir, "requests.json")), "evidence written (requests.json)");
                    File.WriteAllText(Path.Combine(EvidenceDir, "endpoint-body.json"), body.ToString(Newtonsoft.Json.Formatting.Indented));
                    c.Bag["callstack"] = callstack;
                    c.Bag["log"] = log;
                    c.Bag["body"] = body;
                })
                .Step("captured requests", c =>
                {
                    var mock = Mock(c);
                    var sb = new StringBuilder();
                    sb.AppendLine("What the game sent (stand-in of fpage.site, 127.0.0.1):");
                    foreach (var r in mock.Requests)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"{r.Method} {r.Path}  ->  {r.Status}  ({r.BodyLength} bytes JSON)");
                    }
                    if (c.Bag.TryGetValue("body", out var bo) && bo is JObject body)
                        foreach (var p in body.Properties().Where(x => x.Name != "callstack" && x.Name != "log"))
                        {
                            var v = p.Value.ToString(Newtonsoft.Json.Formatting.None);
                            sb.AppendLine($"    {p.Name} = {(v.Length > 150 ? v.Substring(0, 150) + "..." : v)}");
                        }
                    sb.AppendLine();
                    sb.AppendLine("callstack:");
                    var cs = c.Bag.TryGetValue("callstack", out var o) ? (string)o : "(none)";
                    foreach (var l in cs.Split('\n').Take(4)) sb.AppendLine("    " + l.TrimEnd());
                    var lg = c.Bag.TryGetValue("log", out var lo) ? (string)lo : string.Empty;
                    var lgLines = lg.Split('\n');
                    sb.AppendLine();
                    sb.AppendLine($"log ({lgLines.Length} lines, last ones):");
                    foreach (var l in lgLines.Skip(Math.Max(0, lgLines.Length - 8))) sb.AppendLine("    " + (l.Length > 150 ? l.Substring(0, 150) + "..." : l.TrimEnd()));
                    var ui = g.ui.OpenUISafe<UITextInfoLong>(UIType.TextInfoLong);
                    ui.InitData("TT-06: error report sent", sb.ToString().Replace("<", "‹").Replace(">", "›"), "OK", ActionHelper.TracedIl2Action(() => { }), true);
                    ui.ptextInfo.fontSize = 13;
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "captured requests shown");
                })
                .Step("same error again", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfoLong)) g.ui.CloseUI(UIType.TextInfoLong);
                    DebugHelper.WriteLine(MakeError(ERROR_MSG));
                    c.Info("the same error logged again");
                })
                .Step("sent once", c =>
                {
                    var before = c.Bag.TryGetValue("count", out var n) ? (int)n : 3;
                    c.AssertEqual(before, Mock(c).Requests.Count, "no new request for the same error (sent once per session)");
                }, delayMs: 3000)
                // errors of the game while a scene loads (GameErrorHelper): seen by no mod, read from MelonLoader and Unity
                .Step("error of the game (MelonLoader)", c =>
                {
                    CrashReportHelper.ResetSession();
                    c.Bag["posts"] = Posts(c).Count;
                    MelonLoader.MelonLogger.Error("AUTOTEST: another error\nSystem.NullReferenceException: other\n  at UIMapMain.Update ()");
                    MelonLoader.MelonLogger.Error("AUTOTEST: During invoking native->managed trampoline\nSystem.NullReferenceException: autotest TT-06 melon\n  at MapWorldMgr.Init (System.Int32 mapWidth, System.Int32 mapHeight) [0x00000] in <0>:0");
                })
                .Wait("sent (MelonLoader)", c => CrashReportHelper.LastResult != string.Empty, timeoutMs: 20000)
                .Step("error of the game (Unity)", c =>
                {
                    CheckGameError(c, "autotest TT-06 melon");
                    CrashReportHelper.ResetSession();
                    c.Bag["posts"] = Posts(c).Count;
                    UnityEngine.Debug.LogException(new Il2CppSystem.Exception("autotest TT-06 unity, at MapWorldMgr.Init"));
                })
                .Wait("sent (Unity)", c => CrashReportHelper.LastResult != string.Empty, timeoutMs: 20000)
                .Step("errors of the game sent", c => CheckGameError(c, "autotest TT-06 unity"))
                .Step("ModCreator window", c =>
                {
                    var btn = FindButtons(UIType.Login, GameTool.LS("libtxt999990009")).FirstOrDefault();
                    if (!c.Assert(btn != null, "ModCreator tools button")) return;
                    btn.Item.onClick.Invoke();
                })
                .Step("answer shown", c =>
                {
                    var ui = g.ui.HasUI(UIType.TextInfo) ? g.ui.GetUI<UIBase>(UIType.TextInfo) : null;
                    if (!c.Assert(ui != null, "tools window opened")) return;
                    c.Assert(FindTexts(ui, GameTool.LS("libtxt999990019")).Any(), "'Error reports' row");
                    c.Assert(FindTexts(ui, GameTool.LS("libtxt999990021")).Any(), "the row shows the answer (allowed)");
                })
                .Step("real endpoint", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfo)) g.ui.CloseUI(UIType.TextInfo);
                    var live = Environment.GetEnvironmentVariable("CRASH_TEST_ENDPOINT");
                    c.Bag["live"] = CrashReportHelper.IsValidEndpoint(live) ? live : null;
                    if (c.Bag["live"] == null)
                    {
                        c.Skip("real upload not tried: set the environment variable CRASH_TEST_ENDPOINT (e.g. " + REAL_ENDPOINT + ") before run-autotest.ps1");
                        return;
                    }
                    CrashReportHelper.EndpointOverride = live;
                    CrashReportHelper.ResetSession();
                    DebugHelper.WriteLine(MakeError($"{ERROR_MSG} (real upload {DateTime.Now:yyyyMMdd-HHmmss})"));
                    c.Info($"sending to {live}");
                })
                .Wait("real upload", c => c.Bag["live"] == null || CrashReportHelper.LastResult != string.Empty, timeoutMs: 40000)
                .Step("real result", c =>
                {
                    if (c.Bag["live"] == null) { c.Skip("no real upload"); return; }
                    c.AssertEqual("sent", CrashReportHelper.LastResult, "accepted by the endpoint");
                    c.Info(string.IsNullOrEmpty(CrashReportHelper.LastFirstTryError) ? "sent at the first try" : $"first try failed: {CrashReportHelper.LastFirstTryError}");
                })
                .Step("restore", c =>
                {
                    var title = ModTitleEvent.Instance;
                    title.CrashReportConsent = (CrashReportConsentEnum)c.Bag["consent"];
                    title.CrashReportConsentKey = (string)c.Bag["consentKey"];
                    title.CrashReportUserId = (string)c.Bag["userId"];
                    CacheHelper.SaveGlobalCache(title);
                    CrashReportHelper.Mods.Clear();
                    foreach (var kv in (List<KeyValuePair<string, CrashReportHelper.ModSettings>>)c.Bag["mods"])
                        CrashReportHelper.Mods[kv.Key] = kv.Value;
                    CrashReportHelper.EndpointOverride = c.Bag.TryGetValue("endpointOverride", out var eo) ? (string)eo : null;
                    CrashReportHelper.ResetSession();
                    DebugHelper.IsDebugMode = (bool)c.Bag["debugMode"];
                    Mock(c)?.Dispose();
                    foreach (var t in new[] { UIType.CheckPopup, UIType.TextInfo, UIType.TextInfoLong })
                        if (g.ui.HasUI(t)) g.ui.CloseUI(t);
                    c.AssertEqual(c.Bag["consent"], (object)title.CrashReportConsent, "player's answer restored");
                    c.AssertEqual(((List<KeyValuePair<string, CrashReportHelper.ModSettings>>)c.Bag["mods"]).Count, CrashReportHelper.Mods.Count, "mods sending reports restored");
                });
        }
    }
}
