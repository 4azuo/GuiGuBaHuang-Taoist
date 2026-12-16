using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using PlotKind = MOD_nE7UL2.Helper.PoliticsRules.PlotKind;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The master of TownPoliticsEvent and its heir: once a year the NPC master judges the player when it is the heir of
    /// its town (YieldChance): it hands the seat over (a drama), or plots - a duel in the hall, a poisoned banquet, a job
    /// that leads to hired killers; the player who exposes a plot (a proof) may have the council depose the master.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>The destiny of the poison (politics_roleCreateFeature.json): attack, defense, max HP -20 % for 12 months.</summary>
        public const int POISON_LUCK_ID = 420313001;

        /// <summary>The towns where the player is the heir of an NPC master (judged once a year).</summary>
        public static List<MapBuildTown> HeirTowns() =>
            ModMain.Store.Towns.Where(t => MapBuildPropertyEvent.IsTownGuardian(t, Player) && !MapBuildPropertyEvent.IsTownMaster(Player)
                && RankOf(t, Player) >= Rules.HEIR && Alive(MapBuildPropertyEvent.GetTownMaster(t)) && !MapBuildPropertyEvent.GetTownMaster(t).IsPlayer()).ToList();

        /// <summary>The chance the master of the town hands its seat to the player.</summary>
        public static double YieldChanceOf(MapBuildTown town, WorldUnitBase master)
        {
            var life = master.GetProperty<int>(UnitPropertyEnum.Life);
            var age = master.GetProperty<int>(UnitPropertyEnum.Age);
            var old = life > 0 && life - age < life / 10;
            return Rules.YieldChance(Intim(master, Player), StandUp(master), StandDown(master), old, MeritLevel(Player),
                IsKind(master), IsWicked(master), IsProud(master), Player.GetGradeLvl() - master.GetGradeLvl());
        }

        /// <summary>A year: the master of each town the player is heir of judges it (once a year; nothing with JUDGE_IDLE).</summary>
        public static void Judge(Func<double> roll)
        {
            if (GameHelper.IsInBattlle() || (TimeSkipEvent.Instance?.IsProcessing ?? false)) return;
            foreach (var town in HeirTowns())
            {
                if (Instance.Judged.TryGetValue(town.buildData.id, out var y) && y == Year) continue;
                Instance.Judged[town.buildData.id] = Year;
                if (roll() < Rules.JUDGE_IDLE) continue;
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                if (roll() < YieldChanceOf(town, master)) OfferHandOver(town, master);
                else Plot(town, master, roll);
                return; // one a year
            }
        }

        // ------------------------------------------------------------------ the master steps down

        /// <summary>The old master offers its seat: accept (master; it stays a guardian, a farewell gift) or decline.</summary>
        public static void OfferHandOver(MapBuildTown town, WorldUnitBase master)
        {
            var gift = Math.Max(0, master.GetUnitMoney() / 10);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_handover"), town.name, master.GetName(), gift),
                new List<string> { GameTool.LS("politics_handover_accept"), GameTool.LS("politics_handover_decline") }, x =>
                {
                    if (x.id % 10 != 0) { TaoistLogEvent.Log("log_politics_handover_declined", town.name, master.GetName()); return; }
                    HandOver(town, master, gift);
                }, master, Player, 1);
        }

        /// <summary>The seat handed over: the player is master, the old one a guardian; its gift; the council +50 intimacy.</summary>
        public static void HandOver(MapBuildTown town, WorldUnitBase master, int gift)
        {
            BecomeMaster(town, master, true);
            if (gift > 0 && Alive(master)) { master.AddUnitMoney(-gift); Player.AddUnitMoney(gift); }
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer()))
                u.data.unitData.relationData.AddIntim(Player.GetUnitId(), 50);
            TaoistLogEvent.Log("log_politics_handover", town.name, master.GetName());
        }

        // ------------------------------------------------------------------ plots

        /// <summary>The master plots against the player: a duel, poison, an ambush (PlotOf its nature and strength).</summary>
        public static PlotKind Plot(MapBuildTown town, WorldUnitBase master, Func<double> roll)
        {
            var kind = Rules.PlotOf(IsProud(master), IsWicked(master), Power(master), Power(Player), roll());
            switch (kind)
            {
                case PlotKind.Duel: AskDuel(town, master); break;
                case PlotKind.Frame: Frame(town, master, roll); break;
                case PlotKind.Poison: Banquet(town, master, roll); break;
                default: OfferAmbushJob(town, master, roll); break;
            }
            return kind;
        }

        /// <summary>The duel: accept (a real battle with the master) or refuse (-30 % contribution, the master hates more).</summary>
        public static void AskDuel(MapBuildTown town, WorldUnitBase master)
        {
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_duel"), town.name, master.GetName()),
                new List<string> { GameTool.LS("politics_duel_accept"), GameTool.LS("politics_duel_refuse") }, x =>
                {
                    if (x.id % 10 == 0) { StartFight("duel", town, null, master); return; }
                    AddContribution(town, Player, -ContributionOf(town, Player) * 3 / 10);
                    master.data.unitData.relationData.AddHate(Player.GetUnitId(), 50);
                    TaoistLogEvent.Log("log_politics_duel_refused", town.name, master.GetName());
                }, master, Player, 1);
        }

        /// <summary>
        /// The end of a duel (or of the player striking first): won - the master steps down in shame (or fell), the player
        /// is master; struck first, the council dislikes it (-50). Lost - expelled from the council, its contribution lost.
        /// </summary>
        public static void EndDuel(MapBuildTown town, WorldUnitBase master, bool won, bool struckFirst)
        {
            if (town == null) return;
            if (won)
            {
                if (Alive(master)) master.data.unitData.relationData.AddHate(Player.GetUnitId(), 200);
                BecomeMaster(town, master, false);
                if (struckFirst)
                    foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer()))
                        u.data.unitData.relationData.AddHate(Player.GetUnitId(), 50);
                InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_duel_won"), master?.GetName() ?? "-", town.name));
            }
            else
            {
                Expel(town, "log_politics_duel_lost");
                InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_duel_lost"), master?.GetName() ?? "-", town.name));
            }
        }

        /// <summary>The poisoned banquet: noticed (NoticePoison) - drink anyway, expose (a proof), strike now; not noticed - poisoned.</summary>
        public static void Banquet(MapBuildTown town, WorldUnitBase master, Func<double> roll)
        {
            var sense = TaoistSources.SenseLevel(Player);
            var alchemy = ArtisanEvent.Enabled ? ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Alchemy) : 0;
            if (roll() >= Rules.NoticePoison(sense, alchemy))
            {
                Poison(town, master);
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_poisoned"), town.name, master.GetName()),
                    new List<string> { GameTool.LS("politics_ok") }, null, master, Player, 1);
                return;
            }
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_banquet"), town.name, master.GetName()),
                new List<string> { GameTool.LS("politics_banquet_drink"), GameTool.LS("politics_banquet_expose"), GameTool.LS("politics_banquet_strike") }, x =>
                {
                    switch (x.id % 10)
                    {
                        case 0: Poison(town, master); break;
                        case 1: Expose(town, master, "log_politics_exposed_poison"); break;
                        default: StartFight("strike", town, null, master); break;
                    }
                }, master, Player, 1);
        }

        /// <summary>The poison: HP -40 % of the max (at least 1 left), life -12 months, the destiny of the poison for 12 months.</summary>
        public static void Poison(MapBuildTown town, WorldUnitBase master)
        {
            var max = Player.GetDynProperty(UnitDynPropertyEnum.HpMax).value;
            var hp = Player.GetProperty<int>(UnitPropertyEnum.Hp);
            Player.SetProperty<int>(UnitPropertyEnum.Hp, Math.Max(1, hp - (int)(max * Rules.POISON_HP)));
            Player.AddProperty<int>(UnitPropertyEnum.Life, -Rules.POISON_LIFE);
            Player.DelLuck(POISON_LUCK_ID);
            Player.AddLuck(POISON_LUCK_ID, Rules.POISON_MONTHS);
            TaoistLogEvent.Log("log_politics_poisoned", town?.name ?? "-", master?.GetName() ?? "-");
        }

        /// <summary>The player holds a proof of the master's plot: it may call the vote to depose it (24 months); the master hates it.</summary>
        public static void Expose(MapBuildTown town, WorldUnitBase master, string logKey)
        {
            Instance.Proof[town.buildData.id] = Month;
            if (Alive(master)) master.data.unitData.relationData.AddHate(Player.GetUnitId(), 200);
            TaoistLogEvent.Log(logKey, town.name, master?.GetName() ?? "-");
            InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_proof"), master?.GetName() ?? "-", Rules.PROOF_MONTHS));
        }

        /// <summary>The master sends the player on a job to a place where killers wait: accept (a task) or decline (-10 % contribution).</summary>
        public static void OfferAmbushJob(MapBuildTown town, WorldUnitBase master, Func<double> roll)
        {
            var p = PointNear(town, Rules.PATROL_MIN, Rules.PATROL_MAX, roll);
            if (p == null) { AskDuel(town, master); return; }
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_job"), town.name, master.GetName(), p.Value.x, p.Value.y),
                new List<string> { GameTool.LS("politics_job_accept"), GameTool.LS("politics_job_decline") }, x =>
                {
                    if (x.id % 10 != 0)
                    {
                        AddContribution(town, Player, -ContributionOf(town, Player) / 10);
                        TaoistLogEvent.Log("log_politics_job_declined", town.name, master.GetName());
                        return;
                    }
                    Instance.Tasks.RemoveAll(t => t.KindOf == TaskKind.Ambush);
                    Instance.Tasks.Add(new GuardTask { Kind = (int)TaskKind.Ambush, TownId = town.buildData.id, X = p.Value.x, Y = p.Value.y, Deadline = Month + 3 });
                }, master, Player, 1);
        }

        /// <summary>The killers of an ambush: the strongest NPCs of the area, not of the council, not the player's kin or hired, the wicked first.</summary>
        public static List<WorldUnitBase> Killers(MapBuildTown town)
        {
            var council = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(town.buildData.id, out var c) ? c : new List<string>();
            var blood = FamilyEvent.Blood(Player);
            return (ModMain.Store?.WUnits ?? new WorldUnitBase[0])
                .Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitPosAreaId() == Area(town) && !council.Contains(x.GetUnitId())
                    && !HirePeopleEvent.IsHired(x) && !blood.Contains(x.GetUnitId()) && Intim(x, Player) < 100)
                .OrderByDescending(x => IsWicked(x)).ThenByDescending(Power)
                .Take(Rules.Killers(Area(town))).ToList();
        }

        /// <summary>The player reaches the place of the job: the spirit sense may sense the killers (a proof, no fight); else they attack.</summary>
        public static void SpringAmbush(GuardTask t, Func<double> roll)
        {
            var town = Town(t.TownId);
            var killers = town == null ? new List<WorldUnitBase>() : Killers(town);
            if (killers.Count == 0) { Instance.Tasks.Remove(t); return; }
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (SpiritSenseEvent.SenseAmbush(killers[0]))
            {
                Instance.Tasks.Remove(t);
                Expose(town, master, "log_politics_exposed_ambush");
                return;
            }
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_ambush"), string.Join(", ", killers.Select(x => x.GetName())), town.name),
                new List<string> { GameTool.LS("politics_ambush_fight") }, x => StartFight("ambush", town, t, killers.ToArray()), killers[0], Player, 1);
            t.Met = true; // no second drama
        }

        /// <summary>The ambush survived: the letter of the master on a killer (a proof); lost: hurt (not killed).</summary>
        public static void EndAmbush(MapBuildTown town, bool won)
        {
            if (town == null) return;
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (won) Expose(town, master, "log_politics_exposed_ambush");
            else TaoistLogEvent.Log("log_politics_ambush_lost", town.name);
        }

        // ------------------------------------------------------------------ deposing

        /// <summary>
        /// The guardians vote to depose the master on the player's proof: the master 2 votes against, the player its votes
        /// for, each other guardian with DeposeChance; 2/3 passes (the player is master), else the proof is spent and the
        /// master hates the player.
        /// </summary>
        public static List<Ballot> Depose(MapBuildTown town, Func<double> roll, out bool passed)
        {
            passed = false;
            var rs = new List<Ballot>();
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (!HasProof(town) || !Alive(master) || master.IsPlayer()) return rs;
            var proof = true;
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(Alive))
            {
                var votes = VotesOf(town, u);
                if (u.GetUnitId() == master.GetUnitId()) rs.Add(new Ballot { Name = u.GetName(), Votes = votes, Yes = false, IsMaster = true, UnitId = u.GetUnitId() });
                else if (u.IsPlayer()) rs.Add(new Ballot { Name = u.GetName(), Votes = votes, Yes = true, UnitId = u.GetUnitId() });
                else rs.Add(new Ballot { Name = u.GetName(), Votes = votes, Yes = roll() < Rules.DeposeChance(Intim(u, Player), Intim(u, master), proof), UnitId = u.GetUnitId() });
            }
            passed = Rules.DeposePasses(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes));
            Instance.Proof.Remove(town.buildData.id);
            if (passed)
            {
                master.data.unitData.relationData.AddHate(Player.GetUnitId(), 300);
                BecomeMaster(town, master, false);
                AddExile(town, master); // it may come back (step 8)
                TaoistLogEvent.Log("log_politics_deposed", town.name, master.GetName());
            }
            else
            {
                master.data.unitData.relationData.AddHate(Player.GetUnitId(), 200);
                Instance.Judged.Remove(town.buildData.id); // it plots again this year
                TaoistLogEvent.Log("log_politics_depose_failed", town.name, master.GetName());
            }
            return rs;
        }
    }
}
