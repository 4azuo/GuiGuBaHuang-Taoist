using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-79 (NpcConcealEvent, sections 8 and 9): the concealment of the player. The find factor of the strangers follows
    /// H (their perception gap on the player), the talismans lower it (Breath-Hiding H -3, Heaven-Veiling x0 and the
    /// game's "Hidden" feature, Realm-Masking moves the realm the player shows by 3 phases), a talisman ends (log, the
    /// feature removed), the stalkers lose track by the factor, buying / drawing a talisman (town, money, artisan rank),
    /// and the Concealment window. Items, money, talisman, stalkers are put back.
    /// </summary>
    public class TG79_NpcConcealPlayer : IScenarioDefinition
    {
        public string Id => "TG-79";

        public Scenario Create()
        {
            List<WorldUnitBase> strangers = null;
            Dictionary<int, int> counts = null;
            HashSet<string> stalkers = null;
            var money = 0;
            var notes = -1;

            // use a talisman from the bag; a full bag (the save) takes no item: the talisman is activated directly
            bool Use(AutoTestContext c, NpcConcealEvent.TalismanDef t, int mask = -1)
            {
                var before = Player.GetUnitPropCount(t.Id);
                Player.AddUnitProp(t.Id, 1);
                if (Player.GetUnitPropCount(t.Id) > before) return NpcConcealEvent.UseTalisman(t, mask);
                c.Info("the bag is full: the talisman activated without the item");
                NpcConcealEvent.Activate(t, mask);
                return true;
            }

            void PutBack()
            {
                NpcConcealEvent.EndTalisman(false);
                NpcConcealEvent.TestFindFactor = null;
                if (counts != null)
                    foreach (var t in NpcConcealEvent.TALISMANS)
                    {
                        var now = Player.GetUnitPropCount(t.Id);
                        var was = counts.TryGetValue(t.Id, out var n) ? n : 0;
                        if (now > was) Player.RemoveUnitProp(t.Id, now - was);
                        else if (now < was) Player.AddUnitProp(t.Id, was - now);
                    }
                if (money > 0) Player.SetUnitMoney(money);
                if (notes >= 0)
                {
                    var now = SpiritNoteEvent.Notes(Player);
                    if (now > notes) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, now - notes);
                    else if (now < notes) Player.AddUnitProp(SpiritNoteEvent.NOTE_ID, notes - now);
                }
                if (stalkers != null && BattleAfterEvent.Instance != null)
                    foreach (var id in BattleAfterEvent.Instance.Stalkers.Keys.ToList())
                        if (!stalkers.Contains(id)) BattleAfterEvent.Instance.Stalkers.Remove(id);
            }

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the player's concealment, talismans", Overlay = false }
                .Step("find factor", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    strangers = Strangers().Take(15).ToList();
                    if (strangers.Count == 0) { c.Skip("no stranger"); strangers = null; return; }
                    counts = NpcConcealEvent.TALISMANS.ToDictionary(t => t.Id, t => Player.GetUnitPropCount(t.Id));
                    stalkers = new HashSet<string>(BattleAfterEvent.Instance?.Stalkers.Keys.ToList() ?? new List<string>());
                    money = Player.GetUnitMoney();
                    notes = SpiritNoteEvent.Notes(Player);
                    NpcConcealEvent.EndTalisman(false);
                    c.AssertEqual(1.0, NpcConcealEvent.FindFactor(strangers[0]), "autotests (TestFullView): factor 1 for the other features");
                    NpcConcealEvent.TestFullView = false;
                    foreach (var npc in strangers)
                    {
                        var h = NpcConcealEvent.H(npc);
                        c.AssertEqual(NpcConceal.FindFactor(h), NpcConcealEvent.FindFactor(npc), $"{npc.GetName()}: H {h}, factor {NpcConceal.FindFactor(h)}");
                    }
                })
                .Step("Breath-Hiding Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.BreathHiding && x.Months == 3);
                    var before = strangers.Select(NpcConcealEvent.H).ToList();
                    c.Assert(Use(c, t), "used from the bag");
                    c.AssertEqual(NpcConcealEvent.TalismanKind.BreathHiding, NpcConcealEvent.ActiveTalisman, "active");
                    c.AssertEqual(3, NpcConcealEvent.TalismanMonthsLeft, "3 months");
                    c.AssertEqual(counts[t.Id], Player.GetUnitPropCount(t.Id), "the talisman left the bag");
                    var after = strangers.Select(NpcConcealEvent.H).ToList();
                    c.Assert(before.Zip(after, (a, b) => a - b).All(d => d == 3), $"H of every stranger -3 ({before[0]} -> {after[0]})");
                    c.AssertEqual(0.5, NpcConcealEvent.TalismanHunters(NpcConcealEvent.ActiveTalisman), "bounty hunters x0.5");
                })
                .Step("Realm-Masking Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.RealmMasking);
                    NpcConcealEvent.EndTalisman(false);
                    var npc = strangers[0];
                    var plain = NpcConcealEvent.H(npc);
                    Use(c, t, -1);
                    var low = NpcConcealEvent.H(npc);
                    Use(c, t, 1);
                    var high = NpcConcealEvent.H(npc);
                    c.Info($"{npc.GetName()}: H {plain}, looking lower {low}, looking higher {high}");
                    c.Assert(low >= plain && high <= plain && low > high, "looking 1 big realm lower: easier to see through (bait); higher: harder (deterrent)");
                })
                .Step("Heaven-Veiling Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.HeavenVeiling && x.Months == 6);
                    Use(c, t);
                    c.Assert(strangers.All(x => NpcConcealEvent.FindFactor(x) == 0), "nobody finds the player");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) != null, "the game's 'Hidden' feature");
                    c.Assert(NpcConcealEvent.StalkersKeptAway, "stalkers kept away");
                    NpcConcealEvent.EndTalisman(true);
                    c.AssertEqual(NpcConcealEvent.TalismanKind.None, NpcConcealEvent.ActiveTalisman, "broken");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) == null, "the 'Hidden' feature removed");
                })
                .Step("stalkers lose track", c =>
                {
                    if (strangers == null || BattleAfterEvent.Instance == null) { c.Skip("no stalkers"); return; }
                    var npc = strangers[0];
                    NpcConcealEvent.TestFindFactor = 0;
                    c.Assert(NpcConcealEvent.LosesTrack(npc, 49.9f) && !NpcConcealEvent.LosesTrack(npc, 50.1f), "factor 0: 50 % a month");
                    NpcConcealEvent.TestFindFactor = 1.5;
                    c.Assert(!NpcConcealEvent.LosesTrack(npc, 0f), "sees through the player: keeps track");
                    NpcConcealEvent.TestFindFactor = 0;
                    BattleAfterEvent.AddStalker(MOD_nE7UL2.Enum.StalkReasonEnum.KillBoss, npc);
                    var ok = false;
                    for (var i = 0; i < 30 && !ok; i++)
                    {
                        BattleAfterEvent.Instance.OnMonthly();
                        ok = !BattleAfterEvent.Instance.Stalkers.ContainsKey(npc.GetUnitId());
                    }
                    c.Assert(ok, "the stalker lost track within 30 months (log 'lost track')");
                    NpcConcealEvent.TestFindFactor = null;
                })
                .Step("buy and draw", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS[0];
                    Player.SetUnitMoney(0);
                    if (notes > 0) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, notes);
                    var err = NpcConcealEvent.Buy(t);
                    c.Assert(err == "conceal_err_town" || err == "conceal_err_money", $"no money: refused ({err})");
                    Player.SetUnitMoney((int)NpcConcealEvent.Price(t) * 2);
                    err = NpcConcealEvent.Buy(t);
                    if (NpcConcealEvent.InTown && err == "conceal_err_bag") c.Assert(Player.GetUnitMoney() == (int)NpcConcealEvent.Price(t) * 2, "in a town, the bag full: refused, nothing paid");
                    else if (NpcConcealEvent.InTown) c.Assert(err == null && Player.GetUnitPropCount(t.Id) == counts[t.Id] + 1, "in a town: bought");
                    else c.AssertEqual("conceal_err_town", err, "out of town: refused");
                    var rank = ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Talisman);
                    var drawn = NpcConcealEvent.Draw(NpcConcealEvent.TALISMANS.First(x => x.Grade == 9));
                    c.Assert(rank >= NpcConcealEvent.DrawRank(9) || drawn == "conceal_err_rank", $"talisman artisan rank {rank}: drawing a grade 9 talisman needs rank {NpcConcealEvent.DrawRank(9)} ({drawn})");
                    NpcConcealEvent.OpenWindow();
                }, 1500)
                .Step("Concealment window", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var texts = ScreenTexts();
                    c.Assert(texts.Any(x => x.Contains(GameTool.LS("conceal_tal_kind3"))), "the talismans are listed");
                    c.Snap("Concealment window");
                }, 300)
                .Step("close the window", c => CloseAll(UIType.TextInfoLong), 500)
                .Step("restore", c =>
                {
                    PutBack();
                    NpcConcealEvent.TestFullView = true;
                });
        }
    }
}
