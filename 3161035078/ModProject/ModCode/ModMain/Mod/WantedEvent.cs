using MOD_nE7UL2.Helper;
using EBattleTypeData;
using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Bounties (wanted notices).
    /// - Anyone may post a bounty in a town: a town master from the town budget (the reward leaves the budget at once), anyone
    ///   else from its own purse: a deposit (DEPOSIT_RATE of the reward, held until the end) and a fee to the town (FEE_RATE,
    ///   kept); when the target is killed the poster owes the rest of the reward to the killer. A poster who does not pay
    ///   (no money; an NPC of a bad nature may refuse) is a defaulter: the town master posts a bounty on it. When the player
    ///   is the killer, it decides: report to the town master, collect by force (a fight), or forgive.
    ///   Refunds (expired after 36 months, cancelled, the target dead of something else): the deposit to the poster (not the
    ///   fee), the reward of a town to its budget.
    /// - Each month a hunter near the target (HUNTER_RANGE cells) may go after it: 5 % x reward / minimum reward (x3 at most),
    ///   less each month the target stays at large (HUNT_DECAY). An NPC target fights: won -> it dies (TARGET_DEATH by the
    ///   power gap) or escapes hurt; lost -> the hunter dies (HUNTER_DEATH by the power gap) or is hurt. The player is
    ///   ambushed: fight the hunter, or pay 1.5 x the reward to the town to clear the name.
    /// - The player can hunt too: the bounty board lists the wanted units; killing a target in a battle pays its reward.
    /// Off with S&amp;M "No bounty".
    /// </summary>
    [Cache(ModConst.WANTED_EVENT)]
    public class WantedEvent : ModEvent
    {
        public static WantedEvent Instance { get; set; }

        // settings: pursuit_configs.json, "Wanted"
        private static PursuitConfig._Wanted C => PursuitConfig.Conf.Wanted;
        public static int EXPIRE_MONTHS => C.ExpireMonths;
        /// <summary>Chance (%) of a hunt a month at the minimum reward (x3 at most), x HUNT_DECAY a month since the posting.</summary>
        public static float HUNT_RATE => (float)C.HuntRate;
        public static double HUNT_DECAY => C.HuntDecay;
        /// <summary>A town master posts on the unit it hates most (%/year).</summary>
        public static float NPC_POST_RATE => (float)C.NpcPostRate;
        /// <summary>Any other NPC posts from its purse on the unit it hates most (%/year).</summary>
        public static float NPC_PERSONAL_RATE => (float)C.NpcPersonalRate;
        public static float CLEAR_NAME_RATE => (float)C.ClearNameRate;
        public static int NPC_POST_HATE => C.NpcPostHate;
        /// <summary>Paid at once by a poster that is not the town: the deposit (part of the reward) and the fee to the town.</summary>
        public static double DEPOSIT_RATE => C.DepositRate;
        public static double FEE_RATE => C.FeeRate;
        /// <summary>Hunters come from this far around the target (cells).</summary>
        public static int HUNTER_RANGE => C.HunterRange;
        /// <summary>A hunter wants the target dead: not its kin, intimacy with it under this.</summary>
        public static int HUNTER_WILLING_INTIM => C.HunterWillingIntim;
        /// <summary>A bounty hunter takes the job (and goes on the trail) from this far (cells).</summary>
        public static int TRACKER_RANGE => C.TrackerRange;
        /// <summary>The loser of a hunt dies with base x (2 x the winner's share of the power)^2 (DEATH_MIN..DEATH_MAX), else it is hurt.</summary>
        public static double TARGET_DEATH => C.TargetDeath;
        public static double HUNTER_DEATH => C.HunterDeath;
        public static double DEATH_MIN => C.DeathMin;
        public static double DEATH_MAX => C.DeathMax;
        /// <summary>An NPC poster of a bad nature refuses to pay the rest with this chance (even with the money).</summary>
        public static double REFUSE_BAD => C.RefuseBad;

        public class Bounty
        {
            public string Id { get; set; } = Guid.NewGuid().ToString("N");
            public string TownId { get; set; }
            public string TargetId { get; set; }
            /// <summary>Unit id of the poster (a town master, or anyone from its purse: Personal).</summary>
            public string PosterId { get; set; }
            public int Reward { get; set; }
            public int PostedMonth { get; set; }
            public int Attempts { get; set; }
            /// <summary>Posted from the poster's purse: Paid is the deposit, the poster owes the rest after the kill.</summary>
            public bool Personal { get; set; }
            /// <summary>The deposit (Personal); a town's bounty is paid in full.</summary>
            public int Paid { get; set; }
            /// <summary>The bounty hunter on the trail (Pursuit: it moves toward where the target was last month).</summary>
            public string TrackerId { get; set; }
            /// <summary>Where the target was last month; HasLast false before the first month.</summary>
            public int LastX { get; set; }
            public int LastY { get; set; }
            public bool HasLast { get; set; }
            /// <summary>Found in a town by a hunter who did not dare: tailed (Pursuit.SPOTTED_RATE) until the next attack.</summary>
            public bool Spotted { get; set; }

            // the player is not found by g.world.unit.GetUnit
            [JsonIgnore] public WorldUnitBase Target => Unit(TargetId);
            [JsonIgnore] public WorldUnitBase Poster => Unit(PosterId);
            [JsonIgnore] public MapBuildTown Town => g.world.build.GetBuild(TownId)?.TryCast<MapBuildTown>();
            [JsonIgnore] public bool OnPlayer => TargetId == g.world.playerUnit.GetUnitId();
            /// <summary>What is held for the hunter now: the deposit of a personal bounty, else the whole reward.</summary>
            [JsonIgnore] public int Held => Personal ? Paid : Reward;
            /// <summary>What the poster still owes after the kill.</summary>
            [JsonIgnore] public int Owed => Personal ? Math.Max(0, Reward - Paid) : 0;
        }

        public List<Bounty> Bounties { get; set; } = new List<Bounty>();

        /// <summary>Running battle: an ambush of a bounty hunter on the player (bounty id).</summary>
        [JsonIgnore]
        public static string HuntBattleBountyId { get; set; }

        /// <summary>Running battle: the player collects a debt from a defaulter (poster id, amount).</summary>
        [JsonIgnore]
        public static (string posterId, int owed, string townId)? DebtBattle { get; set; }

        /// <summary>A unit by id, the player included.</summary>
        public static WorldUnitBase Unit(string id) =>
            id == null ? null : id == g.world.playerUnit.GetUnitId() ? g.world.playerUnit : g.world.unit.GetUnit(id);

        public static bool Disabled => SMLocalConfigsEvent.Instance?.Configs?.NoBounty ?? false;
        private static WorldUnitBase Player => g.world.playerUnit;
        private static bool Alive(WorldUnitBase u) => u != null && !u.isDie;

        // ------------------------------------------------------------------ formulas (pure, unit tests)

        /// <summary>Lowest reward on a unit: 1,000 x grade² (inflation).</summary>
        public static int MinReward(WorldUnitBase target)
        {
            var grade = Math.Max(1, target?.GetGradeLvl() ?? 1);
            return InflationaryEvent.CalculateInflationary(1000 * grade * grade);
        }

        public static int Deposit(int reward) => (int)Math.Ceiling(reward * DEPOSIT_RATE);
        public static int Fee(int reward) => (int)Math.Ceiling(reward * FEE_RATE);
        /// <summary>What a poster pays at once from its purse.</summary>
        public static int PersonalCost(int reward) => Deposit(reward) + Fee(reward);

        /// <summary>Chance (%) of a hunt this month: HUNT_RATE x min(3, reward / minimum) x HUNT_DECAY^months.</summary>
        public static float HuntChanceOf(int reward, int minReward, int months) =>
            (float)(HUNT_RATE * Math.Min(3.0, reward / (double)Math.Max(1, minReward)) * Math.Pow(HUNT_DECAY, Math.Max(0, months)));

        public static float HuntChance(Bounty b) => HuntChanceOf(b.Reward, MinReward(b.Target), GameHelper.GetGameTotalMonth() - b.PostedMonth);

        /// <summary>Chance (0..1) that the loser of a hunt dies.</summary>
        public static double DeathOf(double baseDeath, double winnerPower, double loserPower) =>
            ClanEvent.DeathChance(baseDeath, winnerPower, loserPower, DEATH_MIN, DEATH_MAX);

        // ------------------------------------------------------------------ queries

        /// <summary>Towns where the player is the master.</summary>
        public static List<MapBuildTown> PlayerTowns() =>
            (ModMain.Store?.Towns ?? new MapBuildTown[0]).Where(t => t != null && MapBuildPropertyEvent.IsTownMaster(t, Player)).ToList();

        public static List<Bounty> On(WorldUnitBase target) =>
            Instance?.Bounties.Where(x => target != null && x.TargetId == target.GetUnitId()).ToList() ?? new List<Bounty>();

        /// <summary>The town a unit posts in: the one it stands in, else the nearest one.</summary>
        public static MapBuildTown TownOf(WorldUnitBase u)
        {
            if (u == null) return null;
            var here = u.GetMapBuild<MapBuildTown>();
            if (here != null) return here;
            var pos = u.GetUnitPos();
            return (ModMain.Store?.Towns ?? new MapBuildTown[0]).Where(t => t != null).OrderBy(t => t.GetOrigiPoint().CalRange(pos)).FirstOrDefault();
        }

        /// <summary>The poster pays from the town budget: it is the master of the town.</summary>
        public static bool IsTownFunded(MapBuildTown town, WorldUnitBase poster) =>
            town != null && poster != null && MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId() == poster.GetUnitId();

        private static bool CanAsk() => !GameHelper.IsInBattlle() && !(TimeSkipEvent.Instance?.IsProcessing ?? false);

        // ------------------------------------------------------------------ post, refund, claim

        /// <summary>
        /// Posts a bounty. personal: from the poster's purse (deposit + fee); else from the town budget (the whole reward).
        /// Null when done, otherwise the reason (localText key).
        /// </summary>
        public string Post(MapBuildTown town, WorldUnitBase poster, WorldUnitBase target, int reward, bool personal = false)
        {
            if (Disabled) return "wanted_err_off";
            if (town == null || poster == null || target == null || target.isDie) return "wanted_err_target";
            if (target.GetUnitId() == poster.GetUnitId()) return "wanted_err_target";
            if (Bounties.Any(x => x.TownId == town.buildData.id && x.TargetId == target.GetUnitId())) return "wanted_err_already";
            if (reward < MinReward(target)) return "wanted_err_min";
            if (personal)
            {
                if (poster.GetUnitMoney() < PersonalCost(reward)) return "wanted_err_money";
                poster.AddUnitMoney(-PersonalCost(reward));
                MapBuildPropertyEvent.AddBuildProperty(town, Fee(reward));
            }
            else
            {
                if (MapBuildPropertyEvent.GetBuildProperty(town) < reward) return "wanted_err_budget";
                MapBuildPropertyEvent.AddBuildProperty(town, -reward);
            }
            var b = new Bounty
            {
                TownId = town.buildData.id, TargetId = target.GetUnitId(), PosterId = poster.GetUnitId(), Reward = reward, PostedMonth = GameHelper.GetGameTotalMonth(),
                Personal = personal, Paid = personal ? Deposit(reward) : reward,
            };
            Bounties.Add(b);
            TaoistLogEvent.Log(personal ? "log_wanted_post_personal" : "log_wanted_post", town.name, target.GetName(), reward, poster.GetName());
            DebugHelper.WriteLine($"WantedEvent: {poster.GetName()} posts {reward} on {target.GetName()} in {town.name} ({(personal ? "personal" : "town")})");
            if (b.OnPlayer && CanAsk())
                DramaHelper.OpenDrama2(string.Format(GameTool.LS("wanted_on_player"), town.name, reward), new List<string> { GameTool.LS("enc_leave") }, null, "xinjianhualuo1");
            return null;
        }

        /// <summary>Removes a bounty: the reward of a town goes back to its budget, a deposit to its poster (the fee is kept).</summary>
        public void Refund(Bounty b, string logKey)
        {
            if (b == null || !Bounties.Remove(b)) return;
            var town = b.Town;
            if (b.Personal)
            {
                var poster = b.Poster;
                if (Alive(poster)) poster.AddUnitMoney(b.Paid);
            }
            else if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, b.Reward);
            TaoistLogEvent.Log(logKey, b.Target?.GetName() ?? "?", b.Held, b.Personal ? b.Poster?.GetName() : town?.name);
        }

        /// <summary>The target is dead: the hunter gets what is held; the poster of a personal bounty owes the rest (Settle).</summary>
        public void Claim(Bounty b, WorldUnitBase hunter)
        {
            if (b == null || !Bounties.Remove(b)) return;
            hunter?.AddUnitMoney(b.Held);
            TaoistLogEvent.Log("log_wanted_claimed", hunter?.GetName(), b.Target?.GetName() ?? "?", b.Held);
            DebugHelper.WriteLine($"WantedEvent: {hunter?.GetName()} claims {b.Held} for {b.Target?.GetName()}");
            if (b.Owed > 0 && hunter != null)
                Settle(b, hunter);
        }

        /// <summary>
        /// The poster of a personal bounty pays the rest to the killer. The player as the poster is asked (pay / refuse); an
        /// NPC pays when it can, unless its bad nature refuses (REFUSE_BAD). Unpaid: Default.
        /// </summary>
        public void Settle(Bounty b, WorldUnitBase hunter, double roll = -1)
        {
            var poster = b.Poster;
            var owed = b.Owed;
            if (!Alive(poster))
            {
                TaoistLogEvent.Log("log_wanted_poster_gone", b.Target?.GetName() ?? "?", owed);
                return;
            }
            if (poster.IsPlayer())
            {
                if (!CanAsk())
                {
                    if (Player.GetUnitMoney() >= owed) PayRest(b, hunter);
                    else Default(b, hunter);
                    return;
                }
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_owe"), hunter.GetName(), b.Target?.GetName() ?? "?", owed),
                    new List<string> { string.Format(GameTool.LS("wanted_owe_pay"), owed), GameTool.LS("wanted_owe_refuse") },
                    x => { if (x.id % 10 == 0 && Player.GetUnitMoney() >= owed) PayRest(b, hunter); else Default(b, hunter); }, hunter, Player);
                return;
            }
            if (roll < 0) roll = CommonTool.Random(0f, 1f);
            var refuses = ClanElderEvent.BadNature(poster) && roll < REFUSE_BAD;
            if (!refuses && poster.GetUnitMoney() >= owed)
            {
                PayRest(b, hunter);
                return;
            }
            if (hunter.IsPlayer() && CanAsk())
                AskDefaulted(b);
            else
                Default(b, hunter);
        }

        /// <summary>The poster pays the rest to the killer.</summary>
        public static void PayRest(Bounty b, WorldUnitBase hunter)
        {
            var poster = b.Poster;
            poster.AddUnitMoney(-b.Owed);
            hunter.AddUnitMoney(b.Owed);
            TaoistLogEvent.Log("log_wanted_rest_paid", poster.GetName(), hunter.GetName(), b.Owed);
        }

        /// <summary>The poster did not pay the rest: the killer hates it, the town master posts a bounty on it (the debt as the reward, from the budget).</summary>
        public void Default(Bounty b, WorldUnitBase hunter)
        {
            var poster = b.Poster;
            var town = b.Town;
            if (!Alive(poster)) return;
            if (hunter != null && !hunter.IsPlayer())
                hunter.data.unitData.relationData.AddHate(poster.GetUnitId(), 100);
            TaoistLogEvent.Log("log_wanted_defaulted", poster.GetName(), hunter?.GetName() ?? "?", b.Owed, town?.name);
            var master = town == null ? null : MapBuildPropertyEvent.GetTownMaster(town);
            if (master == null || master.IsPlayer() || master.GetUnitId() == poster.GetUnitId())
                return;
            var reward = Math.Max(MinReward(poster), b.Owed);
            reward = (int)Math.Min(reward, Math.Max(MinReward(poster), MapBuildPropertyEvent.GetBuildProperty(town)));
            Post(town, master, poster, reward);
        }

        /// <summary>An NPC poster does not pay the player the rest: report it to the town master, collect it by force, or forgive.</summary>
        public void AskDefaulted(Bounty b)
        {
            var poster = b.Poster;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_unpaid"), poster.GetName(), b.Target?.GetName() ?? "?", b.Owed, b.Town?.name),
                new List<string> { GameTool.LS("wanted_unpaid_o1"), GameTool.LS("wanted_unpaid_o2"), GameTool.LS("wanted_unpaid_o3") },
                x => OnDefaulted(b, x.id % 10), poster, Player);
        }

        /// <summary>0: report to the town master (Default); 1: collect by force (a fight with the poster); 2: forgive (+intimacy).</summary>
        public void OnDefaulted(Bounty b, int opt)
        {
            var poster = b.Poster;
            if (!Alive(poster)) return;
            if (opt == 0)
            {
                Default(b, Player);
                InfoDialog.Msg(GameTool.LS("wanted_title"), string.Format(GameTool.LS("wanted_unpaid_reported"), poster.GetName(), b.Town?.name));
            }
            else if (opt == 1 && !GameHelper.IsInBattlle())
            {
                DebtBattle = (poster.GetUnitId(), b.Owed, b.TownId);
                poster.data.unitData.relationData.AddHate(Player.GetUnitId(), 100);
                poster.SetUnitPos(Player.GetUnitPos());
                g.world.battle.IntoBattle(poster, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
                {
                    npcUnit = poster,
                    isRealBattle = true,
                    npcWinNotKillPlayerUnit = true,
                    npcWinInsultPlayerUnit = false,
                });
            }
            else
            {
                FamilyEvent.ChangeIntim(poster.data.unitData.relationData, Player.GetUnitId(), 50);
                TaoistLogEvent.Log("log_wanted_forgiven", poster.GetName(), b.Owed);
            }
        }

        // ------------------------------------------------------------------ monthly / yearly

        /// <summary>Expired/dead targets refunded; hunters go after the targets.</summary>
        public override void OnMonthly()
        {
            base.OnMonthly();
            if (Disabled)
                return;
            var cur = GameHelper.GetGameTotalMonth();
            foreach (var b in Bounties.ToArray())
            {
                var target = b.Target;
                if (cur - b.PostedMonth >= EXPIRE_MONTHS)
                    Refund(b, "log_wanted_expired");
                else if (target == null || target.isDie)
                    Refund(b, "log_wanted_dead");
                else if (b.OnPlayer && SeclusionEvent.IsSecluded)
                    continue; // nobody finds the player in seclusion
                else
                    HuntMonth(b, target);
            }
        }

        /// <summary>
        /// A month of a bounty: its tracker moves on the trail (Pursuit); then a hunter near the target who wants it dead
        /// may go after it (the chance x2 in a town, x3 outside, x1.5 spotted). In a town / sect the hunter only attacks
        /// when it dares (Pursuit.Dares), else it waits for the target to leave (spotted).
        /// </summary>
        public void HuntMonth(Bounty b, WorldUnitBase target)
        {
            try { TrackMonth(b, target); }
            finally { var p = target.GetUnitPos(); b.LastX = p.x; b.LastY = p.y; b.HasLast = true; }
            var hunter = FindHunter(b);
            if (hunter == null)
                return;
            var inTown = Pursuit.InTown(target);
            var baseChance = ModLib.Mod.ModMaster.ChanceOver(HuntChance(b), ModLib.Mod.ModMaster.MonthsPassed) / 100.0;
            if (CommonTool.Random(0f, 1f) >= Pursuit.Chance(baseChance, inTown, b.Spotted))
                return;
            if (inTown && !Pursuit.DaresInTown(target, new List<WorldUnitBase> { hunter }))
            {
                if (!b.Spotted && (b.OnPlayer || b.PosterId == Player.GetUnitId()))
                    TaoistLogEvent.Log(b.OnPlayer ? "log_hunt_spotted_player" : "log_hunt_waits", hunter.GetName(), target.GetMapBuild<MapBuildBase>()?.name ?? "-", target.GetName());
                b.Spotted = true;
                return;
            }
            b.Spotted = false;
            Hunt(b, hunter);
        }

        /// <summary>The bounty hunter on the trail: the one of the bounty while it lives and wants the target dead, else a new one within TRACKER_RANGE.</summary>
        public static WorldUnitBase Tracker(Bounty b)
        {
            var target = b.Target;
            if (target == null) return null;
            var t = b.TrackerId == null ? null : Unit(b.TrackerId);
            if (Alive(t) && !t.IsPlayer() && ClanEvent.WillingToHunt(t, target, HUNTER_WILLING_INTIM)) return t;
            t = FindHunter(b, TRACKER_RANGE);
            b.TrackerId = t?.GetUnitId();
            return t;
        }

        /// <summary>A month of the tracker of a bounty: it moves toward where the target was last month (spotted: where it is).</summary>
        public static bool TrackMonth(Bounty b, WorldUnitBase target)
        {
            if (!b.HasLast && !b.Spotted) return false;
            var t = Tracker(b);
            if (t == null || (target.IsPlayer() && !NpcConcealEvent.Finds(t))) return false;
            return Pursuit.Track(t, target, new Vector2Int(b.LastX, b.LastY), b.Spotted, () => CommonTool.Random(0f, 1f));
        }

        /// <summary>A bounty hunter: an NPC near the target (HUNTER_RANGE) willing to go after it (not its kin, intimacy under HUNTER_WILLING_INTIM), not in its team, the weakest at least as strong as the target (else the strongest around). Null: nobody around.</summary>
        public static WorldUnitBase FindHunter(Bounty b, int range = -1)
        {
            if (range < 0) range = HUNTER_RANGE;
            var target = b.Target;
            if (target == null) return null;
            var pos = target.GetUnitPos();
            var team = HirePeopleEvent.GetTeamDetailData(target).Item2.Select(x => x.GetUnitId()).ToList();
            var pool = (ModMain.Store?.WUnits ?? new WorldUnitBase[0])
                .Where(x => x != null && !x.isDie && !x.IsPlayer() && x.GetUnitId() != target.GetUnitId() && x.GetUnitId() != b.PosterId && !team.Contains(x.GetUnitId())
                    && x.GetUnitPos().CalRange(pos) <= range)
                .Where(x => ClanEvent.WillingToHunt(x, target, HUNTER_WILLING_INTIM))
                .ToList();
            return pool.Where(x => x.GetGradeLvl() >= target.GetGradeLvl()).OrderBy(x => x.GetGradeLvl()).ThenBy(x => CommonTool.Random(0, 1000)).FirstOrDefault()
                ?? pool.OrderByDescending(x => x.GetGradeLvl()).FirstOrDefault();
        }

        /// <summary>
        /// A hunter goes after the target (roll 0..100 decides an NPC fight, deathRoll 0..100 the death of the loser; below 0: random).
        /// Won: the target dies with DeathOf(TARGET_DEATH) (the hunter claims), else it escapes hurt. Lost: the hunter dies with
        /// DeathOf(HUNTER_DEATH), else it is hurt; the target hates it.
        /// </summary>
        public void Hunt(Bounty b, WorldUnitBase hunter = null, float roll = -1f, float deathRoll = -1f)
        {
            hunter = hunter ?? FindHunter(b);
            var target = b.Target;
            if (hunter == null || target == null)
                return;
            b.Attempts++;
            if (b.OnPlayer)
            {
                Ambush(b, hunter);
                return;
            }
            var hp = (double)UnitPowerCalHelper.CalWUnitBattlePower(hunter);
            var tp = (double)UnitPowerCalHelper.CalWUnitBattlePower(target);
            var winChance = 100.0 * ClanEvent.WinChance(hp, tp);
            if (roll < 0f) roll = CommonTool.Random(0f, 100f);
            if (deathRoll < 0f) deathRoll = CommonTool.Random(0f, 100f);
            if (roll < winChance)
            {
                if (deathRoll < 100.0 * DeathOf(TARGET_DEATH, hp, tp))
                {
                    target.Die();
                    if (b.PosterId == Player.GetUnitId())
                        InfoDialog.Msg(GameTool.LS("wanted_title"), string.Format(GameTool.LS("wanted_done"), hunter.GetName(), target.GetName(), b.Reward));
                    Claim(b, hunter);
                }
                else
                {
                    ClanEvent.Hurt(target);
                    TaoistLogEvent.Log("log_wanted_wounded", hunter.GetName(), target.GetName());
                }
            }
            else
            {
                target.data.unitData.relationData.AddHate(hunter.GetUnitId(), 100);
                if (deathRoll < 100.0 * DeathOf(HUNTER_DEATH, tp, hp))
                {
                    hunter.Die();
                    TaoistLogEvent.Log("log_wanted_hunter_died", hunter.GetName(), target.GetName());
                }
                else
                {
                    ClanEvent.Hurt(hunter);
                    TaoistLogEvent.Log("log_wanted_failed", hunter.GetName(), target.GetName());
                }
            }
        }

        /// <summary>A hunter finds the player: fight, or pay 1.5 x the reward to the town to clear the name.</summary>
        public void Ambush(Bounty b, WorldUnitBase hunter)
        {
            if (!CanAsk())
                return;
            // the player's concealment (NpcConcealEvent): the hunter may not find him; the talismans keep hunters away
            if (!NpcConcealEvent.Finds(hunter) || CommonTool.Random(0f, 1f) >= NpcConcealEvent.TalismanHunters(NpcConcealEvent.ActiveTalisman))
            {
                TaoistLogEvent.Log("log_conceal_hunter_lost", hunter.GetName());
                return;
            }
            // the spirit sense feels the hunter coming: the player slips away
            if (SpiritSenseEvent.SenseAmbush(hunter))
                return;
            var price = ClearNamePrice(b);
            hunter.SetUnitPos(Player.GetUnitPos());
            TaoistLogEvent.Log("log_wanted_ambush", hunter.GetName(), b.Town?.name);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_ambush"), b.Town?.name, b.Reward), new List<string>
            {
                GameTool.LS("wanted_ambush_o1"), string.Format(GameTool.LS("wanted_ambush_o2"), price),
            }, x => OnAmbushChoice(b, hunter, x.id % 10), hunter, Player);
        }

        public static int ClearNamePrice(Bounty b) => (int)Math.Ceiling(b.Reward * CLEAR_NAME_RATE);

        /// <summary>0: fight the hunter; 1: clear the name (pay the town; the bounty is cancelled and refunded).</summary>
        public void OnAmbushChoice(Bounty b, WorldUnitBase hunter, int opt)
        {
            var price = ClearNamePrice(b);
            if (opt == 1 && Player.GetUnitMoney() >= price)
            {
                Player.AddUnitMoney(-price);
                var town = b.Town;
                if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, price);
                Refund(b, "log_wanted_cleared");
                return;
            }
            HuntBattleBountyId = b.Id;
            g.world.battle.IntoBattle(hunter, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = hunter });
        }

        /// <summary>
        /// Battle ended. The ambush: the player lost -> the hunter takes the reward (the bounty is done). The debt: the player won
        /// -> takes what the defaulter owes (as far as it has).
        /// </summary>
        public override void OnBattleEndHandler(BattleEndHandler e)
        {
            base.OnBattleEndHandler(e);
            if (DebtBattle != null)
            {
                var d = DebtBattle.Value;
                DebtBattle = null;
                var poster = Unit(d.posterId);
                if (e.isWin && poster != null)
                {
                    var take = (int)Math.Min(d.owed, Math.Max(0, poster.GetUnitMoney()));
                    poster.AddUnitMoney(-take);
                    Player.AddUnitMoney(take);
                    TaoistLogEvent.Log("log_wanted_collected", poster.GetName(), take);
                    InfoDialog.Msg(GameTool.LS("wanted_title"), string.Format(GameTool.LS("wanted_collected"), poster.GetName(), take, d.owed));
                }
                else if (!e.isWin)
                    InfoDialog.Msg(GameTool.LS("wanted_title"), string.Format(GameTool.LS("wanted_collect_failed"), poster?.GetName() ?? "?"));
            }
            if (HuntBattleBountyId == null)
                return;
            var b = Bounties.FirstOrDefault(x => x.Id == HuntBattleBountyId);
            HuntBattleBountyId = null;
            if (b != null && !e.isWin)
                Claim(b, ModBattleEvent.SceneBattle != null ? g.world.unit.GetUnit(ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(x => x.IsWorldUnit() && !x.IsPlayer())) : null);
        }

        /// <summary>The player kills a wanted unit in a battle: the reward is paid.</summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            if (Disabled || e?.unit == null || !e.unit.IsWorldUnit())
                return;
            var killer = e.hitData?.attackUnit?.GetWorldUnit();
            if (killer == null || !killer.IsPlayer())
                return;
            var dead = e.unit.GetWorldUnit();
            foreach (var b in On(dead))
            {
                if (b.PosterId == Player.GetUnitId()) { Refund(b, "log_wanted_dead"); continue; } // the player's own bounty: nothing to pay itself
                TaoistLogEvent.Log("log_wanted_player_claimed", dead.GetName(), b.Reward, b.Town?.name);
                Claim(b, Player);
            }
        }

        /// <summary>
        /// Yearly: NPC town masters post bounties on a unit they hate (the player included) from the budget; other NPCs
        /// (NPC_PERSONAL_RATE) from their purse in their town.
        /// </summary>
        public override void OnYearly()
        {
            base.OnYearly();
            if (Disabled)
                return;
            foreach (var town in ModMain.Store?.Towns ?? new MapBuildTown[0])
            {
                var master = town == null ? null : MapBuildPropertyEvent.GetTownMaster(town);
                if (master == null || master.IsPlayer() || !CommonTool.Random(0f, 100f).IsBetween(0f, ModLib.Mod.ModMaster.ChanceOver(NPC_POST_RATE, ModLib.Mod.ModMaster.YearsPassed)))
                    continue;
                var hated = MostHated(master);
                if (hated == null)
                    continue;
                var reward = Math.Max(MinReward(hated), (int)Math.Min(int.MaxValue, MapBuildPropertyEvent.GetBuildProperty(town) / 10));
                Post(town, master, hated, reward);
            }
            var rate = ModLib.Mod.ModMaster.ChanceOver(NPC_PERSONAL_RATE, ModLib.Mod.ModMaster.YearsPassed);
            foreach (var npc in (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).ToArray())
            {
                if (!Alive(npc) || npc.IsPlayer() || !CommonTool.Random(0f, 100f).IsBetween(0f, rate))
                    continue;
                try { PostPersonal(npc); } catch (Exception ex) { DebugHelper.WriteLine($"WantedEvent.PostPersonal {npc.GetName()}: {ex}"); }
            }
        }

        /// <summary>The unit a unit hates most (intimacy -NPC_POST_HATE or less), null when none.</summary>
        public static WorldUnitBase MostHated(WorldUnitBase u) =>
            u.data.unitData.relationData.GetAllRelation().ToArray()
                .Select(Unit).Where(x => x != null && !x.isDie && x.GetUnitId() != u.GetUnitId() && u.data.unitData.relationData.GetIntim(x) <= -NPC_POST_HATE)
                .OrderBy(x => u.data.unitData.relationData.GetIntim(x)).FirstOrDefault();

        /// <summary>An NPC posts from its purse on the unit it hates most, in its town: a reward it can afford (a third of what its money covers), at least the minimum.</summary>
        public bool PostPersonal(WorldUnitBase npc)
        {
            var hated = MostHated(npc);
            var town = TownOf(npc);
            if (hated == null || town == null || IsTownFunded(town, npc)) return false;
            var affordable = (int)Math.Min(int.MaxValue / 2, npc.GetUnitMoney() / (DEPOSIT_RATE + FEE_RATE));
            var reward = Math.Max(MinReward(hated), affordable / 3);
            return PersonalCost(reward) <= npc.GetUnitMoney() && Post(town, npc, hated, reward, true) == null;
        }

        // ------------------------------------------------------------------ UI

        /// <summary>NPC info: "Post a bounty". Bounty board: "Wanted list", "Post a bounty" (the cultivators the player knows).</summary>
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (Disabled)
                return;
            if (e.uiType.uiName == UIType.NPCInfo.uiName && IsOpenWantedList)
            {
                ShowBountyInfo(e.ui);
            }
            else if (e.uiType.uiName == UIType.NPCInfo.uiName && !RealMarketEvent3.IsOpenMarket && !RealMarketEvent3.IsOpenMySellingList && !HirePeopleEvent.isShowHirePeopleUI)
            {
                var cover = new UICover<UINPCInfo>(e.ui);
                if (cover.UI.unit != null && !cover.UI.unit.IsPlayer())
                    NpcInfoBar.Button(cover, () => OpenPost(cover.UI.unit), GameTool.LS("wanted_post"), () => CanPost(cover.UI.unit));
            }
            else if (e.uiType.uiName == UIType.TownBounty.uiName)
            {
                var cover = new UICover<UITownBounty>(e.ui);
                cover.AddButton(cover.LastCol - 6, cover.FirstRow + 5, () => OpenList(), GameTool.LS("wanted_list")).Size(200, 40);
                cover.AddButton(cover.LastCol - 6, cover.FirstRow + 7, () => OpenPostList(), GameTool.LS("wanted_post_list")).Size(200, 40);
            }
        }

        /// <summary>The town the player posts in (the one it stands in, else the nearest).</summary>
        public static MapBuildTown PostTown() => TownOf(Player);

        /// <summary>The player can post a bounty on the target in its town: the target alive, not already posted there, the
        /// minimum reward affordable (the budget of its own town, else the deposit and the fee from its purse).</summary>
        public bool CanPost(WorldUnitBase target)
        {
            var town = PostTown();
            if (Disabled || town == null || target == null || target.isDie || target.IsPlayer()) return false;
            if (Bounties.Any(x => x.TownId == town.buildData.id && x.TargetId == target.GetUnitId())) return false;
            var min = MinReward(target);
            return IsTownFunded(town, Player) ? MapBuildPropertyEvent.GetBuildProperty(town) >= min : Player.GetUnitMoney() >= PersonalCost(min);
        }

        /// <summary>Post window: the town, the reward (the budget of the player's town, else what its purse covers), post.</summary>
        public void OpenPost(WorldUnitBase target)
        {
            var town = PostTown();
            if (town == null || target == null)
                return;
            var funded = IsTownFunded(town, Player);
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("wanted_title"));
                var row = ui.FirstRow + 2;
                var min = MinReward(target);
                var cap = funded ? MapBuildPropertyEvent.GetBuildProperty(town) : (long)(Player.GetUnitMoney() / (DEPOSIT_RATE + FEE_RATE));
                var max = (int)Math.Min(int.MaxValue / 2, Math.Max(min, cap));
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("wanted_post_desc"), target.GetName(), target.GetGradeLvl(), town.name)).Format(null, 16);
                ui.AddText(ui.MidCol, row++, funded
                    ? string.Format(GameTool.LS("wanted_post_budget"), MapBuildPropertyEvent.GetBuildProperty(town), min)
                    : string.Format(GameTool.LS("wanted_post_purse"), Player.GetUnitMoney(), min)).Format(null, 14);
                row++;
                var reward = ui.AddCompositeSlider(ui.MidCol - 3, row++, GameTool.LS("wanted_reward"), min, max, min, "{0}");
                reward.Postfix.SetWork(new UIItemWork { Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>(x => new object[] { reward.MainComponent.Get().Parse<int>() }) });
                foreach (var line in InfoDialog.Wrap(funded ? GameTool.LS("wanted_post_rule")
                    : string.Format(GameTool.LS("wanted_post_rule_personal"), DEPOSIT_RATE * 100, FEE_RATE * 100), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(null, 13);
                ui.IsAutoUpdate = true;
                row++;
                ui.AddButton(ui.MidCol, row, () =>
                {
                    var err = Post(town, Player, target, reward.MainComponent.Get().Parse<int>(), !funded);
                    InfoDialog.Msg(GameTool.LS("wanted_title"), err == null ? string.Format(GameTool.LS("wanted_posted"), target.GetName()) : GameTool.LS(err));
                    if (err == null) TaoistWindows.CloseMine(true);
                }, GameTool.LS("wanted_post")).Size(200, 40);
            });
        }

        /// <summary>
        /// Who the player may post a bounty on from the bounty board: the cultivators it knows - its relations (GetAllRelation
        /// of the game: family, master, spouse...), the ones it has an intimacy with, the ones it greeted (hidden NPC info) -
        /// whose face and name it knows (NpcConcealEvent.KnowsFaceAndName), the most hated first.
        /// </summary>
        public static List<WorldUnitBase> PostCandidates(int max = 60)
        {
            var r = Player.data.unitData.relationData;
            var ids = new HashSet<string>(r.GetAllRelation().ToArray());
            foreach (var kv in r.intimToUnit) ids.Add(kv.Key);
            if (NpcConcealEvent.Instance != null) ids.UnionWith(NpcConcealEvent.Instance.Known);
            return ids.Select(Unit).Where(x => Alive(x) && !x.IsPlayer() && NpcConcealEvent.KnowsFaceAndName(x))
                .GroupBy(x => x.GetUnitId()).Select(x => x.First())
                .OrderBy(x => r.GetIntim(x)).Take(max).ToList();
        }

        /// <summary>The bounty board: the cultivators the player knows, face and name (NPC search); a click opens the NPC info with "Post a bounty".</summary>
        public void OpenPostList()
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = PostCandidates().ToIl2CppList();
            ui.UpdateUI();
            var cover = new UICover<UINPCSearch>(ui);
            cover.AddText(cover.MidCol, cover.FirstRow + 2, ui.units.Count == 0 ? GameTool.LS("wanted_post_none") : GameTool.LS("wanted_post_list_desc")).Format(Color.white, 18);
        }

        /// <summary>The wanted list (NPC search) is open: the NPC info shows the bounty details, first tab only.</summary>
        [JsonIgnore]
        public static bool IsOpenWantedList { get; private set; }

        /// <summary>Wanted list: portraits of the wanted units (NPC search window); a click shows the details.</summary>
        public void OpenList()
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = Bounties.Select(x => x.Target).Where(x => x != null && !x.isDie).GroupBy(x => x.GetUnitId()).Select(x => x.First()).ToIl2CppList();
            IsOpenWantedList = true; // before UpdateUI: the hidden NPC info reads it to show the names (posters)
            ui.UpdateUI();
            var cover = new UICover<UINPCSearch>(ui);
            cover.AddText(cover.MidCol, cover.FirstRow + 2, ui.units.Count == 0 ? GameTool.LS("wanted_none") : GameTool.LS("wanted_list_desc")).Format(Color.white, 18);
        }

        /// <summary>NPC info opened from the wanted list: first tab only, with the bounties on the unit.</summary>
        private void ShowBountyInfo(UIBase uiBase)
        {
            var cover = new UICover<UINPCInfo>(uiBase);
            var info = cover.UI;
            foreach (var t in new[] { info.tglTitle2, info.tglTitle3, info.tglTitle4, info.tglTitle5, info.tglTitle6, info.tglTitle7 })
                t?.gameObject.SetActive(false);
            if (info.tglTitle1 != null) info.tglTitle1.isOn = true;
            var cur = GameHelper.GetGameTotalMonth();
            // action column of the left panel (NpcInfoBar): each bounty with its details, a cancel button over the player's own ones
            NpcInfoBar.Info(cover, Color.red, GameTool.LS("wanted_title"));
            foreach (var b in On(info.unit))
            {
                var bb = b;
                var detail = string.Format(GameTool.LS("wanted_detail"), b.Reward, b.Town?.name, b.Poster?.GetName(), EXPIRE_MONTHS - (cur - b.PostedMonth));
                if (b.PosterId == Player.GetUnitId())
                    NpcInfoBar.Button(cover, () => { Refund(bb, "log_wanted_cancel"); g.ui.CloseUI(uiBase); }, GameTool.LS("other500020090"), detail);
                else NpcInfoBar.Info(cover, null, detail);
                if (b.Personal)
                    NpcInfoBar.Info(cover, Color.gray, string.Format(GameTool.LS("wanted_detail_personal"), b.Paid, b.Owed));
            }
        }

        /// <summary>Wanted list closed.</summary>
        public override void OnCloseUIStart(CloseUIStart e)
        {
            base.OnCloseUIStart(e);
            if (e.uiType.uiName == UIType.NPCSearch.uiName)
                IsOpenWantedList = false;
        }
    }
}
