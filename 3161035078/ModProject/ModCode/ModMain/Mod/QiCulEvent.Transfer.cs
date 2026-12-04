using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// What happens when Qi is passed (master -> player, player -> NPC, master -> student between NPCs):
    /// - Empowerment (good nature, intimacy 200+): the receiver gets x1.5, both closer.
    /// - Strain (the giver's Qi under its reserve, QI_RESERVE x grade): the giver loses HP; the player may decline.
    /// - Injury (the giver's Qi under 30 % of its reserve and a devoted giver, intimacy 300+): the giver is badly hurt.
    /// - Backfire (the receiver's talent under BACKFIRE_TALENT): most of the Qi is lost, the receiver is hurt.
    /// - Siphon (a scheming NPC: bad nature, low intimacy): the "transfer" drains the other one's Qi instead.
    /// - Taint (an Evil scheming master): the Qi comes with a seed of a heart demon (Dao heart down).
    /// The spirit sense of the player may notice a scheme: cut the flow, turn it back, or leave the master.
    /// </summary>
    public partial class QiCulEvent
    {
        public enum Outcome { Normal, Empower, Strain, Injury, Backfire, Siphon, Taint }

        // settings: pursuit_configs.json, "Qi"
        private static PursuitConfig._Qi Q => PursuitConfig.Conf.Qi;
        /// <summary>Qi a giver keeps without strain: QI_RESERVE x its grade.</summary>
        public static long QI_RESERVE => Q.Reserve;
        public const double STRAIN_LOW = 1.0;
        public static double STRAIN_VERY_LOW => Q.StrainVeryLow;
        public static int DEVOTED_INTIM => Q.DevotedIntim;
        public static int EMPOWER_INTIM => Q.EmpowerIntim;
        public static double EMPOWER_RATE => Q.EmpowerRate;
        public static int BACKFIRE_TALENT => Q.BackfireTalent;
        public static double BACKFIRE_KEEP => Q.BackfireKeep;
        public static double SCHEME_BASE => Q.SchemeBase;
        public static double SCHEME_EVIL => Q.SchemeEvil;
        public static double SCHEME_MAX => Q.SchemeMax;
        /// <summary>Share of the HP lost: a strained giver, an injured giver, a backfire.</summary>
        public static double STRAIN_HP => Q.StrainHp;
        public static double INJURY_HP => Q.InjuryHp;
        public static double BACKFIRE_HP => Q.BackfireHp;
        /// <summary>Dao heart lost to a tainted Qi.</summary>
        public static int TAINT_HEART => Q.TaintHeart;
        /// <summary>Chance (%) a year that an NPC master passes Qi to one of its students (log only).</summary>
        public static float NPC_TRANSFER_RATE => (float)Q.NpcTransferRate;
        /// <summary>Shares of its Qi the player may pass to an NPC: a little, as usual, all it can spare.</summary>
        public static double[] GIVE_RATES => Q.GiveRates;

        // ------------------------------------------------------------------ formulas (pure, unit tests)

        public static long Reserve(int grade) => QI_RESERVE * Math.Max(1, grade);

        /// <summary>The giver's Qi over its reserve (under 1: strained, under 0.3: very low).</summary>
        public static double StrainOf(long qi, int grade) => Math.Max(0, qi) / (double)Reserve(grade);

        /// <summary>Chance that an NPC schemes on a transfer: a bad nature, more when it dislikes the other (and Evil), 0..SCHEME_MAX.</summary>
        public static double SchemeChance(bool badNature, bool evil, float intim) =>
            !badNature ? 0 : Math.Max(0, Math.Min(SCHEME_MAX, SCHEME_BASE - intim / 1000.0 + (evil ? SCHEME_EVIL : 0)));

        /// <summary>Chance of an empowerment: a good giver close to the receiver (intimacy 200+), 0.2..0.5.</summary>
        public static double EmpowerChance(bool badNature, float intim) =>
            badNature || intim < EMPOWER_INTIM ? 0 : Math.Min(0.5, 0.2 + (intim - EMPOWER_INTIM) / 1000.0);

        /// <summary>Chance of a backfire: the receiver's talent under BACKFIRE_TALENT, 0..0.4.</summary>
        public static double BackfireChance(int talent) => Math.Max(0, Math.Min(0.4, (BACKFIRE_TALENT - talent) / 100.0));

        /// <summary>Chance that the player's spirit sense notices a scheme: 10 % + 15 % a level + 5 % a grade above the schemer, 0..90 %.</summary>
        public static double DetectChance(int senseLevel, int playerGrade, int schemerGrade) =>
            Math.Max(0, Math.Min(0.9, 0.1 + 0.15 * senseLevel + 0.05 * (playerGrade - schemerGrade)));

        /// <summary>
        /// What a transfer brings before it starts (rolls 0..1): a scheme of the NPC (schemer: its nature), else the strain of
        /// the giver (its Qi, grade, devotion). Normal: the transfer goes on (Settle decides empowerment / backfire).
        /// </summary>
        public static Outcome Before(double schemeChance, bool evil, long giverQi, int giverGrade, float giverIntim, double roll1, double roll2)
        {
            if (roll1 < schemeChance)
                return evil && roll2 < 0.5 ? Outcome.Taint : Outcome.Siphon;
            var strain = StrainOf(giverQi, giverGrade);
            if (strain < STRAIN_VERY_LOW && giverIntim >= DEVOTED_INTIM) return Outcome.Injury;
            if (strain < STRAIN_LOW) return Outcome.Strain;
            return Outcome.Normal;
        }

        /// <summary>How the Qi settles in the receiver (roll 0..1): a backfire first (talent), else an empowerment, else normal.</summary>
        public static Outcome Settle(double backfireChance, double empowerChance, double roll) =>
            roll < backfireChance ? Outcome.Backfire : roll < backfireChance + empowerChance ? Outcome.Empower : Outcome.Normal;

        // ------------------------------------------------------------------ helpers

        private static WorldUnitBase Player => g.world.playerUnit;
        private static double Roll() => CommonTool.Random(0f, 1f);
        private static bool Alive(WorldUnitBase u) => u != null && !u.isDie;
        private static float Intim(WorldUnitBase from, WorldUnitBase to) => from == null || to == null ? 0 : from.data.unitData.relationData.GetIntim(to.GetUnitId());
        private static bool IsEvil(WorldUnitBase u) => u?.data?.unitData?.propertyData?.inTrait == UnitTraitEnum.Evil.Parse<int>();
        public static long QiOf(WorldUnitBase u) => Instance != null && u != null && Instance.Qi.TryGetValue(u.GetUnitId(), out var q) ? q : 0;
        private static int Talent(WorldUnitBase u) => u.GetDynProperty(UnitDynPropertyEnum.Talent).value;

        private static void AddQi(WorldUnitBase u, long v)
        {
            var id = u.GetUnitId();
            if (!Instance.Qi.ContainsKey(id)) Instance.Qi[id] = 0;
            Instance.Qi[id] = Math.Max(0, Instance.Qi[id] + v);
        }

        /// <summary>The unit loses a share of its max HP (1 HP left at least).</summary>
        public static void LoseHp(WorldUnitBase u, double share)
        {
            if (!Alive(u)) return;
            var max = u.GetDynProperty(UnitDynPropertyEnum.HpMax).value;
            var hp = u.GetProperty<int>(UnitPropertyEnum.Hp);
            u.SetProperty<int>(UnitPropertyEnum.Hp, Math.Max(1, hp - (int)(max * share)));
        }

        private static void Closer(WorldUnitBase a, WorldUnitBase b, float v)
        {
            FamilyEvent.ChangeIntim(a.data.unitData.relationData, b.GetUnitId(), v);
            FamilyEvent.ChangeIntim(b.data.unitData.relationData, a.GetUnitId(), v);
        }

        /// <summary>
        /// Moves Qi: rate of the giver's Qi leaves it, the receiver gets it x its talent / 100 x factor (random 0.8..1.1 each).
        /// Returns (sent, received).
        /// </summary>
        public static (long sent, long received) Move(WorldUnitBase from, WorldUnitBase to, double rate, double factor)
        {
            var sent = (long)(QiOf(from) * rate * CommonTool.Random(0.8f, 1.1f));
            var received = (long)(sent * Talent(to) / 100.0 * factor * CommonTool.Random(0.8f, 1.1f));
            AddQi(from, -sent);
            AddQi(to, received);
            return (sent, received);
        }

        private static void Show(string key, params object[] args) =>
            DramaHelper.OpenDrama2(string.Format(GameTool.LS(key), args), new List<string> { GameTool.LS("enc_leave") }, null, "jinrushihai");

        private static void Ask(string text, WorldUnitBase npc, Action<int> onChoice, params string[] optionKeys) =>
            DramaHelper.OpenDrama1(text, optionKeys.Select(k => GameTool.LS(k)).ToList(), x => onChoice(x.id % 10), npc, Player);

        // ------------------------------------------------------------------ master -> player

        /// <summary>The player asks its master for Qi: a scheme (noticed or not), the master's strain, then the transfer.</summary>
        public static void ReceiveFromMaster(WorldUnitBase master)
        {
            var before = Before(SchemeChance(ClanElderEvent.BadNature(master), IsEvil(master), Intim(master, Player)), IsEvil(master),
                QiOf(master), master.GetGradeLvl(), Intim(master, Player), Roll(), Roll());
            switch (before)
            {
                case Outcome.Siphon:
                case Outcome.Taint:
                    Instance.LastYearReceiveQi = GameHelper.GetGameYear();
                    if (SpiritSenseEvent.Enabled && Roll() < DetectChance(SpiritSenseEvent.Level(Player), Player.GetGradeLvl(), master.GetGradeLvl()))
                        Ask(string.Format(GameTool.LS("qi_scheme_sensed"), master.GetName()), master, opt => OnSchemeSensed(master, before, opt),
                            "qi_scheme_o1", "qi_scheme_o2", "qi_scheme_o3");
                    else
                        ApplyScheme(master, Player, before);
                    break;
                case Outcome.Injury:
                    Ask(string.Format(GameTool.LS("qi_master_insists"), master.GetName()), master, opt =>
                    {
                        if (opt == 0) { Instance.LastYearReceiveQi = GameHelper.GetGameYear(); Give(master, Player, 0.1, Outcome.Injury); }
                        else { Closer(master, Player, 40); TaoistLogEvent.Log("log_qi_spared", master.GetName()); }
                    }, "qi_master_accept", "qi_master_stop");
                    break;
                case Outcome.Strain:
                    Ask(string.Format(GameTool.LS("qi_master_weak"), master.GetName()), master, opt =>
                    {
                        if (opt == 0) { Instance.LastYearReceiveQi = GameHelper.GetGameYear(); Give(master, Player, 0.1, Outcome.Strain); }
                        else { Closer(master, Player, 20); TaoistLogEvent.Log("log_qi_spared", master.GetName()); }
                    }, "qi_master_accept", "qi_master_decline");
                    break;
                default:
                    Instance.LastYearReceiveQi = GameHelper.GetGameYear();
                    Give(master, Player, 0.1, Outcome.Normal);
                    break;
            }
        }

        /// <summary>
        /// A transfer from a giver (strain: Strain / Injury hurts it): the Qi settles (backfire / empowerment) in the receiver.
        /// The player is shown what happened. Returns the outcome of the settling.
        /// </summary>
        public static Outcome Give(WorldUnitBase from, WorldUnitBase to, double rate, Outcome strain, bool show = true)
        {
            var bad = ClanElderEvent.BadNature(from);
            var settle = Settle(BackfireChance(Talent(to)), EmpowerChance(bad, Intim(from, to)), Roll());
            var oldQi = QiOf(from);
            var factor = settle == Outcome.Backfire ? BACKFIRE_KEEP : settle == Outcome.Empower ? EMPOWER_RATE : 1.0;
            var (sent, received) = Move(from, to, rate, factor);
            if (strain == Outcome.Strain) LoseHp(from, STRAIN_HP);
            if (strain == Outcome.Injury) LoseHp(from, INJURY_HP);
            if (settle == Outcome.Backfire) LoseHp(to, BACKFIRE_HP);
            if (settle == Outcome.Empower) Closer(from, to, 20);
            if (from.IsPlayer() || to.IsPlayer())
            {
                if (strain != Outcome.Normal) TaoistLogEvent.Log(strain == Outcome.Injury ? "log_qi_injury" : "log_qi_strain", from.GetName(), to.GetName());
                TaoistLogEvent.Log("log_qi_" + settle.ToString().ToLower(), from.GetName(), to.GetName(), received);
            }
            if (show)
            {
                DramaTool.OpenDrama(QI_TRANSFER_DRAMA);
                var lines = new List<string> { LocalTextHelper.LSF("ui_qi_change", oldQi, QiOf(from)), string.Format(GameTool.LS("qi_received"), to.GetName(), received) };
                if (strain != Outcome.Normal) lines.Add(string.Format(GameTool.LS(strain == Outcome.Injury ? "qi_msg_injury" : "qi_msg_strain"), from.GetName()));
                if (settle != Outcome.Normal) lines.Add(string.Format(GameTool.LS(settle == Outcome.Backfire ? "qi_msg_backfire" : "qi_msg_empower"), to.GetName()));
                InfoDialog.Msg(GameTool.LS("ui_qi_transfer"), string.Join("\n", lines));
            }
            return settle;
        }

        /// <summary>
        /// A scheme goes through (not noticed): Siphon -> the schemer drains 10 % of the victim's Qi (it gets it x its
        /// talent); Taint -> a normal transfer, but the victim's Dao heart falls (a seed of a heart demon).
        /// </summary>
        public static void ApplyScheme(WorldUnitBase schemer, WorldUnitBase victim, Outcome scheme, bool show = true)
        {
            if (scheme == Outcome.Siphon)
            {
                var (sent, _) = Move(victim, schemer, 0.1, 1.0);
                FamilyEvent.ChangeIntim(victim.data.unitData.relationData, schemer.GetUnitId(), -60);
                if (victim.IsPlayer() || schemer.IsPlayer()) TaoistLogEvent.Log("log_qi_siphon", schemer.GetName(), victim.GetName(), sent);
                if (show) Show("qi_siphoned", schemer.GetName(), sent);
                return;
            }
            var (_, received) = Move(schemer, victim, 0.1, 1.0);
            if (DaoHeartEvent.Enabled) DaoHeartEvent.Add(victim, -TAINT_HEART, victim.IsPlayer() ? "qi_src_taint" : null);
            if (victim.IsPlayer() || schemer.IsPlayer()) TaoistLogEvent.Log("log_qi_taint", schemer.GetName(), victim.GetName(), received);
            if (show) Show("qi_tainted", schemer.GetName(), received);
        }

        /// <summary>The player noticed the master's scheme. 0: cut the flow (colder); 1: turn it back (a contest of power: drain the master, or be drained twice); 2: leave the master.</summary>
        public static void OnSchemeSensed(WorldUnitBase master, Outcome scheme, int opt)
        {
            if (opt == 0)
            {
                FamilyEvent.ChangeIntim(Player.data.unitData.relationData, master.GetUnitId(), -50);
                TaoistLogEvent.Log("log_qi_cut", master.GetName());
                Show("qi_cut", master.GetName());
            }
            else if (opt == 1)
            {
                var win = Roll() < ClanEvent.WinChance(UnitPowerCalHelper.CalWUnitBattlePower(Player), UnitPowerCalHelper.CalWUnitBattlePower(master));
                var (sent, _) = win ? Move(master, Player, 0.1, 1.0) : Move(Player, master, 0.2, 1.0);
                Closer(master, Player, -100);
                TaoistLogEvent.Log(win ? "log_qi_turned" : "log_qi_turn_failed", master.GetName(), sent);
                Show(win ? "qi_turned" : "qi_turn_failed", master.GetName(), sent);
            }
            else
            {
                LeaveMaster(master);
                Show("qi_left_master", master.GetName());
            }
        }

        /// <summary>The player leaves its master: the bond ends, hatred both ways.</summary>
        public static void LeaveMaster(WorldUnitBase master)
        {
            var pid = Player.GetUnitId(); var mid = master.GetUnitId();
            try
            {
                Player.data.unitData.relationData.master?.Remove(mid);
                master.data.unitData.relationData.student?.Remove(pid);
            }
            catch (Exception ex) { DebugHelper.WriteLine($"QiCulEvent.LeaveMaster: {ex.Message}"); }
            Closer(master, Player, -200);
            TaoistLogEvent.Log("log_qi_left_master", master.GetName());
        }

        // ------------------------------------------------------------------ player -> NPC

        /// <summary>The player passes Qi to an NPC: how much (a little, as usual, all it can spare), or not.</summary>
        public static void AskGive(WorldUnitBase npc)
        {
            var text = string.Format(GameTool.LS("qi_give_ask"), npc.GetName(), QiOf(Player), StrainOf(QiOf(Player), Player.GetGradeLvl()) < STRAIN_LOW ? GameTool.LS("qi_give_low") : "");
            Ask(text, npc, opt => { if (opt < GIVE_RATES.Length) GiveToNpc(npc, opt); }, "qi_give_o1", "qi_give_o2", "qi_give_o3", "qi_give_o4");
        }

        /// <summary>
        /// The player passes GIVE_RATES[level] of its Qi: an NPC of a bad nature may drain more (noticed: cut it off); the
        /// player strains when its Qi is low or it gives all it can spare; the Qi settles (backfire / empowerment) in the NPC.
        /// </summary>
        public static void GiveToNpc(WorldUnitBase npc, int level)
        {
            var rate = GIVE_RATES[Math.Max(0, Math.Min(GIVE_RATES.Length - 1, level))];
            var scheme = Roll() < SchemeChance(ClanElderEvent.BadNature(npc), IsEvil(npc), Intim(npc, Player));
            if (scheme)
            {
                if (SpiritSenseEvent.Enabled && Roll() < DetectChance(SpiritSenseEvent.Level(Player), Player.GetGradeLvl(), npc.GetGradeLvl()))
                {
                    FamilyEvent.ChangeIntim(Player.data.unitData.relationData, npc.GetUnitId(), -50);
                    TaoistLogEvent.Log("log_qi_cut", npc.GetName());
                    Show("qi_cut_npc", npc.GetName());
                    return;
                }
                ApplyScheme(npc, Player, Outcome.Siphon);
                return;
            }
            var strain = StrainOf(QiOf(Player), Player.GetGradeLvl());
            var s = level >= 2 || strain < STRAIN_LOW ? (strain < STRAIN_VERY_LOW && level >= 2 ? Outcome.Injury : Outcome.Strain) : Outcome.Normal;
            Give(Player, npc, rate, s);
            // gratitude by the share given (empowerment: closer in Give)
            if (!ClanElderEvent.BadNature(npc)) Closer(npc, Player, 10 * (level + 1));
        }

        // ------------------------------------------------------------------ NPC -> NPC (log only)

        /// <summary>Yearly: each NPC master passes Qi to one of its students with NPC_TRANSFER_RATE (no dialogue, a Taoist log line).</summary>
        public override void OnYearly()
        {
            base.OnYearly();
            var rate = ModLib.Mod.ModMaster.ChanceOver(NPC_TRANSFER_RATE, ModLib.Mod.ModMaster.YearsPassed);
            foreach (var m in (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).ToArray())
            {
                if (!Alive(m) || m.IsPlayer() || QiOf(m) <= 0 || !CommonTool.Random(0f, 100f).IsBetween(0f, rate)) continue;
                var students = m.data.unitData.relationData.student;
                if (students == null || students.Count == 0) continue;
                var ids = students.ToArray().Where(x => x != Player.GetUnitId()).ToList();
                if (ids.Count == 0) continue;
                var s = g.world.unit.GetUnit(ids[CommonTool.Random(0, ids.Count - 1)]);
                if (!Alive(s) || !Instance.Qi.ContainsKey(s.GetUnitId())) continue;
                try { NpcTransfer(m, s); } catch (Exception ex) { DebugHelper.WriteLine($"QiCulEvent.NpcTransfer: {ex.Message}"); }
            }
        }

        /// <summary>An NPC master passes Qi to an NPC student (or schemes on it): the outcome goes to the Taoist log.</summary>
        public static Outcome NpcTransfer(WorldUnitBase master, WorldUnitBase student)
        {
            var before = Before(SchemeChance(ClanElderEvent.BadNature(master), IsEvil(master), Intim(master, student)), IsEvil(master),
                QiOf(master), master.GetGradeLvl(), Intim(master, student), Roll(), Roll());
            if (before == Outcome.Siphon || before == Outcome.Taint)
            {
                ApplyScheme(master, student, before, false);
                TaoistLogEvent.Log("log_qi_npc_" + before.ToString().ToLower(), master.GetName(), student.GetName());
                return before;
            }
            var settle = Give(master, student, 0.1, before, false);
            var shown = before != Outcome.Normal ? before : settle;
            TaoistLogEvent.Log("log_qi_npc_" + shown.ToString().ToLower(), master.GetName(), student.GetName());
            return shown;
        }
    }
}
