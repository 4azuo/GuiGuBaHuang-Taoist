using ModLib.AutoTest;
using ModLib.Helper;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-17 (a tool: run only with -Scenario TI-17): the window of the devil demon (UIDevilDemon) with the pet of the
    /// battle: every text of the window (path and text), to find where the game shows the stats of the pet.
    /// </summary>
    public class TI17_DevilDemonWindow : IScenarioDefinition
    {
        public string Id => "TI-17";

        private static object SaveWeapons()
        {
            var list = GodArtifactHelper.GetAnimaWeapon();
            var rs = new GameAnimaWeapon[list.Count];
            for (var i = 0; i < list.Count; i++) rs[i] = list[i];
            return rs;
        }

        private static string PathOf(Transform t, Transform root)
        {
            var path = t.name;
            for (var p = t.parent; p != null && p != root; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        /// <summary>Every text shown in a UI (active objects only): path = text.</summary>
        public static List<string> Texts(Transform root)
        {
            var rs = new List<string>();
            foreach (var t in root.GetComponentsInChildren<Text>(false))
                if (!string.IsNullOrEmpty(t.text)) rs.Add($"{PathOf(t.transform, root)} = {t.text.Replace("\n", "\\n")}");
            foreach (var t in root.GetComponentsInChildren<TextMeshProUGUI>(false))
                if (!string.IsNullOrEmpty(t.text)) rs.Add($"[tmp] {PathOf(t.transform, root)} = {t.text.Replace("\n", "\\n")}");
            return rs;
        }

        /// <summary>The objects of a UI down to a depth: path, active, rect size, screen corners, image sprite, mask.</summary>
        public static List<string> Frames(Transform root, int depth)
        {
            var rs = new List<string>();
            void Walk(Transform t, int d)
            {
                if (d > depth) return;
                for (var i = 0; i < t.childCount; i++)
                {
                    var ch = t.GetChild(i);
                    var rt = ch.GetComponent<RectTransform>();
                    var img = ch.GetComponent<Image>();
                    var corners = new Vector3[4];
                    var screen = "";
                    if (rt != null)
                    {
                        rt.GetWorldCorners(corners);
                        var cam = root.GetComponentInParent<Canvas>()?.worldCamera;
                        var a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                        var b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                        screen = $"screen {a.x:0},{a.y:0}..{b.x:0},{b.y:0}";
                    }
                    rs.Add($"[frame] {PathOf(ch, root)} active={ch.gameObject.activeSelf} size={(rt == null ? "-" : $"{rt.rect.width:0}x{rt.rect.height:0}")} {screen} img={(img != null && img.sprite != null ? img.sprite.name : "-")} mask={(ch.GetComponent<Mask>() != null || ch.GetComponent<RectMask2D>() != null)}");
                    Walk(ch, d + 1);
                }
            }
            Walk(root, 1);
            return rs;
        }

        public Scenario Create()
        {
            return new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the window of the devil demon", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("open", c =>
                {
                    c.Bag["weapons"] = SaveWeapons();
                    GodArtifactHelper.EnableOnlyDevilDemon();
                    g.ui.OpenUISafe<UIDevilDemon>(UIType.DevilDemon);
                }, 2000)
                .Step("texts", c =>
                {
                    var ui = g.ui.GetUI<UIDevilDemon>(UIType.DevilDemon);
                    if (!c.Assert(ui != null, "devil demon window opened")) return;
                    foreach (var line in Texts(ui.transform)) c.Info(line);
                    var item = ui.battlePotmonItem;
                    c.Info($"battle pet item: {(item == null ? "null" : item.GetType().Name)}");
                })
                .Step("an imp", c =>
                {
                    CloseAll(UIType.DevilDemon);
                    var mgr = g.world.devilDemonMgr.potMonMgr;
                    c.Info($"imps: {mgr.potMonDatas.Count}");
                    if (mgr.potMonDatas.Count == 0)
                    {
                        var id = g.conf.potmonBase.allConfList[0].id;
                        c.Bag["added"] = mgr.AddPotMon(id, 3);
                        c.Info($"imp added: {id}");
                    }
                    var bonus = MOD_nE7UL2.Mod.MonstStrongerEvent.PetBonusOf(g.world.playerUnit);
                    c.Info($"share of the player: hp {bonus.Hp:0} atk {bonus.Atk:0} def {bonus.Def:0}");
                    var ui = g.ui.OpenUISafe<UIPotmonList>(UIType.PotmonList);
                    ui.InitData(0);
                }, 2000)
                .Step("imps window", c =>
                {
                    var ui = g.ui.GetUI<UIPotmonList>(UIType.PotmonList);
                    if (!c.Assert(ui != null, "imps window opened")) return;
                    foreach (var line in Texts(ui.transform)) c.Info(line);
                    foreach (var line in Frames(ui.transform, 1)) c.Info(line);
                    var panel = MOD_nE7UL2.Mod.PotmonStatePatches.Panel;
                    if (!c.Assert(panel != null && panel.IsAlive && panel.Root.gameObject.activeInHierarchy, "Taoist panel shown beside the window")) return;
                    foreach (var line in panel.Texts) c.Info("[panel] " + line);
                    c.Info($"panel {panel.Width:0}x{panel.Height:0}");
                    c.Assert(panel.Texts.Exists(t => t.Contains(MOD_nE7UL2.Mod.PotmonStatePatches.PLUS_COLOR)), "stats in battle with the share of the player");
                    c.Assert(ui.infoGroup.potmonState.ptextPotmonValueHp.text.IndexOf("<color=", System.StringComparison.Ordinal) < 0, "the texts of the game left as they are");
                })
                .Step("teaming tab", c =>
                {
                    var ui = g.ui.GetUI<UIPotmonList>(UIType.PotmonList);
                    if (ui == null) return;
                    ui.potmonGroup.tglTeam.isOn = true;
                }, 1000)
                .Step("panel hidden on teaming", c =>
                {
                    var panel = MOD_nE7UL2.Mod.PotmonStatePatches.Panel;
                    c.Assert(panel == null || !panel.Root.gameObject.activeInHierarchy, "panel hidden on the Teaming tab");
                    var ui = g.ui.GetUI<UIPotmonList>(UIType.PotmonList);
                    if (ui != null) ui.potmonGroup.tglInfo.isOn = true;
                }, 1000)
                .Step("info tab again", c =>
                {
                    var panel = MOD_nE7UL2.Mod.PotmonStatePatches.Panel;
                    c.Assert(panel != null && panel.Root.gameObject.activeInHierarchy, "panel shown again on the info");
                })
                .Step("close", c =>
                {
                    CloseAll(UIType.PotmonList);
                    if (c.Bag.TryGetValue("added", out var added) && added is PotMonMgr.PotMonData pot)
                        g.world.devilDemonMgr.potMonMgr.PotmonGiveUp(pot, true);
                    GodArtifactHelper.SetAnimaWeapon((GameAnimaWeapon[])c.Bag["weapons"]);
                });
        }
    }
}
