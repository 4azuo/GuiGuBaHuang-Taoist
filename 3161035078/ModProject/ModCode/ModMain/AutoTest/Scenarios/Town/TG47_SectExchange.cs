using ModLib.AutoTest;
using ModLib.Const;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using ModLib.Object;
using UnityEngine;
using UnityEngine.UI;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-47 (ContributionExchangeEvent): in the player's own sect the "Exchange" button opens an item selector
    /// with the monthly ratio; confirming gives contribution = value / ratio, adds the value to the sect money
    /// and takes the items. A player without sect joins the nearest one for the test and leaves it afterwards.
    /// Replaces the manual TM-08.
    /// </summary>
    public class TG47_SectExchange : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-47";

        private static int HerbId => g.conf.itemProps._allConfList.ToArray().First(x => x.IsHerbItem() != null && x.sale > 0).id;

        /// <summary>
        /// The graphics of a game window (texts, images not transparent, smaller than a quarter of the window) whose rect
        /// overlaps a custom item; the custom items of the window are not counted.
        /// </summary>
        private static List<string> CoveredBy(UIType.UITypeBase t, UIItemBase item)
        {
            var rs = new List<string>();
            var ui = g.ui.GetUI(t);
            var rt = item?.Component?.transform?.TryCast<RectTransform>();
            if (ui == null || rt == null) return rs;
            var ours = UIHelper.GetUICustomBase(t).SelectMany(x => x.Items).Select(x => x.Component?.transform).Where(x => x != null).ToList();
            var me = Bounds(rt);
            var all = Bounds(ui.transform.TryCast<RectTransform>());
            foreach (var gr in ui.GetComponentsInChildren<Graphic>(false))
            {
                if (gr == null || !gr.enabled || !gr.gameObject.activeInHierarchy || gr.color.a < 0.05f) continue;
                if (ours.Any(x => gr.transform.IsChildOf(x))) continue;
                var text = gr.TryCast<Text>();
                if (text != null && string.IsNullOrWhiteSpace(text.text)) continue;
                var r = Bounds(gr.rectTransform);
                if (r.width * r.height > all.width * all.height / 4f) continue;
                // a text: only the width of its letters (a title right-aligned in a wide rect)
                if (text != null && gr.rectTransform.rect.width > 0f)
                {
                    var used = Mathf.Min(1f, text.preferredWidth / gr.rectTransform.rect.width) * r.width;
                    var a = text.alignment;
                    var x = a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight ? r.xMax - used
                        : a == TextAnchor.UpperCenter || a == TextAnchor.MiddleCenter || a == TextAnchor.LowerCenter ? r.center.x - used / 2f : r.xMin;
                    r = new Rect(x, r.yMin, used, r.height);
                }
                if (r.Overlaps(me)) rs.Add(text != null ? $"text '{text.text}'" : gr.name);
            }
            return rs;
        }

        private static Rect Bounds(RectTransform rt)
        {
            var c = rt.GetWorldCorners();
            return Rect.MinMaxRect(c.Min(x => x.x), c.Min(x => x.y), c.Max(x => x.x), c.Max(x => x.y));
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildSchool school = null;
            MapBuildSchool other = null;
            return new Scenario { Id = "TG-47", Feature = "ContributionExchangeEvent", Title = "Exchange items for sect contribution", Overlay = false }
                // an outsider in a sect: the tax button first in the column, not covered either (6.6.7)
                .Step("sect of an outsider", c =>
                {
                    var pos = Player.GetUnitPos();
                    other = (ModMain.Store?.Schools ?? new MapBuildSchool[0]).Where(x => !MapBuildPropertyEvent.IsSchoolMember(x, Player))
                        .OrderBy(x => Math.Abs(x.GetOrigiPoint().x - pos.x) + Math.Abs(x.GetOrigiPoint().y - pos.y)).FirstOrDefault();
                    if (other == null) { c.Skip("no sect of which the player is not a member"); return; }
                    // no check-in at the gate (the tax paid this month for the test)
                    c.Bag["paid"] = MapBuildPropertyEvent.Instance.PayTaxTown.Contains(other.buildData.id);
                    if (!(bool)c.Bag["paid"]) MapBuildPropertyEvent.Instance.PayTaxTown.Add(other.buildData.id);
                    c.Info($"{other.name} opened as an outsider");
                    OpenTownUI<UISchool>(UIType.School, ui => ui.InitData(other.buildData));
                })
                .Step("tax button", c =>
                {
                    if (other == null) { c.Skip("no sect"); return; }
                    if (!c.Assert(g.ui.HasUI(UIType.School), "sect window opened")) return;
                    var tax = FindButtons(UIType.School, GameTool.LS("ui_tax").Split('{')[0].Trim()).FirstOrDefault();
                    if (c.Assert(tax != null, "tax button of an outsider"))
                    {
                        var by = CoveredBy(UIType.School, tax);
                        c.Assert(by.Count == 0, $"tax button not covered by the sect window{(by.Count == 0 ? "" : ": " + string.Join(", ", by))}");
                    }
                    c.Assert(!FindButtons(UIType.School, GameTool.LS("other500020000")).Any(), "no exchange button for an outsider");
                }, 1500)
                .Step("close the sect of an outsider", c =>
                {
                    CloseAll(UIType.School);
                    if (other != null && c.Bag.ContainsKey("paid") && !(bool)c.Bag["paid"]) MapBuildPropertyEvent.Instance.PayTaxTown.Remove(other.buildData.id);
                }, 1000)
                .Step("sect", c =>
                {
                    c.Bag["noExchange"] = SMLocalConfigsEvent.Instance.Configs.SectNoExchange;
                    SMLocalConfigsEvent.Instance.Configs.SectNoExchange = false;
                    var own = Player.data.school;
                    if (own != null)
                    {
                        school = own;
                        c.Info($"player is member of {school?.name}");
                    }
                    else
                    {
                        var pos = Player.GetUnitPos();
                        // the nearest sect that accepts the player (a sect may refuse it)
                        var schools = (ModMain.Store?.Schools ?? new MapBuildSchool[0])
                            .OrderBy(x => Math.Abs(x.GetOrigiPoint().x - pos.x) + Math.Abs(x.GetOrigiPoint().y - pos.y)).ToList();
                        if (!c.Assert(schools.Count > 0, "a sect exists")) return;
                        foreach (var sc in schools)
                        {
                            school = sc;
                            Player.CreateAction(new UnitActionSchoolJoin(sc.buildData.id, SchoolPostType.Out, SchoolDepartmentType.None));
                            if (Player.data.school?.schoolNameID == sc.schoolNameID) break;
                        }
                        c.Bag["joined"] = true;
                        c.Info($"player joins {school.name} for the test");
                    }
                    c.Assert(school != null && Player.data.school?.schoolNameID == school.schoolNameID, "player is a member of the sect");
                })
                .Step("open sect", c =>
                {
                    if (school == null) { c.Skip("no sect"); return; }
                    OpenTownUI<UISchool>(UIType.School, ui => ui.InitData(school.buildData));
                })
                .Step("buttons not covered", c =>
                {
                    // the Taoist buttons of the sect window (exchange, policies, vassals) are not under the game's sect panel
                    // (its title and text at the right edge covered the column of the town buttons before 6.6.7)
                    if (!c.Assert(g.ui.HasUI(UIType.School), "sect window opened")) return;
                    var labels = new[] { GameTool.LS("other500020000"), GameTool.LS("politics_policies_button"), GameTool.LS("politics_vassals_button") };
                    foreach (var label in labels)
                    {
                        var btn = FindButtons(UIType.School, label).FirstOrDefault();
                        if (btn == null) { c.Info($"no button '{label}'"); continue; }
                        var by = CoveredBy(UIType.School, btn);
                        c.Assert(by.Count == 0, $"'{label}' not covered by the sect window{(by.Count == 0 ? "" : ": " + string.Join(", ", by))}");
                    }
                    c.Assert(!QuickPanelEvent.Clickable(1001), "Taoist quick panel hidden in the sect window");
                }, 1500)
                .Step("exchange button", c =>
                {
                    if (!c.Assert(g.ui.HasUI(UIType.School), "sect window opened")) return;
                    var btn = FindButtons(UIType.School, GameTool.LS("other500020000")).FirstOrDefault();
                    if (!c.Assert(btn != null, "'Exchange' button in the own sect")) return;
                    btn.Item.onClick.Invoke();
                    c.Assert(g.ui.HasUI(UIType.PropSelect), "item selector opened");
                    c.Assert(FindTexts(g.ui.GetUI<UIPropSelect>(UIType.PropSelect), ContributionExchangeEvent.Instance.CurMonthRatio.ToString()).Any(), $"ratio {ContributionExchangeEvent.Instance.CurMonthRatio} shown");
                }, 1000)
                .Step("exchange", c =>
                {
                    var ui = g.ui.GetUI<UIPropSelect>(UIType.PropSelect);
                    if (ui == null) { c.Skip("no selector"); return; }
                    Player.AddUnitProp(HerbId, 5);
                    var prop = Player.GetUnitProps(HerbId).First();
                    ui.AddSelectProps(prop);
                    ui.UpdateUI();
                    var value = UIPropSelect.allSlectDataProps.allProps.ToArray().Sum(x => x.propsInfoBase.sale * x.propsCount);
                    var ratio = ContributionExchangeEvent.Instance.CurMonthRatio;
                    var contribution = value == 0 ? 0 : Math.Max(1, value / ratio);
                    var c0 = Player.GetUnitPropCount(ModLibConst.CONTRIBUTION_PROP_ID);
                    var m0 = school.buildData.money;
                    var h0 = Player.GetUnitPropCount(HerbId);
                    c.Info($"selected value {value}, ratio {ratio}");
                    ui.btnOK.onClick.Invoke();
                    c.AssertEqual(c0 + contribution, Player.GetUnitPropCount(ModLibConst.CONTRIBUTION_PROP_ID), $"contribution + {contribution}");
                    c.AssertEqual(m0 + value, school.buildData.money, $"sect money + {value}");
                    c.Assert(Player.GetUnitPropCount(HerbId) < h0, $"exchanged items taken from the bag ({h0} -> {Player.GetUnitPropCount(HerbId)})");
                }, 1000)
                .Step("close", c =>
                {
                    CloseAll(UIType.GetReward, UIType.PropSelect, UIType.School); // the reward window of the contribution too (still open during TG-51, the game crashed refreshing it)
                    if (c.Bag.ContainsKey("joined")) Player.CreateAction(new UnitActionSchoolExit());
                    SMLocalConfigsEvent.Instance.Configs.SectNoExchange = (bool)c.Bag["noExchange"];
                })
                .Step("left sect", c =>
                {
                    if (c.Bag.ContainsKey("joined") && Player.data.school != null) school.ExitSchool(Player);
                    c.Assert(!c.Bag.ContainsKey("joined") || Player.data.school == null, $"temporary sect membership removed ({Player.data.school?.name ?? "no sect"})");
                }, 1500);
        }
    }
}
