using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-97 (NpcConcealEvent): the view of the NPCs of the save, worked out again from their values: who is in full view
    /// (relations, family, team, hire list, the S&amp;M switch, the player), D of 20 strangers (realm gap, perception,
    /// concealment, close look / hearsay at most +2), low focus and energy (-1 each), the intimacy tiers at their
    /// thresholds, the greeting, the migration of an old save, the public names (wanted list, same sect), the God Eye,
    /// the face of an acquaintance whatever the realm gap, the anonymous market (nobody seen) and the contacts of the open
    /// market (an offer makes the seller known, not an anonymous listing), the bounty board (face and name known only),
    /// the scan of the spirit sense (below the player only). Everything changed is put back.
    /// </summary>
    public class TG97_NpcConcealView : IScenarioDefinition
    {
        public string Id => "TG-97";

        public Scenario Create()
        {
            var saved = new NpcConcealTestHelper.Saved();
            List<WorldUnitBase> strangers = null;
            HashSet<string> knownCopy = null;
            var migratedCopy = false;
            int sp = 0, mp = 0;

            NpcConcealEvent.View Expected(WorldUnitBase npc)
            {
                var p = Player;
                var dR = NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl()) - NpcConceal.Realm(npc.GetGradeLvl(), npc.GetPhaseLvl());
                var senseLvl = SpiritSenseEvent.Level(p);
                var pp = p.GetUnitPos();
                var np = npc.GetUnitPos();
                var close = Math.Max(Math.Abs(pp.x - np.x), Math.Abs(pp.y - np.y)) <= SpiritSenseEvent.ScanRange(senseLvl);
                bool Low(UnitDynPropertyEnum cur, UnitDynPropertyEnum max) => p.GetDynProperty(max).value > 0 && p.GetDynProperty(cur).value < p.GetDynProperty(max).value * 0.3;
                var perception = NpcConceal.Perception(senseLvl,
                    p.GetDynProperty(UnitDynPropertyEnum.Talent).value - npc.GetDynProperty(UnitDynPropertyEnum.Talent).value,
                    p.GetDynProperty(UnitDynPropertyEnum.Luck).value - npc.GetDynProperty(UnitDynPropertyEnum.Luck).value,
                    Low(UnitDynPropertyEnum.Sp, UnitDynPropertyEnum.SpMax), Low(UnitDynPropertyEnum.Mp, UnitDynPropertyEnum.MpMax));
                var dark = new[] { UnitTraitEnum.Wicked.Parse<int>(), UnitTraitEnum.Selfish.Parse<int>(), UnitTraitEnum.Evil.Parse<int>() }.Contains(npc.data.unitData.propertyData.inTrait);
                var conceal = NpcConceal.Concealment(SpiritSenseEvent.Level(npc), DaoHeartEvent.Level(npc), dark);
                return new NpcConcealEvent.View { DR = dR, Close = close, D = NpcConceal.D(dR, perception, conceal, close), I = NpcConceal.IntimTier(npc.data.unitData.relationData.GetIntim(p)) };
            }

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the view of the NPCs of the save", Overlay = false }
                .Step("full view", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    var npcs = Npcs.ToList();
                    c.Assert(npcs.Count > 0 && npcs.All(NpcConcealEvent.IsFullView), "autotest flag (TestFullView): every NPC in full view");
                    NpcConcealEvent.TestFullView = false;
                    c.Assert(NpcConcealEvent.IsFullView(Player), "the player: full view");
                    var rel = Player.data.allUnitRelation;
                    var related = npcs.Where(x => rel.ContainsKey(x.GetUnitId()) && rel[x.GetUnitId()] != UnitRelationType.None).ToList();
                    c.Assert(related.All(NpcConcealEvent.IsFullView), $"relations (parents, children, siblings, spouse, master, disciples): {related.Count} NPC(s) in full view");
                    var family = npcs.Where(FamilyEvent.IsFamilyOfPlayer).ToList();
                    c.Assert(family.All(NpcConcealEvent.IsFullView), $"family of the player: {family.Count} NPC(s) in full view");
                    var team = npcs.Where(x => HirePeopleEvent.IsTeam(Player, x)).ToList();
                    c.Assert(team.All(NpcConcealEvent.IsFullView), $"team of the player: {team.Count} NPC(s) in full view");
                    strangers = npcs.Where(x => !NpcConcealEvent.IsFullView(x)).ToList();
                    if (!c.Assert(strangers.Count > 0, $"strangers: {strangers.Count}")) return;
                    HirePeopleEvent.isShowHirePeopleUI = true;
                    c.Assert(!NpcConcealEvent.IsFullView(strangers[0]), "hire list open: a stranger stays hidden (the player hires whom he likes)");
                    HirePeopleEvent.isShowHirePeopleUI = false;
                    saved.NoConceal(true);
                    c.Assert(!NpcConcealEvent.Enabled && NpcConcealEvent.IsFullView(strangers[0]) && NpcConcealEvent.ViewOf(strangers[0]).Full, "S&M 'No hidden NPC info': full view");
                    saved.NoConceal(false);
                    c.Assert(NpcConcealEvent.Enabled && !NpcConcealEvent.IsFullView(strangers[0]), "S&M back on: hidden again");
                })
                .Step("D of the strangers", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var modes = new Dictionary<string, int>();
                    foreach (var npc in strangers.Take(20))
                    {
                        var v = NpcConcealEvent.ViewOf(npc);
                        var e = Expected(npc);
                        c.Assert(v.DR == e.DR && v.D == e.D && v.Close == e.Close, $"{npc.GetName()}: dR {v.DR} (expected {e.DR}), D {v.D} (expected {e.D}), close {v.Close}");
                        if (!v.Close) c.Assert(v.D <= NpcConceal.HEARSAY_CAP, $"{npc.GetName()}: hearsay, D {v.D} <= +2");
                        c.Assert(Math.Abs(v.D - v.DR) <= 4 || (!v.Close && v.D == NpcConceal.HEARSAY_CAP), $"{npc.GetName()}: bonuses at most +-4 (D {v.D}, dR {v.DR})");
                        var key = $"{v.Num}/{v.Realm}/{v.Portrait}";
                        modes[key] = modes.TryGetValue(key, out var n) ? n + 1 : 1;
                    }
                    c.Info("numbers / realm / portrait of the strangers: " + string.Join(", ", modes.Select(x => $"{x.Key} x{x.Value}")));
                    var near = strangers.FirstOrDefault(x => NpcConcealEvent.ViewOf(x).Close);
                    c.Info(near != null ? $"close look: {near.GetName()} (D {NpcConcealEvent.ViewOf(near).D})" : "no stranger in the spirit sense range (hearsay only)");
                })
                .Step("low focus and energy", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    sp = Player.GetDynProperty(UnitDynPropertyEnum.Sp).value;
                    mp = Player.GetDynProperty(UnitDynPropertyEnum.Mp).value;
                    var before = NpcConcealEvent.ViewOf(npc).D;
                    Player.SetProperty<int>(UnitPropertyEnum.Sp, Player.GetDynProperty(UnitDynPropertyEnum.SpMax).value / 10);
                    Player.SetProperty<int>(UnitPropertyEnum.Mp, Player.GetDynProperty(UnitDynPropertyEnum.MpMax).value / 10);
                    NpcConcealEvent.ForgetPlayerLow();   // read again at once (kept a second: slow to read)
                    var after = NpcConcealEvent.ViewOf(npc).D;
                    c.AssertEqual(Expected(npc).D, after, $"focus and energy at 10 %: D {before} -> {after} (-1 each, within the cap)");
                    c.Assert(after <= before, "a tired viewer never sees more");
                    Player.SetProperty<int>(UnitPropertyEnum.Sp, sp);
                    Player.SetProperty<int>(UnitPropertyEnum.Mp, mp);
                    NpcConcealEvent.ForgetPlayerLow();
                    c.AssertEqual(before, NpcConcealEvent.ViewOf(npc).D, "rested: D back");
                })
                .Step("intimacy tiers", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    saved.Unit(npc);
                    var cases = new (float intim, int tier)[] { (-300, 0), (-100, 0), (-99, 1), (0, 1), (49, 1), (50, 2), (119, 2), (120, 3), (179, 3), (180, 4), (249, 4), (250, 5), (900, 5) };
                    foreach (var (intim, tier) in cases)
                    {
                        SetIntim(npc, intim);
                        c.AssertEqual(tier, NpcConcealEvent.ViewOf(npc).I, $"intimacy {intim}: I{tier}");
                    }
                })
                .Step("greeting", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    saved.Unit(npc);
                    NpcConcealEvent.Instance.Known.Remove(npc.GetUnitId());
                    c.Assert(!NpcConcealEvent.ViewOf(npc).Name, "not greeted: no name");
                    NpcConcealEvent.Greet(npc);
                    c.Assert(NpcConcealEvent.ViewOf(npc).Known && NpcConcealEvent.ViewOf(npc).Name, "greeted: the name is known");
                    NpcConcealEvent.Greet(Player);
                    c.Assert(!NpcConcealEvent.Instance.Known.Contains(Player.GetUnitId()), "the player never greets itself");
                })
                .Step("old save", c =>
                {
                    var ev = NpcConcealEvent.Instance;
                    if (ev == null) { c.Skip("not loaded"); return; }
                    knownCopy = new HashSet<string>(ev.Known);
                    migratedCopy = ev.KnownMigrated;
                    ev.Known.Clear();
                    ev.KnownMigrated = false;
                    var intims = Player.data.unitData.relationData.intimToUnit;
                    var keys = new List<string>();
                    foreach (var kv in intims) keys.Add(kv.Key);
                    var n = ev.MigrateKnown();
                    c.AssertEqual(keys.Distinct().Count(), n, $"first load: the {keys.Count} NPC(s) of the player's intimacy list are known");
                    c.Assert(keys.All(ev.Known.Contains) && ev.KnownMigrated, "every one of them, migration done");
                    c.AssertEqual(0, ev.MigrateKnown(), "once only");
                    ev.Known.Clear();
                    foreach (var k in knownCopy) ev.Known.Add(k);
                    ev.KnownMigrated = migratedCopy;
                })
                .Step("wanted list", c =>
                {
                    if (strangers == null || WantedEvent.Instance == null || !IsLoaded(ModConst.WANTED_EVENT)) { c.Skip("no bounties"); return; }
                    var npc = strangers.FirstOrDefault(x => !NpcConcealEvent.ViewOf(x).Known && !NpcConcealEvent.ViewOf(x).PublicName);
                    if (npc == null) { c.Skip("every stranger known"); return; }
                    WantedEvent.Instance.OpenList();
                    c.Assert(NpcConcealEvent.ViewOf(npc).PublicName, "wanted list open: the names are public (posters)");
                    CloseAll(UIType.NPCSearch);
                }, 800)
                .Step("wanted list closed", c =>
                {
                    if (strangers == null || WantedEvent.Instance == null) { c.Skip("no bounties"); return; }
                    c.Assert(!WantedEvent.IsOpenWantedList, "wanted list closed");
                    var npc = strangers.FirstOrDefault(x => !NpcConcealEvent.ViewOf(x).Known);
                    if (npc != null && Player.data.school == null) c.Assert(!NpcConcealEvent.ViewOf(npc).PublicName, "names hidden again");
                })
                .Step("same sect", c =>
                {
                    var sect = Player.data.school?.schoolNameID;
                    if (strangers == null || string.IsNullOrEmpty(sect)) { c.Skip("the player has no sect"); return; }
                    var mates = strangers.Where(x => x.data.school?.schoolNameID == sect).ToList();
                    var others = strangers.Where(x => x.data.school?.schoolNameID != sect).ToList();
                    c.Assert(mates.All(x => NpcConcealEvent.ViewOf(x).PublicName), $"same sect: {mates.Count} name(s) public");
                    c.Assert(others.All(x => !NpcConcealEvent.ViewOf(x).PublicName), $"other sects: {others.Count} name(s) not public");
                })
                .Step("God Eye", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var expected = GodArtifactHelper.IsEnabledGodEye() && !GodArtifactHelper.IsGodEyeDamaged();
                    var v = NpcConcealEvent.ViewOf(strangers[0]);
                    c.AssertEqual(expected, v.GodEye, $"God Eye working: {expected}");
                    if (expected) c.AssertEqual(NpcConceal.Portrait.Clear, v.Portrait, "God Eye: the portrait is always clear");
                })
                .Step("acquaintance", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    saved.Unit(npc);
                    SetIntim(npc, NpcConceal.INTIM_TIERS[1] + 1);
                    var v = NpcConcealEvent.ViewOf(npc);
                    c.Assert(v.I >= 2 && v.Portrait == NpcConceal.Portrait.Clear, $"I{v.I}, dR {v.DR}: an acquaintance's face is seen whatever the realm gap ({v.Portrait})");
                    SetIntim(npc, 0);
                    v = NpcConcealEvent.ViewOf(npc);
                    c.AssertEqual(NpcConceal.PortraitOf(v.DR, v.GodEye), v.Portrait, $"I{v.I}: a stranger's face by the realm gap dR {v.DR}");
                })
                .Step("anonymous market", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    saved.Unit(npc);
                    NpcConcealEvent.Greet(npc);
                    RealMarketEvent3.IsOpenVipMarket = true;
                    var v = NpcConcealEvent.ViewOf(npc);
                    c.Assert(!v.Name && v.Portrait == NpcConceal.Portrait.Silhouette && v.Realm == NpcConceal.RealmShown.Unfathomable, "VIP market: even a known NPC is not seen");
                    var near = Npcs.FirstOrDefault(x => NpcConcealEvent.IsFullView(x) && !x.IsPlayer());
                    if (near != null) c.Assert(!NpcConcealEvent.ViewOf(near).Full, "VIP market: the family / team not seen either");
                    RealMarketEvent3.IsOpenVipMarket = false;
                    RealMarketEvent3.IsOpenAnonymousDeals = true;
                    c.Assert(!NpcConcealEvent.ViewOf(npc).Name, "offers of an anonymous listing: the buyers not seen");
                    RealMarketEvent3.IsOpenAnonymousDeals = false;
                    c.Assert(NpcConcealEvent.ViewOf(npc).Name, "anonymous part closed: the name known again");
                })
                .Step("market contacts", c =>
                {
                    if (strangers == null || strangers.Count < 2) { c.Skip("not enough strangers"); return; }
                    var a = strangers[0]; var b = strangers[1];
                    saved.Unit(a); saved.Unit(b);
                    NpcConcealEvent.Instance.Known.Remove(a.GetUnitId());
                    NpcConcealEvent.Instance.Known.Remove(b.GetUnitId());
                    RealMarketEvent3.Contact(new MOD_nE7UL2.Object.MarketItem { SellerId = a.GetUnitId(), IsHidden = false }, a);
                    c.Assert(NpcConcealEvent.Instance.Known.Contains(a.GetUnitId()), "open market: an offer makes the seller known");
                    RealMarketEvent3.Contact(new MOD_nE7UL2.Object.MarketItem { SellerId = b.GetUnitId(), IsHidden = true }, b);
                    c.Assert(!NpcConcealEvent.Instance.Known.Contains(b.GetUnitId()), "anonymous listing: the seller stays unknown");
                    RealMarketEvent3.IsOpenVipMarket = true;
                    RealMarketEvent3.Contact(new MOD_nE7UL2.Object.MarketItem { SellerId = b.GetUnitId(), IsHidden = false }, b);
                    RealMarketEvent3.IsOpenVipMarket = false;
                    c.Assert(!NpcConcealEvent.Instance.Known.Contains(b.GetUnitId()), "VIP market: the seller stays unknown");
                    // the names of the trades (dramas, Taoist log, offer and buy order messages)
                    var unknown = GameTool.LS("conceal_unknown");
                    var veiled = new MOD_nE7UL2.Object.MarketItem { SellerId = Player.GetUnitId(), IsHidden = true };
                    var open = new MOD_nE7UL2.Object.MarketItem { SellerId = Player.GetUnitId(), IsHidden = false };
                    c.Assert(RealMarketEvent3.Veiled(veiled) && !RealMarketEvent3.Veiled(open), "an anonymous listing is veiled, an open one is not");
                    c.AssertEqual(unknown, RealMarketEvent3.NameIn(veiled, a), "through the merchant guild: no name, even a known one");
                    c.AssertEqual(a.GetName(), RealMarketEvent3.NameIn(open, a), "open market, met: the name");
                    c.AssertEqual(unknown, RealMarketEvent3.NameIn(open, b), "open market, not met: no name");
                    c.AssertEqual(Player.GetName(), RealMarketEvent3.NameIn(veiled, Player), "the player: his own name");
                    c.AssertEqual(0, RealMarketEvent3.SellerStalkers(new MOD_nE7UL2.Object.MarketItem { SellerId = Player.GetUnitId(), IsHidden = true }, 9, null, strangers), "anonymous sale: no stalker");
                })
                .Step("bounty board and scan", c =>
                {
                    var cands = WantedEvent.PostCandidates();
                    c.Assert(cands.All(NpcConcealEvent.KnowsFaceAndName), $"bounty board: {cands.Count} cultivator(s), face and name known");
                    var p = Player;
                    var r = SpiritSenseEvent.Scan(p);
                    var pr = NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl());
                    c.Assert(r.UnitList.All(x => SpiritSenseEvent.Level(x) < SpiritSenseEvent.Level(p) && NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()) < pr),
                        $"scan: {r.UnitList.Count} cultivator(s), all below the player (sense {SpiritSenseEvent.Level(p)}, realm {pr})");
                    c.AssertEqual(r.Units, r.UnitList.Count, "scan: the count is the list");
                })
                .Step("restore", c =>
                {
                    if (sp > 0) Player.SetProperty<int>(UnitPropertyEnum.Sp, sp);
                    if (mp > 0) Player.SetProperty<int>(UnitPropertyEnum.Mp, mp);
                    NpcConcealEvent.ForgetPlayerLow();
                    saved.Restore();
                });
        }
    }
}
