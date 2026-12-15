using System.Collections.Generic;
using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-105 (WantedEvent.Intel, 6.5.3): the information commission of the bounty board, with the hidden NPC info on.
    /// The board has the button, the window the query (name, keyword, interest, trait, sect, place, standing, realm,
    /// sex). A search matches only what the player sees: the name of a stranger never greeted does not match until it is
    /// bought; its sect does not match until its standing is bought; a place lists everyone standing there (a town far
    /// away costs twice). The results open in the NPC search window, a cultivator's NPC info sells what is hidden, a
    /// bought piece shows from then on, the location is told. Concealment, greetings, intel and money restored.
    /// </summary>
    public class TG105_IntelCommission : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-105";

        private static WantedEvent W => WantedEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown town = null;
            var saved = new NpcConcealTestHelper.Saved();
            WorldUnitBase stranger = null, sectStranger = null;
            Dictionary<string, int> intel = null;
            var money = 0;
            return new Scenario { Id = "TG-105", Feature = "WantedEvent", Title = "Information commission: search by what is seen (sect, place), buy information", Overlay = false }
                .Step("town", c =>
                {
                    if (!c.Assert(W != null && !WantedEvent.Disabled, "WantedEvent on")) return;
                    if (!TravelTo(c, FindTown(t => Has(t, MapBuildSubType.TownBounty) && TownPoliticsEvent.FeatureOpen(t, "intel")))) return;
                    town = BagTown(c);
                    intel = new Dictionary<string, int>(W.Intel);
                    money = Player.GetUnitMoney();
                    Player.AddUnitMoney(10000000);
                    // the hidden NPC info on, the real view of the player
                    saved.NoConceal(false);
                    NpcConcealEvent.TestFullView = false;
                    var strangers = NpcConcealTestHelper.Strangers().Where(x => !NpcConcealEvent.ViewOf(x).Name).ToList();
                    stranger = strangers.FirstOrDefault();
                    sectStranger = strangers.FirstOrDefault(x => x != stranger && !string.IsNullOrEmpty(WantedEvent.SectName(x)) && !NpcConcealEvent.ViewOf(x).Side);
                    foreach (var u in new[] { stranger, sectStranger }) saved.Unit(u);
                    c.Assert(stranger != null, $"a stranger never greeted: {stranger?.GetName()}");
                    c.Info($"a sect member of hidden standing: {sectStranger?.GetName()} ({WantedEvent.SectName(sectStranger)})");
                })
                .Step("bounty board", c =>
                {
                    if (town == null) return;
                    OpenTownUI<UITownBounty>(UIType.TownBounty, ui => ui.InitData(town));
                }, 1500)
                .Step("commission button", c =>
                {
                    var btn = FindButtons(UIType.TownBounty, GameTool.LS("wanted_intel_button")).LastOrDefault();
                    if (!c.Assert(btn != null, "'Information commission' on the bounty board")) return;
                    btn.Item.onClick.Invoke();
                }, 2000)
                .Step("commission window", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "the commission window is open");
                    var texts = WindowTexts(UIType.TextInfoLong);
                    foreach (var k in new[] { "wanted_intel_name", "wanted_intel_keyword", "wanted_intel_hobby", "wanted_intel_trait", "wanted_intel_sect", "wanted_intel_place", "wanted_intel_side", "wanted_intel_realm", "wanted_intel_sex" })
                        c.Assert(texts.Any(x => x.Contains(GameTool.LS(k))), $"field '{GameTool.LS(k)}'");
                }, 500)
                .Step("name: only once known", c =>
                {
                    TaoistWindows.CloseMine(true);
                    CloseAll(UIType.TownBounty);
                    if (stranger == null) return;
                    var q = new WantedEvent.IntelQuery { Name = stranger.GetName() };
                    c.Assert(!WantedEvent.Matches(stranger, q), $"the name of {stranger.GetName()} is never heard: no match");
                    c.Assert(!WantedEvent.Search(q).Contains(stranger), "not in the results");
                    var price = WantedEvent.IntelPrice(stranger, WantedEvent.IntelFlag.Name);
                    var m = Player.GetUnitMoney();
                    c.Assert(W.Buy(stranger, WantedEvent.IntelFlag.Name, price), $"name bought ({price:#,##0})");
                    c.AssertEqual(m - (int)price, Player.GetUnitMoney(), "paid");
                    c.Assert(NpcConcealEvent.ViewOf(stranger).Name, "the name shows from now on");
                    c.Assert(WantedEvent.Search(q).Contains(stranger), "found by its name now");
                })
                .Step("sect: only with the standing", c =>
                {
                    if (sectStranger == null) { c.Skip("no sect member of hidden standing"); return; }
                    var q = new WantedEvent.IntelQuery { Sect = WantedEvent.SectName(sectStranger) };
                    var found = WantedEvent.Search(q);
                    c.Assert(!found.Contains(sectStranger), $"its sect is hidden: not in the {found.Count} member(s) found");
                    // the search matches a part of the sect name (TextMatches: "Canopy Sect" finds "Perfect Canopy Sect" too)
                    var wrong = found.Where(x => !NpcConcealEvent.ViewOf(x).Side || !WantedEvent.TextMatches(q.Sect, new[] { WantedEvent.SectName(x) })).ToList();
                    c.Assert(wrong.Count == 0, $"every one found is a member of known standing{(wrong.Count == 0 ? string.Empty : ": not " + string.Join(", ", wrong.Select(x => $"{x.GetName()} ({WantedEvent.SectName(x)}, standing known {NpcConcealEvent.ViewOf(x).Side})")))}");
                    W.Buy(sectStranger, WantedEvent.IntelFlag.Side, WantedEvent.IntelPrice(sectStranger, WantedEvent.IntelFlag.Side));
                    c.Assert(WantedEvent.Search(q).Contains(sectStranger), "its standing bought: found among the members");
                })
                .Step("place: everyone there", c =>
                {
                    if (town == null) return;
                    var q = new WantedEvent.IntelQuery { Place = town.name };
                    var found = WantedEvent.Search(q);
                    var there = Npcs.Count(x => WantedEvent.PlaceName(x) == town.name);
                    c.Assert(found.All(x => WantedEvent.PlaceName(x) == town.name), $"{found.Count} found, all standing in {town.name}");
                    c.AssertEqual(System.Math.Min(WantedEvent.SEARCH_MAX, there), found.Count, "everyone there (names hidden or not)");
                    c.Assert(!WantedEvent.IsRemote(q) && WantedEvent.SearchFee(q) == WantedEvent.SearchFee(), "the town the player stands in: the usual fee");
                    var far = (ModMain.Store?.Towns ?? new MapBuildTown[0]).FirstOrDefault(t => t != null && t.name != town.name && !town.name.Contains(t.name));
                    if (far != null)
                    {
                        var qf = new WantedEvent.IntelQuery { Place = far.name };
                        c.Assert(WantedEvent.IsRemote(qf) && WantedEvent.SearchFee(qf) == WantedEvent.SearchFee() * WantedEvent.REMOTE_FEE_FACTOR, $"{far.name} far away: x{WantedEvent.REMOTE_FEE_FACTOR}");
                        var ff = WantedEvent.Search(qf);
                        c.Assert(ff.All(x => WantedEvent.PlaceName(x) == far.name), $"{ff.Count} found in {far.name}");
                    }
                    c.Bag["found"] = found;
                    W.OpenIntelResults(found);
                }, 2000)
                .Step("results", c =>
                {
                    var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    c.Assert(search != null && WantedEvent.IsOpenIntelList, "the results in the NPC search window");
                    var masked = NpcConcealTestHelper.CheckListItems(c, NpcConcealTestHelper.ListItems(search), "results");
                    c.Info($"{masked} name(s) hidden in the results");
                    var target = ((List<WorldUnitBase>)c.Bag["found"]).FirstOrDefault(x => !NpcConcealEvent.ViewOf(x).Side) ?? sectStranger ?? stranger;
                    c.Bag["shop"] = target;
                    if (target != null) g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(target, false);
                }, 2000)
                .Step("information for sale", c =>
                {
                    var npc = c.Bag.ContainsKey("shop") ? (WorldUnitBase)c.Bag["shop"] : null;
                    var info = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (npc == null || !c.Assert(info != null, "NPC info opened")) return;
                    saved.Unit(npc);
                    var btn = FindButtons(UIType.NPCInfo, GameTool.LS("wanted_intel_shop_btn")).LastOrDefault();
                    if (!c.Assert(btn != null, "'Buy information' in the NPC info")) return;
                    btn.Item.onClick.Invoke();
                }, 2000)
                .Step("informants window", c =>
                {
                    var npc = c.Bag.ContainsKey("shop") ? (WorldUnitBase)c.Bag["shop"] : null;
                    if (npc == null) return;
                    c.Assert(TaoistWindows.MineOpen(true), "the informants' window");
                    var texts = WindowTexts(UIType.TextInfoLong);
                    var v = NpcConcealEvent.ViewOf(npc);
                    foreach (var f in WantedEvent.SOLD)
                    {
                        var label = WantedEvent.Knows(v, f) ? string.Format(GameTool.LS("wanted_intel_known"), GameTool.LS("wanted_intel_kind_" + f.ToString().ToLowerInvariant()))
                            : string.Format(GameTool.LS("wanted_intel_buy_" + f.ToString().ToLowerInvariant()), WantedEvent.IntelPrice(npc, f));
                        c.Assert(texts.Contains(label), $"{f}: '{label}'");
                    }
                    if (v.Name) c.Assert(texts.Contains(string.Format(GameTool.LS("wanted_intel_buy_location"), WantedEvent.IntelPrice(npc, WantedEvent.IntelFlag.None))), "where it was seen, for sale (name known)");
                    else c.Assert(texts.Contains(GameTool.LS("wanted_intel_location_need_name")) && !WantedEvent.CanBuyLocation(npc), "where it was seen: its name first");
                    if (v.Hobbies) { c.Skip("its interests are known already"); return; }
                    var hob = UIHelper.GetUICustomBase(UIType.TextInfoLong).SelectMany(x => x.Items).OfType<UIItemButton>()
                        .FirstOrDefault(x => (x.Get()?.ToString() ?? "") == string.Format(GameTool.LS("wanted_intel_buy_hobbies"), WantedEvent.IntelPrice(npc, WantedEvent.IntelFlag.Hobbies)));
                    if (!c.Assert(hob != null, "its interests for sale")) return;
                    hob.Item.onClick.Invoke();
                }, 2500)
                .Step("bought: shown", c =>
                {
                    var npc = c.Bag.ContainsKey("shop") ? (WorldUnitBase)c.Bag["shop"] : null;
                    if (npc == null) return;
                    c.Assert(NpcConcealEvent.ViewOf(npc).Hobbies, "its interests show from now on");
                    c.Assert(g.ui.GetUI<UINPCInfo>(UIType.NPCInfo) != null, "the NPC info opened again");
                    c.Assert(TaoistWindows.MineOpen(true) && WindowTexts(UIType.TextInfoLong).Contains(string.Format(GameTool.LS("wanted_intel_known"), GameTool.LS("wanted_intel_kind_hobbies"))), "the informants' window again: interests known");
                    c.Assert(NpcConcealTestHelper.RowText(NpcConcealTestHelper.ROW_INTERESTS) != GameTool.LS("conceal_hidden"), $"interests row: {NpcConcealTestHelper.RowText(NpcConcealTestHelper.ROW_INTERESTS)}");
                }, 1500)
                .Step("location", c =>
                {
                    var npc = c.Bag.ContainsKey("shop") ? (WorldUnitBase)c.Bag["shop"] : null;
                    if (npc == null) return;
                    TaoistWindows.CloseMine(true);
                    c.Assert(NpcConcealTestHelper.RowText(NpcConcealTestHelper.ROW_INTERESTS) != GameTool.LS("conceal_hidden"), "the interests row of the NPC info is no longer hidden");
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch);
                    if (!NpcConcealEvent.ViewOf(npc).Name)
                    {
                        c.Assert(!W.BuyLocation(npc, WantedEvent.IntelPrice(npc, WantedEvent.IntelFlag.None)), "no location while its name is unknown");
                        c.Assert(W.Buy(npc, WantedEvent.IntelFlag.Name, WantedEvent.IntelPrice(npc, WantedEvent.IntelFlag.Name)), "its name bought");
                    }
                    c.Assert(W.BuyLocation(npc, WantedEvent.IntelPrice(npc, WantedEvent.IntelFlag.None)), "location bought (name known)");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_wanted_intel"), "Taoist log");
                }, 1500)
                .Step("restore", c =>
                {
                    DismissDramas();
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch, UIType.TownBounty);
                    TaoistWindows.CloseMine(true);
                    if (intel != null) W.Intel = intel;
                    saved.Restore();
                    NpcConcealEvent.TestFullView = true;
                    Player.AddUnitMoney(money - Player.GetUnitMoney());
                    c.Assert(!WantedEvent.IsOpenIntelList, "results closed");
                });
        }
    }
}
