using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-17 (FamilyEvent, 6.6.2): a fertility pill given through the game's own gift: the NPC info of the NPC opened,
    /// then the action the gift window runs when the player confirms (UnitActionRoleGive, PlayerToNPCAction) with a pill
    /// of the player's bag. The patch (FamilyPatches.GiftPatch) reads what was given and not refused: a woman stranger is
    /// offended (FamilyEvent.LastGift: the intimacy of MarriageRules.GiftIntim, negative), a man is pleased (positive).
    /// Moving the item between the bags is the window's part, not the action's: only told. A refused pill changes nothing. The intimacy and the bags are put back.
    /// </summary>
    public class TX17_PillGiftWindow : IScenarioDefinition
    {
        public string Id => "TX-17";

        public Scenario Create()
        {
            WorldUnitBase woman = null, man = null;
            float w0 = 0f, m0 = 0f;
            var tier = 2;
            var pillId = MarriageRules.PILL_IDS[tier - 1];
            var P = (System.Func<WorldUnitBase>)(() => g.world.playerUnit);

            // gives one pill through the game's gift action; returns the intimacy change of the patch (null: none / refused)
            int? Give(AutoTestContext c, WorldUnitBase npc)
            {
                var p = P();
                var at = p.GetUnitPos();
                try { npc.SetUnitPos(at); } catch { }
                // one pill only in the bag (the game's action gives the whole stack of the item)
                var had = p.GetUnitPropCount(pillId);
                if (had > 0) p.RemoveUnitProp(pillId, had);
                p.AddUnitProp(pillId, 1);
                var before = p.GetUnitPropCount(pillId);
                var prop = p.GetUnitProps().ToArray().FirstOrDefault(x => x != null && x.propsID == pillId);
                if (!c.Assert(prop != null, "the pill in the bag")) return null;
                FamilyEvent.LastGift = null;
                var list = new Il2CppSystem.Collections.Generic.List<DataProps.PropsData>();
                list.Add(prop);
                var action = new UnitActionRoleGive(npc, list);
                var rs = p.CreateAction(action, false);
                c.Info($"{npc.GetName()}: the gift action ran ({rs}), refused {action.refuseProps?.Count ?? 0}, bag {before} -> {p.GetUnitPropCount(pillId)}");
                var refused = (action.refuseProps?.Count ?? 0) > 0;
                if (refused)
                {
                    c.Assert(FamilyEvent.LastGift == null, $"{npc.GetName()} refused the pill: no intimacy change of the mod");
                    if (p.GetUnitPropCount(pillId) > 0) p.RemoveUnitProp(pillId, p.GetUnitPropCount(pillId));
                    return null;
                }
                // moving the item is the gift window's part (not the action's, not the mod's): only told
                c.Info($"{npc.GetName()}: pills in its bag {npc.GetUnitPropCount(pillId)}");
                if (p.GetUnitPropCount(pillId) > 0) p.RemoveUnitProp(pillId, p.GetUnitPropCount(pillId));
                c.Assert(FamilyEvent.LastGift?.npcId == npc.GetUnitId(), $"{npc.GetName()}: the patch read the gift");
                return FamilyEvent.LastGift?.intim;
            }

            return new Scenario { Id = Id, Feature = "FamilyEvent", Title = "A fertility pill given through the game's gift window", Overlay = false }
                .Step("pick the NPCs", c =>
                {
                    if (!c.Assert(FamilyEvent.Instance != null && !FamilyEvent.Disabled, "FamilyEvent loaded")) return;
                    var pid = P().GetUnitId();
                    woman = Npcs.FirstOrDefault(x => !FamilyEvent.IsMan(x) && !FamilyEvent.IsPartnerOfPlayer(x));
                    man = Npcs.FirstOrDefault(x => FamilyEvent.IsMan(x) && !FamilyEvent.IsPartnerOfPlayer(x));
                    if (!c.Assert(woman != null && man != null, $"a woman ({woman?.GetName()}) and a man ({man?.GetName()}) not partners of the player")) return;
                    w0 = woman.data.unitData.relationData.GetIntim(pid);
                    m0 = man.data.unitData.relationData.GetIntim(pid);
                    c.Assert(!string.IsNullOrEmpty(GameTool.LS("family_pill_desc2")) && GameTool.LS("family_pill_desc2") != "family_pill_desc2", "the pill has its description");
                })
                .Step("the woman's NPC info", c =>
                {
                    if (woman == null) return;
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(woman, false);
                }, 1500)
                .Step("give the woman a pill", c =>
                {
                    if (woman == null) return;
                    var d = Give(c, woman);
                    if (d == null) { c.Info("the woman refused the pill (the game's rule): nothing to check"); return; }
                    c.AssertEqual(MarriageRules.GiftIntim(false, false, tier), d.Value, "the woman offended");
                    c.Assert(d.Value < 0, "an insult: her intimacy lowered");
                }, 1500)
                .Step("the man's NPC info", c =>
                {
                    CloseAll(UIType.NPCInfo, UIType.DramaDialogue);
                    if (man == null) return;
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(man, false);
                }, 1500)
                .Step("give the man a pill", c =>
                {
                    if (man == null) return;
                    var d = Give(c, man);
                    if (d == null) { c.Info("the man refused the pill (the game's rule): nothing to check"); return; }
                    c.AssertEqual(MarriageRules.GiftIntim(true, false, tier), d.Value, "the man pleased");
                    c.Assert(d.Value > 0, "a welcome gift: his intimacy raised");
                }, 1500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.NPCInfo, UIType.DramaDialogue);
                    var pid = P().GetUnitId();
                    foreach (var (npc, i0) in new[] { (woman, w0), (man, m0) })
                    {
                        if (npc == null) continue;
                        var r = npc.data.unitData.relationData;
                        FamilyEvent.ChangeIntim(r, pid, i0 - r.GetIntim(pid));
                        var n = npc.GetUnitPropCount(pillId);
                        if (n > 0) npc.RemoveUnitProp(pillId, n);
                    }
                    FamilyEvent.LastGift = null;
                });
        }
    }
}
