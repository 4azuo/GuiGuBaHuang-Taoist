using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-95 (NpcConcealEvent): the NPC info of a stranger hides its name (until greeted), its traits, hobbies, family,
    /// relations and Taoist Mind (intimacy), its numbers / realm / portrait by the perception gap; a confidant shows
    /// them; the action bar and the Paths block of the other features in place. The intimacies are restored.
    /// </summary>
    public class TG95_NpcConceal : IScenarioDefinition
    {
        public string Id => "TG-95";

        private static readonly Regex TWO_DIGITS = new Regex(@"\d\d");

        public Scenario Create()
        {
            WorldUnitBase strong = null, weak = null;
            var saved = new Dictionary<string, float?>();
            var known = new HashSet<string>();
            long? qi = null;

            float? GetIntim(WorldUnitBase u)
            {
                var d = u.data.unitData.relationData.intimToUnit;
                var pid = Player.GetUnitId();
                return d.ContainsKey(pid) ? d[pid] : (float?)null;
            }
            void SetIntim(WorldUnitBase u, float? v)
            {
                var d = u.data.unitData.relationData.intimToUnit;
                var pid = Player.GetUnitId();
                if (v.HasValue) d[pid] = v.Value;
                else if (d.ContainsKey(pid)) d.Remove(pid);
            }
            void Open(WorldUnitBase u)
            {
                CloseAll(UIType.NPCInfo);
                g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(u, false);
            }
            UINPCInfo Ui() => g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
            Text Row(int i)
            {
                var rows = Ui()?.uiProperty?.goInfoRoot?.transform;
                return rows != null && i < rows.childCount ? rows.GetChild(i).Find("Text2")?.GetComponent<Text>() : null;
            }
            List<string> Numbers() => Ui()?.uiProperty?.goItem1?.GetComponentsInChildren<Text>(true).Where(t => t.name == "Text2").Select(t => t.text).ToList() ?? new List<string>();
            string Describe(NpcConcealEvent.View v) => $"dR {v.DR}, D {v.D}, I{v.I}, close {v.Close}, numbers {v.Num}, realm {v.Realm}, portrait {v.Portrait}";

            void CheckView(AutoTestContext c, WorldUnitBase npc, string who)
            {
                var v = NpcConcealEvent.ViewOf(npc);
                c.Info($"{who} {npc.GetName()}: {Describe(v)}");
                var ui = Ui();
                if (!c.Assert(ui != null && ui.unit?.GetUnitId() == npc.GetUnitId(), $"{who}: NPC info open")) return;
                // a clear portrait takes the tint of the outward constitution the player sees (white without one)
                var expect = v.Portrait == NpcConceal.Portrait.Clear ? NpcConcealEvent.PortraitTint(npc, v) : v.Portrait == NpcConceal.Portrait.Dark ? new Color(0.3f, 0.3f, 0.3f, 1f) : Color.black;
                c.Assert(ui.uiUnitInfo.rimgUnit.color == expect, $"{who}: portrait {v.Portrait} (color {ui.uiUnitInfo.rimgUnit.color})");
                var realm = Row(5)?.text;
                if (v.Realm == NpcConceal.RealmShown.Unfathomable) c.Assert(realm == GameTool.LS("conceal_unfathomable"), $"{who}: realm '{realm}' unfathomable");
                else if (v.Realm == NpcConceal.RealmShown.BigRealm) c.Assert(realm == GameTool.LS(npc.GetGradeConf().gradeName), $"{who}: realm '{realm}' = big realm only");
                else c.Info($"{who}: realm '{realm}' in full");
                var nums = Numbers();
                if (v.Num == NpcConceal.Num.Hidden) c.Assert(nums.Count > 0 && nums.All(x => x.Contains("???")), $"{who}: numbers hidden: {string.Join(" | ", nums)}");
                else if (v.Num == NpcConceal.Num.FirstDigit) c.Assert(nums.Count > 0 && nums.All(x => !TWO_DIGITS.IsMatch(x)), $"{who}: numbers by the first digit: {string.Join(" | ", nums)}");
                else c.Assert(nums.Any(x => TWO_DIGITS.IsMatch(x)), $"{who}: numbers exact: {string.Join(" | ", nums)}");
            }

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: stranger, greeted, confidant, layout", Overlay = false }
                .Step("setup", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    var patched = ModMain.Harmony?.GetPatchedMethods().Select(x => $"{x.DeclaringType?.Name}.{x.Name}").ToList() ?? new List<string>();
                    c.Assert(patched.Contains("UnitActionRoleChat.PlayerToNPCAction") && patched.Contains("UINPCInfoProperty.UpdateUI"), $"Harmony patches: {string.Join(", ", patched)}");
                    NpcConcealEvent.TestFullView = false;
                    var strangers = Npcs.Where(x => !x.isDie && !NpcConcealEvent.IsFullView(x)).ToList();
                    int R(WorldUnitBase u) => NpcConceal.Realm(u.GetGradeLvl(), u.GetPhaseLvl());
                    strong = strangers.OrderByDescending(R).FirstOrDefault();
                    weak = strangers.OrderBy(R).FirstOrDefault(x => x != strong);
                    if (!c.Assert(strong != null && weak != null, $"strangers: strong {strong?.GetName()}, weak {weak?.GetName()}")) return;
                    foreach (var u in new[] { strong, weak })
                    {
                        saved[u.GetUnitId()] = GetIntim(u);
                        if (NpcConcealEvent.Instance.Known.Contains(u.GetUnitId())) known.Add(u.GetUnitId());
                        NpcConcealEvent.Instance.Known.Remove(u.GetUnitId());
                        SetIntim(u, 0f);
                    }
                    Open(strong);
                })
                .Step("stranger", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    CheckView(c, strong, "strong");
                    var ui = Ui();
                    if (ui == null) return;
                    c.Assert(Row(0)?.text == GameTool.LS("conceal_unknown"), $"name '{Row(0)?.text}': unknown before a greeting");
                    c.Assert(ui.uiProperty.textInTrait2.text == GameTool.LS("conceal_hidden"), $"inner trait '{ui.uiProperty.textInTrait2.text}' hidden (I1)");
                    c.Assert(!ui.uiProperty.goHobbyRoot.activeSelf, "hobbies hidden (I1)");
                    c.Assert(!ui.tglTitle5.gameObject.activeSelf && !ui.tglTitle6.gameObject.activeSelf && !ui.tglTitle7.gameObject.activeSelf, "family, relations, Taoist Mind tabs off (I1)");
                    c.Assert(ui.uiLog.tglWithMe.isOn && !ui.uiLog.tglWithMe.interactable, "life log: 'with me' only (I1)");
                    c.Snap("stranger");
                }, 2000)
                .Step("greeted", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    NpcConcealEvent.Greet(strong);
                    Open(strong);
                })
                .Step("greeted name", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    c.Assert(Row(0)?.text == strong.GetName(), $"name '{Row(0)?.text}' known after a greeting");
                    SetIntim(strong, 500f);
                    Open(strong);
                }, 1500)
                .Step("confidant", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    if (!c.Assert(ui != null, "NPC info open")) return;
                    c.Info($"confidant: {Describe(NpcConcealEvent.ViewOf(strong))}");
                    c.Assert(ui.tglTitle5.gameObject.activeSelf && ui.tglTitle6.gameObject.activeSelf && ui.tglTitle7.gameObject.activeSelf, "family, relations, Taoist Mind tabs on (I5)");
                    c.Assert(ui.uiProperty.textInTrait2.text != GameTool.LS("conceal_hidden"), $"inner trait '{ui.uiProperty.textInTrait2.text}' told (I5)");
                    c.Assert(ui.uiLog.tglWithMe.interactable, "life log: every entry (I5)");
                    c.Snap("confidant");
                    Open(weak);
                }, 1500)
                .Step("weak npc", c =>
                {
                    if (weak == null) { c.Skip("no NPC"); return; }
                    CheckView(c, weak, "weak");
                    c.Snap("weak NPC");
                }, 1500)
                .Step("layout", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    NpcConcealEvent.TestFullView = true;
                    if (QiCulEvent.Instance != null)
                    {
                        var q = QiCulEvent.Instance.Qi;
                        qi = q.ContainsKey(strong.GetUnitId()) ? q[strong.GetUnitId()] : (long?)null;
                        q[strong.GetUnitId()] = 1234;
                        if (!q.ContainsKey(Player.GetUnitId())) q[Player.GetUnitId()] = 0;
                    }
                    Open(strong);
                })
                .Step("layout check", c =>
                {
                    if (strong == null) { c.Skip("no NPC"); return; }
                    c.Assert(Row(0)?.text == strong.GetName() && Row(5)?.text != GameTool.LS("conceal_unfathomable"), "full view: name and realm shown");
                    if (QiCulEvent.Instance != null) c.Assert(NpcInfoBar.PathCount >= 2, $"Paths block: {NpcInfoBar.PathCount} lines (Qi, its bonuses...)");
                    var bar = FindButtons(UIType.NPCInfo, GameTool.LS("other500020071")).FirstOrDefault();
                    if (QiCulEvent.Instance != null) c.Assert(bar != null && bar.Item.gameObject.activeInHierarchy, "'Transfer Qi' on the action bar of the left panel");
                    c.Snap("layout: action bar, Paths block");
                }, 1500)
                .Step("restore", c =>
                {
                    NpcConcealEvent.TestFullView = true;
                    foreach (var u in new[] { strong, weak })
                    {
                        if (u == null) continue;
                        SetIntim(u, saved.TryGetValue(u.GetUnitId(), out var v) ? v : null);
                        if (known.Contains(u.GetUnitId())) NpcConcealEvent.Instance?.Known.Add(u.GetUnitId());
                        else NpcConcealEvent.Instance?.Known.Remove(u.GetUnitId());
                    }
                    if (strong != null && QiCulEvent.Instance != null)
                    {
                        if (qi.HasValue) QiCulEvent.Instance.Qi[strong.GetUnitId()] = qi.Value;
                        else QiCulEvent.Instance.Qi.Remove(strong.GetUnitId());
                    }
                    CloseAll(UIType.NPCInfo);
                });
        }
    }
}
