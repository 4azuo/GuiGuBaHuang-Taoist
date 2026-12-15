using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-125 (MapBuildBattleEvent sieges, 6.6.4): a town war away from the player is a siege of 1-2 months - its picture
    /// by the town on the world map; the player coming to it is asked (help the defenders / the attackers / leave): leave -
    /// not asked again until it goes away; back and help the defenders - the town war battle; a monster wave on a sect run
    /// out is simulated; a town besieging a sect: the player defends it in a real battle against the town's council - won,
    /// the sect stays free. Budgets, bonds and the player's place restored.
    /// </summary>
    public class TG125_Sieges : IScenarioDefinition
    {
        public string Id => "TG-125";

        private static WorldUnitBase Player => g.world.playerUnit;

        private static List<UnitCtrlBase> Foes() =>
            ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned() && x.data.unitType != UnitType.PlayerNPC).ToList();

        private static void Away(MapBuildBase b)
        {
            var o = b.GetOrigiPoint();
            Player.SetUnitPos(new Vector2Int(o.x + 6, o.y));
        }

        public Scenario Create()
        {
            MapBuildTown def = null, atk = null, sieger = null;
            MapBuildSchool sect = null;
            int homeX = 0, homeY = 0;   // plain ints: a Unity type in the closure keeps Create() from running outside the game
            return new Scenario { Id = "TG-125", Feature = "MapBuildBattleEvent", Title = "Sieges on the world map: the picture, the player steps in or leaves", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.School, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("a siege begins", c =>
                {
                    var home = Player.GetUnitPos(); homeX = home.x; homeY = home.y;
                    c.Bag["sieges"] = JsonConvert.SerializeObject(MapBuildBattleEvent.Instance.Sieges);
                    c.Bag["vassals"] = TownPoliticsEvent.Instance == null ? null : JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Vassals);
                    MapBuildBattleEvent.Instance.Sieges.Clear();
                    var towns = ModMain.Store.Towns.Where(t => MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie && !m.IsPlayer()
                        && !MapBuildPropertyEvent.IsTownGuardian(t, Player)).ToList();
                    def = towns.FirstOrDefault();
                    atk = towns.Skip(1).FirstOrDefault(t => t.gridData.areaBaseID == def?.gridData.areaBaseID) ?? towns.Skip(1).FirstOrDefault();
                    if (!c.Assert(def != null && atk != null, $"two NPC towns: {def?.name} attacked by {atk?.name}")) return;
                    c.Bag["budgets"] = JsonConvert.SerializeObject(new[] { MapBuildPropertyEvent.GetBuildProperty(def), MapBuildPropertyEvent.GetBuildProperty(atk) });
                    Away(def);
                    c.Assert(MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_WAR, def, atk), "the siege started");
                    var s = MapBuildBattleEvent.SiegeOf(def);
                    c.Assert(s != null && s.End - s.Start >= MapBuildBattleEvent.SIEGE_MONTHS_MIN && s.End - s.Start <= MapBuildBattleEvent.SIEGE_MONTHS_MAX, $"it lasts {s?.End - s?.Start} month(s)");
                    c.Assert(MapBuildBattleEvent.InSiege(atk), "the attacker is at war too");
                    c.Assert(!MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_WAVE, def, null), "no second siege of the same town");
                    MapBuildBattleEvent.UpdateSiegeMarkers();
                }, 2000)
                .Step("its picture on the world map", c =>
                {
                    MapBuildBattleEvent.UpdateSiegeMarkers();
                    var m = MapBuildBattleEvent.SiegeMarker(def);
                    c.Assert(m != null && m.GetComponent<SpriteRenderer>()?.sprite != null, $"the picture of the fighting by {def.name}");
                    // the camera on the town for the screenshot
                    Player.SetUnitPos(def.GetOrigiPoint());
                    MapBuildBattleEvent.SiegeSecond();
                }, 2500)
                .Step("the player arrives: leave", c =>
                {
                    c.Assert(DramaUI() != null, "asked at the besieged town");
                    c.Assert(ChooseOption(GameTool.LS("siege_leave")), "leave");
                    c.Assert(MapBuildBattleEvent.SiegeOf(def) != null, "the siege goes on");
                }, 1500)
                .Step("not asked again while there", c =>
                {
                    MapBuildBattleEvent.SiegeSecond();
                    c.Assert(DramaUI() == null, "no drama while the player stays");
                    Away(def);
                    MapBuildBattleEvent.SiegeSecond();
                    Player.SetUnitPos(def.GetOrigiPoint());
                    MapBuildBattleEvent.SiegeSecond();
                }, 1500)
                .Step("back: help the defenders", c =>
                {
                    c.Assert(DramaUI() != null, "asked again after going away");
                    c.Assert(ChooseOption(string.Format(GameTool.LS("siege_help_def"), def.name)), "help the defenders");
                    c.Assert(MapBuildBattleEvent.SiegeOf(def) == null, "the siege ends with the battle");
                }, 1500)
                .Wait("the town war loaded", c => { StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Step("the town war", c =>
                {
                    c.Assert(MapBuildBattleEvent.IsBattleTownWar(), "a town war battle");
                    c.AssertEqual(MapBuildBattleEvent.TeamSideEnum.TeamA, MapBuildBattleEvent.PlayerSide, "on the defenders' side");
                    ProtectPlayer();
                    if (InBattle) EndBattle(true);
                }, 2000)
                .Wait("back to the map after the war", c => LeaveBattle(), 90000, 2000)
                .Step("a wave on a sect run out", c =>
                {
                    DismissDramas();
                    var school = ModMain.Store.Schools.FirstOrDefault();
                    if (!c.Assert(school != null, "a sect")) return;
                    Away(school);
                    c.Assert(MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_WAVE, school, null), $"monsters besiege {school.name}");
                    c.AssertEqual(2, MapBuildBattleEvent.SiegeOptions(MapBuildBattleEvent.SiegeOf(school)).Count, "against monsters: help or leave");
                    MapBuildBattleEvent.SiegeOf(school).End = GameHelper.GetGameTotalMonth();
                    MapBuildBattleEvent.SiegesMonth();
                    c.Assert(MapBuildBattleEvent.SiegeOf(school) == null, "run out: simulated and over");
                })
                .Step("a town besieges a sect", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    sect = ModMain.Store.Schools.FirstOrDefault(x => !TownPoliticsEvent.IsVassal(x) && TownPoliticsEvent.SectCouncil(x).Count > 0);
                    sieger = ModMain.Store.Towns.FirstOrDefault(t => t != def && t != atk && TownPoliticsEvent.Defenders(t).Count > 0 && !MapBuildPropertyEvent.IsTownGuardian(t, Player));
                    if (!c.Assert(sect != null && sieger != null, $"{sieger?.name} besieges {sect?.name}")) return;
                    Away(sect);
                    c.Assert(MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_SECT, sect, sieger), "the siege of the sect");
                    c.AssertEqual(3, MapBuildBattleEvent.SiegeOptions(MapBuildBattleEvent.SiegeOf(sect)).Count, "defend, attack or leave");
                    MapBuildBattleEvent.UpdateSiegeMarkers();
                    Player.SetUnitPos(sect.GetOrigiPoint());
                    MapBuildBattleEvent.SiegeSecond();
                }, 2500)
                .Step("defend the sect", c =>
                {
                    c.Assert(MapBuildBattleEvent.SiegeMarker(sect) != null, "the picture by the sect");
                    c.Assert(DramaUI() != null, "asked at the besieged sect");
                    c.Assert(ChooseOption(string.Format(GameTool.LS("siege_help_def"), sect.name)), "help the sect");
                    c.Assert(TownPoliticsEvent.Instance.CurrentSeize?.SiegeDefend == true, "a battle against the town's council");
                }, 1500)
                .Wait("sect battle loaded", c => { if (TownPoliticsEvent.Instance.CurrentSeize == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("sect battle started", c => { if (!InBattle) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Wait("the town's council slain", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("sect battle won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map after the sect", c => LeaveBattle(), 90000, 2000)
                .Step("the sect stays free", c =>
                {
                    DismissDramas();
                    c.Assert(!TownPoliticsEvent.IsVassal(sect), $"{sect.name} is no vassal of {sieger.name}");
                    c.Assert(MapBuildBattleEvent.SiegeOf(sect) == null, "the siege broken");
                }, 2000)
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    Player.SetUnitPos(new Vector2Int(homeX, homeY));
                    if (c.Bag.ContainsKey("sieges")) MapBuildBattleEvent.Instance.Sieges = JsonConvert.DeserializeObject<List<MapBuildBattleEvent.Siege>>((string)c.Bag["sieges"]);
                    if (c.Bag.TryGetValue("vassals", out var v) && v is string vs) TownPoliticsEvent.Instance.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>(vs);
                    if (c.Bag.TryGetValue("budgets", out var b) && b is string bs && def != null && atk != null)
                    {
                        var arr = JsonConvert.DeserializeObject<long[]>(bs);
                        MapBuildPropertyEvent.AddBuildProperty(def, arr[0] - MapBuildPropertyEvent.GetBuildProperty(def));
                        MapBuildPropertyEvent.AddBuildProperty(atk, arr[1] - MapBuildPropertyEvent.GetBuildProperty(atk));
                    }
                });
        }
    }
}
