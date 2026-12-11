using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-98 (NpcConcealEvent, NpcInfoBar): the NPC window while it is used: the masks stay when the game draws the texts
    /// again (Harmony postfixes, at once) and after a tab change; a tab hidden while it is shown sends back to the Stats
    /// tab; S&amp;M off shows everything at once; the layout: the action bar above the game's buttons without overlaps,
    /// the info lines under the Righteous / Demonic bar, the Paths block between the info and the tables. Put back.
    /// </summary>
    public class TG98_NpcConcealWindow : IScenarioDefinition
    {
        public string Id => "TG-98";

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            int money = -1, reputation = -1;
            var saved = new NpcConcealTestHelper.Saved();
            var unknown = "";

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the window in use, layout", Overlay = false }
                .Step("setup", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    npc = Strangers().FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && !MapBuildPropertyEvent.IsTownGuardian(x));
                    if (!c.Assert(npc != null, $"a stranger: {npc?.GetName()}")) return;
                    saved.Unit(npc);
                    NpcConcealEvent.Instance.Known.Remove(npc.GetUnitId());
                    SetIntim(npc, 0f);
                    NpcConcealEvent.TestFullView = false;
                    unknown = GameTool.LS("conceal_unknown");
                    Open(npc);
                })
                .Step("game redraws", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    if (!c.Assert(ui != null, "NPC info open")) return;
                    var num = NpcConcealEvent.ViewOf(npc).Num;
                    c.AssertEqual(unknown, RowText(ROW_NAME), "name unknown");
                    // the game writes every text again: the Harmony postfixes mask them in the same call (no 100 ms flash)
                    ui.uiProperty.UpdateUI();
                    ui.uiUnitInfo.UpdateUI();
                    c.AssertEqual(unknown, RowText(ROW_NAME), "after the game's UpdateUI: name still unknown at once");
                    var nums = Numbers();
                    if (num == NpcConceal.Num.Hidden) c.Assert(nums.All(x => x.Contains("???")), $"numbers still hidden at once: {string.Join(" | ", nums)}");
                    else if (num == NpcConceal.Num.FirstDigit) c.Assert(nums.All(x => !TWO_DIGITS.IsMatch(x)), $"numbers still by the first digit at once: {string.Join(" | ", nums)}");
                    c.Info($"view: {num}");
                }, 1200)
                .Step("other tab", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    // a tab the player can click: the Skills tab is hidden for a stranger whose skills were never seen (turned
                    // on by code its panel stayed over the Stats tab: the game cannot turn a hidden toggle off)
                    var ui = Ui();
                    var tab = new[] { ui.tglTitle2, ui.tglTitle3, ui.tglTitle4 }.FirstOrDefault(t => t != null && t.gameObject.activeInHierarchy);
                    if (!c.Assert(tab != null, "a tab other than Stats shown")) return;
                    c.Info($"tab: {tab.name}");
                    tab.isOn = true;
                }, 800)
                .Step("back to Stats", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    Ui().tglTitle1.isOn = true;
                }, 800)
                .Step("masks after the tabs", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    c.AssertEqual(unknown, RowText(ROW_NAME), "name still unknown after a tab change");
                    c.Assert(Ui().uiSkill?.goGroupRoot == null || !Ui().uiSkill.goGroupRoot.activeInHierarchy, "no skill panel over the Stats tab");
                    c.Assert(!TabOn(Ui().tglTitle7), "Taoist Mind tab still off");
                    c.Snap("after the tabs");
                }, 500)
                .Step("confidant on the Taoist Mind tab", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    SetIntim(npc, 500f);
                    Open(npc);
                }, 1200)
                .Step("select Taoist Mind", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    c.Assert(TabOn(ui.tglTitle7), "I5: Taoist Mind tab on");
                    ui.tglTitle7.isOn = true;
                }, 800)
                .Step("intimacy falls", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    SetIntim(npc, 0f);   // the window is updated every 100 ms
                }, 1000)
                .Step("tab hidden while shown", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    c.Assert(!TabOn(ui.tglTitle7), "Taoist Mind tab off once the intimacy falls");
                    c.Assert(ui.tglTitle1.isOn, "back to the Stats tab");
                    c.Snap("tab hidden while shown");
                })
                .Step("S&M off", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    saved.NoConceal(true);
                    Open(npc);
                }, 1200)
                .Step("S&M off shown", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    c.AssertEqual(npc.GetName(), RowText(ROW_NAME), "S&M off: name shown");
                    c.Assert(Numbers().Any(x => TWO_DIGITS.IsMatch(x)), $"S&M off: numbers exact: {string.Join(" | ", Numbers())}");
                    c.Assert(TabOn(Ui().tglTitle5) && TabOn(Ui().tglTitle7), "S&M off: every tab");
                    saved.NoConceal(false);
                })
                .Step("layout", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    NpcConcealEvent.TestFullView = true;
                    saved.Qi(npc, 2500);
                    if (QiCulEvent.Instance != null && !QiCulEvent.Instance.Qi.ContainsKey(Player.GetUnitId())) saved.Qi(Player, 0);
                    saved.Body(npc);
                    Open(npc);
                }, 1500)
                .Step("layout check", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var ui = Ui();
                    var items = NpcInfoBar.Snapshot();
                    var bars = items.Where(x => x.Kind == "Bar").Select(x => x.Item.Component.transform).ToList();
                    var lines = items.Where(x => x.Kind == "Line").Select(x => x.Item.Component.transform).ToList();
                    var paths = items.Where(x => x.Kind == "Path").Select(x => x.Item.Component.transform).ToList();
                    c.Info($"action bar {bars.Count}, info lines {lines.Count}, Paths {paths.Count}");
                    c.Assert(bars.Count >= 2, "action bar: Transfer Qi and Hire / Team up at least");
                    c.Assert(bars.All(x => x.gameObject.activeInHierarchy), "action bar shown");
                    var scale = ui.uiUnitInfo.sliStand.transform.lossyScale.y;
                    var mark = NpcInfoBar.GameButton(ui);
                    if (c.Assert(mark != null, "the game's first button of the column"))
                    {
                        var size = mark.GetComponent<RectTransform>().sizeDelta;
                        c.Assert(bars.All(x => (x.GetComponent<RectTransform>().sizeDelta - size).magnitude < 1f), $"bar buttons the size of the game's buttons ({size.x:0} x {size.y:0})");
                        var column = bars.Concat(lines).ToList();
                        c.Assert(column.All(x => x.position.y > mark.position.y + size.y / 2f * scale), "the whole action column above the game's first button");
                        c.Assert(column.All(x => Math.Abs(x.position.x - mark.position.x) < 2 * scale), "buttons and their info in the column of the game's buttons");
                        // each info line right under its own button
                        foreach (var g1 in items.Where(x => x.Kind == "Bar"))
                        {
                            var own = items.Where(x => x.Kind == "Line" && x.Slot == g1.Slot).Select(x => x.Item.Component.transform).ToList();
                            var by = g1.Item.Component.transform.position.y;
                            c.Assert(own.All(x => x.position.y < by && by - x.position.y <= (size.y + NpcInfoBar.LINE_H * own.Count) * scale),
                                $"'{g1.Item.Component.GetComponentInChildren<UnityEngine.UI.Text>()?.text}': its {own.Count} info line(s) right under it");
                        }
                        var ys = column.Select(x => x.position.y).OrderBy(x => x).ToList();
                        c.Assert(ys.Zip(ys.Skip(1), (a, b) => b - a).All(d => d >= (NpcInfoBar.LINE_H - 1) * scale), "no two items of the column overlap");
                    }
                    var title = ui.uiProperty.goTitle.transform.GetChild(0).position.y;
                    c.Assert(paths.Count >= 3 && paths.All(x => x.position.y > title), $"Paths block above the tables ({paths.Count} lines: Qi, its bonuses, body refining...)");
                    var cells = paths.Select(x => $"{Math.Round(x.position.x / scale)}:{Math.Round(x.position.y / scale)}").ToList();
                    c.AssertEqual(cells.Count, cells.Distinct().Count(), "every Paths line in its own cell");
                    c.Assert(paths.All(x => x.gameObject.activeInHierarchy), "Paths shown on the Stats tab");
                    ui.tglTitle2.isOn = true;
                }, 1500)
                .Step("Paths on another tab", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    var paths = NpcInfoBar.Snapshot().Where(x => x.Kind == "Path").ToList();
                    c.Assert(paths.All(x => !x.Item.Component.gameObject.activeInHierarchy), "Paths hidden on the Skills tab");
                    c.Assert(NpcInfoBar.Snapshot().Where(x => x.Kind == "Bar").All(x => x.Item.Component.gameObject.activeInHierarchy), "action bar still shown on the Skills tab");
                    c.Snap("Skills tab: the action bar stays");
                }, 800)
                .Step("hire: the button alone", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    if (HirePeopleEvent.IsHired(Player) && !HirePeopleEvent.IsTeamMaster(Player)) { c.Skip("the player is a member of another team: no confirmation"); return; }
                    var items = NpcInfoBar.Snapshot();
                    var hire = items.FirstOrDefault(x => x.Kind == "Bar" && x.Item.Component.GetComponentInChildren<UnityEngine.UI.Text>()?.text == GameTool.LS("team420041133"));
                    if (!c.Assert(hire.Item != null, "Hire / Team up button on the action bar")) return;
                    c.AssertEqual(0, items.Count(x => x.Kind == "Line" && x.Slot == hire.Slot), "no info line under it (they ran over the portrait): cost and reputation in its confirmation");
                    // enough money and reputation: the click opens the confirmation, not a refusal
                    money = Player.GetUnitMoney();
                    reputation = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    // not enough (6.6.2): the button stays usable, the NPC tells why in a drama (HireRefusal)
                    var cg = hire.Item.Component.GetComponent<CanvasGroup>();
                    if (!HirePeopleEvent.IsFriend(Player, npc))
                    {
                        Player.SetUnitMoney(0);
                        NpcInfoBar.Layout();
                        c.Assert(NpcInfoBar.IsUsable(hire.Item), "no money: Hire still usable");
                        var why = HirePeopleEvent.HireRefusal(Player, npc);
                        c.Assert(why != null && why.Contains(HirePeopleEvent.GetRequiredSpiritStones(Player, npc).ToString(ModConst.FORMAT_NUMBER)), $"no money: the NPC tells the stones asked: {why}");
                    }
                    Player.SetUnitMoney(Math.Max(money, HirePeopleEvent.GetRequiredSpiritStones(Player, npc) + 1));
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, Math.Max(reputation, HirePeopleEvent.GetRequiredReputations(Player, npc) + 1));
                    NpcInfoBar.Layout();
                    cg = hire.Item.Component.GetComponent<CanvasGroup>();
                    c.Assert(NpcInfoBar.IsUsable(hire.Item) && (cg == null || cg.alpha >= 1f), "enough money and reputation: Hire usable, not greyed");
                    ((UIItemButton)hire.Item).Item.onClick.Invoke();
                }, 1200)
                .Step("hire: the confirmation", c =>
                {
                    if (npc == null || money < 0) { c.Skip("not clicked"); return; }
                    var texts = string.Join(" | ", ScreenTexts());
                    var friend = HirePeopleEvent.IsFriend(Player, npc);
                    var cost = friend ? GameTool.LS("team420041132") : HirePeopleEvent.GetRequiredSpiritStones(Player, npc).ToString(ModConst.FORMAT_NUMBER);
                    var rep = HirePeopleEvent.GetRequiredReputations(Player, npc).ToString(friend ? "0" : ModConst.FORMAT_NUMBER);
                    c.Assert(texts.Contains(GameTool.LS("team420041128")), "the confirmation question");
                    c.Assert(texts.Contains(cost) && texts.Contains(rep), $"its cost ({cost}) and reputation ({rep}) in the confirmation: {texts}");
                    c.Snap("hire: the confirmation");
                }, 300)
                .Step("hire: no", c =>
                {
                    CloseAll(InfoDialog.LastUIType);
                    if (money >= 0) Player.SetUnitMoney(money);
                    if (reputation >= 0) Player.SetProperty<int>(UnitPropertyEnum.Reputation, reputation);
                    c.Assert(npc == null || !HirePeopleEvent.IsTeam(Player, npc), "not hired (the confirmation closed with no)");
                }, 500)
                .Step("restore", c => saved.Restore());
        }
    }
}
