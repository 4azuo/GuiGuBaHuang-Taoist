using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-16 (a tool: run only with -Scenario TI-16): the windows of Taoist that no test shows, a picture each, to check
    /// their layout (6.6.6): the constitutions with two awakened, the Artisan Dao, the banknotes, the vassals of a town
    /// with one vassal, the clans and the hunts, the intel commission, the hunters, posting a bounty, the buy orders of
    /// the market, the reroll of an artifact, the player's house and its rooms. The save is restored after the run.
    /// </summary>
    public class TI16_WindowGallery : IScenarioDefinition
    {
        public string Id => "TI-16";

        private static void CloseWindows()
        {
            DismissDramas();
            CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup, UIType.Town, UIType.NPCSearch);
        }

        private static bool Shown() => g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo) || g.ui.HasUI(UIType.NPCSearch);

        public Scenario Create()
        {
            MapBuildTown town = null;
            EstateEvent.Plot house = null;
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the windows no test shows", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("travel", c =>
                {
                    if (Player.GetUnitMoney() < 1000000) Player.AddUnitMoney(1000000);
                    TravelTo(c, FindTown(x => x.IsCity()) ?? FindTown(x => true));
                    town = BagTown(c);
                    c.Info($"town {town?.name}");
                }, 1500);

            void Window(string name, Action<AutoTestContext> open) => s = s
                .Step(name, c =>
                {
                    CloseWindows();
                    try { open(c); }
                    catch (Exception ex) { c.Info($"{name}: {ex.Message}"); }
                }, 1800)
                .Step(name + " shown", c => c.Assert(Shown(), $"{name}: a window"), 300);

            Window("constitutions (two awakened)", c =>
            {
                var k = ConstitutionEvent.Instance;
                if (k == null) { c.Skip("no constitutions"); return; }
                k.Awaken(Player, ConstitutionEvent.Kind.Venom);
                k.Add(Player, ConstitutionEvent.Kind.Venom, 600, 100f);
                k.Awaken(Player, ConstitutionEvent.Kind.InnateSpirit);
                ConstitutionEvent.Open();
            });
            Window("artisan dao", c => ArtisanEvent.OpenWindow());
            Window("banknotes", c => { if (town != null) SpiritNoteEvent.OpenBank(town); });
            Window("vassals", c =>
            {
                if (town == null || !TownPoliticsEvent.Enabled) { c.Skip("no town politics"); return; }
                var other = ModMain.Store.Towns.Where(x => x.buildData.id != town.buildData.id && !TownPoliticsEvent.IsVassal(x) && TownPoliticsEvent.OverlordOf(town)?.buildData.id != x.buildData.id)
                    .OrderBy(x => x.GetOrigiPoint().CalRange(town.GetOrigiPoint())).FirstOrDefault();
                if (other != null && TownPoliticsEvent.VassalsOf(town).Count == 0) TownPoliticsEvent.MakeVassal(town, other, false);
                TownPoliticsEvent.OpenVassals(town);
            });
            Window("clans", c => { if (town != null) ClanEvent.OpenClans(town); });
            Window("hunts", c => { if (town != null) ClanElderEvent.OpenHunts(town); });
            Window("intel commission", c => WantedEvent.Instance?.OpenIntel());
            Window("hunters", c => WantedEvent.Instance?.OpenHuntersPage());
            Window("post a bounty", c =>
            {
                var target = (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer() && !FamilyEvent.IsFamilyOfPlayer(x))
                    .OrderBy(x => x.GetUnitPos().CalRange(Player.GetUnitPos())).FirstOrDefault();
                WantedEvent.Instance?.OpenPost(target);
            });
            Window("buy orders", c => { if (town != null) RealMarketEvent3.Instance?.OpenBuyOrders(town); });
            Window("reroll an artifact", c =>
            {
                var conf = g.conf.itemProps._allConfList.ToArray().FirstOrDefault(x => x.IsArtifact() != null);
                if (conf == null || CustomRefineEvent.Instance == null) { c.Skip("no artifact"); return; }
                Player.AddUnitProp(conf.id, 1);
                var item = Player.GetUnitProps(conf.id).LastOrDefault();
                if (item != null) CustomRefineEvent.Instance.OpenReroll(item);
            });
            Window("the house", c =>
            {
                var e = town == null ? null : EstateEvent.Get(town);
                if (e == null) { c.Skip("no estate"); return; }
                house = e.Plots.FirstOrDefault(x => x.OwnerId == Player.GetUnitId() && x.Level > 0);
                if (house == null)
                {
                    house = e.Plots.Where(x => x.OwnerId == null).OrderByDescending(x => EstateEvent.MaxLevelAt(e, x)).ThenByDescending(x => x.Prosperity).FirstOrDefault();
                    if (house == null) { c.Skip("no free plot"); return; }
                    var level = EstateEvent.MaxLevelAt(e, house);
                    var add = EstateEvent.Expansion(e, house, level, _ => 0) ?? new List<EstateEvent.Plot>();
                    house.OwnerId = Player.GetUnitId(); house.Level = level; house.MainIndex = null;
                    foreach (var a in add) EstateEvent.Take(a, house);
                    house.Rooms = new Dictionary<int, int> { [1] = 2, [2] = 1, [3] = 1 };
                    house.Herbs = new List<int>();
                }
                EstateEvent.OpenHouse(town, house);
            });
            Window("a room to build", c => { if (town != null && house != null) EstateEvent.OpenRoomChoice(town, house); });
            return s.Step("close", c => CloseWindows());
        }
    }
}
