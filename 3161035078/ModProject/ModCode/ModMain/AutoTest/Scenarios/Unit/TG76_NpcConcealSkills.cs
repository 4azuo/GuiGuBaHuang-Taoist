using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-76 (NpcConcealEvent, steps 2 and 3): the Skills tab shows only the skills the player saw the NPC cast (off when
    /// none, every one at I5), the worn items of the Items tab (hidden at dR -6, a dark shape without tooltip, the grade,
    /// in full at I3), and a constitution in the destinies (its type for an outward one at D 0, one "special body" line at
    /// D -4, removed at D -6, the tier name at I5). Forced views (TestView); the skills seen and the constitution are put back.
    /// </summary>
    public class TG76_NpcConcealSkills : IScenarioDefinition
    {
        public string Id => "TG-76";

        // no generic method constrained to a Unity type here: the class would not load outside the game (unit tests)
        private static int ShownSteps(UINPCInfo ui) => ui.uiSkill.goGroupRoot.GetComponentsInChildren<UIIconStepItem>(true).Count(x => x.gameObject.activeSelf);
        private static int ShownAbilities(UINPCInfo ui) => ui.uiSkill.goGroupRoot.GetComponentsInChildren<UIIconAbilityItem>(true).Count(x => x.gameObject.activeSelf);

        private static List<UIIconItemBase> WornIcons(UINPCInfo ui) =>
            new[] { ui.uiProp.goRing, ui.uiProp.goMount, ui.uiProp.goCloth, ui.uiProp.goProp }.Where(x => x != null)
                .SelectMany(x => x.GetComponentsInChildren<UIIconItemBase>(true)).ToList();

        /// <summary>The destiny item of a luck id (acquired or born lists, both languages), null when none.</summary>
        private static GameObject LuckItem(UINPCInfo ui, int luckId)
        {
            var p = ui.uiProperty;
            foreach (var root in new[] { p.goAddLuckRoot, p.goAddLuckRoot_En, p.goBornLuckRoot, p.goBornLuckRoot_En })
            {
                if (root == null || !root.activeInHierarchy) continue; // the list of the language shown
                foreach (var it in root.GetComponentsInChildren<UIAddLuckItem>(true))
                    if (it.luckData?.id == luckId) return it.gameObject;
                foreach (var it in root.GetComponentsInChildren<UIBornLuckItem>(true))
                    if (it.item?.id == luckId) return it.gameObject;
            }
            return null;
        }

        /// <summary>Tinted by the mask of the worn items (the dark shape of NpcConcealEvent.ApplyItems).</summary>
        private static bool Dark(Image x) => Mathf.Abs(x.color.r - 0.12f) < 0.01f && Mathf.Abs(x.color.g - 0.12f) < 0.01f && Mathf.Abs(x.color.b - 0.12f) < 0.01f;

        /// <summary>The names of the relatives in the family tree (shown ones only, or all).</summary>
        private static List<string> FamilyNames(UINPCInfo ui, bool shownOnly)
        {
            var r = new List<string>();
            var root = ui.uiRelation1?.goView?.transform;
            if (root == null) return r;
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                if (text.name == "Name" && text.text != "自己" && (!shownOnly || text.transform.parent.gameObject.activeInHierarchy))
                    r.Add(text.text);
            return r;
        }

        /// <summary>No outward constitution (Vajra, Dragon Blood, Thunder).</summary>
        private static bool OUTWARD_NONE(WorldUnitBase w) => NpcConcealEvent.OUTWARD.All(k => ConstitutionEvent.Instance.Tier(w, k) <= 0);

        public Scenario Create()
        {
            var saved = new NpcConcealTestHelper.Saved();
            WorldUnitBase npc = null, worn = null, married = null;
            HashSet<string> seenCopy = null;
            string soleId = null;
            var awakened = false;
            var luckId = 0;
            List<WorldUnitBase> pool = null;

            var s = new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: skills seen, worn items, constitutions", Overlay = false }
                .Step("setup", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    pool = Strangers();
                    npc = pool.FirstOrDefault(x => x.data.unitData.GetActionMartial(MartialType.SkillLeft)?.ToArray().Any(m => m?.data != null) ?? false);
                    if (npc == null) { c.Skip("no stranger with a martial art"); return; }
                    saved.Unit(npc);
                    var ev = NpcConcealEvent.Instance;
                    seenCopy = ev.Seen.TryGetValue(npc.GetUnitId(), out var sc) ? new HashSet<string>(sc) : null;
                    ev.Seen.Remove(npc.GetUnitId());
                    soleId = npc.data.unitData.GetActionMartial(MartialType.SkillLeft).ToArray().First(m => m?.data != null).data.soleID;
                    NpcConcealEvent.TestFullView = false;
                    NpcConcealEvent.TestView = View(0, 0, 1);
                    c.AssertEqual(0, NpcConcealEvent.KnownSkills(npc), "no skill seen yet");
                    Open(npc);
                }, 1500)
                .Step("no skill seen", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    c.Assert(!TabOn(Ui().tglTitle2), "no skill seen: the Skills tab is off");
                    c.Snap("no skill seen");
                    NpcConcealEvent.See(npc, soleId);
                    c.AssertEqual(1, NpcConcealEvent.KnownSkills(npc), "one martial art seen in a battle");
                    Open(npc);
                }, 1500)
                .Step("one skill seen", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    c.Assert(TabOn(Ui().tglTitle2), "a skill seen: the Skills tab is on");
                    Ui().tglTitle2.isOn = true;
                }, 1200)
                .Step("only the skill seen", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    var icons = ui.uiSkill.goGroupRoot.GetComponentsInChildren<UIIconSkillItem>(true).Where(x => x.data?.data != null).ToList();
                    var shown = icons.Where(x => x.gameObject.activeSelf).Select(x => x.data.data.soleID).ToList();
                    c.Assert(shown.Count == 1 && shown[0] == soleId, $"skills shown: {shown.Count} of {icons.Count} (only the one seen)");
                    c.AssertEqual(0, ShownSteps(ui), "movement skill not seen: empty slot");
                    c.AssertEqual(0, ShownAbilities(ui), "heart methods / abilities never cast: hidden");
                    c.Assert(!(ui.uiSkill.textPoint1?.text ?? "").Any(char.IsDigit), $"ability points hidden: '{ui.uiSkill.textPoint1?.text}'");
                    c.Snap("one skill seen");
                }, 300)
                .Step("next view", c =>
                {
                    NpcConcealEvent.TestView = View(0, 0, 5);
                    NpcConcealEvent.Apply(Ui());
                }, 500)
                .Step("confidant: every skill", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    var icons = ui.uiSkill.goGroupRoot.GetComponentsInChildren<UIIconSkillItem>(true).Where(x => x.data?.data != null).ToList();
                    c.Assert(icons.All(x => x.gameObject.activeSelf), $"I5: every skill shown ({icons.Count})");
                    c.Assert(ui.uiSkill.goGroupRoot.GetComponentsInChildren<UIIconAbilityItem>(true).All(x => x.gameObject.activeSelf), "I5: the heart methods / abilities shown");
                    c.Snap("confidant: every skill");
                });

            // worn items: the first strangers until one wears something
            for (var k = 0; k < 6; k++)
            {
                var i = k;
                s.Step($"worn items: NPC {i + 1}", c =>
                {
                    if (pool == null || worn != null || i >= pool.Count) return;
                    NpcConcealEvent.TestView = View(0, 0, 3);
                    Open(pool[i]);
                }, 1200).Step($"worn items: NPC {i + 1} tab", c =>
                {
                    if (pool == null || worn != null || i >= pool.Count || Ui() == null) return;
                    Ui().tglTitle3.isOn = true;
                }, 1200).Step($"worn items: NPC {i + 1} check", c =>
                {
                    if (pool == null || worn != null || i >= pool.Count || Ui() == null) return;
                    if (WornIcons(Ui()).Count > 0) { worn = pool[i]; c.Info($"{worn.GetName()} wears {WornIcons(Ui()).Count} item(s)"); }
                });
            }
            s.Step("worn items: hidden", c =>
                {
                    if (worn == null) { c.Skip("no stranger wears an item"); return; }
                    NpcConcealEvent.TestView = View(0, -6, 3);
                    NpcConcealEvent.Apply(Ui());
                    c.Assert(WornIcons(Ui()).All(x => !x.gameObject.activeSelf), "dR -6: the worn items are hidden");
                    c.Snap("worn items: hidden");
                }, 300)
                .Step("next view", c =>
                {
                    NpcConcealEvent.TestView = View(-4, 0, 1);
                    NpcConcealEvent.Apply(Ui());
                }, 500)
                .Step("worn items: the kind", c =>
                {
                    if (worn == null) { c.Skip("no stranger wears an item"); return; }
                    var icons = WornIcons(Ui());
                    c.Assert(icons.All(x => x.gameObject.activeSelf), "dR 0: the items are there");
                    var imgs = icons.SelectMany(x => x.GetComponentsInChildren<Image>(true)).ToList();
                    c.Assert(imgs.All(x => !x.raycastTarget), "D -4, I1: no tooltip (name, stats)");
                    c.Assert(imgs.All(x => Dark(x)), "the kind only: dark shapes, no grade colour");
                    c.Snap("worn items: the kind");
                }, 300)
                .Step("next view", c =>
                {
                    NpcConcealEvent.TestView = View(0, 0, 1);
                    NpcConcealEvent.Apply(Ui());
                }, 500)
                .Step("worn items: the grade", c =>
                {
                    if (worn == null) { c.Skip("no stranger wears an item"); return; }
                    var imgs = WornIcons(Ui()).SelectMany(x => x.GetComponentsInChildren<Image>(true)).ToList();
                    var pictures = imgs.Where(x => x.name.ToLower().Contains("icon")).ToList();
                    c.Assert(pictures.All(x => Dark(x)), $"D 0: the pictures stay dark ({pictures.Count})");
                    c.Assert(imgs.Where(x => !pictures.Contains(x)).All(x => !Dark(x)), "the frames show the grade");
                    c.Assert(imgs.All(x => !x.raycastTarget), "no tooltip below I3");
                    NpcConcealEvent.TestView = View(0, 0, 3);
                    NpcConcealEvent.Apply(Ui());
                }, 400)
                .Step("worn items: familiar", c =>
                {
                    if (worn == null) { c.Skip("no stranger wears an item"); return; }
                    var imgs = WornIcons(Ui()).SelectMany(x => x.GetComponentsInChildren<Image>(true)).ToList();
                    c.Assert(imgs.Any(x => x.raycastTarget), "I3: the tooltip is back");
                    c.Assert(imgs.All(x => !Dark(x)), "I3: the real pictures and frames");
                    c.Snap("worn items: familiar");
                })
                .Step("constitution", c =>
                {
                    if (npc == null || ConstitutionEvent.Instance == null || !ConstitutionEvent.Enabled) { c.Skip("constitutions off"); return; }
                    var ce = ConstitutionEvent.Instance;
                    awakened = ce.Has(npc, ConstitutionEvent.Kind.Vajra);
                    if (!awakened) ce.Awaken(npc, ConstitutionEvent.Kind.Vajra);
                    ce.SyncLucks(npc);
                    luckId = ConstitutionEvent.LuckId(ConstitutionEvent.Kind.Vajra, ce.Tier(npc, ConstitutionEvent.Kind.Vajra));
                    c.Assert(npc.GetLuck(luckId) != null, $"Vajra Body tier {ce.Tier(npc, ConstitutionEvent.Kind.Vajra)}: destiny {luckId}");
                    NpcConcealEvent.TestView = View(0, 0, 1);
                    Open(npc);
                }, 1500)
                .Step("constitution: outward type", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    var p0 = Ui().uiProperty;
                    DebugHelper.WriteLine("TG-76 add lucks:\n" + MOD_nE7UL2.AutoTest.Scenarios.Tool.TI03_NpcInfoProbe.Dump(p0.goAddLuckRoot_En.transform.parent.parent, 0, 4)
                        + "\nids: " + string.Join(", ", p0.goAddLuckRoot_En.GetComponentsInChildren<UIAddLuckItem>(true).Select(x => $"{x.name}:{x.luckData?.id}:{x.gameObject.activeSelf}")));
                    var go = LuckItem(Ui(), luckId);
                    if (!c.Assert(go != null, "the destiny of the constitution is in the list")) return;
                    var name = go.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name.EndsWith("textName"))?.text;
                    c.Assert(go.activeSelf && name == GameTool.LS("const_vajra"), $"D 0, outward, I1: its type ('{name}'), though the destinies are hidden below I3");
                    c.Snap("constitution: type");
                }, 300)
                .Step("next view", c =>
                {
                    NpcConcealEvent.TestView = View(-4, -3, 1);
                    NpcConcealEvent.Apply(Ui());
                }, 500)
                .Step("constitution: special body", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    var go = LuckItem(Ui(), luckId);
                    var name = go?.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name.EndsWith("textName"))?.text;
                    var pp = Ui().uiProperty;
                    foreach (var root in new[] { pp.goBornLuckRoot, pp.goBornLuckRoot_En, pp.goAddLuckRoot, pp.goAddLuckRoot_En })
                        if (root != null) c.Info($"{root.name} (shown {root.transform.parent.gameObject.activeSelf}): " + string.Join(", ",
                            root.GetComponentsInChildren<UIAddLuckItem>(true).Select(x => $"{x.luckData?.id}:{x.gameObject.activeSelf}")
                            .Concat(root.GetComponentsInChildren<UIBornLuckItem>(true).Select(x => $"{x.item?.id}:{x.gameObject.activeSelf}"))));
                    c.Assert(go != null && go.activeSelf && name == GameTool.LS("conceal_body_special"), $"D -4: one line '{name}' (active {go?.activeSelf})");
                    NpcConcealEvent.TestView = View(-6, -3, 1);
                    NpcConcealEvent.Apply(Ui());
                }, 400)
                .Step("constitution: hidden", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    var go = LuckItem(Ui(), luckId);
                    c.Assert(go == null || !go.activeSelf, "D -6: removed from the list");
                    NpcConcealEvent.TestView = View(-6, -9, 5);
                    NpcConcealEvent.Apply(Ui());
                }, 400)
                .Step("constitution: confidant", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    var go = LuckItem(Ui(), luckId);
                    var name = go?.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name.EndsWith("textName"))?.text;
                    c.Assert(go != null && go.activeSelf && name != GameTool.LS("const_vajra") && name != GameTool.LS("conceal_body_special"), $"I5 (dR -9): the tier name '{name}'");
                    c.Snap("constitution: confidant");
                })
                .Step("aura view", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    NpcConcealEvent.TestView = View(0, 0, 1);
                    Open(npc);
                }, 1500)
                .Step("aura on the portrait", c =>
                {
                    if (luckId == 0) { c.Skip("no constitution"); return; }
                    var col = PortraitColor(Ui());
                    var expected = Color.Lerp(Color.white, NpcConcealEvent.AuraColor(ConstitutionEvent.Kind.Vajra), 0.25f);
                    c.Assert(Mathf.Abs(col.r - expected.r) < 0.02f && Mathf.Abs(col.b - expected.b) < 0.02f, $"Vajra Body seen (its type): golden tint on the portrait ({col})");
                    c.Snap("aura: golden tint");
                    var w = Strangers().FirstOrDefault(x => x != npc && OUTWARD_NONE(x));
                    if (w != null) c.AssertEqual(Color.white, NpcConcealEvent.PortraitTint(w, View(0, 0, 1)), "no outward constitution: no tint");
                }, 300)
                .Step("family: acquaintance", c =>
                {
                    married = Strangers().FirstOrDefault(x => !string.IsNullOrEmpty(FamilyEvent.Spouse(x)) && FamilyEvent.Unit(FamilyEvent.Spouse(x)) != null);
                    if (married == null) { c.Skip("no married stranger"); return; }
                    NpcConcealEvent.TestView = View(0, 0, 2);
                    Open(married);
                }, 1500)
                .Step("family tab", c =>
                {
                    if (married == null) { c.Skip("no married stranger"); return; }
                    c.Assert(TabOn(Ui().tglTitle5), "I2: the family tab is on");
                    Ui().tglTitle5.isOn = true;
                }, 1500)
                .Step("family: the spouse only", c =>
                {
                    if (married == null) { c.Skip("no married stranger"); return; }
                    var spouse = FamilyEvent.Unit(FamilyEvent.Spouse(married)).GetName();
                    var shown = FamilyNames(Ui(), true);
                    c.Info($"the tree: {string.Join(", ", FamilyNames(Ui(), false))}");
                    shown.Remove(married.GetName());
                    c.Assert(shown.Count == 1 && shown[0] == spouse, $"I2: only the spouse in the tree ({string.Join(", ", shown)}; spouse {spouse})");
                    c.Snap("family: acquaintance, the spouse only");
                }, 300)
                .Step("family: familiar", c =>
                {
                    if (married == null) { c.Skip("no married stranger"); return; }
                    NpcConcealEvent.TestView = View(0, 0, 3);
                    NpcConcealEvent.Apply(Ui());
                }, 600)
                .Step("family: the whole tree", c =>
                {
                    if (married == null) { c.Skip("no married stranger"); return; }
                    var all = FamilyNames(Ui(), false);
                    c.AssertEqual(all.Count, FamilyNames(Ui(), true).Count, $"I3: the whole tree shown again ({all.Count} relatives)");
                    Ui().tglTitle4.isOn = true;
                }, 1200)
                .Step("log period", c =>
                {
                    if (married == null) { c.Skip("no married stranger"); return; }
                    var l = Ui().uiLog;
                    var first = Math.Max(0, l.allTime.Count - NpcConceal.LOG_YEARS_I3);
                    c.AssertEqual(l.curYearIndex > first, l.btnTimeLeft1.interactable, $"I3: the older years stop at {NpcConceal.LOG_YEARS_I3} ({l.allTime.Count} year(s), shown {l.curYearIndex})");
                })
                .Step("restore", c =>
                {
                    var ev = NpcConcealEvent.Instance;
                    if (npc != null && ev != null)
                    {
                        if (seenCopy != null) ev.Seen[npc.GetUnitId()] = seenCopy; else ev.Seen.Remove(npc.GetUnitId());
                        if (luckId != 0 && !awakened && ConstitutionEvent.Instance.Awakened.TryGetValue(npc.GetUnitId(), out var a))
                        {
                            a.Remove(ConstitutionEvent.Kind.Vajra);
                            ConstitutionEvent.Instance.SyncLucks(npc);
                        }
                    }
                    saved.Restore();
                });
            return s;
        }
    }
}
