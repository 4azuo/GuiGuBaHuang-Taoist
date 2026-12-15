using EBattleTypeData;
using EGameTypeData;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The Guardian hall of TownPoliticsEvent: a board of tasks a month for the player guardian of a town (patrol a
    /// point, escort a caravan to another town of the area, collect the tax of an evader, defend the town in a war or a
    /// wave), taken 2 at most, each with its deadline; done: contribution, a reward from the budget, the master's favour;
    /// failed or given up: half of the contribution lost, the master's displeasure.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        public class GuardTask
        {
            public int Kind { get; set; }
            public string TownId { get; set; }
            /// <summary>Patrol / ambush: the point.</summary>
            public int X { get; set; }
            public int Y { get; set; }
            /// <summary>Escort: the town to reach.</summary>
            public string TargetTownId { get; set; }
            /// <summary>Tax: the evader.</summary>
            public string TargetId { get; set; }
            /// <summary>The last game month to do it.</summary>
            public int Deadline { get; set; }
            public long Reward { get; set; }
            public int Contribution { get; set; }
            /// <summary>Tax: the month the evader was last confronted (once a month).</summary>
            public int AskedMonth { get; set; } = -1;
            /// <summary>Ambush: the killers met (the fight follows).</summary>
            public bool Met { get; set; }

            public TaskKind KindOf => (TaskKind)Kind;
            public Vector2Int Point() => new Vector2Int(X, Y);
        }

        /// <summary>The tasks the player took.</summary>
        public List<GuardTask> Tasks { get; set; } = new List<GuardTask>();
        /// <summary>The board of the month of the town BoardTown.</summary>
        public List<GuardTask> Board { get; set; } = new List<GuardTask>();
        public int BoardMonth { get; set; } = -1;
        public string BoardTown { get; set; }

        /// <summary>A battle of the politics the player fights (resolved after it).</summary>
        public class Fight
        {
            /// <summary>tax, duel, strike, ambush</summary>
            public string Kind { get; set; }
            public string TownId { get; set; }
            public List<string> Units { get; set; } = new List<string>();
            /// <summary>The task of the fight (tax, ambush), its index in Tasks is not kept: matched by reference after load.</summary>
            public GuardTask Task { get; set; }
            /// <summary>A fight at a sealed border: the leader area, the point the player is moved back to when it loses.</summary>
            public int Area { get; set; }
            public int BackX { get; set; }
            public int BackY { get; set; }
        }

        public Fight PendingFight { get; set; }

        // ------------------------------------------------------------------ the board

        /// <summary>The board of the town this month (made once a month).</summary>
        public static List<GuardTask> BoardOf(MapBuildTown town, Func<double> roll)
        {
            if (Instance.BoardMonth != Month || Instance.BoardTown != town.buildData.id)
            {
                Instance.BoardMonth = Month;
                Instance.BoardTown = town.buildData.id;
                Instance.Board = MakeBoard(town, roll);
            }
            return Instance.Board;
        }

        /// <summary>BOARD_SIZE tasks of the kinds that can be made in the town (a Defend at most, none when one is taken).</summary>
        public static List<GuardTask> MakeBoard(MapBuildTown town, Func<double> roll)
        {
            var rs = new List<GuardTask>();
            var kinds = new List<TaskKind> { TaskKind.Patrol, TaskKind.Escort, TaskKind.Tax };
            if (!Instance.Tasks.Any(x => x.KindOf == TaskKind.Defend && x.TownId == town.buildData.id)) kinds.Add(TaskKind.Defend);
            // a town struck by a plague lately: bring herbs (step 8)
            if (Instance.Plagues.TryGetValue(town.buildData.id, out var py) && Year - py < Rules.HERBS_TASK_YEARS
                && !Instance.Tasks.Any(x => x.KindOf == TaskKind.Herbs && x.TownId == town.buildData.id)) kinds.Insert(0, TaskKind.Herbs);
            for (var i = 0; i < Rules.BOARD_SIZE * 3 && rs.Count < Rules.BOARD_SIZE && kinds.Count > 0; i++)
            {
                var k = kinds[Math.Min(kinds.Count - 1, (int)(roll() * kinds.Count))];
                var t = MakeTask(town, k, roll);
                if (t == null) { kinds.Remove(k); continue; }
                rs.Add(t);
                if (k == TaskKind.Defend || k == TaskKind.Tax || k == TaskKind.Herbs) kinds.Remove(k);
            }
            return rs;
        }

        /// <summary>A task of the kind in the town, null when it cannot be made (no other town, no evader...).</summary>
        public static GuardTask MakeTask(MapBuildTown town, TaskKind kind, Func<double> roll)
        {
            var rank = RankOf(town, Player);
            var t = new GuardTask
            {
                Kind = (int)kind, TownId = town.buildData.id, Deadline = Month + Rules.TaskMonths(kind),
                Reward = Rules.TaskReward(kind, MapBuildPropertyEvent.GetBaseTax(town), rank),
                Contribution = Rules.TaskContribution(kind, Area(town)),
            };
            switch (kind)
            {
                case TaskKind.Patrol:
                    var p = PointNear(town, Rules.PATROL_MIN, Rules.PATROL_MAX, roll);
                    if (p == null) return null;
                    t.X = p.Value.x; t.Y = p.Value.y;
                    break;
                case TaskKind.Escort:
                    var o = town.GetOrigiPoint();
                    var to = ModMain.Store.Towns.Where(x => x.buildData.id != town.buildData.id && Area(x) == Area(town))
                        .OrderBy(x => x.GetOrigiPoint().CalRange(o)).Take(3).ToList();
                    if (to.Count == 0) return null;
                    t.TargetTownId = to[Math.Min(to.Count - 1, (int)(roll() * to.Count))].buildData.id;
                    break;
                case TaskKind.Tax:
                    var ev = Evaders(town).FirstOrDefault(x => !Instance.Tasks.Any(y => y.TargetId == x.GetUnitId()));
                    if (ev == null) return null;
                    t.TargetId = ev.GetUnitId();
                    break;
                case TaskKind.Herbs:
                    // the nearest herb valley (held by the town first)
                    if (!ArtisanEvent.Enabled) return null;
                    var oo = town.GetOrigiPoint();
                    var spot = ArtisanEvent.Instance.Spots.Where(s => s.Kind == (int)ArtisanEvent.SpotKind.Herb)
                        .OrderByDescending(s => HolderOf(s) == town.buildData.id).ThenBy(s => s.Point().CalRange(oo)).FirstOrDefault();
                    if (spot == null) return null;
                    t.X = spot.X; t.Y = spot.Y;
                    break;
            }
            return t;
        }

        /// <summary>A free cell of the town's area minD..maxD cells from the town, null when none found.</summary>
        public static Vector2Int? PointNear(MapBuildTown town, int minD, int maxD, Func<double> roll)
        {
            var o = town.GetOrigiPoint();
            for (var i = 0; i < 20; i++)
            {
                var d = minD + (int)(roll() * (maxD - minD + 1));
                var a = roll() * Math.PI * 2;
                var p = new Vector2Int(o.x + (int)Math.Round(Math.Cos(a) * d), o.y + (int)Math.Round(Math.Sin(a) * d));
                try
                {
                    var gd = g.data.grid.GetGridData(p);
                    if (gd != null && gd.areaBaseID == Area(town)) return p;
                }
                catch { }
            }
            return null;
        }

        /// <summary>Who would not pay the tax: NPCs of the area near the town (12 cells), not of the council, not the player's kin or hired, the richest first.</summary>
        public static List<WorldUnitBase> Evaders(MapBuildTown town)
        {
            var o = town.GetOrigiPoint();
            var council = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(town.buildData.id, out var c) ? c : new List<string>();
            return (ModMain.Store?.WUnits ?? new WorldUnitBase[0])
                .Where(x => Alive(x) && !x.IsPlayer() && !council.Contains(x.GetUnitId()) && !HirePeopleEvent.IsHired(x)
                    && !FamilyEvent.Blood(Player).Contains(x.GetUnitId()) && x.GetUnitPos().CalRange(o) <= 12 && x.GetMapBuild<MapBuildTown>()?.buildData.id != town.buildData.id)
                .OrderByDescending(x => x.GetUnitMoney()).Take(5).ToList();
        }

        /// <summary>Why the player cannot take the task (a LocalText key), null when it can.</summary>
        public static string CannotTake(MapBuildTown town, GuardTask t)
        {
            if (!MapBuildPropertyEvent.IsTownGuardian(town, Player)) return "politics_err_not_guardian";
            if (Instance.Tasks.Count >= Rules.MAX_TAKEN) return "politics_err_too_many";
            if (Instance.Tasks.Contains(t)) return "politics_err_taken";
            return null;
        }

        /// <summary>The player takes a task of the board.</summary>
        public static bool Take(MapBuildTown town, GuardTask t)
        {
            if (CannotTake(town, t) != null) return false;
            Instance.Board.Remove(t);
            t.Deadline = Month + Rules.TaskMonths(t.KindOf);
            // an escort sets out from the town (the half way of its road: the bandits, 6.6.4)
            if (t.KindOf == TaskKind.Escort) { var o = town.GetOrigiPoint(); t.X = o.x; t.Y = o.y; t.Met = false; }
            Instance.Tasks.Add(t);
            TaoistLogEvent.Log("log_politics_task_taken", town.name, TaskText(t));
            return true;
        }

        /// <summary>The text of a task: what to do, where.</summary>
        public static string TaskText(GuardTask t)
        {
            switch (t.KindOf)
            {
                case TaskKind.Patrol: return string.Format(GameTool.LS("politics_task_patrol"), t.X, t.Y);
                case TaskKind.Escort: return string.Format(GameTool.LS("politics_task_escort"), Town(t.TargetTownId)?.name ?? "-");
                case TaskKind.Tax:
                    var u = Unit(t.TargetId);
                    var p = u?.GetUnitPos() ?? Vector2Int.zero;
                    return string.Format(GameTool.LS("politics_task_tax"), u?.GetName() ?? "-", p.x, p.y);
                case TaskKind.Defend: return GameTool.LS("politics_task_defend");
                case TaskKind.Ambush: return string.Format(GameTool.LS("politics_task_ambush"), t.X, t.Y);
                case TaskKind.Herbs: return string.Format(GameTool.LS(t.Met ? "politics_task_herbs_back" : "politics_task_herbs"), t.X, t.Y, Town(t.TownId)?.name ?? "-");
            }
            return "-";
        }

        // ------------------------------------------------------------------ done / failed

        /// <summary>A task done: contribution, the reward from the budget (as far as it goes), the master +10 intimacy.</summary>
        public static void Complete(GuardTask t)
        {
            if (!Instance.Tasks.Remove(t)) return;
            var town = Town(t.TownId);
            if (town == null) return;
            AddContribution(town, Player, t.Contribution);
            var reward = Math.Max(0, Math.Min((long)(t.Reward * (t.KindOf == TaskKind.Escort ? CaravanRate(town) : 1)), MapBuildPropertyEvent.GetBuildProperty(town)));
            if (reward > 0)
            {
                MapBuildPropertyEvent.AddBuildProperty(town, -reward);
                Player.AddUnitMoney((int)Math.Min(int.MaxValue, reward));
            }
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (Alive(master) && !master.IsPlayer()) master.data.unitData.relationData.AddIntim(Player.GetUnitId(), 10);
            TaoistLogEvent.Log("log_politics_task_done", town.name, TaskText(t), t.Contribution, reward);
            InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_task_done"), TaskText(t), t.Contribution, reward));
        }

        /// <summary>A task failed (late) or given up: half of its contribution lost, the master -10 intimacy.</summary>
        public static void Fail(GuardTask t, string logKey)
        {
            if (!Instance.Tasks.Remove(t)) return;
            var town = Town(t.TownId);
            if (town == null || t.KindOf == TaskKind.Ambush) return;
            AddContribution(town, Player, -Rules.FailContribution(t.Contribution));
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (Alive(master) && !master.IsPlayer()) master.data.unitData.relationData.AddHate(Player.GetUnitId(), 10);
            TaoistLogEvent.Log(logKey, town.name, TaskText(t), Rules.FailContribution(t.Contribution));
        }

        /// <summary>A month of the tasks: late ones fail; a task of a town the player no longer guards is dropped.</summary>
        public static void TasksMonth(Func<double> roll)
        {
            foreach (var t in Instance.Tasks.ToList())
            {
                var town = Town(t.TownId);
                if (town == null || !MapBuildPropertyEvent.IsTownGuardian(town, Player)) { Instance.Tasks.Remove(t); continue; }
                if (t.KindOf == TaskKind.Tax && !Alive(Unit(t.TargetId))) { Instance.Tasks.Remove(t); continue; }
                if (Month > t.Deadline) Fail(t, "log_politics_task_late");
            }
        }

        // ------------------------------------------------------------------ progress

        /// <summary>The player defended a town in a war or a wave (MapBuildBattleEvent): a guardian of it earns half a Defend task, a Defend task taken is done.</summary>
        public static void OnDefended(MapBuildTown town, bool won)
        {
            if (!Enabled || town == null || !MapBuildPropertyEvent.IsTownGuardian(town, Player)) return;
            var t = Instance.Tasks.FirstOrDefault(x => x.KindOf == TaskKind.Defend && x.TownId == town.buildData.id);
            if (t != null && won) { Complete(t); return; }
            AddContribution(town, Player, Rules.TaskContribution(TaskKind.Defend, Area(town)) / (won ? 2 : 4));
        }

        /// <summary>The player entered a town: refused by its policies (martial law), else an escort to it is done; a sect: refused by closed gates.</summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (!Enabled) return;
            if (e.uiType.uiName == UIType.School.uiName)
            {
                var sect = Player?.GetMapBuild<MapBuildSchool>();
                var no = Refused(sect);
                if (no != null) { g.ui.CloseUI(e.ui); InfoDialog.Msg(sect.name, string.Format(GameTool.LS(no), sect.name)); }
                return;
            }
            if (e.uiType.uiName != UIType.Town.uiName) return;
            var here = Player?.GetMapBuild<MapBuildTown>();
            if (here == null) return;
            var refused = Refused(here);
            if (refused != null) { g.ui.CloseUI(e.ui); InfoDialog.Msg(here.name, string.Format(GameTool.LS(refused), here.name)); return; }
            foreach (var t in Instance.Tasks.Where(x => x.KindOf == TaskKind.Escort && x.TargetTownId == here.buildData.id).ToList())
                Complete(t);
            BringHerbs(here);
        }

        /// <summary>The player enters the town with the herbs of a task gathered: the town's stock + HERBS_TASK_STOCK years of need, its stability, the task done.</summary>
        public static void BringHerbs(MapBuildTown here)
        {
            foreach (var t in Instance.Tasks.Where(x => x.KindOf == TaskKind.Herbs && x.Met && x.TownId == here.buildData.id).ToList())
            {
                AddStock(here, PoliticsRules.Res.Herb, HerbNeedOf(here) * Rules.HERBS_TASK_STOCK);
                AddStability(here, Rules.HERBS_TASK_STABILITY);
                Complete(t);
            }
        }

        /// <summary>No drama now: a battle, a time skip, a seclusion, a drama or a window over the map.</summary>
        public static bool CanAsk() =>
            !GameHelper.IsInBattlle() && !(TimeSkipEvent.Instance?.IsProcessing ?? false) && !SeclusionEvent.IsSecluded
            && DramaHelper.GetOpenDrama() == null && Instance.PendingFight == null
            && g.ui.HasUI(UIType.MapMain) && !g.ui.HasUI(UIType.Town) && !g.ui.HasUI(UIType.School);

        /// <summary>Every second: in a fight of the politics, the others join; on the map, the tasks (MapSecond).</summary>
        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.Ignore, IsInBattle = HandleEnum.Ignore)]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if (!Enabled) return;
            if (GameHelper.IsInBattlle()) { FightSecond(); SeizeSecond(); }
            else if (GameHelper.IsInGame())
            {
                if (PendingMessage != null && BattleHelper.OnMap)
                {
                    var msg = PendingMessage;
                    PendingMessage = null;
                    InfoDialog.Msg(GameTool.LS("politics_title"), msg);
                    return;
                }
                try { UpdateLevelMarkers(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.UpdateLevelMarkers: {ex.Message}"); }
                try { UpdateTerritoryOverlay(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.UpdateTerritoryOverlay: {ex.Message}"); }
                AllianceDue();
                try { ChargesSecond(); AskTorn(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Schemes: {ex.Message}"); }
                try { BorderSecond(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.BorderSecond: {ex.Message}"); }
                MapSecond();
            }
        }

        /// <summary>A second on the map: a patrol point reached, an evader met, the place of an ambush reached.</summary>
        public static void MapSecond()
        {
            if (Player == null || Instance.Tasks.Count == 0 || !CanAsk()) return;
            var pos = Player.GetUnitPos();
            foreach (var t in Instance.Tasks.ToList())
            {
                switch (t.KindOf)
                {
                    case TaskKind.Patrol:
                        if (pos.CalRange(t.Point()) <= 1) Complete(t);
                        break;
                    case TaskKind.Escort:
                        // bandits on the road, half way (6.6.4)
                        if (EscortSecond(t, pos)) return;
                        break;
                    case TaskKind.Tax:
                        var u = Unit(t.TargetId);
                        if (Alive(u) && t.AskedMonth != Month && pos.CalRange(u.GetUnitPos()) <= 1) { AskTax(t, u, Roll); return; }
                        break;
                    case TaskKind.Ambush:
                        if (!t.Met && pos.CalRange(t.Point()) <= 1) { SpringAmbush(t, Roll); return; }
                        break;
                    case TaskKind.Herbs:
                        if (!t.Met && pos.CalRange(t.Point()) <= 1)
                        {
                            t.Met = true;
                            InfoDialog.Msg(Town(t.TownId)?.name ?? "-", string.Format(GameTool.LS("politics_herbs_gathered"), Town(t.TownId)?.name ?? "-"));
                            return;
                        }
                        break;
                }
            }
        }

        /// <summary>The evader met: demand the tax (it pays with PayChance, else a fight) or let it go (the task given up).</summary>
        public static void AskTax(GuardTask t, WorldUnitBase u, Func<double> roll)
        {
            t.AskedMonth = Month;
            var town = Town(t.TownId);
            var due = MapBuildPropertyEvent.GetBaseTax(town) * 12;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_tax_meet"), u.GetName(), town?.name ?? "-", due),
                new List<string> { GameTool.LS("politics_tax_demand"), GameTool.LS("politics_tax_leave") }, x =>
                {
                    if (!Instance.Tasks.Contains(t)) return;
                    if (x.id % 10 != 0) { Fail(t, "log_politics_task_dropped"); return; }
                    if (roll() < Rules.PayChance(Power(Player), Power(u), Intim(u, Player)))
                    {
                        var paid = Math.Min(due, Math.Max(0, u.GetUnitMoney()));
                        u.AddUnitMoney(-paid);
                        MapBuildPropertyEvent.AddBuildProperty(town, paid);
                        Complete(t);
                        return;
                    }
                    u.data.unitData.relationData.AddHate(Player.GetUnitId(), 30);
                    StartFight("tax", town, t, u);
                }, u, Player);
        }

        // ------------------------------------------------------------------ fights

        /// <summary>A real battle with the first unit, the others join after JOIN_SECONDS (the player is not killed when it loses).</summary>
        public static void StartFight(string kind, MapBuildTown town, GuardTask t, params WorldUnitBase[] units)
        {
            var list = units.Where(Alive).ToList();
            if (list.Count == 0 || GameHelper.IsInBattlle()) return;
            Instance.PendingFight = new Fight { Kind = kind, TownId = town?.buildData.id, Task = t, Units = list.Select(x => x.GetUnitId()).ToList() };
            fightSeconds = 0;
            var lead = list[0];
            lead.SetUnitPos(Player.GetUnitPos());
            BattleEvent.TownLawExempt = true;
            g.world.battle.IntoBattle(lead, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
            {
                npcUnit = lead,
                isRealBattle = true,
                npcWinNotKillPlayerUnit = true,
                npcWinInsultPlayerUnit = false,
            });
        }

        public const int JOIN_SECONDS = 3;
        private static int fightSeconds;

        /// <summary>A second of a fight of the politics: the others of an ambush join after JOIN_SECONDS.</summary>
        public static void FightSecond()
        {
            var f = Instance?.PendingFight;
            if (f == null || f.Units.Count < 2 || !BattleHelper.BattleStarted || ++fightSeconds != JOIN_SECONDS) return;
            var others = f.Units.Skip(1).Select(Unit).Where(Alive).ToArray();
            if (others.Length > 0) BattleEvent.NPCJoin(UnitType.Monst, others);
        }

        public override void OnBattleEndHandler(BattleEndHandler e)
        {
            base.OnBattleEndHandler(e);
            if (InSeize)
            {
                try { EndSeizeBattle(e.isWin); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.EndSeizeBattle: {ex}"); }
                return;
            }
            var f = Instance?.PendingFight;
            if (f == null) return;
            Instance.PendingFight = null;
            try { EndFight(f, e.isWin); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.EndFight: {ex}"); }
        }

        /// <summary>The end of a fight of the politics: the task or the plot resolved.</summary>
        public static void EndFight(Fight f, bool won)
        {
            var town = Town(f.TownId);
            var units = f.Units.Select(Unit).Where(x => x != null).ToList();
            var task = f.Task == null ? null : Instance.Tasks.FirstOrDefault(x => x == f.Task || (x.Kind == f.Task.Kind && x.TownId == f.Task.TownId && x.TargetId == f.Task.TargetId && x.X == f.Task.X && x.Y == f.Task.Y));
            switch (f.Kind)
            {
                case "tax":
                    if (task == null) return;
                    if (won)
                    {
                        var u = units.FirstOrDefault();
                        if (u != null && !u.isDie)
                        {
                            var paid = Math.Min(MapBuildPropertyEvent.GetBaseTax(town) * 12, Math.Max(0, u.GetUnitMoney()));
                            u.AddUnitMoney(-paid);
                            MapBuildPropertyEvent.AddBuildProperty(town, paid);
                        }
                        Complete(task);
                    }
                    else Fail(task, "log_politics_task_failed");
                    break;
                case "duel":
                case "strike":
                    EndDuel(town, units.FirstOrDefault(), won, f.Kind == "strike");
                    break;
                case "ambush":
                    if (task != null) Instance.Tasks.Remove(task);
                    EndAmbush(town, won);
                    break;
                case "border":
                    EndBorder(f, won);
                    break;
                case "coup":
                    EndCoupFight(town, units, won);
                    break;
                case "exile":
                    EndExileFight(town, units.FirstOrDefault(), won);
                    break;
                case "assassin":
                    EndAssassinFight(town, won);
                    break;
                case "tournament":
                    EndTournament(town, won);
                    break;
                case "forger":
                    EndForger(town, units.FirstOrDefault(), won);
                    break;
                case "bandits":
                    EndBandits(task, won);
                    break;
            }
        }
    }
}
