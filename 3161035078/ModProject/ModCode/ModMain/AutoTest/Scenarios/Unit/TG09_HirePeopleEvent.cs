using ModLib.AutoTest;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-09 (HirePeopleEvent): hire a team member; the windows of the team as the player sees them (the team management
    /// window with the member, the member's NPC info with its Dismiss button); dismiss it.
    /// </summary>
    public class TG09_HirePeopleEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-09";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            return new Scenario { Id = "TG-09", Feature = "HirePeopleEvent", Title = "Hire and dismiss a team member", Overlay = false }
                .Step("hire", c =>
                {
                    npc = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && !HirePeopleEvent.IsTeamMaster(x));
                    if (npc == null) { c.Skip("no free NPC"); return; }
                    c.Assert(HirePeopleEvent.GetRequiredSpiritStones(Player, npc) > 0, $"price of {npc.GetName()}: {HirePeopleEvent.GetRequiredSpiritStones(Player, npc)}");
                    c.Assert(HirePeopleEvent.GetRequiredReputations(Player, npc) > 0, $"reputation: {HirePeopleEvent.GetRequiredReputations(Player, npc)}");
                    HirePeopleEvent.Hire(Player, npc);
                    c.Assert(HirePeopleEvent.IsTeam(Player, npc), "member is in the player team");
                    c.Assert(HirePeopleEvent.GetTotalMonthlyPayment(Player) > 0, $"monthly payment {HirePeopleEvent.GetTotalMonthlyPayment(Player)}");
                    HirePeopleEvent.OpenUIManageTeam();
                }, 2000)
                .Step("the team window", c =>
                {
                    if (npc == null) { c.Skip("no free NPC"); return; }
                    var ui = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    c.Assert(ui != null && ui.units.ToArray().Any(x => x.GetUnitId() == npc.GetUnitId()), "the team management window lists the member");
                    c.Snap("the team window");
                }, 300)
                .Step("the member's window", c =>
                {
                    if (npc == null) { c.Skip("no free NPC"); return; }
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                }, 1500)
                .Step("its Dismiss button", c =>
                {
                    if (npc == null) { c.Skip("no free NPC"); return; }
                    c.Assert(FindButtons(UIType.NPCInfo, GameTool.LS("other500020012")).Any(), "Dismiss on the member's action bar");
                    c.Snap("the member: Dismiss");
                }, 300)
                .Step("dismiss", c =>
                {
                    if (npc == null) { c.Skip("no free NPC"); return; }
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch);
                    HirePeopleEvent.Dismiss(Player, npc);
                    c.Assert(!HirePeopleEvent.IsTeam(Player, npc), "member dismissed");
                }, 800);
        }
    }
}
