using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using MOD_nE7UL2.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-103 (NpcConcealEvent): the lists and windows of the mod that show NPCs:
    /// - the hire lists (team; guardians, in a town): every hirable cultivator listed (strangers brought next to the
    ///   player), each as the player perceives it, a stranger masked, no full view;
    /// - the bounty board: only the cultivators whose face and name the player knows (not greeted: left out; greeted:
    ///   listed; greeted but the face hidden - a forced view, the save may have the God Eye -: left out; an acquaintance
    ///   far above: listed), the window shows no hidden name;
    /// - the scan of the spirit sense: the rule (sense and realm below the player), a real scan with the player raised
    ///   (grade 10, spirit sense level 5: the cultivators below sensed, one given a stronger sense slips past), the names
    ///   of the cards as known (window);
    /// - the stalkers of a sale in the open market (grade, anonymous listing, S&amp;M switch, the buyer, a player not
    ///   found, the reason, a stalker already following);
    /// - the list of the NPCs on the player's cell (map, UIMapMainGridUnit) masked by a forced view.
    /// Everything changed is put back (positions, grade, spirit sense, intimacy, greetings, stalkers, settings).
    /// </summary>
    public class TG103_NpcConcealLists : IScenarioDefinition
    {
        public string Id => "TG-103";

        /// <summary>The cultivators on the cards of the scan window, in its order (SpiritSenseEvent.OpenScanWindow: the
        /// marked first, room kept for the unknown presences).</summary>
        private static List<WorldUnitBase> Cards(SpiritSenseEvent.ScanResult r)
        {
            var presences = (r.Marks ?? new List<SpiritSenseEvent.ScanMark>()).Where(x => x.Presence).Take(SpiritSenseEvent.SCAN_MAX_UNITS / 2).Count();
            return (r.UnitList ?? new List<WorldUnitBase>()).OrderByDescending(SpiritSenseEvent.IsMarked).Take(SpiritSenseEvent.SCAN_MAX_UNITS - presences).ToList();
        }

        public Scenario Create()
        {
            var saved = new NpcConcealTestHelper.Saved();
            List<WorldUnitBase> strangers = null;
            // strangers brought next to the player (hire lists, the tile list), put back at the end
            // (cells as x, y: a Unity struct captured here makes the scenario unloadable outside the game, unit tests)
            var moved = new Dictionary<string, (WorldUnitBase u, int x, int y)>();
            (int x, int y)? playerPos = null;
            void Bring(int n)
            {
                var here = Player.GetUnitPos();
                var cands = strangers.Where(x => moved.ContainsKey(x.GetUnitId()) || HirePeopleEvent.IsMatchCondWUnit(x) && MapBuildPropertyEvent.IsMatchCondWUnit(x)
                    && x.GetGradeLvl() < Player.GetGradeLvl() + 2 && !BattleAfterEvent.Instance.Stalkers.ContainsKey(x.GetUnitId())).Take(n).ToList();
                foreach (var u in cands)
                {
                    if (!moved.ContainsKey(u.GetUnitId())) moved[u.GetUnitId()] = (u, u.GetUnitPos().x, u.GetUnitPos().y);
                    u.SetUnitPos(here);
                }
            }
            // spirit sense / grade raised for the scan, put back
            int? grade = null;
            var senses = new Dictionary<string, long?>();
            void Sense(WorldUnitBase u, long exp)
            {
                var id = u.GetUnitId();
                if (!senses.ContainsKey(id)) senses[id] = SpiritSenseEvent.Instance.Senses.TryGetValue(id, out var d0) ? d0.Exp : (long?)null;
                SpiritSenseEvent.Get(u, true).Exp = exp;
            }
            SpiritSenseEvent.ScanResult scan = null;
            Dictionary<string, StalkReasonEnum> stalkers = null;
            var healed = new List<(WorldUnitBase u, int hp, int mp, int sp)>();
            float stalkRate = 0, attackedRate = 0;
            bool noStalker = false;

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the lists and windows of the mod", Overlay = false }
                .Step("strangers", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    strangers = Strangers();
                    if (strangers.Count == 0) { c.Skip("no stranger"); strangers = null; return; }
                    NpcConcealEvent.TestFullView = false;
                    NpcConcealEvent.TestView = null;
                    playerPos = (Player.GetUnitPos().x, Player.GetUnitPos().y);
                    Bring(3);
                    c.Info($"{strangers.Count} stranger(s) in the save, {moved.Count} hirable one(s) brought to the player's cell");
                })
                // ------------------------------------------------------------ hire lists
                .Step("hire list", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    CloseAll(UIType.NPCSearch);
                    HirePeopleEvent.OpenUIHirePeople();
                }, 2500)
                .Step("hire list masked", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    if (!c.Assert(search != null && HirePeopleEvent.isShowHirePeopleUI, "hire list opened")) return;
                    var hirable = HirePeopleEvent.GetHirablePeople();
                    c.AssertEqual(hirable.Count, search.units.Count, "every hirable cultivator is listed, known or not");
                    c.Assert(moved.Count > 0 && moved.Values.All(m => hirable.Any(x => x.GetUnitId() == m.u.GetUnitId())), $"the {moved.Count} stranger(s) next to the player are hirable, known or not");
                    // a cultivator with a relation to the player (family, master, friend...) or of the team is seen whole
                    // (IsFullView): the others are not, the list gives no full view
                    var seen = hirable.Where(x => !NpcConcealEvent.IsFullView(x) && NpcConcealEvent.ViewOf(x).Full).ToList();
                    c.Assert(seen.Count == 0, $"the hire list gives no full view of a cultivator without a relation{string.Concat(seen.Select(x => $"; seen whole: {x.GetName()}"))}");
                    c.Assert(CheckListItems(c, ListItems(search), "hire list") > 0, "strangers not greeted: their names hidden");
                    c.Snap("hire list");
                    CloseAll(UIType.NPCSearch);
                }, 300)
                .Step("into a town", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    // the guardian hire list takes the cultivators of the town the player stands in
                    if (!TravelTo(c, FindTown(t => true))) return;
                    Bring(3);
                    MapBuildPropertyEvent.OpenUIHirePeople();
                }, 2500)
                .Step("guardian hire list masked", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    if (!c.Assert(search != null && MapBuildPropertyEvent.isShowHirePeopleUI, "guardian hire list opened")) return;
                    var hirable = MapBuildPropertyEvent.GetHirablePeople();
                    c.Assert(moved.Values.All(m => hirable.Any(x => x.GetUnitId() == m.u.GetUnitId())), $"the {moved.Count} stranger(s) in the town are hirable as guardians, known or not");
                    c.Assert(hirable.Where(x => !NpcConcealEvent.IsFullView(x)).All(x => !NpcConcealEvent.ViewOf(x).Full), "the guardian hire list gives no full view");
                    c.Assert(CheckListItems(c, ListItems(search), "guardian hire list") > 0, "strangers not greeted: their names hidden");
                    c.Snap("guardian hire list");
                    CloseAll(UIType.NPCSearch);
                }, 300)
                // ------------------------------------------------------------ bounty board
                .Step("bounty board", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    CloseAll(UIType.NPCSearch);
                    bool Listed(WorldUnitBase u) => WantedEvent.PostCandidates(int.MaxValue).Any(x => x.GetUnitId() == u.GetUnitId());
                    // a stranger made an acquaintance (I2: the face seen), not greeted
                    var s = strangers.First(x => !moved.ContainsKey(x.GetUnitId()));
                    saved.Unit(s);
                    SetIntim(s, NpcConceal.INTIM_TIERS[1] + 10);
                    NpcConcealEvent.Instance.Known.Remove(s.GetUnitId());
                    c.Assert(!Listed(s), $"{s.GetName()}: never greeted: not on the board");
                    NpcConcealEvent.Greet(s);
                    c.Assert(Listed(s), $"{s.GetName()}: greeted, face seen: on the board");
                    // the face hidden (a stranger 3 big realms above, no God Eye): forced view, the save may have the God Eye
                    NpcConcealEvent.TestView = View(0, -9, 1, known: true);
                    c.Assert(!NpcConcealEvent.KnowsFaceAndName(s) && !Listed(s), "greeted but the face hidden (stranger far above): not on the board");
                    NpcConcealEvent.TestView = View(0, -9, 2, known: true);
                    c.Assert(NpcConcealEvent.KnowsFaceAndName(s) && Listed(s), "greeted, an acquaintance far above (face seen): on the board");
                    NpcConcealEvent.TestView = View(0, 0, 3);
                    c.Assert(!NpcConcealEvent.KnowsFaceAndName(s) && !Listed(s), "the face seen but the name not known: not on the board");
                    NpcConcealEvent.TestView = null;
                    c.Assert(WantedEvent.PostCandidates(int.MaxValue).All(NpcConcealEvent.KnowsFaceAndName), "everyone on the board: face and name known");
                    WantedEvent.Instance?.OpenPostList();
                }, 2500)
                .Step("bounty board window", c =>
                {
                    if (strangers == null || WantedEvent.Instance == null) { c.Skip("no stranger / bounties off"); return; }
                    var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    if (!c.Assert(search != null, "the bounty board list opened")) return;
                    var items = ListItems(search);
                    c.Assert(items.Count > 0, $"{items.Count} cultivator(s) on the board (the one greeted at least)");
                    c.AssertEqual(0, CheckListItems(c, items, "bounty board"), "bounty board: no name hidden");
                    c.Snap("bounty board");
                    CloseAll(UIType.NPCSearch);
                }, 300)
                // ------------------------------------------------------------ scan
                .Step("scan rule", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    c.Assert(SpiritSenseEvent.CanSenseOf(3, 10, 2, 9), "sense and realm below: sensed");
                    c.Assert(!SpiritSenseEvent.CanSenseOf(3, 10, 3, 9), "the same sense: not sensed");
                    c.Assert(!SpiritSenseEvent.CanSenseOf(3, 10, 4, 9), "a stronger sense: not sensed");
                    c.Assert(!SpiritSenseEvent.CanSenseOf(3, 10, 2, 10), "the same realm: not sensed");
                    c.Assert(!SpiritSenseEvent.CanSenseOf(3, 10, 0, 12), "a higher realm: not sensed");
                    c.Assert(!SpiritSenseEvent.CanSenseOf(0, 10, 0, 1), "no spirit sense: nobody sensed");
                    NpcConcealEvent.TestFullView = true;
                    c.Assert(SpiritSenseEvent.CanSense(Player, strangers.OrderByDescending(x => x.GetGradeLvl()).First()), "hidden NPC info off: everyone sensed");
                    NpcConcealEvent.TestFullView = false;
                })
                .Step("scan raised", c =>
                {
                    if (strangers == null || SpiritSenseEvent.Instance == null || SpiritSenseEvent.Get(Player, true) == null) { c.Skip("spirit sense off"); return; }
                    var p = Player;
                    // the player raised: grade 10, spirit sense level 5 (the cultivators around below him)
                    grade = p.GetProperty<int>(UnitPropertyEnum.GradeID);
                    var conf = g.conf.roleGrade._allConfList.ToArray().Where(x => x.grade == 10).OrderBy(x => x.id).FirstOrDefault();
                    if (conf != null) p.SetProperty<int>(UnitPropertyEnum.GradeID, conf.id);
                    Sense(p, SpiritSenseEvent.LEVELS[4]);
                    var range = SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(p));
                    var around = p.GetUnitsAround(range, false, false).ToArray().Where(x => x != null && !x.isDie && !x.IsPlayer()).ToList();
                    foreach (var u in around) Sense(u, 0);
                    // one of them given a spirit sense as strong as the player's: it slips past
                    var strong = around.FirstOrDefault(x => NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()) < NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl()));
                    if (strong != null) Sense(strong, SpiritSenseEvent.LEVELS[4]);
                    scan = SpiritSenseEvent.Scan(p);
                    c.Info($"grade {p.GetGradeLvl()}, sense {SpiritSenseEvent.Level(p)}: {around.Count} cultivator(s) in range {range}, {scan.UnitList.Count} sensed");
                    c.Assert(scan.UnitList.Count > 0, "the cultivators below the player are sensed");
                    c.Assert(scan.UnitList.All(x => SpiritSenseEvent.CanSense(p, x)), "every one sensed is below the player, sense and realm");
                    c.AssertEqual(around.Count(x => SpiritSenseEvent.CanSense(p, x)), scan.UnitList.Count, "every one below the player is sensed");
                    if (strong != null) c.Assert(scan.UnitList.All(x => x.GetUnitId() != strong.GetUnitId()), $"{strong.GetName()}: a spirit sense as strong as the player's slips past");
                    c.AssertEqual(scan.Units, scan.UnitList.Count, "the count is the list");
                    // the cards: not greeted, no name
                    var cards = Cards(scan);
                    foreach (var u in cards) { saved.Unit(u); NpcConcealEvent.Instance.Known.Remove(u.GetUnitId()); }
                    if (cards.Count > 0) NpcConcealEvent.Greet(cards[0]);
                    SpiritSenseEvent.OpenScanWindow(scan);
                }, 1500)
                .Step("scan window", c =>
                {
                    if (scan == null) { c.Skip("no scan"); return; }
                    var shown = Cards(scan);
                    if (shown.Count == 0) { c.Skip("nobody sensed"); return; }
                    var unknown = GameTool.LS("conceal_unknown");
                    c.Assert(FindButtons(UIType.TextInfoLong, shown[0].GetName()).Any(), $"the one greeted: its name on its card ({shown[0].GetName()})");
                    var hidden = shown.Skip(1).ToList();
                    c.Assert(hidden.All(x => !FindButtons(UIType.TextInfoLong, x.GetName()).Any()), $"the {hidden.Count} not greeted: no name on their cards");
                    if (hidden.Count > 0) c.Assert(FindButtons(UIType.TextInfoLong, unknown).Any(), "'Unknown cultivator' on their cards");
                    c.Snap("scan window");
                    CloseAll(UIType.TextInfoLong);
                }, 500)
                .Step("scan put back", c =>
                {
                    if (grade.HasValue) Player.SetProperty<int>(UnitPropertyEnum.GradeID, grade.Value);
                    if (SpiritSenseEvent.Instance != null)
                        foreach (var kv in senses)
                        {
                            if (kv.Value.HasValue) SpiritSenseEvent.Instance.Senses[kv.Key].Exp = kv.Value.Value;
                            else SpiritSenseEvent.Instance.Senses.Remove(kv.Key);
                        }
                })
                // ------------------------------------------------------------ stalkers of a sale
                .Step("seller stalkers", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var cfg = SMLocalConfigsEvent.Instance.Configs;
                    stalkers = new Dictionary<string, StalkReasonEnum>(BattleAfterEvent.Instance.Stalkers);
                    stalkRate = RealMarketEvent3.Configs.GetStalkedRate;
                    attackedRate = cfg.MarketItemGetAttackedRate;
                    noStalker = cfg.NoStalker;
                    RealMarketEvent3.Configs.GetStalkedRate = 100;
                    cfg.MarketItemGetAttackedRate = 0;
                    cfg.NoStalker = false;
                    NpcConcealEvent.TestFindFactor = 1;
                    // a greedy cultivator: hostile, healthy, at least as strong as the player
                    var power = UnitPowerCalHelper.CalWUnitBattlePower(Player);
                    WorldUnitBase rival = null;
                    foreach (var x in strangers.OrderByDescending(UnitPowerCalHelper.CalWUnitBattlePower).Take(30))
                    {
                        if (UnitPowerCalHelper.CalWUnitBattlePower(x) < power || BattleAfterEvent.Instance.Stalkers.ContainsKey(x.GetUnitId())) continue;
                        saved.Unit(x);
                        SetIntim(x, -150);
                        // healthy (a stalker needs 70 % HP, 50 % MP, 30 % SP): HP / MP / SP put back at the end
                        healed.Add((x, x.GetProperty<int>(UnitPropertyEnum.Hp), x.GetProperty<int>(UnitPropertyEnum.Mp), x.GetProperty<int>(UnitPropertyEnum.Sp)));
                        x.SetProperty<int>(UnitPropertyEnum.Hp, x.GetDynProperty(UnitDynPropertyEnum.HpMax).value);
                        x.SetProperty<int>(UnitPropertyEnum.Mp, x.GetDynProperty(UnitDynPropertyEnum.MpMax).value);
                        x.SetProperty<int>(UnitPropertyEnum.Sp, x.GetDynProperty(UnitDynPropertyEnum.SpMax).value);
                        if (BattleAfterEvent.IsStalker(x)) { rival = x; break; }
                    }
                    if (!c.Assert(rival != null, $"a greedy cultivator at least as strong as the player (power {power})")) return;
                    var min = RealMarketEvent3.Configs.SellerStalkMinGrade;
                    var open = new MarketItem { SellerId = Player.GetUnitId(), IsHidden = false };
                    var rivals = new List<WorldUnitBase> { rival };
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(open, min - 1, null, rivals), $"grade {min - 1}: not precious, no stalker");
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(new MarketItem { SellerId = Player.GetUnitId(), IsHidden = true }, min, null, rivals), "anonymous listing: no stalker");
                    cfg.NoStalker = true;
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(open, min, null, rivals), "S&M no stalker: no stalker");
                    cfg.NoStalker = false;
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(open, min, rival, rivals), "the buyer does not stalk the seller");
                    NpcConcealEvent.TestFindFactor = 0;
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(open, min, null, rivals), "the player not found (find factor 0): no stalker");
                    NpcConcealEvent.TestFindFactor = 1;
                    c.AssertEqual(1, RealMarketEvent3.SellerStalkers(open, min, null, rivals), $"grade {min} in the open market: {rival.GetName()} stalks the seller");
                    c.Assert(BattleAfterEvent.Instance.Stalkers.TryGetValue(rival.GetUnitId(), out var why) && why == StalkReasonEnum.MarketSellerShowUp, "the reason: the seller showed up");
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(open, min, null, rivals), "already stalking: not added again");
                })
                .Step("seller stalkers put back", c =>
                {
                    if (stalkers == null) { c.Skip("nothing changed"); return; }
                    BattleAfterEvent.Instance.Stalkers.Clear();
                    foreach (var kv in stalkers) BattleAfterEvent.Instance.Stalkers[kv.Key] = kv.Value;
                    RealMarketEvent3.Configs.GetStalkedRate = stalkRate;
                    SMLocalConfigsEvent.Instance.Configs.MarketItemGetAttackedRate = attackedRate;
                    SMLocalConfigsEvent.Instance.Configs.NoStalker = noStalker;
                    NpcConcealEvent.TestFindFactor = null;
                    foreach (var h in healed)
                    {
                        h.u.SetProperty<int>(UnitPropertyEnum.Hp, h.hp);
                        h.u.SetProperty<int>(UnitPropertyEnum.Mp, h.mp);
                        h.u.SetProperty<int>(UnitPropertyEnum.Sp, h.sp);
                    }
                })
                // ------------------------------------------------------------ the NPCs on the player's cell
                .Step("tile list", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var grid = g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiGridUnit;
                    if (!c.Assert(grid != null, "the cell panel of the map")) return;
                    Bring(3);
                    foreach (var m in moved.Values) { saved.Unit(m.u); NpcConcealEvent.Instance.Known.Remove(m.u.GetUnitId()); }
                    NpcConcealEvent.TestView = View(-6, -9, 1);
                    grid.UpdateUI(Player.GetUnitPos());
                }, 2000)
                .Step("tile list masked", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var grid = g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiGridUnit;
                    var items = ListItems(grid?.npcInfoList).Where(x => !x.unit.IsPlayer()).ToList();
                    c.Assert(items.Count > 0, $"{items.Count} cultivator(s) in the list of the player's cell");
                    c.Assert(items.All(x => x.textName.text == GameTool.LS("conceal_unknown")), "tile list: the names hidden");
                    c.Assert(items.All(x => x.rimgUnit == null || x.rimgUnit.color.r < 0.05f), "tile list: silhouettes at dR -9");
                    c.Assert(items.All(x => x.imgGrade == null || !x.imgGrade.gameObject.activeSelf), "tile list: no grade icon (not greeted)");
                    c.Snap("tile list");
                    NpcConcealEvent.TestView = null;
                    try { grid?.CloseUI(); } catch (Exception ex) { c.Info($"cell panel: {ex.Message}"); }
                }, 300)
                .Step("restore", c =>
                {
                    NpcConcealEvent.TestView = null;
                    CloseAll(UIType.NPCSearch, UIType.TextInfoLong);
                    foreach (var m in moved.Values) m.u.SetUnitPos(new Vector2Int(m.x, m.y));
                    if (playerPos.HasValue) Player.SetUnitPos(new Vector2Int(playerPos.Value.x, playerPos.Value.y));
                    saved.Restore();
                });
        }
    }
}
