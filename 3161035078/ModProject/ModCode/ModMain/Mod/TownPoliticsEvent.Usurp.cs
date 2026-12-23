using EBattleTypeData;
using EGameTypeData;
using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Master by force (step 3, design section 4): the player, in no council, attacks a town - a real battle against its
    /// master, its guardians and its guards, the righteous cultivators of the town coming in waves to their help. Won (the
    /// master and every guardian fell): the player is its master; the town is shaken (stability 10, half of the budget
    /// burned, a third of the mortals gone), karma -1,000. Then the righteous alliance: the righteous town masters around
    /// gather (a spy tells it 2 months before) and come for the usurper - fight (a real battle, the player's guardians on
    /// its side), pay a ransom, step down or flee. Beaten, the alliance comes back stronger; after 20 years held with a
    /// merit level of 0 or more, the world forgets.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>A battle of a usurpation or of the alliance against the usurper.</summary>
        public class Seize
        {
            public string TownId { get; set; }
            /// <summary>A sect whose council the player fights to make it a vassal of TownId (step 5), null otherwise.</summary>
            public string SectId { get; set; }
            /// <summary>A siege of SectId (MapBuildBattleEvent): the player defends the sect against TownId's council.</summary>
            public bool SiegeDefend { get; set; }
            /// <summary>False: the player attacks the town; true: the alliance attacks the player's town.</summary>
            public bool Alliance { get; set; }
            /// <summary>The enemies from the start (the council of the town, or the alliance).</summary>
            public List<string> Enemies { get; set; } = new List<string>();
            /// <summary>The righteous cultivators who come in waves (a usurpation).</summary>
            public List<string> Helpers { get; set; } = new List<string>();
            /// <summary>The player's side (the alliance battle: its guardians).</summary>
            public List<string> Allies { get; set; } = new List<string>();
            public int Guards { get; set; }
            public int Waves { get; set; }
            public bool Spawned { get; set; }
            /// <summary>The cultivators slain in the battle, noted as they die: the list of the battle does not keep all its dead.</summary>
            public List<string> Fallen { get; set; } = new List<string>();
        }

        /// <summary>A town the player took by force.</summary>
        public class Usurped
        {
            public string TownId { get; set; }
            public int Since { get; set; }
            /// <summary>The month the alliance comes.</summary>
            public int AllianceMonth { get; set; }
            public bool Warned { get; set; }
            /// <summary>Alliances beaten off.</summary>
            public int Defenses { get; set; }
            /// <summary>The world forgot: no alliance any more.</summary>
            public bool Legit { get; set; }
            /// <summary>The usurper submitted to the alliance (6.6.4): a vassal of OverlordId, no alliance while bound.</summary>
            public bool Submitted { get; set; }
            public string OverlordId { get; set; }
        }

        public Seize CurrentSeize { get; set; }
        public List<Usurped> Usurpations { get; set; } = new List<Usurped>();

        /// <summary>A message for the map after a battle of the politics.</summary>
        public static string PendingMessage { get; set; }

        private static bool InSeize => Enabled && Instance.CurrentSeize != null && GameHelper.IsInBattlle() && ModBattleEvent.SceneBattle != null;

        /// <summary>The battle running is a usurpation or the alliance's attack (its own sides: no town guard or passer-by joins).</summary>
        public static bool IsSeizeBattle => InSeize;

        // ------------------------------------------------------------------ the usurpation

        /// <summary>The council of the town that fights (the master first).</summary>
        public static List<WorldUnitBase> Defenders(MapBuildTown town) =>
            MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer()).OrderByDescending(MapBuildPropertyEvent.IsTownMaster).ThenByDescending(Power).ToList();

        /// <summary>The righteous cultivators of the town who come to its help (the strongest first, WAVES x WAVE_SIZE at most).</summary>
        public static List<WorldUnitBase> Helpers(MapBuildTown town)
        {
            var council = new HashSet<string>(MapBuildPropertyEvent.GetTownGuardians(town).Select(x => x.GetUnitId()));
            var pg = Player.GetGradeLvl();
            return g.world.unit.GetUnitExact(town.GetOrigiPoint(), Rules.HELP_RANGE, false, true).ToArray()
                .Where(x => Alive(x) && !x.IsPlayer() && !council.Contains(x.GetUnitId())
                    && Rules.Helps(SideOf(x), x.GetGradeLvl(), pg, FamilyEvent.IsFamilyOfPlayer(x), HirePeopleEvent.IsHired(x)))
                .OrderByDescending(x => x.GetGradeLvl()).Take(Rules.WAVES * Rules.WAVE_SIZE).ToList();
        }

        /// <summary>Why the player cannot seize the town now (a LocalText key), null when it can.</summary>
        public static string CannotSeize(MapBuildTown town)
        {
            if (!Enabled || town == null || Player == null || Instance.CurrentSeize != null || GameHelper.IsInBattlle()) return "politics_err_seize";
            if (MapBuildPropertyEvent.IsTownGuardian(Player)) return "politics_err_seated";
            if (MeritEvent.IsRuin(town)) return "politics_err_ruin";
            return null;
        }

        /// <summary>The drama of a usurpation: who fights, who may come, the karma; then the battle.</summary>
        public static void OfferSeize(MapBuildTown town)
        {
            var err = CannotSeize(town);
            if (err != null) { InfoDialog.Msg(town?.name ?? "-", GameTool.LS(err)); return; }
            var defenders = Defenders(town);
            if (defenders.Count == 0) { OfferClaim(town); return; }
            var helpers = Helpers(town);
            var guards = GuardsOf(town);
            // outcasts of the town who side with the player (6.6.4)
            var outcasts = Outcasts(town, Roll);
            var text = string.Format(GameTool.LS("politics_seize_text"), town.name, defenders[0].GetName(), defenders.Count - 1, guards, helpers.Count, -Rules.USURP_KARMA);
            if (outcasts.Count > 0) text += "\n" + string.Format(GameTool.LS("politics_seize_outcasts"), string.Join(", ", outcasts.Select(u => u.GetName())));
            DramaHelper.OpenDrama2(text, new List<string> { GameTool.LS("politics_seize_go"), GameTool.LS("politics_seize_leave") }, x =>
            {
                if (x.id % 10 != 0) return;
                StartSeize(town, defenders, helpers, guards, outcasts);
            }, "hundengshangren");
        }

        /// <summary>A town with nobody left in its council (all dead: no master is ever elected again): taken without a battle, with
        /// the price of a usurpation (ApplyUsurpation: the town shaken, the karma, the alliance).</summary>
        private static void OfferClaim(MapBuildTown town)
        {
            DramaHelper.OpenDrama2(string.Format(GameTool.LS("politics_claim_text"), town.name, -Rules.USURP_KARMA),
                new List<string> { GameTool.LS("politics_claim_go"), GameTool.LS("politics_seize_leave") }, x =>
            {
                if (x.id % 10 != 0 || CannotSeize(town) != null || Defenders(town).Count > 0) return;
                ApplyUsurpation(town);
                PendingMessage = string.Format(GameTool.LS("politics_claim_won"), town.name);
            }, "hundengshangren");
        }

        public static void StartSeize(MapBuildTown town, List<WorldUnitBase> defenders, List<WorldUnitBase> helpers, int guards, List<WorldUnitBase> outcasts = null)
        {
            if (defenders.Count == 0 || GameHelper.IsInBattlle()) return;
            Instance.CurrentSeize = new Seize
            {
                TownId = town.buildData.id, Enemies = defenders.Select(x => x.GetUnitId()).ToList(),
                Helpers = helpers.Select(x => x.GetUnitId()).ToList(), Guards = guards,
                Allies = (outcasts ?? new List<WorldUnitBase>()).Where(Alive).Select(x => x.GetUnitId()).ToList(),
            };
            TaoistLogEvent.Log("log_politics_usurp_start", town.name, defenders.Count, helpers.Count);
            TaoistWindows.CloseMine(true);
            SeizeFight(defenders[0]);
        }

        /// <summary>A real battle with the lead (the others join at the start).</summary>
        private static void SeizeFight(WorldUnitBase lead)
        {
            seizeSeconds = 0;
            lead.SetUnitPos(Player.GetUnitPos());
            BattleEvent.TownLawExempt = true;
            g.world.battle.IntoBattle(lead, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData { npcUnit = lead, isRealBattle = true });
        }

        private static int seizeSeconds;

        /// <summary>The other enemies, the guards and the player's allies join at the start.</summary>
        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            if (!InSeize || Instance.CurrentSeize.Spawned) return;
            var s = Instance.CurrentSeize;
            s.Spawned = true;
            var enemies = s.Enemies.Skip(1).Select(Unit).Where(Alive).ToArray();
            if (enemies.Length > 0) BattleEvent.NPCJoin(UnitType.Monst, enemies);
            var allies = s.Allies.Select(Unit).Where(Alive).ToArray();
            if (allies.Length > 0) BattleEvent.NPCJoin(UnitType.PlayerNPC, allies);
            var lvl = Math.Max(0, Math.Min(MapBuildBattleEvent.WaveLevels - 1, Player.GetUnitPosAreaId() - 1));
            for (var i = 0; i < s.Guards; i++)
            {
                var cunit = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.WaveMonster(lvl), Vector2.zero, UnitType.Monst, CommonTool.Random(1, 5) + 5 * lvl);
                cunit.move.SetPosition(MapBuildBattleEvent.GetTeamBPosi());
            }
        }

        /// <summary>A second of a usurpation: a wave of the righteous helpers every WAVE_SECONDS.</summary>
        public static void SeizeSecond()
        {
            var s = Instance?.CurrentSeize;
            if (s == null || s.Alliance || !BattleHelper.BattleStarted || s.Waves >= Rules.WAVES) return;
            if (++seizeSeconds % Rules.WAVE_SECONDS != 0) return;
            var wave = s.Helpers.Skip(s.Waves * Rules.WAVE_SIZE).Take(Rules.WAVE_SIZE).Select(Unit).Where(Alive).ToArray();
            s.Waves++;
            if (wave.Length > 0) BattleEvent.NPCJoin(UnitType.Monst, wave);
        }

        /// <summary>A cultivator slain in a seize battle is noted at once.</summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            if (!InSeize) return;
            var id = e?.unit?.GetWorldUnit()?.GetUnitId();
            if (id != null && !Instance.CurrentSeize.Fallen.Contains(id)) Instance.CurrentSeize.Fallen.Add(id);
        }

        /// <summary>The fallen of a battle: those noted as they died, the dead still in the list of the battle, and those of ids dead or gone from the world.</summary>
        public static HashSet<string> FallenOf(IEnumerable<string> noted, IEnumerable<string> ids)
        {
            var fallen = new HashSet<string>(noted);
            fallen.UnionWith(ModBattleEvent.BattleUnitsIncludeDie.ToArray().Where(x => x.isDie).Select(x => x.GetWorldUnit()?.GetUnitId()).Where(x => x != null));
            fallen.UnionWith(ids.Where(x => x != null && !Alive(Unit(x))));
            return fallen;
        }

        /// <summary>The end of a seize battle: won when the player stands and its enemies from the start fell (the alliance: the battle won).</summary>
        public static void EndSeizeBattle(bool isWin)
        {
            var s = Instance.CurrentSeize;
            Instance.CurrentSeize = null;
            var fallen = FallenOf(s.Fallen, s.Enemies.Concat(s.Helpers).Concat(s.Allies));
            var up = ModBattleEvent.PlayerUnit != null && !ModBattleEvent.PlayerUnit.isDie;
            var town = Town(s.TownId);
            if (town == null) return;
            if (s.SectId != null)
            {
                var sect = Build(s.SectId);
                var won = up && s.Enemies.All(fallen.Contains);
                if (s.SiegeDefend)
                {
                    // the player defended the sect: won, the siege broken (the sect likes the player, the town hates it); lost, a vassal
                    if (!won && sect != null) MakeVassal(town, sect, false);
                    if (won && sect != null)
                    {
                        foreach (var m in SectCouncil(sect.TryCast<MapBuildSchool>()).Select(x => x.Unit).Where(x => Alive(x) && !x.IsPlayer())) m.data.unitData.relationData.AddIntim(Player.GetUnitId(), 50);
                        foreach (var u in Defenders(town)) u.data.unitData.relationData.AddHate(Player.GetUnitId(), 100);
                    }
                    PendingMessage = string.Format(GameTool.LS(won ? "siege_sect_saved" : "siege_sect_fell"), sect?.name ?? "-", town.name);
                    return;
                }
                if (won && sect != null) MakeVassal(town, sect, false);
                PendingMessage = string.Format(GameTool.LS(won ? "politics_submitted" : "politics_submit_lost"), sect?.name ?? "-", town.name);
                return;
            }
            if (s.Alliance) PendingMessage = EndAlliance(town, s, isWin && up, fallen);
            else PendingMessage = EndSeize(town, s, up && s.Enemies.All(fallen.Contains), fallen);
        }

        /// <summary>The end of a usurpation. Returns the message for the map.</summary>
        public static string EndSeize(MapBuildTown town, Seize s, bool won, ICollection<string> fallen)
        {
            foreach (var id in s.Helpers.Where(x => !fallen.Contains(x)))
                Unit(id)?.data.unitData.relationData.AddHate(Player.GetUnitId(), 200);
            if (!won)
            {
                if (MeritEvent.Enabled) MeritEvent.Add(Player, Rules.USURP_FAIL_KARMA, "merit_src_usurp_fail");
                TaoistLogEvent.Log("log_politics_usurp_failed", town.name);
                return string.Format(GameTool.LS("politics_seize_lost"), town.name, -Rules.USURP_FAIL_KARMA);
            }
            foreach (var id in s.Enemies)
            {
                var u = Unit(id);
                if (u == null) continue;
                MapBuildPropertyEvent.Leave(u);
                if (!u.isDie) u.Die();
            }
            ApplyUsurpation(town);
            var seated = SeatOutcasts(town, s.Allies, fallen);
            return string.Format(GameTool.LS("politics_seize_won"), town.name) + (seated > 0 ? "\n" + string.Format(GameTool.LS("politics_outcasts_seated"), seated) : "");
        }

        /// <summary>The player holds the town taken by force: master of an empty council, the town shaken, karma, the alliance on its way.</summary>
        public static Usurped ApplyUsurpation(MapBuildTown town)
        {
            MapBuildPropertyEvent.Leave(Player);
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).ToList()) MapBuildPropertyEvent.Leave(u);
            MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id] = new List<string>();
            MapBuildPropertyEvent.Hire(town, Player, MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            MapBuildPropertyEvent.ResetCaches();
            Instance.Stability[town.buildData.id] = Rules.USURP_STABILITY;
            MapBuildPropertyEvent.AddBuildProperty(town, -(long)(MapBuildPropertyEvent.GetBuildProperty(town) * (1 - Rules.USURP_BUDGET_KEPT)));
            var e = EstateEvent.Instance == null ? null : EstateEvent.Get(town);
            if (e != null) e.Population = (long)Math.Round(e.Population * Rules.USURP_MORTALS_KEPT);
            if (MeritEvent.Enabled) MeritEvent.Add(Player, Rules.USURP_KARMA, "merit_src_usurp");
            var masters = AllianceMasters(town).Count;
            var u0 = new Usurped { TownId = town.buildData.id, Since = Month, AllianceMonth = Month + Rules.AllianceDelay(masters, MeritLevel(Player)) };
            Instance.Usurpations.RemoveAll(x => x.TownId == town.buildData.id);
            Instance.Usurpations.Add(u0);
            TaoistLogEvent.Log("log_politics_usurped", town.name);
            return u0;
        }

        // ------------------------------------------------------------------ the righteous alliance

        /// <summary>The righteous NPC masters of the towns within ALLIANCE_AREAS of the town's area (not the town itself).</summary>
        public static List<WorldUnitBase> AllianceMasters(MapBuildTown town) =>
            ModMain.Store.Towns.Where(t => t.buildData.id != town.buildData.id && Math.Abs(Area(t) - Area(town)) <= Rules.ALLIANCE_AREAS)
                .Select(MapBuildPropertyEvent.GetTownMaster).Where(x => Alive(x) && !x.IsPlayer() && SideOf(x) > 0).ToList();

        /// <summary>The cultivators of the alliance: those masters and their righteous guardians, the strongest first, AllianceSize of them.</summary>
        public static List<WorldUnitBase> AllianceHost(MapBuildTown town, int defenses)
        {
            var masters = AllianceMasters(town);
            var all = masters.Concat(masters.SelectMany(m => MapBuildPropertyEvent.GetTownGuardians(MapBuildPropertyEvent.GetGuardTown(m)))
                .Where(x => Alive(x) && !x.IsPlayer() && SideOf(x) > 0))
                .GroupBy(x => x.GetUnitId()).Select(x => x.First());
            return all.OrderByDescending(Power).Take(Rules.AllianceSize(defenses)).ToList();
        }

        /// <summary>A month of the usurpations: lost towns dropped, the spy's warning, the alliance coming.</summary>
        public static void UsurpMonth()
        {
            foreach (var u in Instance.Usurpations.ToList())
            {
                var town = Town(u.TownId);
                if (town == null || !MapBuildPropertyEvent.IsTownMaster(town, Player)) { Instance.Usurpations.Remove(u); continue; }
                if (u.Legit) continue;
                // submitted to the alliance (6.6.4): no alliance while the bond stands; broken, it comes back
                if (u.Submitted)
                {
                    if (StillSubmitted(u)) { u.AllianceMonth = Math.Max(u.AllianceMonth, Month + 12); continue; }
                    u.Submitted = false;
                    u.AllianceMonth = Month + Rules.SUBMIT_BROKEN_MONTHS;
                    u.Warned = false;
                    TaoistLogEvent.Log("log_politics_submit_broken", town.name);
                    PendingMessage = string.Format(GameTool.LS("politics_submit_broken"), town.name, Rules.SUBMIT_BROKEN_MONTHS);
                    continue;
                }
                if (Month - u.Since >= Rules.LEGIT_YEARS * 12 && MeritLevel(Player) >= 0)
                {
                    u.Legit = true;
                    TaoistLogEvent.Log("log_politics_legit", town.name);
                    PendingMessage = string.Format(GameTool.LS("politics_legit"), town.name);
                    continue;
                }
                if (!u.Warned && Month >= u.AllianceMonth - Rules.ALLIANCE_WARN)
                {
                    u.Warned = true;
                    var host = AllianceMasters(town);
                    var at = host.Count == 0 ? "-" : MapBuildPropertyEvent.GetGuardTown(host.OrderByDescending(Power).First())?.name ?? "-";
                    TaoistLogEvent.Log("log_politics_alliance_warn", town.name, at);
                    PendingMessage = string.Format(GameTool.LS("politics_alliance_warn"), at, town.name, Math.Max(1, u.AllianceMonth - Month));
                }
            }
        }

        /// <summary>The alliance due now (checked on the map, when no drama is open): its drama.</summary>
        public static void AllianceDue()
        {
            var u = Instance.Usurpations.FirstOrDefault(x => !x.Legit && !StillSubmitted(x) && Month >= x.AllianceMonth);
            if (u == null || !CanAsk()) return;
            var town = Town(u.TownId);
            if (town == null) return;
            var host = AllianceHost(town, u.Defenses);
            if (host.Count == 0) { u.AllianceMonth = Month + 12; u.Warned = false; return; }
            AskAlliance(town, u, host);
        }

        /// <summary>The envoy of the alliance: fight, pay the ransom, step down or flee.</summary>
        public static void AskAlliance(MapBuildTown town, Usurped u, List<WorldUnitBase> host)
        {
            u.AllianceMonth = Month + 1; // asked again next month if the drama is closed without an answer
            var ransom = (long)(MapBuildPropertyEvent.GetBuildProperty(town) * Rules.RANSOM_BUDGET);
            var text = string.Format(GameTool.LS("politics_alliance_text"), town.name, string.Join(", ", host.Select(x => x.GetName())));
            var opts = new List<string>
            {
                GameTool.LS("politics_alliance_fight"), string.Format(GameTool.LS("politics_alliance_pay"), ransom),
                GameTool.LS("politics_alliance_stepdown"), GameTool.LS("politics_alliance_flee"),
            };
            // submit: a vassal of the alliance's strongest town (6.6.4)
            var over = AllianceOverlord(host);
            if (over != null) opts.Add(string.Format(GameTool.LS("politics_alliance_submit"), over.name, (int)(Rules.SUBMIT_RATE * 100)));
            DramaHelper.OpenDrama1(text, opts, x => OnAlliance(town, u, host, x.id % 10, ransom), host[0], Player, 1);
        }

        /// <summary>0 fight, 1 ransom, 2 step down, 3 flee, 4 submit.</summary>
        public static void OnAlliance(MapBuildTown town, Usurped u, List<WorldUnitBase> host, int opt, long ransom)
        {
            if (!Instance.Usurpations.Contains(u)) return;
            switch (opt)
            {
                case 0:
                    Player.SetUnitPos(town.GetOrigiPoint());
                    Instance.CurrentSeize = new Seize
                    {
                        TownId = town.buildData.id, Alliance = true, Enemies = host.Where(Alive).Select(x => x.GetUnitId()).ToList(),
                        Allies = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer()).Select(x => x.GetUnitId()).ToList(),
                        Guards = 0,
                    };
                    TaoistLogEvent.Log("log_politics_alliance_fight", town.name, host.Count);
                    SeizeFight(host[0]);
                    break;
                case 1:
                    if (MapBuildPropertyEvent.GetBuildProperty(town) < ransom || ransom <= 0) { InfoDialog.Msg(town.name, GameTool.LS("politics_alliance_no_money")); return; }
                    MapBuildPropertyEvent.AddBuildProperty(town, -ransom);
                    u.AllianceMonth = Month + Rules.RANSOM_MONTHS;
                    u.Warned = false;
                    TaoistLogEvent.Log("log_politics_alliance_paid", town.name, ransom);
                    InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_alliance_paid"), town.name, Rules.RANSOM_MONTHS / 12));
                    break;
                case 2:
                    LoseTown(town, host, false, "log_politics_stepped_down");
                    InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_alliance_lost"), town.name));
                    break;
                case 4:
                    var over = AllianceOverlord(host);
                    if (Submit(town, u, over))
                        InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_alliance_submitted"), town.name, over.name, (int)(Rules.SUBMIT_RATE * 100)));
                    break;
                default:
                    LoseTown(town, host, true, "log_politics_fled");
                    var from = Player.GetUnitPos();
                    Player.SetUnitRandomPos(from, 12);
                    InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_alliance_lost"), town.name));
                    break;
            }
        }

        /// <summary>The end of the alliance's attack. Returns the message for the map.</summary>
        public static string EndAlliance(MapBuildTown town, Seize s, bool won, ICollection<string> fallen)
        {
            var u = Instance.Usurpations.FirstOrDefault(x => x.TownId == town.buildData.id);
            if (u == null) return null;
            if (!won)
            {
                LoseTown(town, s.Enemies.Select(Unit).Where(Alive).ToList(), true, "log_politics_alliance_lost");
                return string.Format(GameTool.LS("politics_alliance_lost"), town.name);
            }
            u.Defenses++;
            u.AllianceMonth = Month + Rules.AllianceReturn(u.Defenses);
            u.Warned = false;
            AddStability(town, Rules.STABILITY_WAR_WON);
            TaoistLogEvent.Log("log_politics_alliance_won", town.name, u.Defenses);
            return string.Format(GameTool.LS("politics_alliance_won"), town.name, Rules.AllianceReturn(u.Defenses) / 12);
        }

        /// <summary>The player loses the town to the alliance: out of its council, a righteous master put in (the strongest free righteous cultivator near, else the council's own choice), the bounties (fled / beaten).</summary>
        public static void LoseTown(MapBuildTown town, List<WorldUnitBase> host, bool bounty, string logKey)
        {
            Instance.Usurpations.RemoveAll(x => x.TownId == town.buildData.id);
            MapBuildPropertyEvent.Leave(Player);
            var o = town.GetOrigiPoint();
            var master = (ModMain.Store?.WUnits ?? new WorldUnitBase[0])
                .Where(x => Alive(x) && !x.IsPlayer() && SideOf(x) > 0 && !MapBuildPropertyEvent.IsTownGuardian(x) && !HirePeopleEvent.IsHired(x) && x.GetUnitPos().CalRange(o) <= 12)
                .OrderByDescending(Power).FirstOrDefault();
            if (master != null && MapBuildPropertyEvent.GetTownMaster(town) == null)
            {
                foreach (var g0 in MapBuildPropertyEvent.GetTownGuardians(town).ToList()) MapBuildPropertyEvent.Leave(g0);
                MapBuildPropertyEvent.Hire(town, master, MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            }
            MapBuildPropertyEvent.ResetCaches();
            if (bounty && MeritEvent.Enabled && !WantedEvent.Disabled && WantedEvent.Instance != null) MeritEvent.PostKarmaBounties();
            TaoistLogEvent.Log(logKey, town.name);
        }
    }
}
