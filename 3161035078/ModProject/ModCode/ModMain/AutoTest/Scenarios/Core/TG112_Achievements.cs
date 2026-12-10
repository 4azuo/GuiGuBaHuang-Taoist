using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-112 (achievements, ModLib AchievementHelper + TaoistAchievements, 6.6.0): the game's achievements are read and
    /// declared with 3 tiers of Taoist each; a mod's achievement (declared by the test) is achieved by its condition (kept
    /// for every game: a record with the character and the date), a condition that throws is skipped; turned off in this
    /// save it leaves Active; an applied achievement adds its stat to the battle pipeline (StatBonus, x realm for the flat
    /// ones) and, with Dao of Creation, its resistance; a new game takes 500 P a level; a tier needs its difficulty and its
    /// score and an achievement achieved in this save; the windows (Taoist Settings, toggle mode) show a card each. The
    /// records, the save's choice, the score and the applied ones are put back.
    /// </summary>
    public class TG112_Achievements : IScenarioDefinition
    {
        public string Id => "TG-112";
        private const string TEST = "tg112";
        private static readonly string[] IDS = { "tg112.evade", "tg112.flat", "tg112.never", "tg112.broken", "tg112.res" };

        public Scenario Create()
        {
            HashSet<string> applied0 = null, off0 = null;
            int score0 = 0, penalty0 = 0;
            return new Scenario { Id = Id, Feature = "AchievementHelper/TaoistAchievements", Title = "Achievements: declared, achieved, applied, chosen at the new save", Overlay = false }
                .Step("declared", c =>
                {
                    var game = TaoistAchievements.Game(true);
                    c.Info($"achievements of the game: {game.Count}, achieved {game.Count(x => x.Achieved)}; fields of a row: {string.Join(", ", game.FirstOrDefault()?.Fields.Keys ?? Enumerable.Empty<string>())}");
                    c.Info($"game manager: {AchievementHelper.FindGameManager()?.GetType().FullName ?? "not found"}; achieved ids from: {(AchievementHelper.FindAchievedIds() != null ? AchievementHelper.AchievedSource : "not found")}");
                    c.Info($"levels of the game's achievements (Difficulty): {string.Join(", ", game.GroupBy(x => x.Level).OrderBy(x => x.Key).Select(x => $"{x.Key}: {x.Count()}"))}");
                    var all = AchievementHelper.All();
                    c.Assert(game.Count == 0 || all.Count(x => x.Group == AchievementHelper.GAME) == game.Count, $"every achievement of the game declared ({all.Count(x => x.Group == AchievementHelper.GAME)} of {game.Count})");
                    c.Assert(game.Count == 0 || all.Count(x => x.Group == TaoistAchievements.GROUP) == game.Count * TaoistAchievements.TIERS.Length, $"{TaoistAchievements.TIERS.Length} tiers of Taoist each");
                    c.Assert(all.All(x => x.SafeLevel >= 1 && x.SafeLevel <= 6 && x.Stats.Count == 1 && !string.IsNullOrEmpty(AchievementHelper.DescribeOf(x))), "a level 1-6, one stat and its text each");
                    c.Assert(game.All(x => !string.IsNullOrEmpty(x.Name)), "the names of the game's achievements read");
                })
                .Step("a mod's achievements", c =>
                {
                    applied0 = new HashSet<string>(AchievementEvent.Instance.Applied);
                    off0 = new HashSet<string>(ModAchievementSaveEvent.Instance.Off);
                    score0 = SMLocalConfigsEvent.Instance.Configs.Score;
                    penalty0 = AchievementEvent.Instance.Penalty;
                    foreach (var id in IDS) AchievementHelper.Lock(id);
                    var evade = new AchievementDef { Id = IDS[0], Name = "TG-112 evade", Condition = "always", Level = 2, IsMet = () => true };
                    evade.Stats["EvadeChance"] = 1.5;
                    var flat = new AchievementDef { Id = IDS[1], Name = "TG-112 flat", Condition = "always", Level = 4, IsMet = () => true };
                    flat.Stats["MinDamage"] = 3;
                    var never = new AchievementDef { Id = IDS[2], Name = "TG-112 never", Condition = "never", Level = 6, IsMet = () => false };
                    var broken = new AchievementDef { Id = IDS[3], Name = "TG-112 broken", Condition = "throws", Level = 1, IsMet = () => throw new InvalidOperationException("on purpose") };
                    var res = new AchievementDef { Id = IDS[4], Name = "TG-112 resist", Condition = "always", Level = 3, IsMet = () => true };
                    res.Stats[TaoistAchievements.RESIST + "Poison"] = 6;
                    AchievementHelper.Register(TEST, evade, flat, never, broken, res);
                    var got = AchievementHelper.CheckAll().Select(x => x.Id).ToList();
                    c.Assert(got.Contains(IDS[0]) && got.Contains(IDS[1]) && got.Contains(IDS[4]), $"achieved by their condition: {string.Join(", ", got.Where(IDS.Contains))}");
                    c.Assert(!AchievementHelper.IsUnlocked(IDS[2]), "a condition not met: not achieved");
                    c.Assert(!AchievementHelper.IsUnlocked(IDS[3]), "a condition that throws: skipped");
                    var r = AchievementHelper.RecordOf(IDS[0]);
                    c.Assert(r != null && r.Player == Player.GetName() && r.Year == GameHelper.GetGameYear(), $"record: {r?.Player}, year {r?.Year}, {r?.At}");
                    c.Assert(!AchievementHelper.Unlock(IDS[0]), "achieved once only");
                    c.Assert(AchievementHelper.CheckAll().All(x => !IDS.Contains(x.Id)), "checked again: nothing new");
                })
                .Step("on / off in the save", c =>
                {
                    c.Assert(AchievementHelper.Active(TEST).Any(x => x.Id == IDS[0]), "achieved and on: active");
                    AchievementHelper.SetOff(IDS[0], true);
                    c.Assert(ModAchievementSaveEvent.Instance.Off.Contains(IDS[0]) && !AchievementHelper.Active(TEST).Any(x => x.Id == IDS[0]), "turned off in this save: not active");
                    c.Assert(!(ModAchievementEvent.Instance.PendingOff.Contains(IDS[0])), "in a game: the choice of the save, not of the next new game");
                    AchievementHelper.SetOff(IDS[0], false);
                    c.AssertEqual(1.5d + 0, AchievementHelper.StatTotal("EvadeChance", TEST), "StatTotal of the active ones");
                })
                .Step("applied stats", c =>
                {
                    var id = Player.GetUnitId();
                    AchievementEvent.Instance.Applied.Clear();
                    StatBonus.InvalidateAll();
                    var evade0 = StatBonus.Of(Player, "EvadeChance");
                    var min0 = StatBonus.Of(Player, "MinDamage");
                    var res0 = TaoistSources.Resist(Player, "Poison");
                    AchievementEvent.Instance.Applied.UnionWith(new[] { IDS[0], IDS[1], IDS[4] });
                    StatBonus.InvalidateAll();
                    c.Assert(Math.Abs(StatBonus.Of(Player, "EvadeChance") - evade0 - 1.5) < 0.01 || StatBonus.Of(Player, "EvadeChance") >= StatBonus.CAPS["EvadeChance"] - 0.01,
                        $"evasion {evade0:0.##} -> {StatBonus.Of(Player, "EvadeChance"):0.##} (+1.5, or the cap)");
                    c.AssertEqual(min0 + 3 * Math.Max(1, Player.GetGradeLvl()), StatBonus.Of(Player, "MinDamage"), $"min damage +3 x realm {Player.GetGradeLvl()}");
                    c.Assert(Math.Abs(TaoistSources.Resist(Player, "Poison") - Math.Min(100, res0 + 6)) < 0.01, $"poison resistance {res0:0.#} -> {TaoistSources.Resist(Player, "Poison"):0.#} (+6)");
                    var npc = g.world.unit.GetUnits().ToArray().FirstOrDefault(x => !x.IsPlayer() && !x.isDie);
                    if (npc != null) c.AssertEqual(0d, TaoistAchievements.Stat(npc, "EvadeChance"), "an NPC: nothing");
                    var d = StatBonus.Breakdown(Player, "EvadeChance");
                    c.Assert(d.Sources.Any(s => s.source == TaoistAchievements.SOURCE), "the source on the stats page");
                })
                .Step("new game", c =>
                {
                    // as at month 1 of a new game: the achievements on applied, their P taken
                    var cfg = SMLocalConfigsEvent.Instance.Configs;
                    var before = cfg.Score;
                    AchievementEvent.Instance.ApplyNewGame();
                    var active = AchievementHelper.Active();
                    var p = active.Sum(x => TaoistAchievements.Penalty(x.SafeLevel));
                    c.AssertEqual(active.Count, AchievementEvent.Instance.Applied.Count, $"{active.Count} applied");
                    c.AssertEqual(before - p, cfg.Score, $"score -{p} P (100 a level)");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_achievements") || active.Count == 0, "in the Taoist log");
                })
                .Step("tiers", c =>
                {
                    var t = TaoistAchievements.TIERS;
                    c.Assert(TaoistAchievements.TierMet(true, false, t[0].gameLvl, t[0].score, t[0]), "achieved in this save at the difficulty and the score: met");
                    c.Assert(!TaoistAchievements.TierMet(true, true, 5, 999999, t[0]), "achieved before the save: not met");
                    c.Assert(!TaoistAchievements.TierMet(true, false, t[2].gameLvl - 1, t[2].score, t[2]), "an easier difficulty: not met");
                    c.Assert(!TaoistAchievements.TierMet(true, false, t[2].gameLvl, t[2].score - 1, t[2]), "a lower score: not met");
                    c.Info($"this save: difficulty {TaoistAchievements.GameLevel()}, score {TaoistAchievements.Score()}, game achievements at its start {AchievementEvent.Instance.GameAtStart.Count}");
                })
                .Step("own achievements", c =>
                {
                    // Taoist's own (storylines, paths): declared with their texts; conditions read the save (not unlocked here:
                    // the records are global)
                    var own = AchievementHelper.All().Where(x => x.Id.StartsWith(TaoistOwnAchievements.PREFIX)).ToList();
                    c.AssertEqual(TaoistOwnAchievements.Specs().Count(), own.Count, $"{own.Count} own achievements declared");
                    c.Assert(own.All(x => !string.IsNullOrEmpty(x.Name) && !x.Name.Contains("{") && !x.Condition.Contains("{")), "names and conditions written (arguments filled)");
                    c.AssertEqual(2, own.Select(x => x.Group).Distinct().Count(), $"2 groups: {string.Join(", ", own.Select(x => x.Group).Distinct())}");
                    var a = MOD_nE7UL2.Story.StoryEvent.Instance.State("A");
                    var ending0 = a.Ending;
                    try
                    {
                        a.Ending = "A_Companion";
                        c.Assert(TaoistOwnAchievements.Met("story_A"), "line A ended: its achievement met");
                        c.Assert(TaoistOwnAchievements.Met("best_A_Companion"), "best ending A_Companion: met");
                        c.Assert(TaoistOwnAchievements.Met("story_first"), "a storyline finished: met");
                        a.Ending = "A_Traitor";
                        c.Assert(!TaoistOwnAchievements.Met("best_A_Companion"), "another ending: the best one not met");
                    }
                    finally { a.Ending = ending0; }
                    var met = TaoistOwnAchievements.Specs().Where(x => !x.id.StartsWith("story_") && !x.id.StartsWith("best_")).Where(x => TaoistOwnAchievements.Met(x.id)).Select(x => x.id).ToList();
                    c.Info($"paths met in this save: {(met.Count == 0 ? "none" : string.Join(", ", met))}");
                })
                .Step("window", c =>
                {
                    TaoistWindows.Open1(() => AchievementWindow.Create());
                }, 1500)
                .Step("window shown", c =>
                {
                    var all = AchievementHelper.All();
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) && AchievementWindow.Window != null, "the achievements window");
                    // a page a mod (ModLib 2.4.0): its button on top, its cards only; every card on one of the pages
                    var pages = AchievementWindow.Pages(all);
                    c.AssertEqual(pages.Count, (AchievementWindow.Rail != null && AchievementWindow.Rail.IsAlive ? AchievementWindow.Rail.Rows.Count : 0), $"a row a mod on the rail beside the window: {string.Join(", ", pages.Select(x => AchievementWindow.PageName(x, all)))}");
                    c.AssertEqual(AchievementHelper.GAME, pages[0], "the game's achievements first");
                    // an endless list (BATCH_SIZE cards, the next ones when scrolled near the end): every card built once
                    var cards = 0;
                    var biggest = 0;
                    for (var i = 0; i < pages.Count; i++)
                    {
                        AchievementWindow.ShowPage(i);
                        var mine = all.Count(x => (x.ModId ?? string.Empty) == pages[i]);
                        c.AssertEqual(mine, AchievementWindow.Total, $"page {AchievementWindow.PageName(pages[i], all)}: {mine} cards");
                        c.AssertEqual(System.Math.Min(AchievementWindow.BATCH_SIZE, mine), AchievementWindow.Cards.Count, $"page {AchievementWindow.PageName(pages[i], all)}: the first {AchievementWindow.BATCH_SIZE} built");
                        var batches = 1;
                        while (AchievementWindow.LoadMore()) batches++;
                        c.AssertEqual(mine, AchievementWindow.Cards.Count, $"page {AchievementWindow.PageName(pages[i], all)}: every card after {batches} batches");
                        cards += AchievementWindow.Cards.Count;
                        if (mine > all.Count(x => (x.ModId ?? string.Empty) == pages[biggest])) biggest = i;
                    }
                    c.AssertEqual(all.Count, cards, "every achievement on a page");
                    // a click on a row of the rail shows its page, the row chosen
                    if (pages.Count > 1 && AchievementWindow.Rail != null)
                    {
                        AchievementWindow.Rail.Rows[1].Button.onClick.Invoke();
                        c.AssertEqual(1, AchievementWindow.Page, "a click on the second row of the rail: its page shown");
                        c.AssertEqual(1, AchievementWindow.Rail.Selected, "the row of the page shown chosen");
                    }
                    // the biggest page, scrolled to the end: the next cards built by the scroll itself
                    AchievementWindow.ShowPage(biggest);
                    var before = AchievementWindow.Cards.Count;
                    var sc = AchievementWindow.Window.Items.OfType<UIItemScroll>().FirstOrDefault();
                    if (sc != null) { sc.Scroll.verticalNormalizedPosition = 0f; sc.CheckNearEnd(); }
                    c.Assert(AchievementWindow.Total <= before || AchievementWindow.Cards.Count > before, $"scrolled to the end: {before} -> {AchievementWindow.Cards.Count} cards of {AchievementWindow.Total}");
                    c.Snap("achievements endless");
                    // the search: the name of one card finds it; a word of nothing finds none; cleared: the whole page
                    AchievementWindow.ShowPage(pages.IndexOf(TEST));
                    c.Assert(AchievementWindow.SearchBox != null, "the search box");
                    AchievementWindow.Search("TG-112 evade");
                    c.Assert(AchievementWindow.Cards.ContainsKey(IDS[0]) && AchievementWindow.Cards.Count < all.Count(x => x.ModId == TEST), $"search by name: {AchievementWindow.Cards.Count} cards");
                    c.Snap("achievements search");
                    AchievementWindow.Search("zzqqxx");
                    c.AssertEqual(0, AchievementWindow.Cards.Count, "search of nothing: no card");
                    AchievementWindow.Search(string.Empty);
                    c.AssertEqual(all.Count(x => x.ModId == TEST), AchievementWindow.Total, "search cleared: the whole page");
                    AchievementWindow.ShowPage(pages.IndexOf(TEST));
                    c.Assert(AchievementWindow.Toggles.ContainsKey(IDS[0]) && !AchievementWindow.Toggles.ContainsKey(IDS[2]), "on / off shown on the achieved ones only");
                    var shown = AchievementWindow.Window.Items.OfType<UIItemText>().Select(x => x.Item.text).ToList();
                    c.Assert(shown.Any(x => x.Contains("TG-112 evade")), "its name on its card");
                    c.Snap("achievements");
                    CloseAll();
                }, 500)
                // the filter (a step a state: the screenshot is taken at the end of the frame)
                .Step("filter window", c =>
                {
                    TaoistWindows.Open1(() => AchievementWindow.Create(false, null, null, AchievementWindow.Pages(AchievementHelper.All()).IndexOf(TEST)));
                }, 1500)
                .Step("filter achieved", c =>
                {
                    // the checkboxes "Achieved" and "Not achieved", both checked; "Not achieved" unchecked as by the player
                    var mine = AchievementHelper.All().Where(x => x.ModId == TEST).ToList();
                    if (!c.Assert(AchievementWindow.FilterAchieved != null && AchievementWindow.FilterNotAchieved != null, "the filter checkboxes")) return;
                    c.Assert(IsOn(AchievementWindow.FilterAchieved) && IsOn(AchievementWindow.FilterNotAchieved), "both checked at the opening");
                    Box(AchievementWindow.FilterNotAchieved).isOn = false;
                    c.AssertEqual(AchievementFilter.Achieved, AchievementWindow.Filter, "\"Not achieved\" unchecked: the achieved ones");
                    c.AssertEqual(mine.Count(x => AchievementHelper.IsUnlocked(x.Id)), AchievementWindow.Total, "filter achieved: the achieved cards only");
                    c.Assert(AchievementWindow.Cards.ContainsKey(IDS[0]) && !AchievementWindow.Cards.ContainsKey(IDS[2]), "filter achieved: no card not achieved");
                    c.Assert(IsOn(AchievementWindow.FilterAchieved) && !IsOn(AchievementWindow.FilterNotAchieved), "the checkboxes shown: Achieved only");
                    c.Snap("achievements filter achieved");
                }, 500)
                .Step("filter not achieved", c =>
                {
                    // the last checked one unchecked: the other checked instead (never an empty list)
                    var mine = AchievementHelper.All().Where(x => x.ModId == TEST).ToList();
                    Box(AchievementWindow.FilterAchieved).isOn = false;
                    c.AssertEqual(AchievementFilter.NotAchieved, AchievementWindow.Filter, "\"Achieved\" unchecked (the last one): the others");
                    c.AssertEqual(mine.Count(x => !AchievementHelper.IsUnlocked(x.Id)), AchievementWindow.Total, "filter not achieved: the others only");
                    c.Assert(!AchievementWindow.Cards.ContainsKey(IDS[0]) && AchievementWindow.Cards.ContainsKey(IDS[2]), "filter not achieved: no achieved card");
                    c.Assert(!IsOn(AchievementWindow.FilterAchieved) && IsOn(AchievementWindow.FilterNotAchieved), "the checkboxes shown: Not achieved only");
                    c.Snap("achievements filter not achieved");
                }, 500)
                .Step("filter all", c =>
                {
                    Box(AchievementWindow.FilterAchieved).isOn = true;
                    c.AssertEqual(AchievementFilter.All, AchievementWindow.Filter, "both checked again: every card");
                    c.AssertEqual(AchievementHelper.All().Count(x => x.ModId == TEST), AchievementWindow.Total, "filter all: the whole page");
                    CloseAll();
                }, 500)
                .Step("toggle window", c =>
                {
                    AchievementWindow.Create(true, null, () => $"-{TaoistAchievements.PendingPenalty()} P", AchievementWindow.Pages(AchievementHelper.All()).IndexOf(TEST));
                }, 1500)
                .Step("toggle", c =>
                {
                    AchievementWindow.Click(IDS[0]);
                    c.Assert(AchievementHelper.IsOff(IDS[0]) && AchievementWindow.Toggles[IDS[0]].Item.text == GameTool.LS("libtxt999990087"), "a click: off");
                    AchievementWindow.Click(IDS[0]);
                    c.Assert(!AchievementHelper.IsOff(IDS[0]), "a click again: on");
                    AchievementWindow.Click(IDS[2]);
                    c.Assert(!AchievementHelper.IsOff(IDS[2]), "not achieved: no toggle");
                    c.Snap("toggles");
                }, 500)
                .Step("all off", c =>
                {
                    var got = IDS.Where(AchievementHelper.IsUnlocked).ToList();
                    c.Assert(AchievementWindow.AllOn != null && AchievementWindow.AllOff != null, "All on / All off buttons on the new save screen");
                    AchievementWindow.AllOff.Item.onClick.Invoke();
                    c.Assert(got.Count > 0 && got.All(AchievementHelper.IsOff), $"All off: every achieved card off ({got.Count})");
                    c.Assert(got.All(id => AchievementWindow.Toggles.TryGetValue(id, out var t) && t.Item.text == GameTool.LS("libtxt999990087")), "the cards show Off");
                    c.Assert(!AchievementHelper.IsOff(IDS[2]), "not achieved: untouched");
                }, 500)
                .Step("all off shown", c => c.Snap("all off"), 300)
                .Step("all on", c =>
                {
                    AchievementWindow.AllOn.Item.onClick.Invoke();
                    c.Assert(!IDS.Any(AchievementHelper.IsOff), "All on: every card on");
                    c.Assert(IDS.Where(AchievementHelper.IsUnlocked).All(id => AchievementWindow.Toggles[id].Item.text == GameTool.LS("libtxt999990086")), "the cards show On");
                }, 500)
                .Step("all on shown", c =>
                {
                    c.Snap("all on");
                    CloseAll();
                }, 300)
                .Step("settings button", c =>
                {
                    // the windows before closed for good (the toggle window stayed open: the settings did not open)
                    for (var i = 0; i < 3 && g.ui.HasUI(UIType.TextInfoLong); i++) g.ui.CloseUI(UIType.TextInfoLong);
                    UISettingScreenEvent.Instance?.OpenTaoistSettings();
                }, 1500)
                .Step("settings button shown", c =>
                {
                    c.Assert(FindButtons(UIType.TextInfoLong, GameTool.LS("ach_title")).Any(), "the achievements button in Taoist Settings");
                    c.Assert(FindButtons(UIType.TextInfoLong, GameTool.LS("setting_stories")).Any(), "the stories button beside it");
                    c.Snap("settings");
                    CloseAll();
                }, 500)
                .Step("restore", c =>
                {
                    foreach (var id in IDS) AchievementHelper.Lock(id);
                    AchievementHelper.Unregister(TEST);
                    AchievementEvent.Instance.Applied = applied0 ?? new HashSet<string>();
                    AchievementEvent.Instance.Penalty = penalty0;
                    ModAchievementSaveEvent.Instance.Off = off0 ?? new HashSet<string>();
                    SMLocalConfigsEvent.Instance.Configs.Score = score0;
                    StatBonus.InvalidateAll();
                    c.Assert(!AchievementHelper.All().Any(x => IDS.Contains(x.Id)), "test achievements removed");
                });
        }

        private static UnityEngine.UI.Toggle Box(UIItemComposite comp) => ((UIItemToggle)comp.MainComponent).Item;
        private static bool IsOn(UIItemComposite comp) => Box(comp).isOn;
    }
}
