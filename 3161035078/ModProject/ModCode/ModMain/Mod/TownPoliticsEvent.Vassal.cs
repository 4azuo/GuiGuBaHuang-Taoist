using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Vassals (step 5, design sections 5, 6 and 10): a town war has a goal (pillage, take a held spot, make a vassal, annex
    /// a small town, free the vassals of the loser). A vassal town keeps its council and pays a yearly tribute (a share of its
    /// income and of its production) to its overlord, cannot start a war, is defended by its overlord (more lives); its
    /// loyalty moves every year (power, tribute, intimacy, natures, sides, the overlord's wars), under 20 it may rebel. A
    /// sect takes small towns of its area under protection (a lighter tribute, the same defense); a town of level 4+ makes a
    /// weak sect its vassal (it submits, or the player fights its council).
    /// </summary>
    public partial class TownPoliticsEvent
    {
        public class Vassal
        {
            /// <summary>Town or sect id of the overlord (a town; a sect for a protectorate).</summary>
            public string OverlordId { get; set; }
            public int Since { get; set; }
            public double Rate { get; set; } = Rules.TRIBUTE_RATE;
            public int Loyalty { get; set; } = Rules.LOYALTY_START;
            /// <summary>A protectorate of a sect (true) or a vassal (false).</summary>
            public bool Protectorate { get; set; }
        }

        /// <summary>Vassal (town or sect) id -> its bond.</summary>
        public Dictionary<string, Vassal> Vassals { get; set; } = new Dictionary<string, Vassal>();
        /// <summary>"attacker>defender" -> the goal of a town war under way.</summary>
        public Dictionary<string, string> WarGoals { get; set; } = new Dictionary<string, string>();
        /// <summary>Town ids that lost a war this year (loyalty of their vassals).</summary>
        public List<string> LostThisYear { get; set; } = new List<string>();

        // ------------------------------------------------------------------ queries

        public static Vassal BondOf(MapBuildBase b) => b != null && Instance != null && Instance.Vassals.TryGetValue(b.buildData.id, out var v) ? v : null;
        public static MapBuildBase OverlordOf(MapBuildBase b) => Build(BondOf(b)?.OverlordId);
        public static bool IsVassal(MapBuildBase b) => BondOf(b) != null;

        public static List<MapBuildBase> VassalsOf(MapBuildBase b) =>
            b == null || Instance == null ? new List<MapBuildBase>() : Instance.Vassals.Where(x => x.Value.OverlordId == b.buildData.id).Select(x => Build(x.Key)).Where(x => x != null).ToList();

        public static int VassalSlotsOf(MapBuildBase b) => b == null ? 0 : IsSect(b) ? Rules.SECT_PROTECTORATES : Rules.VassalSlots(LevelOf(b.TryCast<MapBuildTown>()));

        /// <summary>The power of a town / sect: its council's.</summary>
        public static double PowerOf(MapBuildBase b) => CouncilOf(b).Sum(x => Power(x.Unit));

        private static long YearlyIncome(MapBuildBase b) =>
            (long)MapBuildPropertyEvent.GetBaseTax(b) * (IsSect(b) ? MapBuildPropertyEvent.SCHOOL_YEARLY_BUDGET : MapBuildPropertyEvent.TOWN_YEARLY_BUDGET);

        /// <summary>A town may attack another (a vassal never; nor its own vassal or overlord).</summary>
        public static bool CanAttack(MapBuildBase atk, MapBuildBase def) =>
            !Enabled || (!IsVassal(atk) && BondOf(def)?.OverlordId != atk?.buildData.id && BondOf(atk)?.OverlordId != def?.buildData.id);

        /// <summary>The defender's lives: x1.3 with an overlord / a protector.</summary>
        public static double ProtectionRate(MapBuildBase def) => Enabled && IsVassal(def) ? Rules.PROTECTION_LIVES : 1;

        /// <summary>The vassal becomes free (a log when the player is in it).</summary>
        public static void Free(MapBuildBase vassal, string logKey)
        {
            var over = OverlordOf(vassal);
            TerritoriesChanged();
            if (Instance.Vassals.Remove(vassal.buildData.id) && over != null)
                TaoistLogEvent.LogIf(Related(vassal) || Related(over), logKey, vassal.name, over.name);
        }

        /// <summary>The loser becomes a vassal of the winner (its old bond ends).</summary>
        public static void MakeVassal(MapBuildBase overlord, MapBuildBase vassal, bool protectorate)
        {
            Instance.Vassals[vassal.buildData.id] = new Vassal
            {
                OverlordId = overlord.buildData.id, Since = Month, Protectorate = protectorate,
                Rate = protectorate ? Rules.PROTECTORATE_RATE : Rules.TRIBUTE_RATE, Loyalty = Rules.LOYALTY_START,
            };
            TerritoriesChanged();
            // its own vassals are freed (one overlord a chain)
            foreach (var v in VassalsOf(vassal)) Instance.Vassals.Remove(v.buildData.id);
            TaoistLogEvent.LogIf(Related(vassal) || Related(overlord), protectorate ? "log_politics_protectorate" : "log_politics_vassal", vassal.name, overlord.name);
        }

        // ------------------------------------------------------------------ war goals

        public static string GoalName(string goal) => GameTool.LS($"politics_goal_{goal}");

        /// <summary>The goals the attacker may choose against the defender.</summary>
        public static List<string> GoalsAgainst(MapBuildTown atk, MapBuildTown def)
        {
            var rs = new List<string> { "pillage" };
            if (HeldBy(def).Count > 0 && !AreaHas(AreaOf(def), "vein_accord")) rs.Add("spot");
            if (VassalsOf(atk).Count < VassalSlotsOf(atk)) rs.Add("vassal");
            if (LevelOf(def) <= Rules.ANNEX_MAX_LEVEL && Area(def) <= Area(atk)) rs.Add("annex");
            if (VassalsOf(def).Count > 0) rs.Add("liberate");
            return rs;
        }

        /// <summary>A town war starts (MapBuildBattleEvent.TownWar): an NPC attacker's goal when none was chosen.</summary>
        public static void OnWarDeclared(MapBuildTown def, MapBuildTown atk)
        {
            if (!Enabled || def == null || atk == null) return;
            var key = $"{atk.buildData.id}>{def.buildData.id}";
            SpyWarns(def, atk);
            // the just cause (6.6.4): none - the area angry, the town shaken; the defender's grudge kept
            try { OnCause(def, atk); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.OnCause: {ex.Message}"); }
            if (Instance.WarGoals.ContainsKey(key)) return;
            var master = MapBuildPropertyEvent.GetTownMaster(atk);
            var goals = GoalsAgainst(atk, def);
            var goal = master == null || master.IsPlayer() ? "pillage"
                : Rules.NpcGoal(IsProud(master), IsWicked(master), IsKind(master), goals.Contains("annex"), goals.Contains("spot"), goals.Contains("liberate"));
            if (!goals.Contains(goal)) goal = goal == "annex" && goals.Contains("vassal") ? "vassal" : "pillage";
            Instance.WarGoals[key] = goal;
        }

        /// <summary>The player, master of a town, declares war on another: the goal (a drama), then the war.</summary>
        public static void AskWarGoal(MapBuildTown def, MapBuildTown atk)
        {
            if (!CanAttack(atk, def)) { InfoDialog.Msg(atk.name, GameTool.LS("politics_err_war_bond")); return; }
            var goals = GoalsAgainst(atk, def);
            var opts = goals.Select(g0 => string.Format(GameTool.LS("politics_goal_option"), GoalName(g0), GameTool.LS($"politics_goal_{g0}_desc"))).ToList();
            opts.Add(GameTool.LS("politics_goal_cancel"));
            // the just cause of the war, or the price of none (6.6.4)
            var cause = CauseOf(atk, def);
            var causeLine = cause == Rules.Cause.None ? string.Format(GameTool.LS("politics_cause_none_warn"), Rules.NO_CAUSE_HATE, -Rules.NO_CAUSE_STABILITY)
                : string.Format(GameTool.LS("politics_cause_line"), CauseText(cause));
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_goal_ask"), def.name) + "\n" + causeLine, opts, x =>
            {
                var i = x.id % 10;
                if (i < 0 || i >= goals.Count) return;
                Instance.WarGoals[$"{atk.buildData.id}>{def.buildData.id}"] = goals[i];
                BreakTruce(atk, def);
                MapBuildBattleEvent.TownWar(def, atk, true);
            });
        }

        /// <summary>The goal of a won war applied (OnWar): a spot taken, a vassal made, a town annexed, vassals freed; the bond goals ended.</summary>
        public static string ApplyGoal(MapBuildBase winner, MapBuildBase loser)
        {
            if (winner == null || loser == null) return null;
            Instance.LostThisYear.Add(loser.buildData.id);
            var won = $"{winner.buildData.id}>{loser.buildData.id}";
            Instance.WarGoals.Remove($"{loser.buildData.id}>{winner.buildData.id}"); // the defender won: no goal
            if (!Instance.WarGoals.TryGetValue(won, out var goal)) return null;
            Instance.WarGoals.Remove(won);
            var wt = winner.TryCast<MapBuildTown>();
            var lt = loser.TryCast<MapBuildTown>();
            switch (goal)
            {
                case "spot":
                    var s = HeldBy(lt).FirstOrDefault();
                    if (s != null && wt != null) { Instance.HeldSpots[SpotKey(s)] = wt.buildData.id; TaoistLogEvent.LogIf(Related(winner) || Related(loser), "log_politics_spot_taken", winner.name, loser.name, ArtisanEvent.SpotName(s)); }
                    break;
                case "vassal":
                    MakeVassal(winner, loser, false);
                    break;
                case "annex":
                    if (wt != null && lt != null) Annex(wt, lt);
                    break;
                case "liberate":
                    foreach (var v in VassalsOf(loser)) Free(v, "log_politics_liberated");
                    break;
            }
            return goal;
        }

        /// <summary>
        /// A small town annexed: its council is dismissed (they hate the winner's master) and the strongest NPC guardian of
        /// the winner becomes its master (none: the winner's town gets it as a vassal instead).
        /// </summary>
        public static void Annex(MapBuildTown winner, MapBuildTown loser)
        {
            var newMaster = MapBuildPropertyEvent.GetTownGuardians(winner).Where(x => Alive(x) && !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x)).OrderByDescending(Power).FirstOrDefault();
            if (newMaster == null) { MakeVassal(winner, loser, false); return; }
            var wm = MapBuildPropertyEvent.GetTownMaster(winner);
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(loser).ToList())
            {
                if (Alive(wm) && Alive(u)) u.data.unitData.relationData.AddHate(wm.GetUnitId(), 100);
                MapBuildPropertyEvent.Leave(u);
            }
            MapBuildPropertyEvent.Leave(newMaster);
            MapBuildPropertyEvent.Hire(loser, newMaster, MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            newMaster.SetUnitPos(loser.GetOrigiPoint());
            MakeVassal(winner, loser, false);
            Instance.Vassals[loser.buildData.id].Loyalty = 80; // a master of its own
            MapBuildPropertyEvent.ResetCaches();
            TaoistLogEvent.LogIf(Related(winner) || Related(loser), "log_politics_annexed", loser.name, winner.name, newMaster.GetName());
        }

        // ------------------------------------------------------------------ the year

        /// <summary>
        /// A year of the vassals: dead bonds dropped; tributes paid; loyalty; rebellions (an NPC overlord fights by power, the
        /// player overlord is asked); the sects' protectorates and the towns subjugating weak sects (NPC).
        /// </summary>
        public static void VassalsYear(Func<double> roll)
        {
            var years = Math.Max(1, ModLib.Mod.ModMaster.YearsPassed);
            foreach (var kv in Instance.Vassals.ToList())
            {
                var vassal = Build(kv.Key);
                var over = Build(kv.Value.OverlordId);
                if (vassal == null || over == null) { Instance.Vassals.Remove(kv.Key); continue; }
                var bond = kv.Value;
                // the tribute: budget, and a share of the production of a town to a town
                var t = Rules.Tribute(bond.Rate, YearlyIncome(vassal) * years, MapBuildPropertyEvent.GetBuildProperty(vassal));
                MapBuildPropertyEvent.AddBuildProperty(vassal, -t);
                MapBuildPropertyEvent.AddBuildProperty(over, t);
                var vt = vassal.TryCast<MapBuildTown>(); var ot = over.TryCast<MapBuildTown>();
                if (vt != null && ot != null)
                {
                    var p = ProductionOf(vt);
                    for (var i = 0; i < Rules.RES_COUNT; i++)
                    {
                        var share = Math.Min(StockOf(vt, (Res)i), (long)Math.Round(p[i] * years * bond.Rate));
                        AddStock(vt, (Res)i, -share); AddStock(ot, (Res)i, share);
                    }
                }
                // a vassal sect sends pills too (6.6.4)
                try { SectPillsYear(vassal, over, bond.Rate, years); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SectPillsYear: {ex.Message}"); }
                // loyalty
                var vm = MasterOf(vassal); var om = MasterOf(over);
                var ratio = PowerOf(over) / Math.Max(1.0, PowerOf(vassal));
                bond.Loyalty = Math.Max(0, Math.Min(100, bond.Loyalty + years * Rules.LoyaltyYear(ratio, bond.Rate, Intim(vm, om), IsProud(vm), SideOf(vm) == SideOf(om) && SideOf(vm) != 0,
                    om != null && om.IsPlayer() && MeritLevel(om) <= -1, Instance.LostThisYear.Contains(over.buildData.id), !IsSect(vassal) && StabilityOf(vassal) < 25)));
                if (roll() < Rules.RebelChance(bond.Loyalty)) Rebel(vassal, over, roll);
            }
            Instance.LostThisYear.Clear();
            foreach (var s in ModMain.Store.Schools) { try { SectYear(s, roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SectYear: {ex.Message}"); } }
            foreach (var town in ModMain.Store.Towns) { try { SubjugateYear(town, roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SubjugateYear: {ex.Message}"); } }
        }

        /// <summary>A vassal rebels: the player overlord is asked (crush it: a war to make it a vassal again; or let it go); an NPC overlord wins by power x a roll (vassal again, loyalty 40) or loses it.</summary>
        public static void Rebel(MapBuildBase vassal, MapBuildBase over, Func<double> roll)
        {
            TaoistLogEvent.LogIf(Related(vassal) || Related(over), "log_politics_rebel", vassal.name, over.name);
            Instance.Rebels[$"{over.buildData.id}>{vassal.buildData.id}"] = Year; // a just cause for the overlord (6.6.4)
            var om = MasterOf(over);
            var vt = vassal.TryCast<MapBuildTown>(); var ot = over.TryCast<MapBuildTown>();
            if (om != null && om.IsPlayer() && vt != null && ot != null && CanAsk())
            {
                Instance.Vassals.Remove(vassal.buildData.id);
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_rebel_ask"), vassal.name), new List<string> { GameTool.LS("politics_rebel_crush"), GameTool.LS("politics_rebel_free") }, x =>
                {
                    if (x.id % 10 != 0) { TaoistLogEvent.Log("log_politics_freed", vassal.name, over.name); return; }
                    Instance.WarGoals[$"{ot.buildData.id}>{vt.buildData.id}"] = "vassal";
                    MapBuildBattleEvent.TownWar(vt, ot, true);
                }, MasterOf(vassal), Player, 1);
                return;
            }
            var po = PowerOf(over); var pv = PowerOf(vassal);
            if (roll() < po / Math.Max(1.0, po + pv)) { Instance.Vassals[vassal.buildData.id].Loyalty = 40; TaoistLogEvent.LogIf(Related(vassal) || Related(over), "log_politics_rebel_crushed", vassal.name, over.name); }
            else Free(vassal, "log_politics_rebel_free");
        }

        /// <summary>An NPC sect takes the weakest free small town of its area under protection (SECT_PROTECT a year, room left); a player master of the town is asked.</summary>
        public static void SectYear(MapBuildSchool s, Func<double> roll)
        {
            var master = MasterOf(s);
            if (!Alive(master) || master.IsPlayer() || VassalsOf(s).Count >= Rules.SECT_PROTECTORATES || roll() >= Rules.SECT_PROTECT) return;
            var side = SideOf(master);
            var town = ModMain.Store.Towns.Where(t => Area(t) == s.gridData.areaBaseID && !IsVassal(t) && VassalsOf(t).Count == 0 && LevelOf(t) <= 2 && Alive(MapBuildPropertyEvent.GetTownMaster(t))
                && (side <= 0 || SideOf(MapBuildPropertyEvent.GetTownMaster(t)) >= 0)).OrderBy(PowerOf).FirstOrDefault();
            if (town == null || PowerOf(s) < PowerOf(town) * Rules.SUBJUGATE_POWER) return;
            var tm = MapBuildPropertyEvent.GetTownMaster(town);
            if (tm.IsPlayer())
            {
                if (!CanAsk()) return;
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_protect_ask"), s.name, town.name, (int)(Rules.PROTECTORATE_RATE * 100)),
                    new List<string> { GameTool.LS("politics_protect_accept"), GameTool.LS("politics_protect_refuse") }, x =>
                    {
                        if (x.id % 10 == 0) MakeVassal(s, town, true);
                        else master.data.unitData.relationData.AddHate(Player.GetUnitId(), 50);
                    }, master, Player, 1);
                return;
            }
            MakeVassal(s, town, true);
        }

        /// <summary>
        /// An NPC town of level 4+ with a proud master makes a weak sect of its area its vassal (TOWN_SUBJUGATE a year, power
        /// x2): a siege of the sect on the world map first (MapBuildBattleEvent), the player may step in; run out, EndSectSiege.
        /// </summary>
        public static void SubjugateYear(MapBuildTown town, Func<double> roll)
        {
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (!Alive(master) || master.IsPlayer() || !IsProud(master) || !Rules.TownConflicts(Area(town)) || LevelOf(town) < 4 || IsVassal(town) || VassalsOf(town).Count >= VassalSlotsOf(town) || roll() >= Rules.TOWN_SUBJUGATE) return;
            var sect = ModMain.Store.Schools.Where(x => x.gridData.areaBaseID == Area(town) && !IsVassal(x) && !InCouncil(x, Player)).OrderBy(PowerOf).FirstOrDefault();
            if (sect == null || PowerOf(town) < PowerOf(sect) * Rules.SUBJUGATE_POWER) return;
            if (MapBuildBattleEvent.StartSiege(MapBuildBattleEvent.SIEGE_SECT, sect, town))
                OnSectSiege(town, sect); // the player of the sect and of the town's council: torn (6.6.4)
            else if (!MapBuildBattleEvent.InSiege(sect) && !MapBuildBattleEvent.InSiege(town))
                MakeVassal(town, sect, false);
        }

        /// <summary>A siege of a sect nobody stepped in: the town wins by its share of the power (a vassal), else the sect holds.</summary>
        public static void EndSectSiege(MapBuildTown town, MapBuildSchool sect, Func<double> roll)
        {
            if (!Enabled || town == null || sect == null || IsVassal(sect)) return;
            var pt = PowerOf(town); var ps = PowerOf(sect);
            ConflictBonds(town, sect);
            if (roll() < pt / Math.Max(1.0, pt + ps)) MakeVassal(town, sect, false);
            else TaoistLogEvent.LogIf(Related(sect) || Related(town), "log_siege_sect_held", sect.name, town.name);
        }

        /// <summary>
        /// The player steps into the siege of a sect: defend it (a real battle against the town's council; won, the siege is
        /// broken) or attack it with the town (against the sect's council; won, its vassal). The other side fights beside the
        /// player.
        /// </summary>
        public static void JoinSectSiege(MapBuildTown town, MapBuildSchool sect, bool defend)
        {
            if (!Enabled || town == null || sect == null || GameHelper.IsInBattlle()) return;
            var townSide = Defenders(town);
            var sectSide = SectCouncil(sect).Select(x => x.Unit).Where(x => Alive(x) && !x.IsPlayer()).ToList();
            var enemies = defend ? townSide : sectSide;
            var allies = defend ? sectSide : townSide;
            ConflictBonds(town, sect);
            if (enemies.Count == 0) { if (!defend) MakeVassal(town, sect, false); return; }
            Instance.CurrentSeize = new Seize
            {
                TownId = town.buildData.id, SectId = sect.buildData.id, SiegeDefend = defend,
                Enemies = enemies.Select(u => u.GetUnitId()).ToList(), Allies = allies.Take(4).Select(u => u.GetUnitId()).ToList(),
            };
            TaoistWindows.CloseMine(true);
            SeizeFight(enemies[0]);
        }

        /// <summary>
        /// The player, master of a town of level 4+, demands a sect of the area submit: it does when the town is 1.5 x
        /// stronger; else the player may fight its council (a seize battle: won, the sect is a vassal).
        /// </summary>
        public static string CannotSubjugate(MapBuildSchool s)
        {
            var town = MapBuildPropertyEvent.GetGuardTown(Player);
            if (town == null || !MapBuildPropertyEvent.IsTownMaster(town, Player)) return "politics_err_not_master";
            if (LevelOf(town) < 4) return "politics_err_level4";
            if (!Rules.TownConflicts(Area(town))) return "politics_err_no_conflicts";
            if (s.gridData.areaBaseID != Area(town)) return "politics_err_far";
            if (IsVassal(s)) return "politics_err_already_vassal";
            if (VassalsOf(town).Count >= VassalSlotsOf(town)) return "politics_err_vassal_slots";
            return null;
        }

        public static void DemandSubmission(MapBuildSchool s)
        {
            var err = CannotSubjugate(s);
            if (err != null) { InfoDialog.Msg(s.name, GameTool.LS(err)); return; }
            var town = MapBuildPropertyEvent.GetGuardTown(Player);
            if (PowerOf(town) >= PowerOf(s) * Rules.SUBMIT_POWER)
            {
                MakeVassal(town, s, false);
                InfoDialog.Msg(s.name, string.Format(GameTool.LS("politics_submitted"), s.name, town.name));
                return;
            }
            var council = SectCouncil(s).Select(x => x.Unit).Where(Alive).ToList();
            DramaHelper.OpenDrama2(string.Format(GameTool.LS("politics_submit_refused"), s.name, council.Count), new List<string> { GameTool.LS("politics_seize_go"), GameTool.LS("politics_seize_leave") }, x =>
            {
                if (x.id % 10 != 0 || council.Count == 0 || GameHelper.IsInBattlle()) return;
                Instance.CurrentSeize = new Seize { TownId = town.buildData.id, SectId = s.buildData.id, Enemies = council.Select(u => u.GetUnitId()).ToList() };
                SeizeFight(council[0]);
            }, "hundengshangren");
        }
    }
}
