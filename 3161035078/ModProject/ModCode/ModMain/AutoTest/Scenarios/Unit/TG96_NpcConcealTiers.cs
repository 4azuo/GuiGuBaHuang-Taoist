using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using UnityEngine;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-96 (NpcConcealEvent): every tier of the NPC window, the view of the NPC forced (NpcConcealEvent.TestView):
    /// perception D +6 / +3 / -2 / -3 / -6 (numbers, realm, Paths lines of Qi and body refining), realm gap dR -5 / -6 /
    /// -9 / -9 with the God Eye (portrait), intimacy I0..I5 (position, standing, traits, hobbies, destinies, tabs, log),
    /// the name (not greeted, greeted, public) and the full view. The NPC gets Qi and body refining for the Paths block;
    /// everything is put back.
    /// </summary>
    public class TG96_NpcConcealTiers : IScenarioDefinition
    {
        public string Id => "TG-96";

        /// <summary>A check of the window (a delegate of its own: a generic Action with a game type would load the game's types in Create, outside the game too).</summary>
        private delegate void Check(AutoTestContext c, UINPCInfo ui);

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            var saved = new NpcConcealTestHelper.Saved();
            string bodyPrefix = null, hidden = null;
            var s = new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: every tier of the window (forced views)", Overlay = false }
                .Step("setup", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    npc = Strangers().FirstOrDefault(x => x.data.unitData.propertyData.inTrait > 0);
                    if (!c.Assert(npc != null, $"a stranger: {npc?.GetName()}")) return;
                    saved.Unit(npc);
                    saved.Qi(npc, 4321);
                    saved.Body(npc);
                    // the Qi buttons read the player's Qi
                    if (QiCulEvent.Instance != null && !QiCulEvent.Instance.Qi.ContainsKey(Player.GetUnitId())) saved.Qi(Player, 0);
                    bodyPrefix = GameTool.LS("body_npc").Split('{')[0];
                    hidden = GameTool.LS("conceal_hidden");
                    NpcConcealEvent.TestFullView = false;
                    c.Info($"NPC {npc.GetName()}: realm {npc.GetGradeLvl()}-{npc.GetPhaseLvl()}, body refining level {BodyCulEvent.GetLevel(npc)}, Qi 4,321");
                });

            void Case(string name, Func<NpcConcealEvent.View> view, Check check)
            {
                s.Step(name, c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    NpcConcealEvent.TestView = view();
                    Open(npc);
                }).Step(name + " check", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    if (!c.Assert(ui != null && ui.unit?.GetUnitId() == npc.GetUnitId(), $"{name}: NPC info open")) return;
                    check(c, ui);
                    c.Snap(name);
                }, 1200);
            }

            bool Exact() => Numbers().Any(x => TWO_DIGITS.IsMatch(x));
            bool FirstDigit() => Numbers().Count > 0 && Numbers().All(x => !TWO_DIGITS.IsMatch(x) && !x.Contains("???"));
            bool Hidden() => Numbers().Count > 0 && Numbers().All(x => x.Contains("???"));
            bool HasQi() => StatsTexts().Any(x => x.Contains("Qi:"));
            bool HasBody() => StatsTexts().Any(x => x.StartsWith(bodyPrefix));
            // the standing bar: shown when one of its images is drawn
            bool StandBarShown(UINPCInfo ui) => ui.uiUnitInfo.sliStand.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(x => x.enabled);
            string Grade() => GameTool.LS(npc.GetGradeConf().gradeName);
            int Active(GameObject root, string name) { var n = 0; if (root == null) return 0; for (var i = 0; i < root.transform.childCount; i++) if (root.transform.GetChild(i).name.StartsWith(name) && root.transform.GetChild(i).gameObject.activeSelf) n++; return n; }
            int All(GameObject root, string name) { var n = 0; if (root == null) return 0; for (var i = 0; i < root.transform.childCount; i++) if (root.transform.GetChild(i).name.StartsWith(name)) n++; return n; }

            // ---- perception D (intimacy I3, greeted)
            Case("D +6", () => View(6, 0, 3, known: true), (c, ui) =>
            {
                c.Assert(Exact(), $"numbers exact: {string.Join(" | ", Numbers())}");
                c.Assert(RowText(ROW_REALM) != Grade() && RowText(ROW_REALM) != GameTool.LS("conceal_unfathomable"), $"realm in full: {RowText(ROW_REALM)}");
                c.Assert(HasQi(), "Paths: Qi line (D >= +6)");
                c.Assert(HasBody(), "Paths: body refining line (D >= +3)");
            });
            Case("D +3", () => View(3, 0, 3, known: true), (c, ui) =>
            {
                c.Assert(FirstDigit(), $"numbers by the first digit: {string.Join(" | ", Numbers())}");
                c.Assert(!HasQi(), "Paths: no Qi line (D < +6)");
                c.Assert(HasBody(), "Paths: body refining line (D >= +3)");
            });
            Case("D -2", () => View(-2, 0, 3, known: true), (c, ui) =>
            {
                c.Assert(FirstDigit(), $"numbers by the first digit: {string.Join(" | ", Numbers())}");
                c.Assert(RowText(ROW_REALM) != Grade() && RowText(ROW_REALM) != GameTool.LS("conceal_unfathomable"), $"realm in full: {RowText(ROW_REALM)}");
                c.Assert(!HasQi() && !HasBody(), "Paths: no Qi, no body refining (D < +3)");
            });
            Case("D -3", () => View(-3, 0, 3, known: true), (c, ui) =>
            {
                c.Assert(Hidden(), $"numbers hidden: {string.Join(" | ", Numbers())}");
                c.AssertEqual(Grade(), RowText(ROW_REALM), "realm: the big realm only");
            });
            Case("D -6", () => View(-6, 0, 3, known: true), (c, ui) =>
            {
                c.Assert(Hidden(), $"numbers hidden: {string.Join(" | ", Numbers())}");
                c.AssertEqual(GameTool.LS("conceal_unfathomable"), RowText(ROW_REALM), "realm: unfathomable");
                var adj = StatsTexts().Where(x => x.Contains("+Hp:") || x.Contains("+Mp:") || x.Contains("+Sp:")).ToList();
                c.Assert(adj.Count > 0 && adj.All(x => x.Contains("???")), $"+Hp / +Mp / +Sp lines hidden: {string.Join(" | ", adj)}");
            });

            // ---- realm gap dR (portrait)
            Case("dR -5", () => View(0, -5, 3, known: true), (c, ui) => c.AssertEqual(Color.white, PortraitColor(ui), "portrait clear"));
            Case("dR -6", () => View(0, -6, 1, known: true), (c, ui) => c.Assert(PortraitColor(ui).r > 0.2f && PortraitColor(ui).r < 0.4f, $"portrait darkened: {PortraitColor(ui)}"));
            Case("dR -9", () => View(0, -9, 1, known: true), (c, ui) => c.AssertEqual(Color.black, PortraitColor(ui), "portrait: black silhouette"));
            Case("dR -9 God Eye", () => View(0, -9, 1, known: true, godEye: true), (c, ui) => c.AssertEqual(Color.white, PortraitColor(ui), "God Eye: portrait clear"));
            Case("dR -9 acquaintance", () => View(0, -9, 2, known: true), (c, ui) => c.AssertEqual(Color.white, PortraitColor(ui), "an acquaintance (I2): portrait clear whatever the realm gap"));

            // ---- intimacy I0..I5 (D 0, greeted)
            Case("I0 enemy", () => View(0, 0, 0, known: true), (c, ui) =>
            {
                var p = ui.uiProperty;
                c.AssertEqual(hidden, RowText(ROW_POSITION), "position hidden (not acquainted)");
                c.Assert(ui.uiUnitInfo.textStand1.text.Contains("???") && !StandBarShown(ui), $"standing hidden, bar hidden: {ui.uiUnitInfo.textStand1.text}");
                c.Assert(p.textOutTraitA2_En.text != hidden, $"outer trait shown (an enemy has shown its character): {p.textOutTraitA2_En.text}");
                c.AssertEqual(hidden, p.textInTrait2.text, "inner trait hidden");
                c.Assert(!p.goHobbyRoot.activeSelf, "hobbies hidden");
                c.Assert(Active(p.goBornLuckRoot_En, "BornLuckItem") == 0 && Active(p.goAddLuckRoot_En, "AddLuckItem") == 0, "destinies hidden");
                c.Assert(!TabOn(ui.tglTitle5) && !TabOn(ui.tglTitle6) && !TabOn(ui.tglTitle7), "tabs 5-7 off");
                c.Assert(ui.uiLog.tglWithMe.isOn && !ui.uiLog.tglWithMe.interactable, "log: 'with me' locked");
            });
            Case("I1 stranger", () => View(0, 0, 1, known: true), (c, ui) =>
            {
                var p = ui.uiProperty;
                c.AssertEqual(hidden, RowText(ROW_POSITION), "position hidden");
                c.Assert(ui.uiUnitInfo.textStand1.text.Contains("???") && ui.uiUnitInfo.textStand2.text.Contains("???"), $"standing hidden: {ui.uiUnitInfo.textStand1.text} / {ui.uiUnitInfo.textStand2.text}");
                c.Assert(!StandBarShown(ui), "bar hidden (the balance hidden)");
                c.AssertEqual(hidden, p.textOutTraitA2_En.text, "outer traits hidden");
                c.Assert(!p.btnOutTraitB_En.gameObject.activeSelf, "second outer trait hidden");
                c.AssertEqual(hidden, RowText(ROW_INTERESTS), "interests hidden");
            });
            Case("I2 acquaintance", () => View(0, 0, 2, known: true), (c, ui) =>
            {
                var p = ui.uiProperty;
                c.Assert(RowText(ROW_POSITION) != hidden, "position shown (acquainted)");
                c.Assert(!ui.uiUnitInfo.textStand1.text.Contains("???") && ui.uiUnitInfo.sliStand.fillRect.gameObject.activeSelf && StandBarShown(ui), $"standing shown with its bar: {ui.uiUnitInfo.textStand1.text}");
                c.Assert(p.textOutTraitA2_En.text != hidden, $"first outer trait shown: {p.textOutTraitA2_En.text}");
                c.Assert(!p.btnOutTraitB_En.gameObject.activeSelf, "second outer trait hidden");
                c.Assert(!p.goHobbyRoot.activeSelf && TabOn(ui.tglTitle5), "hobbies still hidden; the family tab on (the spouse only)");
            });
            Case("I3 familiar", () => View(0, 0, 3, known: true), (c, ui) =>
            {
                var p = ui.uiProperty;
                c.Assert(p.goHobbyRoot.activeSelf && RowText(ROW_INTERESTS) != hidden, "hobbies shown");
                c.Assert(TabOn(ui.tglTitle5) && !TabOn(ui.tglTitle6) && !TabOn(ui.tglTitle7), "family tab on, relations / Taoist Mind off");
                c.Assert(ui.uiLog.tglWithMe.interactable, "log: every entry");
                c.AssertEqual(All(p.goAddLuckRoot_En, "AddLuckItem"), Active(p.goAddLuckRoot_En, "AddLuckItem"), "acquired destinies shown");
                c.AssertEqual(0, Active(p.goBornLuckRoot_En, "BornLuckItem"), "born destinies hidden");
                c.AssertEqual(hidden, p.textInTrait2.text, "inner trait hidden");
            });
            Case("I4 friend", () => View(0, 0, 4, known: true), (c, ui) =>
            {
                var p = ui.uiProperty;
                c.Assert(TabOn(ui.tglTitle5) && TabOn(ui.tglTitle6) && !TabOn(ui.tglTitle7), "family, relations on, Taoist Mind off");
                c.AssertEqual(All(p.goBornLuckRoot_En, "BornLuckItem"), Active(p.goBornLuckRoot_En, "BornLuckItem"), "born destinies shown");
                c.AssertEqual(hidden, p.textInTrait2.text, "inner trait still hidden");
            });
            Case("I5 confidant", () => View(0, 0, 5, known: true), (c, ui) =>
            {
                c.Assert(TabOn(ui.tglTitle5) && TabOn(ui.tglTitle6) && TabOn(ui.tglTitle7), "every tab on");
                c.Assert(ui.uiProperty.textInTrait2.text != hidden, $"inner trait told: {ui.uiProperty.textInTrait2.text}");
            });

            // ---- name
            Case("not greeted", () => View(6, 0, 5), (c, ui) => c.AssertEqual(GameTool.LS("conceal_unknown"), RowText(ROW_NAME), "name unknown, even for a confidant seen through"));
            Case("public name", () => View(-9, -9, 1, publicName: true), (c, ui) => c.AssertEqual(npc.GetName(), RowText(ROW_NAME), "public name (wanted list / same sect)"));
            Case("greeted", () => View(-9, -9, 1, known: true), (c, ui) => c.AssertEqual(npc.GetName(), RowText(ROW_NAME), "greeted: name known, even far above"));

            // ---- full view
            Case("full view", () => NpcConcealEvent.View.All, (c, ui) =>
            {
                c.AssertEqual(npc.GetName(), RowText(ROW_NAME), "name");
                c.Assert(Exact(), "numbers exact");
                c.Assert(TabOn(ui.tglTitle5) && TabOn(ui.tglTitle6) && TabOn(ui.tglTitle7), "every tab on");
                c.AssertEqual(Color.white, PortraitColor(ui), "portrait clear");
                c.Assert(HasQi() && HasBody(), "Paths: Qi and body refining");
            });

            return s.Step("restore", c => saved.Restore());
        }
    }
}
