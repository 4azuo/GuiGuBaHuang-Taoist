using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using System.Reflection;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-134: the crash reports of 6.6.10 / 6.6.11. 55: the refine values without the data of Taoist (a save played
    /// without it). 51 / 52: the NPC window drawn with the hidden texts of a closed one. 54: the offers of a listing left
    /// open when the market closes, then the window of any NPC.
    /// </summary>
    public class TG134_ReportedCrashes : IScenarioDefinition
    {
        public string Id => "TG-134";

        private static void Flag(string name, bool on) => typeof(RealMarketEvent3).GetProperty(name).SetValue(null, on);

        private static bool Destroyed(string field)
        {
            var item = (ModLib.Object.UIItemBase)typeof(NpcConcealEvent).GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            return item != null && item.Component == null;
        }

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            return new Scenario { Id = Id, Feature = "CustomRefineEvent/NpcConcealEvent/RealMarketEvent3", Title = "Crash reports 51, 52, 54, 55", Overlay = false }
                .Step("refine without data (55)", c =>
                {
                    var kept = CustomRefineEvent.Instance;
                    if (!c.Assert(kept != null, "refine data loaded")) return;
                    try
                    {
                        CustomRefineEvent.Instance = null;
                        c.AssertEqual(0d, CustomRefineEvent.GetCustomAdjValue(Player, AdjTypeEnum.SummonPower), "no data: no refine value");
                        c.AssertEqual(0L, CustomRefineEvent.GetRefineExp("any"), "no data: no refine exp");
                        PotmonStatePatches.Refresh(null);
                        c.Assert(true, "the panel of the imp window left alone");
                    }
                    catch (Exception ex) { c.Assert(false, $"no exception: {ex}"); }
                    finally { CustomRefineEvent.Instance = kept; }
                })
                .Step("NPC window (51)", c =>
                {
                    CloseAll(UIType.PropSelect, UIType.NPCSearch, UIType.NPCInfo);
                    npc = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x));
                    if (!c.Assert(npc != null, "an NPC")) return;
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                })
                .Step("closed", c => CloseAll(UIType.NPCInfo), 1500)
                .Step("masks with the texts of the closed window", c =>
                {
                    if (npc == null) return;
                    c.Assert(Destroyed("_bornHidden") && Destroyed("_addHidden"), "the hidden texts of the closed window are destroyed");
                    var set = typeof(NpcConcealEvent).GetMethod("SetActive", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(ModLib.Object.UIItemBase), typeof(bool) }, null);
                    var item = typeof(NpcConcealEvent).GetField("_bornHidden", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                    try { set.Invoke(null, new[] { item, (object)true }); c.Assert(true, "a destroyed text is left alone"); }
                    catch (Exception ex) { c.Assert(false, $"no exception: {ex.InnerException ?? ex}"); }
                }, 1500)
                .Step("offers left open by the market (54)", c =>
                {
                    if (npc == null) return;
                    // the market open, the offers of a listing opened from it
                    g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
                    Flag("IsOpenMarket", true);
                    Flag("IsOpenMySellingList", true);
                    CloseAll(UIType.NPCSearch);
                    c.Assert(!RealMarketEvent3.IsOpenMarket && !RealMarketEvent3.IsOpenMySellingList && !RealMarketEvent3.IsOpenMyDeals, "every list of the market closed with it");
                    // and with the flag left on, no listing selected
                    Flag("IsOpenMySellingList", true);
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                }, 1000)
                .Step("the window of the NPC, not an offer", c =>
                {
                    Flag("IsOpenMySellingList", false);
                    if (npc == null) return;
                    c.Assert(g.ui.HasUI(UIType.NPCInfo), "the NPC window is open");
                    c.Assert(!g.ui.HasUI(UIType.PropSelect), "no list of an offer over it");
                    CloseAll(UIType.PropSelect, UIType.NPCInfo);
                }, 1500);
        }
    }
}
