using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using MOD_nE7UL2.Story;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Story
{
    /// <summary>
    /// Story line tests (TS-01..TS-06): a line is opened (its NPCs cast or created), then driven to an ending: every
    /// drama is answered (first option, or the given plan), the waits between steps are skipped, the battles are won at
    /// once (StoryEvent.NoBattles), and the conditions of the steps are met by the test (the player in the right town,
    /// Granny's lifespan...). Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public static class StoryDriver
    {
        /// <summary>Items and spirit stones the steps may ask for.</summary>
        public static void Supply()
        {
            Player.SetUnitMoney(100_000_000);
            var grade = Player.GetGradeLvl() + 2;
            for (var i = 0; i < 6; i++)
            {
                EncounterEvent.GiveItem(x => x.IsPill() != null, grade);
                EncounterEvent.GiveItem(x => x.IsHerbItem() != null, grade);
                EncounterEvent.GiveItem(x => x.IsHerbItem() != null, 1);
            }
            EncounterEvent.GiveItem(x => x.IsArtifact() != null, grade); // A4 "Give her a sword"
        }

        /// <summary>A town (the player is moved there).</summary>
        public static void GoToTown(string townId = null)
        {
            var town = townId != null ? g.world.build.GetBuild(townId)?.TryCast<MapBuildTown>()
                : (ModMain.Store?.Towns ?? new MapBuildTown[0]).FirstOrDefault(t => t != null && t.GetBuildSub<MapBuildTownMarket>() != null);
            if (town != null && Player.GetMapBuild<MapBuildTown>()?.buildData.id != town.buildData.id)
                Player.SetUnitPos(town.GetOrigiPoint());
        }

        /// <summary>Out of towns (a point near the player that is not a town).</summary>
        public static void LeaveTown()
        {
            if (Player.GetMapBuild<MapBuildTown>() == null) return;
            var p = Player.GetUnitPos();
            for (var d = 3; d < 30; d += 3)
                foreach (var q in new[] { new UnityEngine.Vector2Int(p.x + d, p.y), new UnityEngine.Vector2Int(p.x - d, p.y), new UnityEngine.Vector2Int(p.x, p.y + d), new UnityEngine.Vector2Int(p.x, p.y - d) })
                {
                    if (!WUnitHelper.IsValidPoint(q) || g.world.mapEvent.GetGridEvent(q) != null) continue; // not on a map event (its own drama)
                    Player.SetUnitPos(q);
                    if (Player.GetMapBuild<MapBuildTown>() == null) return;
                }
        }

        /// <summary>
        /// One poll: answers the open drama (plan[n] of the n-th drama, else 0), meets the conditions (prep), skips the
        /// wait of the step. True when the line has ended.
        /// </summary>
        public static bool Drive(AutoTestContext c, string id, Action<StoryState> prep = null, int[] plan = null)
        {
            var s = StoryEvent.Instance.State(id);
            if (StoryEvent.LastError != null) { c.Info($"error of a step: {StoryEvent.LastError}"); StoryEvent.LastError = null; }
            if (s.Closed) return true;
            var key = $"{s.Id}{s.Act}.{s.Step}";
            // an option whose condition is not met (proofs, intimacy...; spirit stones and items: Supply): its message
            // box, captured and closed; the choice comes again and the next option is taken
            if (g.ui.HasUI(UIType.CheckPopup))
            {
                var popup = g.ui.GetUI<UICheckPopup>(UIType.CheckPopup);
                var text = string.Join(" / ", popup.GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text?.Trim()).Where(t => !string.IsNullOrEmpty(t)));
                c.Info($"{key}: condition of the option not met: {text}");
                c.Snap("condition");
                c.Bag["skip_" + key] = (c.Bag.TryGetValue("picked_" + key, out var p) ? (int)p : 0) + 1;
                // its only button (the label depends on the game: "Yes" for the Ok popup)
                popup.btn1?.onClick?.Invoke();
                return false;
            }
            if (DramaUI() != null)
            {
                if (!ReadDrama(c)) return false;
                var labels = DramaOptions().Select(x => x.Item2).ToList();
                if (labels.Count == 0) { DramaNext(); return false; }
                var n = c.Bag.TryGetValue("dramas_" + id, out var v) ? (int)v : 0;
                c.Bag["dramas_" + id] = n + 1;
                var pick = plan != null && n < plan.Length ? Math.Min(plan[n], labels.Count - 1) : 0;
                if (Answers.TryGetValue($"{s.Id}{s.Act}.{s.Step}", out var fixedPick)) pick = Math.Min(fixedPick, labels.Count - 1);
                if (c.Bag.TryGetValue("skip_" + key, out var skip)) pick = Math.Min(Math.Max(pick, (int)skip), labels.Count - 1);
                c.Bag["picked_" + key] = pick;
                c.Info($"{s.Id}{s.Act}.{s.Step}: {string.Join(" | ", labels)} -> {labels[pick]}");
                ChooseOption(labels[pick]);
                return false;
            }
            if (!s.Open) return false;
            prep?.Invoke(s);
            if (s.Battle == null)
            {
                s.NextMonth = GameHelper.GetGameTotalMonth();
                s.Soon = true;
            }
            return false;
        }

        /// <summary>
        /// Lets the drama be read before it is answered (evidence): its text typed out (unchanged since the last poll and
        /// at least 1.5 s + 30 ms a character, at most 8 s), then a screenshot, then the answer at the next poll (the
        /// capture takes ~0.3 s). True when it can be answered now.
        /// </summary>
        private static bool ReadDrama(AutoTestContext c)
        {
            var text = DramaText();
            var now = DateTime.Now;
            var prev = c.Bag.TryGetValue("drama_text", out var o) ? (string)o : null;
            if (prev != text)
            {
                // a new drama (the clock starts), or its text still typing (it grows from the previous one)
                if (string.IsNullOrEmpty(prev) || !text.StartsWith(prev)) c.Bag["drama_since"] = now;
                c.Bag["drama_text"] = text;
                c.Bag.Remove("drama_snap");
                return false;
            }
            var since = (DateTime)c.Bag["drama_since"];
            var need = System.Math.Min(8.0, 1.5 + 0.03 * text.Length);
            if ((now - since).TotalSeconds < need) return false;
            if (!c.Bag.ContainsKey("drama_snap"))
            {
                c.Bag["drama_snap"] = now;
                c.Snap("drama");
                return false;
            }
            if ((now - (DateTime)c.Bag["drama_snap"]).TotalSeconds < 0.6) return false;
            c.Bag.Remove("drama_text");
            c.Bag.Remove("drama_snap");
            return true;
        }

        /// <summary>Dao of Creation loaded: the art of the line was created and the player knows it.</summary>
        public static void CheckArt(AutoTestContext c, StoryState s)
        {
            if (!MOD_nE7UL2.Helper.DocBridge.Ready) { c.Info("Dao of Creation not loaded: no art to check"); return; }
            c.Assert(s.Roles.TryGetValue(StoryLine.ART, out var art), "the art of the line was created");
            var known = MOD_nE7UL2.Helper.DocBridge.ArtsOf(Player.GetUnitId()).Length;
            c.Assert(known > 0, $"art '{MOD_nE7UL2.Helper.DocBridge.BookName(art)}': {known} created art(s) learnt by the player");
        }

        /// <summary>Answers fixed for some steps ("C2.3": act 2 step 3 of line C -> option index), on top of the plan.</summary>
        public static Dictionary<string, int> Answers = new Dictionary<string, int>();

        public static Scenario Build(string scenarioId, string line, string title, Action<AutoTestContext> before, Action<StoryState> prep, string[] endings, int[] plan = null, Action<AutoTestContext, StoryState> after = null, Dictionary<string, int> answers = null)
        {
            var sc = new Scenario { Id = scenarioId, Feature = "StoryEvent", Title = title, Overlay = false }
                .Step("open", c =>
                {
                    DismissDramas();
                    StoryEvent.NoBattles = true;
                    Answers = answers ?? new Dictionary<string, int>();
                    StoryEvent.NoGates = true;   // the long lines (G-L): their acts open without waiting for years / realms
                    Mod.AutoTestEvent.DramaTimeoutSec = 20; // every drama is read and captured before its answer
                    Supply();
                    before?.Invoke(c);
                    // from a clean state (a line may have been opened by another one, e.g. C opens E); the other lines
                    // closed so that only this one shows dramas
                    foreach (var other in StoryEvent.Instance.Lines.Values.Where(x => x.Open && x.Id != line).ToList())
                        StoryLine.Close(other, "test of another line");
                    StoryEvent.Instance.Lines.Remove(line);
                    var s = StoryEvent.Instance.State(line);
                    var opened = StoryEvent.Instance.Open(line, true);
                    c.Assert(opened, $"line {line} opened: roles {string.Join(", ", s.Roles.Select(x => $"{x.Key}={FamilyEvent.Unit(x.Value)?.GetName() ?? x.Value}"))}");
                    // the quest of the line: name, progress (act), guide of the act with names
                    StoryEvent.Instance.UpdateTasks();
                    var task = Player.GetTask(StoryEvent.TaskId(line)).ToArray().FirstOrDefault();
                    var guide = GameTool.LS("story_task_desc_" + line);
                    c.Assert(task != null && !string.IsNullOrEmpty(guide) && !guide.Contains("{"), $"quest of the line: {GameTool.LS("story_name_" + line)} - {guide}");
                    // the first drama waits for the evidence of the quest (next steps)
                    s.Soon = false;
                    s.NextMonth = GameHelper.GetGameTotalMonth() + 1;
                }, 1000)
                .Step("open the Mission window", c =>
                {
                    // a game event of the place may have opened meanwhile; the window opened like its map button
                    DismissDramas();
                    g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.OnTaskClick();
                }, 2500)
                .Step("select the quest", c =>
                {
                    // the quest of the line selected: its guide in Mission Info
                    var ui = g.ui.GetUI<UIPlayerTask>(UIType.PlayerTask);
                    var task = Player.GetTask(StoryEvent.TaskId(line)).ToArray().FirstOrDefault();
                    if (!c.Assert(ui != null && task != null, "Mission window and quest")) return;
                    ui.uiTaskInfo.InitData(task);
                    c.Info($"Mission Info: {GameTool.LS("story_name_" + line)} - {GameTool.LS("story_task_desc_" + line)}");
                }, 1500)
                .Step("mission window", c =>
                {
                    c.Assert(g.ui.HasUI(UIType.PlayerTask), "Mission window opened (screenshot of the step before)");
                    g.ui.CloseUI(UIType.PlayerTask);
                }, 1000);
            // one step per act (its dramas and screenshots grouped in the viewer), then the rest (fail branches) to the ending
            var acts = StoryEvent.Line(line)?.Acts ?? 5;
            for (var a = 0; a < acts; a++)
            {
                var act = a;
                sc = sc.Wait($"{line}{act}", c => Drive(c, line, prep, plan) || StoryEvent.Instance.State(line).Act > act, 600000, 400);
            }
            return sc
                .Wait("to the ending", c => Drive(c, line, prep, plan), 600000, 400)
                .Step("ending", c =>
                {
                    DismissDramas();
                    StoryEvent.NoBattles = false;
                    StoryEvent.NoGates = false;
                    Mod.AutoTestEvent.DramaTimeoutSec = 5;
                    var s = StoryEvent.Instance.State(line);
                    c.Assert(s.Closed && s.Ending != null && endings.Contains(s.Ending), $"line {line} ended: {s.Ending} (expected one of {string.Join(", ", endings)}); flags {string.Join(", ", s.Flags.Where(x => !x.Key.StartsWith("seen_")).Select(x => $"{x.Key}={x.Value}"))}");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_story_end"), "ending in the Taoist log");
                    StoryEvent.Instance.UpdateTasks();
                    c.Assert(!Player.GetTask(StoryEvent.TaskId(line)).ToArray().Any(), "quest of the line removed at the end");
                    after?.Invoke(c, s);
                    // the history of the line (6.6.0): what was said, the player's choices, the ending last
                    var h = s.History;
                    c.Assert(h.Any(x => x.Role != "p" && x.Role != "!"), $"history: {h.Count} lines, {h.Count(x => x.Role != "p" && x.Role != "" && x.Role != "!")} of NPCs, {h.Count(x => x.Role == "")} of narration");
                    c.Assert(h.Any(x => x.Choice && x.Role == "p"), $"history: the player's choices ({h.Count(x => x.Choice)})");
                    // the ending in the history (an epilogue of Dao of Creation may follow it)
                    var endText = StoryLine.T(s, "end_" + s.Ending);
                    var endAt = h.FindLastIndex(x => x.Role == "!" && x.Text == endText);
                    c.Assert(endAt >= 0 && h.Skip(endAt + 1).All(x => x.Role != "!"), $"history: the ending ({endText}), {h.Count - 1 - Math.Max(0, endAt)} line(s) of epilogue after it");
                    c.Assert(h.All(x => x.Year > 0 && x.Month > 0 && !x.Text.Contains("{")), "history: every line dated, no token left");
                    StoryHistoryWindow.Open();
                }, 1500)
                .Step("stories window", c =>
                {
                    // the rail of the lines met (the latest first: this one, chosen), its history on the right: a chat (NPCs
                    // left, the player right, dates), the ending in its title
                    var w = StoryHistoryWindow.Window;
                    var s = StoryEvent.Instance.State(line);
                    var lines = StoryHistoryWindow.Lines();
                    var idx = lines.IndexOf(s);
                    if (!c.Assert(w != null && g.ui.HasUI(UIType.TextInfoLong) && idx >= 0, $"Stories window: line {idx + 1} of {lines.Count} on the rail")) return;
                    c.AssertEqual(0, idx, "the line just ended first on the rail (the latest first)");
                    c.AssertEqual(idx, StoryHistoryWindow.Selected, "the first line of the rail shown at the opening");
                    var rail = StoryHistoryWindow.Rail;
                    if (!c.Assert(rail != null && rail.IsAlive, "the rail beside the window")) return;
                    c.AssertEqual(lines.Count, rail.Rows.Count, $"a row a line on the rail: {string.Join(", ", lines.Select(x => x.Id))}");
                    c.AssertEqual(idx, rail.Selected, "the row of the line shown chosen");
                    // outside the window: the rail ends left of the first column of the window
                    c.Assert(rail.Root.anchoredPosition.x <= w.Columns[0], $"the rail left of the window ({rail.Root.anchoredPosition.x:0} <= {w.Columns[0]:0})");
                    c.Assert(StoryHistoryWindow.Title != null && StoryHistoryWindow.Title.Item.text.Contains(StoryHistoryWindow.Status(s)), $"title: {StoryLine.T(s, "name_" + line)} - {StoryHistoryWindow.Status(s)}");
                    var shown = w.Items.OfType<ModLib.Object.UIItemText>().Where(x => x.IsActive()).Select(x => x.Item.text).ToList();
                    var choice = s.History.LastOrDefault(x => x.Choice);
                    c.Assert(choice == null || shown.Any(x => choice.Text.StartsWith(x.Trim()) || x.Trim().Length > 3 && choice.Text.Contains(x.Trim())), "a choice of the player shown");
                    c.Assert(StoryHistoryWindow.SpeakerColors(s).Values.Distinct().Count() == StoryHistoryWindow.SpeakerColors(s).Count || StoryHistoryWindow.SpeakerColors(s).Count > 8, $"a color per speaker ({StoryHistoryWindow.SpeakerColors(s).Count})");
                    c.Snap("stories");
                }, 1500)
                // several lines (lines of the scenarios before, closed): a click on another entry of the rail shows its
                // history (a step of its own: the screenshot is taken at the end of the frame)
                .Step("stories rail", c =>
                {
                    var lines = StoryHistoryWindow.Lines();
                    if (lines.Count < 2) { c.Info($"{lines.Count} line on the rail: no other to show"); return; }
                    var other = lines[1];
                    var rail = StoryHistoryWindow.Rail;
                    if (!c.Assert(rail != null && rail.Rows.Count > 1, $"the row of {other.Id} on the rail")) return;
                    rail.Rows[1].Button.onClick.Invoke();
                    c.AssertEqual(1, StoryHistoryWindow.Selected, "a click on the second entry: its line shown");
                    c.Assert(StoryHistoryWindow.Title != null && StoryHistoryWindow.Title.Item.text.Contains(StoryLine.T(other, "name_" + other.Id)), $"title: {StoryLine.T(other, "name_" + other.Id)}");
                    c.AssertEqual(lines.Count, rail.Rows.Count, "the rail kept every line");
                    c.AssertEqual(1, rail.Selected, "the row clicked chosen");
                    c.Snap("stories rail other line");
                }, 1000)
                .Step("stories closed", c => CloseAll());
        }
    }

    public class TS01_ColdSword : IScenarioDefinition
    {
        public string Id => "TS-01";
        public Scenario Create() => StoryDriver.Build(Id, "A", "Story A Cold Sword: A0-A5 to an ending", c => StoryDriver.LeaveTown(), s =>
        {
            if (s.Act == 0 && s.Step == 3) StoryDriver.GoToTown();
            else if (s.Act == 2 && s.Step == 2 && s.Roles.TryGetValue("T", out var t)) StoryDriver.GoToTown(t);
            else if (s.Act >= 1 && s.Act != 2) StoryDriver.LeaveTown();
        }, new[] { "A_SectMaster", "A_Companion" });
    }

    public class TS02_OldHuangDebt : IScenarioDefinition
    {
        public string Id => "TS-02";
        public Scenario Create() => StoryDriver.Build(Id, "B", "Story B Old Huang's Debt: B0-B5 to an ending", c => StoryDriver.GoToTown(), s =>
        {
            if (s.Act == 2 && s.Step == 11 && s.Roles.TryGetValue("T", out var t))
            {
                var other = (ModMain.Store?.Towns ?? new MapBuildTown[0]).FirstOrDefault(x => x != null && x.buildData.id != t);
                if (other != null) StoryDriver.GoToTown(other.buildData.id);
            }
        }, new[] { "B_MerchantPrince", "B_Betrayed", "B_Tribute" });
    }

    public class TS03_ExplodingFurnace : IScenarioDefinition
    {
        public string Id => "TS-03";
        // C2 fire control: the right answers (small fire, put the fire out, the lotus now) given by the exam steps' plan
        public Scenario Create() => StoryDriver.Build(Id, "C", "Story C Exploding Furnace: C0-C4 to an ending", c => StoryDriver.GoToTown(), null,
            new[] { "C_MasterAlchemist", "C_Companion", "C_LastExplosion" }, null, null, new Dictionary<string, int> { ["C2.2"] = 1, ["C2.3"] = 1, ["C2.4"] = 0 });
    }

    public class TS04_SwornBrothers : IScenarioDefinition
    {
        public string Id => "TS-04";
        public Scenario Create() => StoryDriver.Build(Id, "D", "Story D Sworn Brothers: D0-D4 to an ending", c => StoryDriver.GoToTown(), null,
            new[] { "D_ThreeSworn", "D_BrotherLost", "D_MurongCompanion", "D_Rivals" }, null, (c, s) =>
            {
                if (s.Ending != "D_ThreeSworn") return;
                // 6.6.0: both brothers join the team; the player struck down, a brother puts a bounty on the killer
                var n = StoryLine.U(s, "N");
                var g2 = StoryLine.U(s, "C");
                c.Assert(n != null && HirePeopleEvent.IsHired(n) && g2 != null && HirePeopleEvent.IsHired(g2), $"{n?.GetName()} and {g2?.GetName()} joined the team");
                var killer = Npcs.FirstOrDefault(x => x != n && x != g2 && !x.isDie && !HirePeopleEvent.IsHired(x));
                if (killer != null && n != null && g2 != null && WantedEvent.Instance != null && !WantedEvent.Disabled)
                {
                    int mn = n.GetUnitMoney(), mc = g2.GetUnitMoney();
                    // the bounty comes from their purses: empty, none
                    n.SetUnitMoney(0); g2.SetUnitMoney(0);
                    var before = WantedEvent.Instance.Bounties.Count;
                    LineD_SwornBrothers.Avenge(killer);
                    c.AssertEqual(before, WantedEvent.Instance.Bounties.Count, "brothers without stones: no bounty");
                    // the richer brother pays it, at most half of his stones
                    var cost = WantedEvent.PersonalCost(WantedEvent.MinReward(killer) * 2, StoryLine.BOUNTY_MONTHS);
                    n.SetUnitMoney(cost * 3);
                    LineD_SwornBrothers.Avenge(killer);
                    var b = WantedEvent.Instance.Bounties.LastOrDefault();
                    c.Assert(WantedEvent.Instance.Bounties.Count == before + 1 && b.TargetId == killer.GetUnitId() && b.PosterId == n.GetUnitId(), $"{n.GetName()} puts a bounty on the killer {killer.GetName()}");
                    c.AssertEqual(cost * 3 - cost, n.GetUnitMoney(), $"paid from his purse: {cost:#,##0}");
                    if (b != null && b.TargetId == killer.GetUnitId()) WantedEvent.Instance.Bounties.Remove(b);
                    n.SetUnitMoney(mn); g2.SetUnitMoney(mc);
                }
                foreach (var u in new[] { n, g2 }) if (u != null && HirePeopleEvent.IsHired(u)) HirePeopleEvent.Dismiss(Player, u);
            });
    }

    public class TS05_HerbGarden : IScenarioDefinition
    {
        public string Id => "TS-05";
        public Scenario Create() => StoryDriver.Build(Id, "E", "Story E Granny's Herb Garden: E0-E4, A Li, garden seclusion", c => StoryDriver.LeaveTown(), s =>
        {
            var o = StoryLine.U(s, "O");
            if (o == null || o.isDie) return;
            // E3 needs her last 3 years; E4 her death
            if (s.Act == 3 && s.Step == 1) o.SetProperty<int>(UnitPropertyEnum.Life, o.GetProperty<int>(UnitPropertyEnum.Age) + 30);
            if (s.Act == 4 && !s.Has("O_dead")) o.Die();
        }, new[] { "E_GardenOfGenerations", "E_Successor", "E_LostChild" }, null, (c, s) =>
        {
            c.Assert(s.Has("Y_born") && s.Roles.ContainsKey("Yrec"), "A Li adopted (a child record of the family)");
            if (s.Ending == "E_GardenOfGenerations")
            {
                c.Assert(LineE_HerbGarden.GardenOpen(s), $"garden seclusion open (intimacy at her death {s.Flag("O_intim")})");
                var point = StoryEvent.GardenPoint(s);
                c.Assert(point != null, $"garden on the world map at {point}");
                StoryEvent.Instance.UpdateGarden();
                c.Assert(StoryEvent.GardenMarkerShown, "garden icon (fruit tree) on the world map");
                // away from the garden: the quest leads there, no window
                StoryDriver.LeaveTown();
                Player.SetUnitPos(new UnityEngine.Vector2Int(point.Value.x + 2, point.Value.y));
                StoryEvent.Instance.UpdateGarden();
                c.Snap("garden-icon-on-the-map");
                var task = Player.GetTask(StoryEvent.GARDEN_TASK_ID).ToArray().FirstOrDefault();
                c.Assert(task != null, "quest \"Granny Shi's garden\" given");
                c.Assert(g.conf.mapPosition.GetItem(StoryEvent.GARDEN_POSITION_ID)?.posiID == $"{point.Value.x}_{point.Value.y}", $"quest position = garden ({g.conf.mapPosition.GetItem(StoryEvent.GARDEN_POSITION_ID)?.posiID})");
                c.Assert(DramaUI() == null, "no garden window away from the garden");
                // at the garden: the window opens
                Player.SetUnitPos(point.Value);
                StoryEvent.Instance.UpdateGarden();
                var labels = DramaOptions().Select(x => x.Item2).ToList();
                c.Assert(labels.Count == StoryEvent.GARDEN_YEARS.Length + 1, $"garden options: {string.Join(" | ", labels)}");
                if (labels.Count > 0) ChooseOption(labels.Last());
            }
        });
    }

    public class TS06_RedLotus : IScenarioDefinition
    {
        public string Id => "TS-06";
        // line G ended as friends (an ally of 6.6.0) and line J with a demon disciple (an enemy at the pavilion)
        public Scenario Create() => StoryDriver.Build(Id, "F", "Story F Red Lotus: allies, the Lotus Pavilion, victory", c => Ended(c), null, new[] { "F_Victory" }, null, (c, s) =>
        {
            c.Assert(s.Has("ally_W"), "Lan Qiu (G, Lifelong Friend) joined the allies");
            c.Assert(s.Flag("F3_foe") != 0, "Xiao Ye (J, Demon Disciple) fought at the pavilion");
            var hired = s.Roles.Keys.Where(k => k.StartsWith("ally_") && s.Has("hired_" + k.Substring(5))).Select(k => FamilyEvent.Unit(s.Roles[k])).Where(u => u != null).ToList();
            var team = HirePeopleEvent.Instance.TeamData.TryGetValue(Player.GetUnitId(), out var t) ? t : new List<string>();
            c.Assert(!hired.Any(u => team.Contains(u.GetUnitId())), $"allies hired for the battle dismissed ({hired.Count} hired)");
        });

        /// <summary>Lines G (G_Friend) and J (J_Demon) ended, with living NPCs of their roles.</summary>
        private static void Ended(AutoTestContext c)
        {
            var npcs = Npcs.Where(x => !x.isDie && !HirePeopleEvent.IsHired(x) && !StoryEvent.Instance.TakenUnits().Contains(x.GetUnitId())).Take(2).ToList();
            if (!c.Assert(npcs.Count == 2, "two NPCs for the endings of G and J")) return;
            foreach (var (line, role, ending, u) in new[] { ("G", "W", "G_Friend", npcs[0]), ("J", "J", "J_Demon", npcs[1]) })
            {
                StoryEvent.Instance.Lines.Remove(line);
                var st = StoryEvent.Instance.State(line);
                st.Roles[role] = u.GetUnitId();
                st.Ending = ending;
                st.Closed = true;
                st.Open = false;
            }
            c.Info($"G_Friend: {npcs[0].GetName()}, J_Demon: {npcs[1].GetName()}");
            c.AssertEqual(1, LineF_RedLotus.Enemies().Count(x => x.line == "J"), "the demon disciple stands with the Lady");
        }
    }

    // ---- the long lines G-L (their acts open at once in the tests: StoryEvent.NoGates)

    public class TS07_HundredYearWager : IScenarioDefinition
    {
        public string Id => "TS-07";
        public Scenario Create() => StoryDriver.Build(Id, "G", "Story G Hundred-Year Wager: G0-G5 over a century, to an ending", null, null,
            new[] { "G_Friend", "G_Rival", "G_Surpassed", "G_Grave" });
    }

    public class TS08_RoadsideInn : IScenarioDefinition
    {
        public string Id => "TS-08";
        public Scenario Create() => StoryDriver.Build(Id, "H", "Story H Roadside Inn: H0-H5, the wedding, the fire, her son, her last years", c => StoryDriver.GoToTown(), null,
            new[] { "H_InnOfAges", "H_Lineage", "H_Ashes" }, null, (c, s) =>
            {
                c.Assert(s.Roles.ContainsKey("R") && s.Roles.ContainsKey("K2"), "her husband and her son cast");
                c.Assert(LineH_RoadsideInn.InnStands(s) == (s.Ending != "H_Ashes"), "the inn stands unless burned (read by line J)");
            });
    }

    public class TS09_SealedTomb : IScenarioDefinition
    {
        public string Id => "TS-09";
        public Scenario Create() => StoryDriver.Build(Id, "I", "Story I Sealed Tomb: the map, the halls, Gu's betrayal, the tomb owner", c => StoryDriver.LeaveTown(), null,
            new[] { "I_Heir", "I_FreedSoul", "I_Sealer", "I_Looted" });
    }

    public class TS10_CursedDisciple : IScenarioDefinition
    {
        public string Id => "TS-10";
        // J1: mercy twice (option 0), J5: side by side against the sect master (option 0)
        public Scenario Create() => StoryDriver.Build(Id, "J", "Story J Cursed Disciple: the execution ground, 3 lessons, the hunters, the last duel", c => StoryDriver.GoToTown(), null,
            new[] { "J_Righteous", "J_Demon", "J_Sealed" }, null, (c, s) =>
            {
                c.Assert(s.Flag("mercy") + s.Flag("strength") + s.Flag("freedom") >= 3, $"3 lessons taught (mercy {s.Flag("mercy")}, strength {s.Flag("strength")}, freedom {s.Flag("freedom")})");
                // the righteous disciple walks with his master (6.6.0)
                var j = StoryLine.U(s, "J");
                if (s.Ending == "J_Righteous") c.Assert(j != null && HirePeopleEvent.IsHired(j), $"{j?.GetName()} joined the team");
                if (j != null && HirePeopleEvent.IsHired(j)) HirePeopleEvent.Dismiss(Player, j);
            });
    }

    public class TS11_ThunderRemnant : IScenarioDefinition
    {
        public string Id => "TS-11";
        public Scenario Create() => StoryDriver.Build(Id, "K", "Story K Thunder Remnant: the voice, the platform, his descendants, the second tribulation", null, null,
            new[] { "K_Guided", "K_Devourer", "K_SecondChance" }, null, (c, s) =>
            {
                // K0 (script): the scar of the ninth bolt, a story item
                c.Assert(Player.GetUnitPropCount(StoryLine.ITEM_THUNDER_SCAR) > 0, "the Thunder Scar (story item) given in K0");
                // Guided (6.6.0): the next trial of lightning strikes at 70 %, once
                if (s.Ending == "K_Guided")
                {
                    c.AssertEqual(LineK_ThunderRemnant.GUIDED_RATE, LineK_ThunderRemnant.LightningRate(), "the next trial of lightning at 70 %");
                    LineK_ThunderRemnant.TrialDone();
                    c.AssertEqual(1f, LineK_ThunderRemnant.LightningRate(), "used once");
                }
            });
    }

    public class TS12_HeartDemon : IScenarioDefinition
    {
        public string Id => "TS-12";
        public Scenario Create() => StoryDriver.Build(Id, "L", "Story L Heart Demon: dreams of the other lines, the mirror lake, the copy, clear heart", null, null,
            new[] { "L_ClearHeart", "L_Scarred", "L_Embraced" }, null, (c, s) =>
            {
                c.Assert(!string.IsNullOrEmpty(LineL_HeartDemon.Dreams()), $"dreams of the other lines: {LineL_HeartDemon.Dreams()}");
                // L1 (script): three regrets shown, read from the endings of the other lines when there are some
                var regrets = new[] { 1, 2, 3 }.Select(n => s.Flag("regret" + n) - 1).ToArray();
                c.Assert(regrets.All(i => i >= 0 && i < LineL_HeartDemon.REGRETS.Length), $"3 regrets at the lake: {string.Join(", ", regrets.Select(i => i >= 0 && i < LineL_HeartDemon.REGRETS.Length ? LineL_HeartDemon.REGRETS[i].key : "?"))}");
                // L3: the copy fought (the player's looks and arts) and gone back into the mirror
                c.Assert(s.Flag("L3_copy") != 0, "the copy of the player fought in L3");
            });
    }

    // ---- the lines of 6.0 (the new cultivation paths and the estates)

    public class TS13_OldTieForge : IScenarioDefinition
    {
        public string Id => "TS-13";
        public Scenario Create() => StoryDriver.Build(Id, "M", "Story M Old Tie's Forge: the burned hand, the ore of the vein, the apprentice, the guild, the last blade", c => StoryDriver.GoToTown(), null,
            new[] { "M_Masterwork", "M_Heir", "M_Secret" }, null, (c, s) =>
                c.Assert(!ArtisanEvent.Enabled || ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Forge) >= 1, $"the player learned the forge (rank {ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Forge)})"));
    }

    public class TS14_HouseSeven : IScenarioDefinition
    {
        public string Id => "TS-14";
        // the player needs a house: one is bought in the town of the test (released after)
        public Scenario Create() => StoryDriver.Build(Id, "N", "Story N House on the Old Street: the cellar, the bandits, the notes, the attack, the street's verdict", c =>
            {
                StoryDriver.GoToTown();
                var town = Player.GetMapBuild<MapBuildTown>();
                if (town != null) c.Bag["ts14_estate"] = Newtonsoft.Json.JsonConvert.SerializeObject(EstateEvent.Get(town));
                if (town != null && !EstateEvent.HasHouse(town, Player))
                {
                    // a free plot, else a mortal house (a town grown for years has no free plot): lent, given back after
                    var plots = EstateEvent.Get(town)?.Plots;
                    var p = plots?.FirstOrDefault(x => x.Level <= 0 && x.OwnerId == null && x.MainIndex == null) ?? plots?.FirstOrDefault(EstateEvent.IsMortalHome);
                    if (p != null) { c.Bag["ts14_level"] = p.Level; p.OwnerId = Player.GetUnitId(); p.Level = System.Math.Max(1, p.Level); c.Bag["ts14_plot"] = p; }
                }
                c.Assert(LineN_HouseSeven.HouseTown() != null, $"a house of the player ({LineN_HouseSeven.HouseTown()?.name})");
            }, null,
            new[] { "N_Home", "N_Manor", "N_Empty" }, null, (c, s) =>
            {
                // the estate (6.6.0): Manor raises the house (or its garden, or the land in stones); Home: half the house tax
                var town = LineN_HouseSeven.Town(s);
                var h = town == null ? null : EstateEvent.HouseOf(town, Player);
                if (s.Ending == "N_Manor")
                    c.Assert(s.Flag("manor_level") >= LineN_HouseSeven.MANOR || s.Flag("manor_garden") > 0 || s.Flag("manor_stones") > 0,
                        $"the street pulled down: house level {h?.Level} (flag {s.Flag("manor_level")}), garden {s.Flag("manor_garden")}, stones {s.Flag("manor_stones")}");
                if (s.Ending == "N_Home" && h != null)
                    c.AssertEqual(LineN_HouseSeven.HOME_TAX, (float)LineN_HouseSeven.HouseTaxRate(town, h), "the street pays half of the house tax");
                if (town != null && c.Bag.TryGetValue("ts14_estate", out var est))
                {
                    EstateEvent.Instance.Towns[town.buildData.id] = Newtonsoft.Json.JsonConvert.DeserializeObject<EstateEvent.TownEstate>((string)est);
                    EstateEvent.Touch();
                }
                else if (c.Bag.TryGetValue("ts14_plot", out var o)) { var p = (EstateEvent.Plot)o; p.OwnerId = null; p.Level = (int)c.Bag["ts14_level"]; }
            });
    }

    public class TS15_AshesOfTown : IScenarioDefinition
    {
        public string Id => "TS-15";
        public Scenario Create() => StoryDriver.Build(Id, "O", "Story O Ashes of the Town: the child in the ashes, the question, the training, the new town", null, null,
            new[] { "O_Atonement", "O_Ashes", "O_Rebuilt" });
    }

    public class TS16_SenseVoice : IScenarioDefinition
    {
        public string Id => "TS-16";
        public Scenario Create() => StoryDriver.Build(Id, "P", "Story P Heartbeat in the Stone: the sense finds him, the stone man, the body, his tribulation", c => StoryDriver.LeaveTown(), null,
            new[] { "P_Brothers", "P_Alone", "P_Devourer" }, null, (c, s) =>
                c.Assert(!BodyCulEvent.Enabled || BodyCulEvent.GetLevel(Player) >= 1, $"the player refines the body (level {BodyCulEvent.GetLevel(Player)})"));
    }

    // ---- the lines of 6.2 (Dao of Creation; without it the dialogue is tested, not the arts)

    public class TS17_NamelessArt : IScenarioDefinition
    {
        public string Id => "TS-17";
        public Scenario Create() => StoryDriver.Build(Id, "Q", "Story Q Nameless Art: the outcast, the first art, the sect's claim, the manual", null, null,
            new[] { "Q_Founder", "Q_Lost", "Q_Traitor" }, null, StoryDriver.CheckArt);
    }

    public class TS18_LastHeir : IScenarioDefinition
    {
        public string Id => "TS-18";
        public Scenario Create() => StoryDriver.Build(Id, "R", "Story R For One Heir Only: three trials, the theft, the heir, the art handed on", null, null,
            new[] { "R_Lineage", "R_Buried", "R_Stolen" }, null, StoryDriver.CheckArt);
    }

    // ---- the line of 6.3 (recovery of the potions, PillBodyEvent)

    public class TS19_MedicineKing : IScenarioDefinition
    {
        public string Id => "TS-19";
        // outside towns; first options: the page found, a potion given to the village, the player tastes the poison, ending Heal
        public Scenario Create() => StoryDriver.Build(Id, "S", "Story S Medicine King's Testament: the lair, the plague village, the poison, the last page", c =>
            {
                StoryDriver.LeaveTown();
                c.Bag["ts19_heal"] = PillBodyEvent.Instance.KingHeal;
                c.Bag["ts19_focus"] = PillBodyEvent.Instance.KingFocus;
            }, null,
            new[] { "S_Heal", "S_Focus", "S_Fragment" }, null, (c, s) =>
            {
                c.Assert(s.Ending != "S_Heal" || PillBodyEvent.Instance.KingHeal, $"ending {s.Ending}: the perk of the potions kept");
                PillBodyEvent.Instance.KingHeal = (bool)c.Bag["ts19_heal"];
                PillBodyEvent.Instance.KingFocus = (bool)c.Bag["ts19_focus"];
            });
    }

    public class TS20_HeavenlyLedger : IScenarioDefinition
    {
        public string Id => "TS-20";
        // first options: "How thick?", every entry stood by, every witness thanked, the page chased, "Write my name"
        public Scenario Create() => StoryDriver.Build(Id, "T", "Story T The Heavenly Ledger: the summons, the audit, the witnesses, the missing page, the verdict", null, null,
            new[] { "T_Registered", "T_Torn", "T_Mortal" }, null, (c, s) =>
            {
                c.Assert(s.Ending != "T_Registered" || Player.GetLuck(LineT_HeavenlyLedger.LUCK_REGISTERED) != null, $"ending {s.Ending}: the destiny of the Register");
                Player.DelLuck(LineT_HeavenlyLedger.LUCK_REGISTERED);
            });
    }

    public class TS21_FirstBlood : IScenarioDefinition
    {
        public string Id => "TS-21";
        // first options: lead, fight {E} (won) and spare, the young one held on, "Become one"
        public Scenario Create() => StoryDriver.Build(Id, "U", "Story U The First Blood: the blood moon, the council, the rival, the descent, the Ancestor", null, null,
            new[] { "U_United", "U_Sealed", "U_Primordial" }, null, (c, s) =>
            {
                c.Assert(s.Ending != "U_United" || Player.GetLuck(LineU_FirstBlood.LUCK_UNITED) != null, $"ending {s.Ending}: the destiny of the mingled blood");
                c.Assert(!s.Has("k_saved") || StoryEvent.PreferredHeirs().Any(x => x.GetUnitId() == s.Roles["K"]), "the young one saved: a preferred heir");
                Player.DelLuck(LineU_FirstBlood.LUCK_UNITED);
                Player.DelLuck(LineU_FirstBlood.LUCK_BLOOD_GIVEN);
            });
    }

    public class TS22_WeighingBell : IScenarioDefinition
    {
        public string Id => "TS-22";
        // first options: carry the bell, grain bought, the seller exposed (spar won), the unseen deed: Saint
        public Scenario Create() => StoryDriver.Build(Id, "V", "Story V The Weighing Bell: the bell, the starving town, the merit seller, the silent bell", null, null,
            new[] { "V_Saint", "V_Keeper", "V_Hollow" }, null, (c, s) =>
            {
                c.Assert(s.Ending != "V_Saint" || Player.GetLuck(LineV_WeighingBell.LUCK_SAINT) != null, $"ending {s.Ending}: the destiny of the saint");
                Player.DelLuck(LineV_WeighingBell.LUCK_SAINT);
            });
    }

    public class TS23_DebtCollector : IScenarioDefinition
    {
        public string Id => "TS-23";
        // first options: the collector, stones paid, the avenger lets strike, the debt shifted: Shifted (karma 0)
        public Scenario Create() => StoryDriver.Build(Id, "W", "Story W The Debt Collector: the dead, the instalment, the avenger, the bargain", null, null,
            new[] { "W_Atoned", "W_Sovereign", "W_Shifted" }, null, (c, s) =>
            {
                c.Assert(s.Ending == "W_Sovereign" || MeritEvent.MeritOf(Player) >= 0, $"ending {s.Ending}: no karma left (merit {MeritEvent.MeritOf(Player)})");
            });
    }

    public class TS24_MendingBond : IScenarioDefinition
    {
        public string Id => "TS-24";
        // the letter followed, {P} found in {T} (the player moved there), sorry, the three things: Mended
        public Scenario Create() => StoryDriver.Build(Id, "X", "Story X Mending the Bond: the letter, the town, three things, the answer", null,
            s => { if (s.Act == 1 && s.Roles.TryGetValue("T", out var t)) StoryDriver.GoToTown(t); },
            new[] { "X_Mended", "X_Parted", "X_LetGo" }, null, (c, s) => c.Info($"points {s.Flag("points")}, intimacy {StoryLine.Intim(s, "P")}"));
    }

    // ---- the bounty hunter's life HA-HH (6.6.2, docs/Taoist/11-Bounty-Hunters-Draft.md section 6): first options

    public class TS25_OldHunter : IScenarioDefinition
    {
        public string Id => "TS-25";
        // the partner, the trail lesson, the son's contract told, the demon lord killed together: Partner (the old hunter's eye)
        public Scenario Create() => StoryDriver.Build(Id, "HA", "Story HA The Old Hunter's Last Contract: the lesson, the son's contract, the demon lord", c => StoryDriver.GoToTown(), null,
            new[] { "HA_Partner", "HA_Retirement", "HA_Betrayal" }, null, (c, s) =>
                c.Assert(s.Ending != "HA_Partner" || LineHA_OldHunter.OldHunterEye, "Partner: a bought location stays fresh twice as long"));
    }

    public class TS26_WrongFace : IScenarioDefinition
    {
        public string Id => "TS-26";
        // the widow heard, the poster's past bought, the poster beaten: Justice (the widow's bounty on it)
        public Scenario Create() => StoryDriver.Build(Id, "HB", "Story HB The Wrong Face: the widow, the truth, the poster", null, null,
            new[] { "HB_Justice", "HB_Silence", "HB_Guilt" });
    }

    public class TS27_HuntedHunter : IScenarioDefinition
    {
        public string Id => "TS-27";
        // the guild's bounty, the poisoner, the archer, the disguise, the master beaten: Guild Master (its bounty cancelled)
        public Scenario Create() => StoryDriver.Build(Id, "HC", "Story HC Hunted Hunter: the Crow Guild's three, its master", null, null,
            new[] { "HC_GuildMaster", "HC_Truce", "HC_LoneWolf" }, null, (c, s) =>
                c.Assert(s.Ending == "HC_LoneWolf" || !WantedEvent.On(Player).Any(x => s.Roles.TryGetValue("G", out var gid) && x.PosterId == gid), "the guild's bounty on the player cancelled"));
    }

    public class TS28_CopperChild : IScenarioDefinition
    {
        public string Id => "TS-28";
        // the coins refused, the bandit fought and killed, the elder of his sect: The Elder's Wrath
        public Scenario Create() => StoryDriver.Build(Id, "HD", "Story HD The Child Who Pays in Copper: the bandit, his sect's elder", c => StoryDriver.GoToTown(), null,
            new[] { "HD_Hero", "HD_Copper", "HD_Wrath" });
    }

    public class TS29_CompanionBounty : IScenarioDefinition
    {
        public string Id => "TS-29";
        // the notice, the past faced together, the poster fought: Together (the bounties on the companion cancelled)
        public Scenario Create() => StoryDriver.Build(Id, "HE", "Story HE The Bounty on My Companion: the past, the poster", null, null,
            new[] { "HE_Together", "HE_Buried", "HE_Lost" }, null, (c, s) =>
                c.Assert(s.Ending == "HE_Lost" || !WantedEvent.On(StoryLine.U(s, "P")).Any(), "no bounty left on the companion"));
    }

    public class TS30_PriceOfAName : IScenarioDefinition
    {
        public string Id => "TS-30";
        // the blackmailer paid twice: Bought Silence
        public Scenario Create() => StoryDriver.Build(Id, "HF", "Story HF The Price of a Name: the letter, the informant, the second price", null, null,
            new[] { "HF_Silenced", "HF_Bought", "HF_Exposed" });
    }

    public class TS31_Apprentice : IScenarioDefinition
    {
        public string Id => "TS-31";
        // taken on, the first hunt, the lesson the hard way: Proud Master (the apprentice's fame)
        public Scenario Create() => StoryDriver.Build(Id, "HG", "Story HG The Hunter's Apprentice: the first hunt, the wrong bounty", null, null,
            new[] { "HG_Proud", "HG_Fallen", "HG_Buried" }, null, (c, s) =>
                c.Assert(s.Ending != "HG_Proud" || WantedEvent.FameOf(StoryLine.U(s, "A")) > 0, $"the apprentice's hunter fame: {WantedEvent.FameOf(StoryLine.U(s, "A"))}"));
    }

    public class TS32_GhostOnTheBoard : IScenarioDefinition
    {
        public string Id => "TS-32";
        // the presence three times, the trap, walk beside me: Guardian Shadow (it joins the player's ambushes)
        public Scenario Create() => StoryDriver.Build(Id, "HH", "Story HH Ghost on the Board: the presence, the trap, the promise", null, null,
            new[] { "HH_Guardian", "HH_DebtPaid", "HH_LastHunt" }, null, (c, s) =>
                c.Assert(s.Ending != "HH_Guardian" || LineHH_GhostOnTheBoard.GuardianId == s.Roles["G"], "the guardian joins the ambushes"));
    }
}
