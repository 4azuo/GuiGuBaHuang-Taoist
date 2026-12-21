using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The bounty hunters, part 2 (6.6.2, design docs/Taoist/11-Bounty-Hunters-Draft.md sections 3-4; rules: Helper/HunterRules.cs):
    /// - hunting parties: a bounty of 5 x the least reward or more is taken by 2-4 hunters (PartySize); all track, the ones
    ///   near the target fight with the taker, the reward is split by fame; an ambush of the player brings them into the battle;
    /// - the target strikes first: the player with a spirit sense of level 3+ or the intelligence "Who hunts me" learns who
    ///   took a bounty on it (a drama: strike first, pay the hunter to drop it, ignore); an NPC target with a sense of level
    ///   3+ strikes with StrikeChance (by power);
    /// - the hire of a famous hunter on the player's own bounty (the bounty board);
    /// - anonymous bounties (the post window; PosterName);
    /// - the intelligence "Who hunts me" (the information commission) and the stale locations (exact for 3 months).
    /// </summary>
    public partial class WantedEvent
    {
        /// <summary>The month the player bought "Who hunts me" (-1: never): it knows the takers for HUNTERS_INTEL_MONTHS.</summary>
        public int HuntersIntelMonth { get; set; } = -1;

        public class SeenRecord
        {
            public int Month { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
            public string Place { get; set; }
        }
        /// <summary>The locations bought from the informants (unit id -> where and when).</summary>
        public Dictionary<string, SeenRecord> Seen { get; set; } = new Dictionary<string, SeenRecord>();

        /// <summary>Running battle: the player strikes first at the hunter of a bounty on it (bounty id, hunter id).</summary>
        [JsonIgnore] public static (string bountyId, string hunterId)? StrikeBattle { get; set; }
        /// <summary>The party members to bring into the ambush battle once it has started.</summary>
        [JsonIgnore] public static List<string> PendingJoin { get; } = new List<string>();
        [JsonIgnore] public static bool IsOpenHireList { get; private set; }
        [JsonIgnore] public static Bounty HireBounty { get; private set; }

        // ------------------------------------------------------------------ anonymous

        /// <summary>The poster's name as shown: "an anonymous poster" unless it is the player's own bounty.</summary>
        public static string PosterName(Bounty b) =>
            b == null ? "?" : b.Anonymous && b.PosterId != Player?.GetUnitId() ? GameTool.LS("wanted_anonymous") : b.Poster?.GetName() ?? "?";

        // ------------------------------------------------------------------ parties

        /// <summary>The other hunters of the party alive and still willing (the others leave it).</summary>
        public static List<WorldUnitBase> PartyOf(Bounty b)
        {
            if (b?.Party == null || b.Party.Count == 0) return new List<WorldUnitBase>();
            var target = b.Target;
            var rs = new List<WorldUnitBase>();
            foreach (var id in b.Party.ToList())
            {
                var u = Unit(id);
                if (Alive(u) && !u.IsPlayer() && id != b.TrackerId && target != null && ClanEvent.WillingToHunt(u, target, HUNTER_WILLING_INTIM)) rs.Add(u);
                else b.Party.Remove(id);
            }
            return rs;
        }

        /// <summary>A big bounty just taken: the next willing ones of the pool join the taker up to PartySize (drawn by TakerWeight).</summary>
        public static void FillParty(Bounty b, List<WorldUnitBase> pool, WorldUnitBase taker)
        {
            if (b == null || taker == null) return;
            var size = HunterRules.PartySize(b.Reward, MinReward(b.Target));
            var have = PartyOf(b).Count + 1;
            var left = pool.Where(x => x.GetUnitId() != taker.GetUnitId() && !b.Party.Contains(x.GetUnitId())).ToList();
            while (have < size && left.Count > 0)
            {
                var total = left.Sum(TakerWeight);
                var roll = CommonTool.Random(0, total);
                var pick = left[left.Count - 1];
                foreach (var x in left) { roll -= TakerWeight(x); if (roll < 0) { pick = x; break; } }
                b.Party.Add(pick.GetUnitId());
                left.Remove(pick);
                have++;
            }
            if (have > 1 && (b.OnPlayer || b.PosterId == Player.GetUnitId()))
                TaoistLogEvent.Log("log_hunter_party", NpcConcealEvent.NameOf(taker), have, b.Target?.GetName() ?? "?");
        }

        /// <summary>The party members near the target (HUNTER_RANGE), the taker apart.</summary>
        public static List<WorldUnitBase> NearParty(Bounty b, WorldUnitBase hunter, WorldUnitBase target) =>
            target == null ? new List<WorldUnitBase>() :
            PartyOf(b).Where(x => x.GetUnitId() != hunter?.GetUnitId() && x.GetUnitPos().CalRange(target.GetUnitPos()) <= HUNTER_RANGE).ToList();

        /// <summary>The ambush of the player: the party members near it join the battle once it starts.</summary>
        public static void QueuePartyJoin(Bounty b, WorldUnitBase hunter)
        {
            PendingJoin.Clear();
            PendingJoin.AddRange(NearParty(b, hunter, Player).Select(x => x.GetUnitId()));
        }

        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.Ignore, IsInBattle = HandleEnum.True)]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if ((PendingJoin.Count == 0 && PendingAllies.Count == 0 && PendingEdges.Count == 0) || ModBattleEvent.SceneBattle?.battleMap == null || !ModBattleEvent.SceneBattle.battleMap.isStartBattle) return;
            ApplyEdges();
            var units = PendingJoin.Select(Unit).Where(Alive).ToArray();
            PendingJoin.Clear();
            if (units.Length > 0)
            {
                BattleEvent.NPCJoin(UnitType.Monst, units);
                TaoistLogEvent.Log("log_hunter_party_joins", string.Join(", ", units.Select(x => x.GetName())));
            }
            // the companion the player defends fights at its side
            var allies = PendingAllies.Select(Unit).Where(Alive).ToArray();
            PendingAllies.Clear();
            if (allies.Length > 0) BattleEvent.NPCJoin(UnitType.PlayerNPC, allies);
        }

        // ------------------------------------------------------------------ the initiative and the surprise in a battle

        /// <summary>Battle effects of the mod (hunt_battleEffect.json, game effect 3001: a stat in %, 15 s, shown by the game's effect icons).</summary>
        public const int EDGE_INITIATIVE = 903151130, EDGE_OFF_GUARD = 903151131, EDGE_AMBUSHED = 903151132, EDGE_AMBUSHER = 903151133;

        /// <summary>The effects to put once the battle started (unit id, effect id).</summary>
        [JsonIgnore] public static List<(string unitId, int effectId)> PendingEdges { get; } = new List<(string, int)>();
        /// <summary>Tests: the effects put in the last battle (unit id, effect id).</summary>
        [JsonIgnore] public static List<(string unitId, int effectId)> AppliedEdges { get; } = new List<(string, int)>();

        public static void QueueEdge(WorldUnitBase u, int effectId)
        {
            if (u == null) return;
            if (PendingEdges.Count == 0) AppliedEdges.Clear();
            PendingEdges.Add((u.GetUnitId(), effectId));
        }

        /// <summary>Puts the queued effects on their battle units (a unit not in the battle: dropped).</summary>
        public static void ApplyEdges()
        {
            foreach (var (id, eid) in PendingEdges.ToList())
            {
                try
                {
                    var cunit = Unit(id).GetBattleUnit();
                    if (cunit == null || cunit.isDie) continue;
                    cunit.AddEffect(eid, cunit, new SkillCreateData
                    {
                        mainSkillID = eid,
                        valueData = new BattleSkillValueData { grade = cunit.data.grade.value, level = 1, data = new BattleSkillValueData.Data { unitCtrlBase = cunit } },
                    });
                    AppliedEdges.Add((id, eid));
                }
                catch (Exception ex) { DebugHelper.WriteLine($"WantedEvent edge {eid}: {ex.Message}"); }
            }
            PendingEdges.Clear();
        }

        // ------------------------------------------------------------------ teams

        /// <summary>A unit travels with the player (the player's team, or the team the player is in).</summary>
        public static bool WithPlayer(WorldUnitBase u)
        {
            if (u == null || u.IsPlayer() || HirePeopleEvent.Instance == null) return false;
            try
            {
                var t = HirePeopleEvent.GetTeamDetailData(Player);
                var id = u.GetUnitId();
                return t != null && (t.Item1?.GetUnitId() == id || (t.Item2 ?? new WorldUnitBase[0]).Any(x => x != null && x.GetUnitId() == id));
            }
            catch { return false; }
        }

        /// <summary>The members of a unit's team (the master included) near it (HUNTER_RANGE), the unit and the player apart.</summary>
        public static List<WorldUnitBase> TeamNear(WorldUnitBase u)
        {
            if (u == null || HirePeopleEvent.Instance == null) return new List<WorldUnitBase>();
            try
            {
                var t = HirePeopleEvent.GetTeamDetailData(u);
                var id = u.GetUnitId();
                return new[] { t?.Item1 }.Concat(t?.Item2 ?? new WorldUnitBase[0])
                    .Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitId() != id && x.GetUnitPos().CalRange(u.GetUnitPos()) <= HUNTER_RANGE)
                    .GroupBy(x => x.GetUnitId()).Select(x => x.First()).ToList();
            }
            catch { return new List<WorldUnitBase>(); }
        }

        /// <summary>Favour a companion left alone loses (it also leaves the player's team).</summary>
        public const int STAND_ASIDE_INTIM = -300;

        /// <summary>Running battle: the player defends a wanted companion (bounty id, hunter id, companion id).</summary>
        [JsonIgnore] public static (string bountyId, string hunterId, string mateId)? MateBattle { get; set; }
        [JsonIgnore] public static List<string> PendingAllies { get; } = new List<string>();

        /// <summary>A hunter comes for a companion of the player: fight together, pay the town to clear its name, or stand aside.</summary>
        public void AmbushTeammate(Bounty b, WorldUnitBase hunter)
        {
            var mate = b.Target;
            hunter.SetUnitPos(Player.GetUnitPos());
            TaoistLogEvent.Log("log_hunter_mate_ambush", hunter.GetName(), mate.GetName());
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_mate_ambush"), NpcConcealEvent.NameOf(hunter), mate.GetName(), b.Town?.name, b.Reward),
                new List<string> { GameTool.LS("wanted_mate_o1"), string.Format(GameTool.LS("wanted_mate_o2"), ClearNamePrice(b)), GameTool.LS("wanted_mate_o3") },
                x => OnMateChoice(b, hunter, x.id % 10), hunter, Player);
        }

        /// <summary>0: a real battle (the companion and the hunter's party join; lost: the companion is taken); 1: pay; 2: stand aside (the companion fights alone, it resents it).</summary>
        public void OnMateChoice(Bounty b, WorldUnitBase hunter, int opt)
        {
            var mate = b.Target;
            if (!Bounties.Contains(b) || !Alive(mate) || !Alive(hunter)) return;
            if (opt == 1 && Player.GetUnitMoney() >= ClearNamePrice(b))
            {
                var price = ClearNamePrice(b);
                Player.AddUnitMoney(-price);
                if (b.Town != null) MapBuildPropertyEvent.AddBuildProperty(b.Town, price);
                FamilyEvent.ChangeIntim(mate.data.unitData.relationData, Player.GetUnitId(), 100);
                Refund(b, "log_wanted_cleared");
                return;
            }
            if (opt == 0 && !GameHelper.IsInBattlle())
            {
                MateBattle = (b.Id, hunter.GetUnitId(), mate.GetUnitId());
                QueuePartyJoin(b, hunter);
                PendingAllies.Clear();
                PendingAllies.Add(mate.GetUnitId());
                g.world.battle.IntoBattle(hunter, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
                {
                    npcUnit = hunter,
                    isRealBattle = true,
                    npcWinNotKillPlayerUnit = true,
                    npcWinInsultPlayerUnit = false,
                });
                return;
            }
            // stand aside: the companion faces the hunter alone, betrayed: a deep loss of favour, it leaves the team
            FamilyEvent.ChangeIntim(mate.data.unitData.relationData, Player.GetUnitId(), STAND_ASIDE_INTIM);
            if (HirePeopleEvent.Instance != null && HirePeopleEvent.IsTeam(Player, mate)) HirePeopleEvent.Dismiss(Player, mate);
            TaoistLogEvent.Log("log_hunter_mate_alone", mate.GetName(), hunter.GetName());
            Hunt(b, hunter, -1f, -1f, true);
        }

        /// <summary>The battle for a companion ended: won, the hunter fails (fame); lost, the companion is taken (the hunter claims). True when it was that battle.</summary>
        public bool OnMateEnd(bool won)
        {
            if (MateBattle == null) return false;
            var (bid, hid, mid) = MateBattle.Value;
            MateBattle = null;
            PendingAllies.Clear();
            var b = Bounties.FirstOrDefault(x => x.Id == bid);
            var hunter = Unit(hid);
            var mate = Unit(mid);
            if (won)
            {
                if (hunter != null) OnHuntFailed(hunter, mate);
                if (mate != null) FamilyEvent.ChangeIntim(mate.data.unitData.relationData, Player.GetUnitId(), 100);
                TaoistLogEvent.Log("log_hunter_mate_saved", mate?.GetName() ?? "?", hunter?.GetName() ?? "?");
            }
            else if (b != null && Alive(mate))
            {
                mate.Die();
                Helper.RaceBridge.Killed(hunter, mate, "race_cause_bounty");
                TaoistLogEvent.Log("log_hunter_mate_taken", mate.GetName(), hunter?.GetName() ?? "?");
                Claim(b, hunter);
            }
            return true;
        }

        // ------------------------------------------------------------------ the target strikes first

        /// <summary>The player knows who takes the bounties on it: a spirit sense of level 3+, or "Who hunts me" bought this year.</summary>
        public static bool KnowsTakers() =>
            SpiritSenseEvent.Level(Player) >= HunterRules.STRIKE_SENSE
            || (Instance != null && Instance.HuntersIntelMonth >= 0 && GameHelper.GetGameTotalMonth() - Instance.HuntersIntelMonth < HunterRules.HUNTERS_INTEL_MONTHS);

        /// <summary>A bounty was just taken: the player asked when it knows, an NPC target may strike first.</summary>
        public void OnTaken(Bounty b, WorldUnitBase taker, float roll = -1f)
        {
            var target = b.Target;
            if (target == null || taker == null) return;
            if (b.OnPlayer)
            {
                if (KnowsTakers() && CanAsk()) AskStrikeFirst(b, taker);
                return;
            }
            NpcStrikesFirst(b, target, taker, roll, -1f);
        }

        /// <summary>
        /// An NPC target with a sense of level 3+ learns its taker (StrikeChance) and strikes first, by power: won, the hunter is
        /// hurt, loses fame and drops the bounty; lost, the target is hurt (and spotted). True when it struck.
        /// </summary>
        public bool NpcStrikesFirst(Bounty b, WorldUnitBase target, WorldUnitBase hunter, float roll = -1f, float fight = -1f)
        {
            var sense = SpiritSenseEvent.Level(target);
            var reads = SpiritSenseEvent.CanSenseOf(sense, NpcConceal.Realm(target.GetGradeLvl(), target.GetPhaseLvl()),
                SpiritSenseEvent.Level(hunter), NpcConceal.Realm(hunter.GetGradeLvl(), hunter.GetPhaseLvl()));
            var chance = HunterRules.StrikeChance(sense, reads, Math.Max(0, hunter.GetGradeLvl() - target.GetGradeLvl()));
            if (roll < 0) roll = Roll();
            if (roll >= chance) return false;
            // the initiative: the one who strikes first fights 1.2 x
            var tp = (double)UnitPowerCalHelper.CalWUnitBattlePower(target) * HunterRules.INITIATIVE;
            var hp = (double)UnitPowerCalHelper.CalWUnitBattlePower(hunter);
            if (fight < 0) fight = Roll();
            var tell = b.PosterId == Player.GetUnitId();
            if (fight < 100.0 * ClanEvent.WinChance(tp, hp))
            {
                ClanEvent.Hurt(hunter);
                OnHuntFailed(hunter, target);
                DropTaker(b, hunter);
                if (tell) TaoistLogEvent.Log("log_hunter_struck_first", target.GetName(), hunter.GetName());
            }
            else
            {
                ClanEvent.Hurt(target);
                b.Spotted = true;
                if (tell) TaoistLogEvent.Log("log_hunter_struck_failed", target.GetName(), hunter.GetName());
            }
            return true;
        }

        /// <summary>The taker leaves the bounty for good (the party stays; the next month another may take it).</summary>
        public static void DropTaker(Bounty b, WorldUnitBase hunter)
        {
            if (b == null || hunter == null) return;
            var id = hunter.GetUnitId();
            if (!b.Refused.Contains(id)) b.Refused.Add(id);
            b.Party.Remove(id);
            if (b.TrackerId == id) { b.TrackerId = null; b.TakenMonth = -1; }
        }

        /// <summary>The player learns who took the bounty on it: strike first, pay the hunter to drop it, or ignore.</summary>
        public void AskStrikeFirst(Bounty b, WorldUnitBase hunter)
        {
            var pay = HunterRules.DropPrice(b.Reward);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_strike"), NpcConcealEvent.NameOf(hunter), RankName(RankOf(hunter)), b.Town?.name, b.Reward,
                    PartyOf(b).Count + 1),
                new List<string> { GameTool.LS("wanted_strike_o1"), string.Format(GameTool.LS("wanted_strike_o2"), pay), GameTool.LS("wanted_strike_o3") },
                x => OnStrikeChoice(b, hunter, x.id % 10), hunter, Player);
        }

        /// <summary>0: a real battle with the hunter (not to the death); 1: pay it 1.2 x the reward to drop the bounty; 2: ignore.</summary>
        public void OnStrikeChoice(Bounty b, WorldUnitBase hunter, int opt)
        {
            if (!Bounties.Contains(b) || !Alive(hunter)) return;
            if (opt == 1)
            {
                var pay = HunterRules.DropPrice(b.Reward);
                if (Player.GetUnitMoney() < pay) { InfoDialog.Msg(GameTool.LS("wanted_title"), GameTool.LS("enc_nomoney")); return; }
                Player.AddUnitMoney((int)-Math.Min(int.MaxValue, pay));
                hunter.AddUnitMoney((int)Math.Min(int.MaxValue, pay));
                DropTaker(b, hunter);
                TaoistLogEvent.Log("log_hunter_paid_off", hunter.GetName(), pay);
                return;
            }
            if (opt != 0 || GameHelper.IsInBattlle()) return;
            StrikeBattle = (b.Id, hunter.GetUnitId());
            // the initiative: the player ATK +20 %, the hunter caught off guard DEF -20 % (15 s, the game's effect icons)
            QueueEdge(Player, EDGE_INITIATIVE);
            QueueEdge(hunter, EDGE_OFF_GUARD);
            hunter.SetUnitPos(Player.GetUnitPos());
            g.world.battle.IntoBattle(hunter, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
            {
                npcUnit = hunter,
                isRealBattle = true,
                npcWinNotKillPlayerUnit = true,
                npcWinInsultPlayerUnit = false,
            });
        }

        /// <summary>The battle of the player striking first ended: won, the hunter loses fame and drops the bounty. True when it was that battle.</summary>
        public bool OnStrikeEnd(bool won)
        {
            if (StrikeBattle == null) return false;
            var (bid, hid) = StrikeBattle.Value;
            StrikeBattle = null;
            var b = Bounties.FirstOrDefault(x => x.Id == bid);
            var hunter = Unit(hid);
            if (won)
            {
                if (hunter != null) OnHuntFailed(hunter, Player);
                if (b != null && hunter != null) DropTaker(b, hunter);
                TaoistLogEvent.Log("log_hunter_you_struck", hunter?.GetName() ?? "?");
            }
            else TaoistLogEvent.Log("log_hunter_you_struck_lost", hunter?.GetName() ?? "?");
            return true;
        }

        // ------------------------------------------------------------------ the hire of a hunter

        /// <summary>The player's own open bounties (nobody took them yet).</summary>
        public List<Bounty> HireableBounties() =>
            Bounties.Where(x => x.PosterId == Player.GetUnitId() && !x.Taken && Alive(x.Target)).ToList();

        /// <summary>A hunter can be commissioned directly on a bounty: alive, not the target, willing, not refused, not of the player's team.</summary>
        public static bool CanHireFor(Bounty b, WorldUnitBase h) =>
            b != null && Alive(h) && !h.IsPlayer() && h.GetUnitId() != b.TargetId && !b.Refused.Contains(h.GetUnitId()) && !WithPlayer(h)
            && b.Target != null && ClanEvent.WillingToHunt(h, b.Target, HUNTER_WILLING_INTIM);

        /// <summary>The player commissions a hunter met anywhere (NPC info): one of its open bounties (asked when several), the fee by rank.</summary>
        public void Commission(WorldUnitBase h)
        {
            var list = HireableBounties().Where(x => CanHireFor(x, h)).Take(9).ToList();
            if (list.Count == 0) return;
            void Ask(Bounty b) => DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_commission"), b.Target?.GetName() ?? "?", b.Reward, HirePriceOf(b, h), RankName(RankOf(h))),
                new List<string> { string.Format(GameTool.LS("wanted_hire_btn"), HirePriceOf(b, h)), GameTool.LS("wanted_strike_o3") },
                x => { if (x.id % 10 == 0) Hire(b, h); }, h, Player);
            if (list.Count == 1) { Ask(list[0]); return; }
            DramaHelper.OpenDrama1(GameTool.LS("wanted_hire_which"),
                list.Select(x => string.Format(GameTool.LS("wanted_hire_bounty"), x.Target?.GetName() ?? "?", x.Reward)).ToList(),
                x => { var i = x.id % 10; if (i < list.Count) Ask(list[i]); }, h, Player);
        }

        /// <summary>The 10 most famous hunters of the town's area willing to hunt the target (not refused, not the poster's team).</summary>
        public static List<WorldUnitBase> HireCandidates(Bounty b, int max = 10)
        {
            var target = b?.Target;
            var area = b?.Town?.gridData.areaBaseID ?? -1;
            if (target == null || Instance == null) return new List<WorldUnitBase>();
            return Instance.HunterFame.Where(x => x.Value > 0).OrderByDescending(x => x.Value).Select(x => Unit(x.Key))
                .Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitId() != b.TargetId && !b.Refused.Contains(x.GetUnitId())
                    && !HirePeopleEvent.IsTeam(Player, x) && AreaOf(x) == area && ClanEvent.WillingToHunt(x, target, HUNTER_WILLING_INTIM))
                .Take(max).ToList();
        }

        private static int AreaOf(WorldUnitBase u)
        {
            try { return g.data.grid.GetGridData(u.GetUnitPos())?.areaBaseID ?? -1; } catch { return -1; }
        }

        public static long HirePriceOf(Bounty b, WorldUnitBase hunter) => HunterRules.HirePrice(b.Reward, RankOf(hunter));

        /// <summary>"Hire a hunter" on the bounty board: one of the player's open bounties (asked when several), then the hunters.</summary>
        public void OpenHire()
        {
            var list = HireableBounties();
            if (list.Count == 0) { InfoDialog.Msg(GameTool.LS("wanted_title"), GameTool.LS("wanted_hire_none")); return; }
            if (list.Count == 1) { OpenHireList(list[0]); return; }
            var shown = list.Take(9).ToList();
            DramaHelper.OpenDrama1(GameTool.LS("wanted_hire_which"),
                shown.Select(x => string.Format(GameTool.LS("wanted_hire_bounty"), x.Target?.GetName() ?? "?", x.Reward)).ToList(),
                x => { var i = x.id % 10; if (i < shown.Count) OpenHireList(shown[i]); }, null, Player);
        }

        /// <summary>The hunters for hire on a bounty (NPC search window); the NPC info has the "Hire" button.</summary>
        public void OpenHireList(Bounty b)
        {
            var hunters = HireCandidates(b);
            if (hunters.Count == 0) { InfoDialog.Msg(GameTool.LS("wanted_title"), GameTool.LS("wanted_hire_nobody")); return; }
            HireBounty = b;
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = hunters.ToIl2CppList();
            IsOpenHireList = true;
            ui.UpdateUI();
            var cover = new UICover<UINPCSearch>(ui);
            cover.AddText(cover.MidCol, cover.FirstRow + 2, string.Format(GameTool.LS("wanted_hire_desc"), b.Target?.GetName() ?? "?", b.Reward)).Format(Color.white, 18);
        }

        private void ShowHire(UIBase uiBase)
        {
            var cover = new UICover<UINPCInfo>(uiBase);
            var h = cover.UI.unit;
            var b = HireBounty;
            if (h == null || b == null) return;
            NpcInfoBar.Info(cover, new Color(0.55f, 0.35f, 0.05f), string.Format(GameTool.LS("hunter_info"), RankName(RankOf(h)), FameOf(h)));
            var price = HirePriceOf(b, h);
            NpcInfoBar.Button(cover, () => { if (Hire(b, h)) { g.ui.CloseUI(uiBase); var s = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch); if (s != null) g.ui.CloseUI(s); } },
                string.Format(GameTool.LS("wanted_hire_btn"), price), () => Player.GetUnitMoney() >= price && !b.Taken);
        }

        /// <summary>Hires a hunter on the player's bounty: the fee paid to it, the bounty taken by it at once.</summary>
        public bool Hire(Bounty b, WorldUnitBase hunter)
        {
            if (b == null || hunter == null || b.Taken || !Bounties.Contains(b)) return false;
            var price = HirePriceOf(b, hunter);
            if (Player.GetUnitMoney() < price) { InfoDialog.Msg(GameTool.LS("wanted_title"), GameTool.LS("enc_nomoney")); return false; }
            Player.AddUnitMoney((int)-Math.Min(int.MaxValue, price));
            hunter.AddUnitMoney((int)Math.Min(int.MaxValue, price));
            b.TrackerId = hunter.GetUnitId();
            b.TakenMonth = GameHelper.GetGameTotalMonth();
            b.HasLast = false;
            TaoistLogEvent.Log("log_hunter_hired", hunter.GetName(), b.Target?.GetName() ?? "?", price);
            return true;
        }

        // ------------------------------------------------------------------ Sense Domain: someone is following you

        /// <summary>The bounty on the player a unit hunts (the taker or one of its party), null: none.</summary>
        public static Bounty HuntsPlayer(WorldUnitBase u)
        {
            var id = u?.GetUnitId();
            return id == null || Instance == null ? null : Instance.Bounties.FirstOrDefault(b => b.OnPlayer && (b.TrackerId == id || b.Party.Contains(id)));
        }

        public const int DOMAIN_SENSE = 4;

        /// <summary>
        /// A month (TailsMonthly): with a spirit sense of level 4+ (Sense Domain), a hunter of the player that just came within
        /// the scan range is sensed with the scan's chances (read: MarkChance; stronger: it hides, else half): marked, and the
        /// player is told (a drama: confront it now, or let it be). Once a month. Returns the hunter sensed.
        /// </summary>
        public WorldUnitBase SenseFollowers(Func<float> roll = null)
        {
            var p = Player;
            if (p == null || SpiritSenseEvent.Level(p) < DOMAIN_SENSE) return null;
            roll = roll ?? (() => Roll());
            var sense = SpiritSenseEvent.Level(p);
            var range = SpiritSenseEvent.ScanRange(sense);
            foreach (var u in SpiritSenseEvent.Around(p, range))
            {
                if (TailMonths(u) != 1) continue; // just came near
                var b = HuntsPlayer(u);
                if (b == null) continue;
                var above = Math.Max(0, u.GetGradeLvl() - p.GetGradeLvl());
                var chance = HunterRules.MarkChance(sense, above, 20);
                var read = SpiritSenseEvent.CanSense(p, u);
                if (!read)
                {
                    if (roll() < HunterRules.HideChance(SpiritSenseEvent.Level(u) - sense, above)) continue;
                    chance /= 2;
                }
                if (roll() >= chance) continue;
                SpiritSenseEvent.Marked[u.GetUnitId()] = "sense_mark_taker";
                if (CanAsk())
                {
                    var p0 = p.GetUnitPos();
                    var dist = Math.Max(Math.Abs(u.GetUnitPos().x - p0.x), Math.Abs(u.GetUnitPos().y - p0.y));
                    var who = read ? NpcConcealEvent.NameOf(u) : GameTool.LS("sense_presence");
                    DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_followed"), who, dist, GameTool.LS($"sense_dir_{ArtisanEvent.Direction(p0, u.GetUnitPos())}")),
                        new List<string> { GameTool.LS("wanted_followed_o1"), GameTool.LS("wanted_strike_o3") },
                        x => { if (x.id % 10 == 0) OnStrikeChoice(b, u, 0); }, read ? u : null, p);
                }
                else TaoistLogEvent.Log("log_hunter_followed", NpcConcealEvent.NameOf(u));
                return u;
            }
            return null;
        }

        // ------------------------------------------------------------------ the poster commissions a famous hunter in its town

        public const int JOB_FROM_RANK = 3, JOB_MONTHS = 12, JOB_WAIT_MONTHS = 1;

        /// <summary>The player takes commissions (the toggle of the bounty board counter).</summary>
        public bool AcceptJobs { get; set; } = true;
        /// <summary>Anonymous bounties posted by the player (line HF "The Price of a Name").</summary>
        public int AnonPosted { get; set; }
        /// <summary>Commissions the player turned down in a row (HunterRules.RefusalFameLoss) and the month of the last one.</summary>
        public int JobRefusals { get; set; }
        public int JobRefusalMonth { get; set; } = -1;
        /// <summary>Bounties already offered to the player (no second offer).</summary>
        public List<string> JobOffered { get; set; } = new List<string>();

        /// <summary>
        /// A bounty the poster wants a hunter for: open, not taken, not held, posted in that town at least a month ago (the
        /// board found nobody), its target alive. Paid by the poster's purse (personal) or the town's budget.
        /// </summary>
        public static bool SeeksHunter(Bounty b) =>
            b != null && !b.Taken && !b.Reserved && Alive(b.Target) && b.Town != null
            && GameHelper.GetGameTotalMonth() - b.PostedMonth >= JOB_WAIT_MONTHS;

        /// <summary>The poster can pay the fee of that hunter (its purse; a town's bounty: the town's budget).</summary>
        public static bool PosterPays(Bounty b, WorldUnitBase h)
        {
            var fee = HirePriceOf(b, h);
            if (b.Personal) return b.Poster != null && b.Poster.GetUnitMoney() >= fee;
            return MapBuildPropertyEvent.GetBuildProperty(b.Town) >= fee;
        }

        private static void PayFee(Bounty b, WorldUnitBase h)
        {
            var fee = (int)Math.Min(int.MaxValue, HirePriceOf(b, h));
            if (b.Personal) b.Poster?.AddUnitMoney(-fee);
            else MapBuildPropertyEvent.AddBuildProperty(b.Town, -fee);
            h.AddUnitMoney(fee);
        }

        /// <summary>The bounty of the player's town the poster would commission it on (the best reward), null: none.</summary>
        public Bounty BoardJobFor(WorldUnitBase p)
        {
            var town = p?.GetMapBuild<MapBuildTown>();
            if (town == null) return null;
            var pid = p.GetUnitId();
            return Bounties.Where(x => SeeksHunter(x) && x.TownId == town.buildData.id && !x.OnPlayer && x.PosterId != pid && !WithPlayer(x.Target)
                    && !JobOffered.Contains(x.Id) && PosterPays(x, p))
                .OrderByDescending(x => x.Reward).FirstOrDefault();
        }

        /// <summary>
        /// A month: a player of rank 3+ (Famed Hunter) who takes commissions and stands in a town where a poster seeks a
        /// hunter is asked by it (the town master for a town's bounty): its fee by rank paid now, the bounty held a year.
        /// </summary>
        public Bounty OfferBoardJob()
        {
            if (!AcceptJobs || RankOf(Player) < JOB_FROM_RANK || !CanAsk()) return null;
            var b = BoardJobFor(Player);
            if (b == null) return null;
            JobOffered.Add(b.Id);
            var t = b.Target;
            var asker = b.Personal ? b.Poster : MapBuildPropertyEvent.GetTownMaster(b.Town);
            var who = b.Anonymous ? GameTool.LS("wanted_anonymous") : asker?.GetName() ?? "?";
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("wanted_job"), who, RankName(RankOf(Player)), t.GetName(), t.GetGradeLvl(), b.Reward, HirePriceOf(b, Player)),
                new List<string> { GameTool.LS("wanted_job_o1"), GameTool.LS("wanted_job_o2") },
                x => { if (x.id % 10 == 0) AcceptBoardJob(b); else RefuseBoardJob(); }, b.Anonymous ? null : asker, Player);
            return b;
        }

        /// <summary>The commission accepted: the fee paid to the player, no NPC takes the bounty for JOB_MONTHS, where the target was seen given.</summary>
        public void AcceptBoardJob(Bounty b)
        {
            var t = b?.Target;
            if (t == null || !Bounties.Contains(b) || b.Taken) return;
            var fee = PosterPays(b, Player) ? HirePriceOf(b, Player) : 0;
            if (fee > 0) PayFee(b, Player);
            b.JobFee = (int)Math.Min(int.MaxValue, fee);
            JobRefusals = 0; // a commission taken ends the row of refusals
            b.ReservedFor = Player.GetUnitId();
            b.ReservedUntil = GameHelper.GetGameTotalMonth() + JOB_MONTHS;
            NoteSeen(t, t.GetMapBuild<MapBuildBase>()?.name ?? TownOf(t)?.name ?? "?");
            var s = SeenLine(t);
            TaoistLogEvent.Log("log_hunter_job", t.GetName(), b.Reward, s?.text ?? "?", fee);
        }

        /// <summary>
        /// The player turned a commission down: two in a row are free, each one after them costs a share of its hunter
        /// fame (the row shortens every JOB_REFUSAL_DECAY_MONTHS without a refusal). Returns the fame lost.
        /// </summary>
        public int RefuseBoardJob()
        {
            var now = GameHelper.GetGameTotalMonth();
            JobRefusals = JobRefusalMonth < 0 ? 0 : HunterRules.RefusalsAfter(JobRefusals, now - JobRefusalMonth);
            JobRefusals++;
            JobRefusalMonth = now;
            var loss = HunterRules.RefusalFameLoss(FameOf(Player), JobRefusals);
            if (loss > 0)
            {
                AddFame(Player, -loss);
                TaoistLogEvent.Log("log_hunter_job_refused", JobRefusals, loss);
            }
            return loss;
        }

        /// <summary>
        /// A commission of the player not done: its year is over (or the bounty runs out) with the target alive. The fee is
        /// paid back to the poster (its purse, or the town's budget; what the player has), the hunter fame lowered.
        /// Returns the fame lost.
        /// </summary>
        public int FailBoardJob(Bounty b)
        {
            if (b == null || b.ReservedFor != Player.GetUnitId()) return 0;
            var back = Math.Min(b.JobFee, Math.Max(0, Player.GetUnitMoney()));
            if (back > 0)
            {
                Player.AddUnitMoney(-back);
                if (b.Personal) b.Poster?.AddUnitMoney(back);
                else if (b.Town != null) MapBuildPropertyEvent.AddBuildProperty(b.Town, back);
            }
            var loss = HunterRules.JobFailFameLoss(FameOf(Player));
            if (loss > 0) AddFame(Player, -loss);
            TaoistLogEvent.Log("log_hunter_job_failed", b.Target?.GetName() ?? "?", back, loss);
            b.ReservedFor = null;
            b.ReservedUntil = -1;
            b.JobFee = 0;
            return loss;
        }

        /// <summary>
        /// A month: the NPC posters do the same - a bounty the board found nobody for is commissioned to the most famous
        /// willing hunter of rank 3+ standing in its town, when the poster can pay its fee (paid to it, the bounty taken).
        /// Returns the bounties commissioned.
        /// </summary>
        public int NpcCommissions()
        {
            var n = 0;
            var open = Bounties.Where(x => SeeksHunter(x) && x.PosterId != Player.GetUnitId()).ToList();
            if (open.Count == 0) return 0;
            // the famous hunters standing in a town (rank 3+: few)
            var famous = HunterFame.Where(x => x.Value >= HunterRules.RANKS[JOB_FROM_RANK]).Select(x => Unit(x.Key)).Where(x => Alive(x) && !x.IsPlayer())
                .Select(x => (u: x, town: x.GetMapBuild<MapBuildTown>()?.buildData.id)).Where(x => x.town != null).ToList();
            foreach (var b in open)
            {
                var tid = b.TownId;
                var h = famous.Where(x => x.town == tid).Select(x => x.u)
                    .Where(x => CanHireFor(b, x) && WorthIt(b, x) && x.GetUnitId() != b.PosterId && !Bounties.Any(o => o.TrackerId == x.GetUnitId()))
                    .OrderByDescending(FameOf).FirstOrDefault();
                if (h == null || !PosterPays(b, h)) continue;
                var fee = HirePriceOf(b, h);
                PayFee(b, h);
                b.TrackerId = h.GetUnitId();
                b.TakenMonth = GameHelper.GetGameTotalMonth();
                b.HasLast = false;
                OnTaken(b, h);
                if (b.OnPlayer || b.PosterId == Player.GetUnitId()) TaoistLogEvent.Log("log_hunter_commissioned", PosterName(b), h.GetName(), b.Target?.GetName() ?? "?", fee);
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ the intelligence: who hunts me, stale locations

        public static long HuntersIntelPrice() => SearchFee() * 2L;

        /// <summary>Buys "Who hunts me": the bounties on the player (the takers known for a year, they can be struck first).</summary>
        public void BuyHuntersIntel()
        {
            var price = HuntersIntelPrice();
            if (Player.GetUnitMoney() < price) { InfoDialog.Msg(GameTool.LS("wanted_intel_title"), GameTool.LS("enc_nomoney")); return; }
            Player.AddUnitMoney((int)-Math.Min(int.MaxValue, price));
            var town = Player.GetMapBuild<MapBuildTown>();
            if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, price);
            HuntersIntelMonth = GameHelper.GetGameTotalMonth();
            TaoistLogEvent.Log("log_wanted_intel", Player.GetName(), GameTool.LS("wanted_intel_kind_hunters"), price);
            OpenHuntersPage();
        }

        /// <summary>The lines of the page "Who hunts me": a bounty each (town, reward, months left, poster, takers).</summary>
        public List<string> HuntersLines()
        {
            var cur = GameHelper.GetGameTotalMonth();
            return Bounties.Where(x => x.OnPlayer).Select(b =>
            {
                var takers = new[] { b.Taken ? Unit(b.TrackerId) : null }.Concat(PartyOf(b)).Where(Alive).Select(NpcConcealEvent.NameOf).ToList();
                return string.Format(GameTool.LS("wanted_hunters_line"), b.Town?.name ?? "?", b.Reward, b.Duration - (cur - b.PostedMonth), PosterName(b),
                    takers.Count == 0 ? GameTool.LS("wanted_hunters_open") : string.Join(", ", takers));
            }).ToList();
        }

        public void OpenHuntersPage()
        {
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("wanted_hunters_title"));
                // 6.6.6: a card a bounty on the player (its lines wrapped in it), the empty list on a card
                var dy = MOD_nE7UL2.Helper.InfoPanel.Dy(ui);
                var cw = 1000f;
                var cl = ui.Columns[ui.MidCol] - cw / 2f;
                var y = MOD_nE7UL2.Helper.InfoPanel.Top(ui) - dy * 0.5f;
                var bottom = MOD_nE7UL2.Helper.InfoPanel.Bottom(ui) + dy * 1.2f;
                var lines = HuntersLines();
                if (lines.Count == 0)
                {
                    MOD_nE7UL2.Helper.InfoPanel.Box(ui, cl, y, cw, dy * 2.2f, MOD_nE7UL2.Helper.InfoPanel.CARD);
                    MOD_nE7UL2.Helper.InfoPanel.Center(ui, cl + cw / 2f, y - dy * 1.1f, GameTool.LS("wanted_hunters_none"), MOD_nE7UL2.Helper.InfoPanel.GREY, 16, FontStyle.Italic);
                }
                foreach (var l in lines)
                {
                    var wrapped = TextWrapHelper.WrapPixels(l, cw - 30f, 14);
                    var h = wrapped.Count * dy * 0.75f + dy * 0.5f;
                    if (y - h < bottom) break;
                    MOD_nE7UL2.Helper.InfoPanel.Box(ui, cl, y, cw, h, new Color(0.7f, 0.15f, 0.1f, 0.10f));
                    var ly = y - dy * 0.6f;
                    foreach (var w in wrapped)
                    {
                        MOD_nE7UL2.Helper.InfoPanel.Text(ui, cl + 14f, ly, TextIconHelper.ToSprites(w), MOD_nE7UL2.Helper.InfoPanel.TEXT, 14);
                        ly -= dy * 0.75f;
                    }
                    y -= h + 6f;
                }
                ui.AddText(ui.MidCol, ui.LastRow, string.Format(GameTool.LS("wanted_hunters_rule"), HunterRules.HUNTERS_INTEL_MONTHS)).Format(Color.gray, 13);
            });
        }

        /// <summary>Notes a bought location (stale after FRESH_MONTHS).</summary>
        public void NoteSeen(WorldUnitBase npc, string place)
        {
            var p = npc.GetUnitPos();
            Seen[npc.GetUnitId()] = new SeenRecord { Month = GameHelper.GetGameTotalMonth(), X = p.x, Y = p.y, Place = place };
        }

        /// <summary>The line of the last bought location: exact for 3 months, then "seen N months ago" (stale, grey). Null: never bought.</summary>
        public (string text, bool fresh)? SeenLine(WorldUnitBase npc)
        {
            if (npc == null || !Seen.TryGetValue(npc.GetUnitId(), out var s)) return null;
            var ago = GameHelper.GetGameTotalMonth() - s.Month;
            // line HA, ending Partner: the old hunter's eye keeps a location fresh twice as long
            var fresh = HunterRules.Fresh(MOD_nE7UL2.Story.LineHA_OldHunter.OldHunterEye ? ago / 2 : ago);
            return (string.Format(GameTool.LS(fresh ? "wanted_seen_fresh" : "wanted_seen_stale"), s.Place, s.X, s.Y, ago), fresh);
        }
    }
}
