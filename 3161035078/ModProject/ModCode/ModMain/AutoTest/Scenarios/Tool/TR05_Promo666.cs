using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TR-05 (in the game): the pictures of the features new since 6.0, for Taoist 6.6.6. Town politics (a seat asked
    /// and the council's vote, the Guardian hall, the council in session, the policies, the resources of the town, the
    /// poisoned banquet, the territories, the assembly of an area, a usurpation offered, a siege on the world map and its
    /// call); married life (a pregnancy, a scene of married life), the arts of a clan; the achievements, the
    /// constitutions, the special stats and their sources, the player's concealment, the Taoist panel of the world map, the estate map of a small town. The save is restored after the run.
    /// </summary>
    public class TR05_Promo666 : IScenarioDefinition
    {
        public string Id => "TR-05";

        /// <summary>A town of an NPC master whose seat the player's realm can hold, with room for the player (TG-117).</summary>
        private static bool Fits(MapBuildTown t)
        {
            var m = MapBuildPropertyEvent.GetTownMaster(t);
            return m != null && !m.isDie && !m.IsPlayer() && Player.GetGradeLvl() >= Rules.SeatGrade(t.gridData.areaBaseID)
                && MapBuildPropertyEvent.GetTownGuardians(t).Count < Rules.Seats(t.IsCity()) - 2;
        }

        private static void SetIntim(WorldUnitBase from, WorldUnitBase to, float value)
        {
            var r = from.data.unitData.relationData;
            FamilyEvent.ChangeIntim(r, to.GetUnitId(), value - r.GetIntim(to.GetUnitId()));
        }

        /// <summary>Every window of the pictures closed, the dramas dismissed.</summary>
        private static void CloseWindows()
        {
            DismissDramas();
            if (DamageInfo.IsOpen) DamageInfo.Close();
            CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup, UIType.NPCInfoRelation, UIType.Town, UIType.NPCSearch);
        }

        private static bool WindowShown() => g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo);

        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase master = null, spouse = null;
            MapBuildTown siegeDef = null;
            var s = new Scenario { Id = "TR-05", Feature = "Promo", Title = "Promotion pictures: Taoist 6.6.6", Kind = ScenarioKind.Tool, Overlay = false, SnapSteps = false }
                .Step("travel", c =>
                {
                    // the artifact window the save opens on load: not behind the pictures
                    CloseAll(UIType.GodEye, UIType.PiscesPendant, UIType.DevilDemon);
                    var trainer = FeatureEvent<TrainerEvent>(ModConst.TRAINER_EVENT);
                    for (var i = 0; i < 40 && Player.GetGradeLvl() < TR02_PromoGame.PROMO_GRADE; i++) trainer.Levelup();
                    if (Player.GetUnitMoney() < 1000000) Player.AddUnitMoney(1000000);
                    // out of every council: the player asks a town of an NPC master for a seat
                    if (TownPoliticsEvent.Enabled) MapBuildPropertyEvent.Leave(Player);
                    var t = TownPoliticsEvent.Enabled ? FindTown(x => x.IsCity() && Fits(x)) ?? FindTown(Fits) : null;
                    // a realm too low for the seats of the save: a few realms more
                    for (var i = 0; t == null && TownPoliticsEvent.Enabled && i < 10; i++)
                    {
                        trainer.Levelup();
                        t = FindTown(x => x.IsCity() && Fits(x)) ?? FindTown(Fits);
                    }
                    TravelTo(c, t ?? FindTown(x => x.IsCity()) ?? FindTown(x => true));
                    town = BagTown(c);
                    master = town == null ? null : MapBuildPropertyEvent.GetTownMaster(town);
                    c.Info($"town: {town?.name} (city {town?.IsCity()}), master {master?.GetName()}, politics {TownPoliticsEvent.Enabled && t != null}, realm {Player.GetGradeLvl()}");
                }, 1500)

                // ---- town politics: a seat on the council
                .Step("the council trusts the player", c =>
                {
                    if (!TownPoliticsEvent.Enabled || town == null || master == null || master.IsPlayer()) return;
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, Math.Max(Player.GetProperty<int>(UnitPropertyEnum.Reputation), 100000));
                    // a council worth showing (a young save has the master alone): strong cultivators as guardians, a seat
                    // left for the player
                    var room = Rules.Seats(town.IsCity()) - 3 - MapBuildPropertyEvent.GetTownGuardians(town).Count;
                    foreach (var npc in MapBuildPropertyEvent.GetHirablePeople().Where(x => !x.IsPlayer() && !FamilyEvent.IsFamilyOfPlayer(x)).OrderByDescending(x => x.GetGradeLvl()).Take(Math.Max(0, Math.Min(5, room))))
                        MapBuildPropertyEvent.Hire(town, npc, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => !x.IsPlayer())) SetIntim(u, Player, 200);
                    TownPoliticsEvent.Instance.SeatAsked.Remove(town.buildData.id);
                    c.Info($"can ask: {TownPoliticsEvent.CannotAsk(town) ?? "yes"}, council {MapBuildPropertyEvent.GetTownGuardians(town).Count}");
                });
            s.Shot("politics-seat", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null || TownPoliticsEvent.CannotAsk(town) != null) return false;
                CloseAll(UIType.Town);
                TownPoliticsEvent.AskSeat(town, () => 0);
                return WindowShown();
            }).Close(CloseWindows);
            s.Step("a guardian of rank", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null || !MapBuildPropertyEvent.IsTownGuardian(town, Player)) return;
                TownPoliticsEvent.AddContribution(town, Player, Rules.RANKS[Rules.HEIR]);
                // a policy in force for the Policies window
                TownPoliticsEvent.Propose(town, "light_tax", false, () => 0);
                CloseWindows();
                c.Info($"rank {TownPoliticsEvent.RankOf(town, Player)}, light taxes {TownPoliticsEvent.Has(town, "light_tax")}");
            }, PromoShot.RENDER_MS);
            s.Shot("politics-hall", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null || !MapBuildPropertyEvent.IsTownGuardian(town, Player)) return false;
                TownPoliticsEvent.OpenHall(town);
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            s.Shot("politics-council", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null) return false;
                TownPoliticsEvent.OpenCouncilRing(town);
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            s.Shot("politics-policies", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null) return false;
                TownPoliticsEvent.OpenPolicies(town);
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            s.Shot("politics-resources", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null) return false;
                TownPoliticsEvent.OpenResources(town);
                return WindowShown();
            }).Close(CloseWindows);
            // the master's plot: the poisoned cup noticed at the banquet
            s.Shot("politics-banquet", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null || master == null || master.IsPlayer()) return false;
                TownPoliticsEvent.Banquet(town, master, () => 0);
                return true;
            }, () => DramaUI() != null).Close(() => { CloseWindows(); Player.DelLuck(TownPoliticsEvent.POISON_LUCK_ID); });
            s.Shot("politics-territories", c =>
            {
                if (!TownPoliticsEvent.Enabled) return false;
                TownPoliticsEvent.OpenTerritories();
                return WindowShown();
            }).Close(CloseWindows);
            // the masters of the area in session around their leader
            s.Shot("politics-assembly", c =>
            {
                if (!TownPoliticsEvent.Enabled || town == null) return false;
                var area = town.gridData.areaBaseID;
                if (TownPoliticsEvent.AreaMembers(area).Count == 0) return false;
                if (TownPoliticsEvent.LeaderUnit(area) == null)
                {
                    var winner = TownPoliticsEvent.Elect(area, () => 0.5, out _);
                    if (winner != null) TownPoliticsEvent.SetLeader(area, winner);
                }
                TownPoliticsEvent.OpenAssemblyRing(area);
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            // seize a small town by force
            s.Shot("politics-usurp", c =>
            {
                if (!TownPoliticsEvent.Enabled) return false;
                var t = FindTown(x => x.IsSmallTown() && MapBuildPropertyEvent.GetTownMaster(x) is WorldUnitBase m && !m.IsPlayer() && !MeritEvent.IsRuin(x));
                if (t == null || !TravelTo(c, t)) return false;
                var small = Player.GetMapBuild<MapBuildTown>();
                // a guardian of a council may not seize a town: the seat taken above given up
                MapBuildPropertyEvent.Leave(Player);
                if (small == null || TownPoliticsEvent.CannotSeize(small) != null) { c.Info($"no usurpation in {small?.name}: {(small == null ? "-" : TownPoliticsEvent.CannotSeize(small))}"); return false; }
                CloseAll(UIType.Town);
                TownPoliticsEvent.OfferSeize(small);
                return true;
            }, () => DramaUI() != null).Close(CloseWindows);
            // a town at war: the fighting on the world map, then the player asked at its gates
            s.Shot("siege-map", c =>
            {
                if (MapBuildBattleEvent.Instance == null) return false;
                CloseWindows();
                MapBuildBattleEvent.Instance.Sieges.Clear();
                var towns = ModMain.Store.Towns.Where(t => MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie && !m.IsPlayer()
                    && !MapBuildPropertyEvent.IsTownGuardian(t, Player)).ToList();
                // a town of mortals (not the Cultivator Alliance, a "city" of the game) attacked by a neighbour
                siegeDef = towns.FirstOrDefault(t => t.IsSmallTown() && towns.Any(a => a != t && a.gridData.areaBaseID == t.gridData.areaBaseID)) ?? towns.FirstOrDefault(t => t.IsSmallTown());
                var atk = towns.FirstOrDefault(t => t != siegeDef && t.gridData.areaBaseID == siegeDef?.gridData.areaBaseID) ?? towns.FirstOrDefault(t => t != siegeDef);
                if (siegeDef == null || atk == null) return false;
                var o = siegeDef.GetOrigiPoint();
                // beside the town (out of SIEGE_REACH: not asked yet), the fighting in the middle of the picture
                Player.SetUnitPos(new UnityEngine.Vector2Int(o.x + 2, o.y));
                if (!MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_WAR, siegeDef, atk)) { siegeDef = null; return false; }
                MapBuildBattleEvent.UpdateSiegeMarkers();
                c.Info($"{siegeDef.name} besieged by {atk.name}");
                return true;
            }, () => { MapBuildBattleEvent.UpdateSiegeMarkers(); return MapBuildBattleEvent.SiegeMarker(siegeDef) != null; });
            s.Shot("siege-call", c =>
            {
                if (siegeDef == null) return false;
                Player.SetUnitPos(siegeDef.GetOrigiPoint());
                MapBuildBattleEvent.SiegeSecond();
                return true;
            }, () => DramaUI() != null).Close(() =>
            {
                if (DramaUI() != null) ChooseOption(GameTool.LS("siege_leave"));
                CloseWindows();
                MapBuildBattleEvent.Instance?.Sieges.Clear();
                MapBuildBattleEvent.UpdateSiegeMarkers();
            });

            // ---- married life: a child on the way, an evening of the couple
            s.Step("married", c =>
            {
                var F = FamilyEvent.Instance;
                if (F == null || FamilyEvent.Disabled) { c.Info("family off"); return; }
                CloseWindows();
                if (string.IsNullOrEmpty(FamilyEvent.Spouse(Player)))
                {
                    var mate = Npcs.Where(x => string.IsNullOrEmpty(FamilyEvent.Spouse(x)) && !HirePeopleEvent.IsHired(x) && FamilyEvent.IsMan(x) != FamilyEvent.IsMan(Player)
                            && F.PregnancyOf(x.GetUnitId()) == null && FamilyEvent.AgeYears(x) < FamilyEvent.LifeYears(x) / 2)
                        .OrderByDescending(x => x.GetGradeLvl()).FirstOrDefault();
                    if (mate == null) { c.Info("no one to marry"); return; }
                    FamilyEvent.SetMarried(Player, mate);
                }
                spouse = FamilyEvent.Unit(FamilyEvent.Spouse(Player));
                spouse?.SetUnitPos(Player.GetUnitPos());
                c.Info($"married to {spouse?.GetName()}");
            }, PromoShot.RENDER_MS);
            s.Shot("pregnancy", c =>
            {
                var F = FamilyEvent.Instance;
                if (F == null || spouse == null) return false;
                var father = FamilyEvent.IsMan(Player) ? Player : spouse;
                var mother = FamilyEvent.IsMan(Player) ? spouse : Player;
                var old = F.PregnancyOf(mother.GetUnitId());
                if (old != null) { F.Pregnancies.Remove(old); FamilyEvent.SetPregnant(mother, false); }
                F.Conceive(father, mother, GameHelper.GetGameTotalMonth());
                return true;
            }, () => DramaUI() != null).Close(CloseWindows);
            s.Shot("married-life", c =>
            {
                var F = FamilyEvent.Instance;
                if (F == null || spouse == null) return false;
                F.OpenScene(FamilyEvent.LifeScene.Anniversary, spouse);
                return true;
            }, () => DramaUI() != null).Close(CloseWindows);
            // the arts of a clan: the pyramid of techniques set by its head
            s.Shot("clan-arts", c =>
            {
                if (!ClanArtsEvent.Enabled) return false;
                if (!ClanArtsEvent.AllHeads().Any(x => !ClanEvent.IsPlayerClan(x)))
                {
                    // a save without a clan of NPCs: an NPC with a family buys a house in the town (as TG-113)
                    var here = Player.GetMapBuild<MapBuildTown>() ?? town;
                    var settled = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !FamilyEvent.IsFamilyOfPlayer(x) && !EstateEvent.HousesOf(x).Any())
                        .Where(x => ClanEvent.Members(x).All(m => !m.IsPlayer())).OrderByDescending(x => ClanEvent.Members(x).Count).FirstOrDefault();
                    if (here == null || settled == null || ClanEvent.Members(settled).Count < ClanEvent.Conf.MinMembers) return false;
                    settled.SetUnitPos(here.GetOrigiPoint());
                    settled.SetUnitMoney(int.MaxValue / 2);
                    c.Info($"{settled.GetName()} settles in {here.name}: {EstateEvent.NpcHouse(settled, 1, () => 0, here)}");
                }
                var head = ClanArtsEvent.AllHeads().Select(FamilyEvent.Unit).Where(x => x != null && !x.isDie && !ClanEvent.IsPlayerClan(x.GetUnitId()))
                    .OrderByDescending(x => ClanEvent.Members(x).Count).ThenByDescending(x => x.GetGradeLvl()).FirstOrDefault();
                if (head == null) return false;
                if (ClanArtsEvent.Of(head.GetUnitId()).All(x => x == null)) ClanArtsEvent.SetStrongest(head, GameHelper.GetGameTotalMonth());
                ClanArtsEvent.Open(head.GetUnitId());
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);

            // ---- the cultivator: achievements, constitutions, special stats, stories, concealment
            s.Shot("achievements", c =>
            {
                TaoistWindows.Open1(() => AchievementWindow.Create());
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            s.Shot("constitutions", c =>
            {
                if (!ConstitutionEvent.Enabled) return false;
                ConstitutionEvent.Open();
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            // every special stat and where it comes from (the third page of the Damage Calc window)
            s.Shot("special-stats", c =>
            {
                DamageInfo.Open(2);
                return DamageInfo.IsOpen;
            }).Close(CloseWindows);
            s.Shot("concealment", c =>
            {
                if (NpcConcealEvent.Instance == null) return false;
                NpcConcealEvent.OpenWindow();
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);
            // the Taoist panel on the world map: every feature a click (or a hotkey) away
            s.Shot("quick-panel", c =>
            {
                var P = QuickPanelEvent.Instance;
                if (P == null || !g.ui.HasUI(UIType.MapMain)) return false;
                CloseWindows();
                if (!P.Expanded) P.Toggle();
                P.Refresh();
                return QuickPanelEvent.ShownCount > 0;
            });
            // the estates of a small town on its own map (by the level of the town)
            s.Shot("estate-small-town", c =>
            {
                if (EstateEvent.Instance == null) return false;
                var t = FindTown(x => x.IsSmallTown() && EstateEvent.Get(x) != null);
                if (t == null || !TravelTo(c, t)) return false;
                var here = Player.GetMapBuild<MapBuildTown>();
                if (here == null || EstateEvent.Get(here) == null) return false;
                CloseAll(UIType.Town);
                EstateEvent.OpenPlots(here);
                return g.ui.HasUI(UIType.TextInfoLong);
            }).Close(CloseWindows);

            return s.Step("cleanup", c =>
            {
                CloseWindows();
                MapBuildBattleEvent.Instance?.Sieges.Clear();
                c.Info("done (the save is restored by run-autotest.ps1)");
            });
        }
    }
}
