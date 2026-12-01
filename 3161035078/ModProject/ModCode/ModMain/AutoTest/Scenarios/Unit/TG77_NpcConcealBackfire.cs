using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-77 (NpcConcealEvent, step 4): the backfire of a close look. B3 on the player (HP -20 %, SP -40 %, MP -20 %,
    /// softened by his spirit sense, a wounded sense for 3 months: perception -1, no scan), B5 never kills (HP >= 1) and
    /// costs spirit sense exp, the reactions (a kind NPC loses intimacy, a Middle Way one hates, a Wicked one may stalk
    /// the player), and the real roll when the player opens the window of a NPC far above (the window closes). Everything
    /// is put back (HP / SP / MP, wound, sense exp, relations, stalkers, positions).
    /// </summary>
    public class TG77_NpcConcealBackfire : IScenarioDefinition
    {
        public string Id => "TG-77";

        public Scenario Create()
        {
            var saved = new NpcConcealTestHelper.Saved();
            int hp = 0, sp = 0, mp = 0, wounded = -1;
            long exp = 0;
            WorldUnitBase npc = null, far = null;
            // the position as ints: a Unity struct in the closure makes Create() fail outside the game (unit tests)
            int farX = 0, farY = 0;
            var hateBefore = 0f;
            HashSet<string> stalkers = null;

            void Back()
            {
                if (hp <= 0) return;
                Player.SetProperty<int>(UnitPropertyEnum.Hp, hp);
                Player.SetProperty<int>(UnitPropertyEnum.Sp, sp);
                Player.SetProperty<int>(UnitPropertyEnum.Mp, mp);
                if (NpcConcealEvent.Instance != null) NpcConcealEvent.Instance.WoundedUntil = wounded;
                var d = SpiritSenseEvent.Get(Player);
                if (d != null) d.Exp = exp;
            }

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: backfire of a close look", Overlay = false }
                .Step("setup", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    npc = Strangers().FirstOrDefault();
                    if (npc == null) { c.Skip("no stranger"); return; }
                    saved.Unit(npc);
                    hp = Player.GetProperty<int>(UnitPropertyEnum.Hp);
                    sp = Player.GetProperty<int>(UnitPropertyEnum.Sp);
                    mp = Player.GetProperty<int>(UnitPropertyEnum.Mp);
                    wounded = NpcConcealEvent.Instance.WoundedUntil;
                    exp = SpiritSenseEvent.Get(Player)?.Exp ?? 0;
                    stalkers = new HashSet<string>(BattleAfterEvent.Instance?.Stalkers.Keys.ToList() ?? new List<string>());
                    // full HP / SP / MP to read the losses
                    Player.SetProperty<int>(UnitPropertyEnum.Hp, Player.GetProperty<int>(UnitPropertyEnum.HpMax));
                    Player.SetProperty<int>(UnitPropertyEnum.Sp, Player.GetProperty<int>(UnitPropertyEnum.SpMax));
                    Player.SetProperty<int>(UnitPropertyEnum.Mp, Player.GetProperty<int>(UnitPropertyEnum.MpMax));
                    NpcConcealEvent.Instance.WoundedUntil = -1;
                    NpcConcealEvent.TestFullView = false;
                    NpcConcealEvent.TestReactionRoll = 100f;
                })
                .Step("B3 sense wound", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var max = Player.GetProperty<int>(UnitPropertyEnum.HpMax);
                    var spMax = Player.GetProperty<int>(UnitPropertyEnum.SpMax);
                    var mpMax = Player.GetProperty<int>(UnitPropertyEnum.MpMax);
                    var guard = NpcConceal.BackfireGuard(SpiritSenseEvent.Level(Player));
                    var vBefore = NpcConcealEvent.ViewOf(npc).D;
                    NpcConcealEvent.ApplyBackfire(npc, 3);
                    c.AssertEqual(3, NpcConcealEvent.LastBackfire, "B3");
                    c.AssertEqual(max - (int)Math.Round(max * 0.20 * guard), Player.GetProperty<int>(UnitPropertyEnum.Hp), $"HP -20 % x {guard} (spirit sense)");
                    c.AssertEqual(spMax - (int)Math.Round(spMax * 0.40 * guard), Player.GetProperty<int>(UnitPropertyEnum.Sp), "SP -40 %");
                    c.AssertEqual(mpMax - (int)Math.Round(mpMax * 0.20 * guard), Player.GetProperty<int>(UnitPropertyEnum.Mp), "MP -20 %");
                    c.Assert(NpcConcealEvent.IsSenseWounded && NpcConcealEvent.WoundedMonthsLeft == 3, $"wounded sense: {NpcConcealEvent.WoundedMonthsLeft} months");
                    var vAfter = NpcConcealEvent.ViewOf(npc).D;
                    c.Assert(vAfter <= vBefore, $"perception -1 while wounded: D {vBefore} -> {vAfter}");
                    c.Snap("B3: the drama");
                }, 1500)
                .Step("no scan while wounded", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    CloseAll(UIType.DramaDialogue);
                    SpiritSenseEvent.OpenWindow();
                }, 1200)
                .Step("sense window", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var texts = ScreenTexts();
                    var wound = string.Format(GameTool.LS("conceal_sense_wounded"), NpcConcealEvent.WoundedMonthsLeft);
                    c.Assert(texts.Any(x => x.Contains(wound)), "the spirit sense window tells the wound (no scan button)");
                    c.Snap("sense window: wounded");
                    CloseAll(UIType.TextInfoLong);
                    // B5: HP never under 1, sense exp lost
                    Player.SetProperty<int>(UnitPropertyEnum.Hp, 1);
                    var d = SpiritSenseEvent.Get(Player, true);
                    d.Exp = 10000;
                    NpcConcealEvent.ApplyBackfire(npc, 5);
                    c.AssertEqual(1, Player.GetProperty<int>(UnitPropertyEnum.Hp), "B5: HP never under 1");
                    c.AssertEqual(9000L, d.Exp, "B5: spirit sense exp -10 %");
                    c.Assert(NpcConcealEvent.WoundedMonthsLeft == 12, $"B5: wounded 12 months ({NpcConcealEvent.WoundedMonthsLeft})");
                    CloseAll(UIType.DramaDialogue);
                }, 800)
                .Step("reactions", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var pid = Player.GetUnitId();
                    var r = npc.data.unitData.relationData;
                    var trait = npc.data.unitData.propertyData.inTrait;
                    var group = NpcConcealEvent.TraitGroup(trait);
                    SetIntim(npc, 0);
                    NpcConcealEvent.ApplyBackfire(npc, 2);
                    var after = GetIntim(npc) ?? 0f;
                    var outs = new[] { npc.data.unitData.propertyData.outTrait1, npc.data.unitData.propertyData.outTrait2 };
                    var factor = outs.Contains((int)UnitTraitEnum.Vengeful) ? 1.5 : outs.Contains((int)UnitTraitEnum.Carefree) ? 0.5 : 1;
                    var (loss, hate, _) = NpcConceal.Reaction(group, 2, factor);
                    c.Info($"inner trait {trait} (group {group}): intimacy 0 -> {after} (loss {loss}, hate {hate})");
                    c.Assert(after < 0, "the NPC that noticed likes the player less");
                    c.AssertEqual("none", NpcConcealEvent.LastReaction, "roll 100: no attack, no bounty");
                    CloseAll(UIType.DramaDialogue);
                    // a dark NPC that rolls the attack stalks the player
                    var dark = Strangers().FirstOrDefault(x => NpcConcealEvent.TraitGroup(x.data.unitData.propertyData.inTrait) >= 2);
                    if (dark == null || (SMLocalConfigsEvent.Instance?.Configs?.NoStalker ?? false)) { c.Info("no Wicked / Evil stranger (or no stalkers): attack not checked"); return; }
                    saved.Unit(dark);
                    NpcConcealEvent.TestReactionRoll = 0f;
                    NpcConcealEvent.ApplyBackfire(dark, 2);
                    c.AssertEqual("stalker", NpcConcealEvent.LastReaction, $"{dark.GetName()} (Wicked / Evil) rolled the attack");
                    c.Assert(BattleAfterEvent.Instance.Stalkers.TryGetValue(dark.GetUnitId(), out var why) && why == StalkReasonEnum.Peeked, "it stalks the player (reason Peeked)");
                    NpcConcealEvent.TestReactionRoll = 100f;
                    CloseAll(UIType.DramaDialogue);
                }, 800)
                .Step("the roll of a close look", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    Back();
                    NpcConcealEvent.Instance.WoundedUntil = -1;
                    // the strongest stranger, brought next to the player
                    far = Strangers().OrderByDescending(x => NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl())).FirstOrDefault();
                    if (far == null) { c.Skip("no stranger"); return; }
                    saved.Unit(far);
                    farX = far.GetUnitPos().x; farY = far.GetUnitPos().y;
                    far.SetUnitPos(Player.GetUnitPos());
                    var v = NpcConcealEvent.ViewOf(far);
                    var level = NpcConceal.BackfireLevel(v.D);
                    c.Info($"{far.GetName()}: D {v.D}, close {v.Close}, backfire B{level}");
                    if (level == 0 || v.Full) { c.Info("no stranger far enough above the player: the roll is not checked"); far.SetUnitPos(new Vector2Int(farX, farY)); far = null; return; }
                    hateBefore = far.data.unitData.relationData.GetIntim(Player);
                    NpcConcealEvent.LastBackfire = 0;
                    NpcConcealEvent.TestBackfireRoll = 0f;
                    Open(far);
                }, 1500)
                .Step("backfired", c =>
                {
                    if (far == null) { c.Skip("not checked"); return; }
                    c.Assert(Ui() == null, "the window closed");
                    c.Assert(NpcConcealEvent.LastBackfire > 0, $"backfire B{NpcConcealEvent.LastBackfire}");
                    c.Snap("backfire on opening");
                    CloseAll(UIType.DramaDialogue);
                    NpcConcealEvent.TestBackfireRoll = 100f;
                    NpcConcealEvent.LastBackfire = 0;
                }, 1000)
                .Step("look again", c =>
                {
                    if (far == null) { c.Skip("not checked"); return; }
                    Open(far);
                }, 1500)
                .Step("a missed roll", c =>
                {
                    if (far == null) { c.Skip("not checked"); return; }
                    c.Assert(Ui() != null && NpcConcealEvent.LastBackfire == 0, "roll 100: a free look, the window stays");
                })
                .Step("restore", c =>
                {
                    NpcConcealEvent.TestBackfireRoll = NpcConcealEvent.NO_BACKFIRE_ROLL;
                    NpcConcealEvent.TestReactionRoll = NpcConcealEvent.NO_BACKFIRE_ROLL;
                    CloseAll(UIType.DramaDialogue);
                    if (far != null) far.SetUnitPos(new Vector2Int(farX, farY));
                    if (stalkers != null && BattleAfterEvent.Instance != null)
                        foreach (var id in BattleAfterEvent.Instance.Stalkers.Keys.ToList())
                            if (!stalkers.Contains(id)) BattleAfterEvent.Instance.Stalkers.Remove(id);
                    Back();
                    saved.Restore();
                });
        }
    }
}
