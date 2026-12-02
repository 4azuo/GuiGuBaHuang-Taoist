using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-43 (QiCulEvent): NPC info shows Qi and its bonuses; "transfer Qi" asks how much (a little / as usual / all I can
    /// spare / not now) and moves Qi from the player to the NPC; a siphon drains the victim; an injury hurts the giver; a
    /// master passes Qi to a student between NPCs (a Taoist log line).
    /// </summary>
    public class TG43_QiCulEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-43";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            return new Scenario { Id = "TG-43", Feature = "QiCulEvent", Title = "Qi in NPC info and Qi transfer", Overlay = false }
                .Step("npc info", c =>
                {
                    if (!IsLoaded(ModConst.QI_CUL_EVENT)) { c.Skip("Qi cultivation disabled"); return; }
                    // a good nature: no scheme on the transfer
                    npc = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && !ClanElderEvent.BadNature(x)) ?? Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x));
                    var qi = QiCulEvent.Instance.Qi;
                    qi[Player.GetUnitId()] = 50000;
                    qi[npc.GetUnitId()] = 1000;
                    c.Info($"test data: player Qi 50000, {npc.GetName()} Qi 1000");
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                })
                .Step("qi texts", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    // the Qi texts are in the "Paths" block of the Stats tab (NpcInfoBar; the autotests see every NPC in full)
                    var texts = ui?.uiProperty?.goGroupRoot?.GetComponentsInChildren<UnityEngine.UI.Text>(true).Select(t => ModLib.Helper.TextIconHelper.GetShownText(t) ?? "").ToList() ?? new System.Collections.Generic.List<string>();
                    c.Assert(texts.Any(t => t.Contains("Qi: 1,000")), $"Qi text (Paths block of the Stats tab): {texts.FirstOrDefault(t => t.Contains("Qi:"))}");
                    // one line of the bonuses, each with the icon of the stat ("[icon:gongji] Atk: ...  Hp: ...  Mp: ...")
                    c.Assert(texts.Any(t => t.Contains("Atk:") && t.Contains("Hp:") && t.Contains("Mp:")), "Qi Atk/Hp/Mp bonus line");
                }, 1500)
                .Step("transfer", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var btn = FindButtons(UIType.NPCInfo, GameTool.LS("other500020071")).FirstOrDefault();
                    if (!c.Assert(btn != null, "'transfer Qi' button")) return;
                    btn.Item.onClick.Invoke();
                }, 1500)
                .Step("how much", c =>
                {
                    if (npc == null) return;
                    var labels = DramaOptions().Select(x => x.Item2).ToList();
                    c.Assert(new[] { "qi_give_o1", "qi_give_o2", "qi_give_o3", "qi_give_o4" }.All(k => labels.Contains(GameTool.LS(k))), $"a little / as usual / all I can spare / not now: {string.Join(" | ", labels)}");
                    c.Assert(ChooseOption(GameTool.LS("qi_give_o2")), "as usual");
                    var qi = QiCulEvent.Instance.Qi;
                    c.Assert(qi[Player.GetUnitId()] < 50000, $"player Qi 50000 -> {qi[Player.GetUnitId()]}");
                    c.Assert(qi[npc.GetUnitId()] > 1000, $"{npc.GetName()} Qi 1000 -> {qi[npc.GetUnitId()]}");
                }, 1500)
                .Step("message", c =>
                {
                    c.Info("transfer drama and message shown");
                    DismissDramas();
                    CloseAll(UIType.NPCInfo, UIType.CheckPopup, UIType.TextInfo);
                }, 1500)
                .Step("siphon, injury, master to student", c =>
                {
                    if (npc == null) return;
                    var qi = QiCulEvent.Instance.Qi;
                    // a siphon: the schemer drains 10 % of the victim's Qi
                    qi[Player.GetUnitId()] = 50000;
                    QiCulEvent.ApplyScheme(npc, Player, QiCulEvent.Outcome.Siphon, false);
                    c.Assert(qi[Player.GetUnitId()] < 50000, $"siphoned: player Qi 50000 -> {qi[Player.GetUnitId()]}");
                    // an injury: the giver loses most of its HP
                    var other = Npcs.FirstOrDefault(x => x != npc && !HirePeopleEvent.IsHired(x));
                    if (other == null) { c.Info("no second NPC"); return; }
                    qi[other.GetUnitId()] = 1000;
                    qi[npc.GetUnitId()] = 1000;
                    var hp = npc.GetProperty<int>(UnitPropertyEnum.Hp);
                    QiCulEvent.Give(npc, other, 0.1, QiCulEvent.Outcome.Injury, false);
                    c.Assert(npc.GetProperty<int>(UnitPropertyEnum.Hp) < hp || hp <= 1, $"injured giver: HP {hp} -> {npc.GetProperty<int>(UnitPropertyEnum.Hp)}");
                    // between NPCs: only a Taoist log line
                    var n = TaoistLogEvent.Instance.Entries.Count(x => x.Key.StartsWith("log_qi_npc_"));
                    var outcome = QiCulEvent.NpcTransfer(npc, other);
                    c.Assert(TaoistLogEvent.Instance.Entries.Count(x => x.Key.StartsWith("log_qi_npc_")) == n + 1, $"logged ({outcome})");
                });
        }
    }
}
