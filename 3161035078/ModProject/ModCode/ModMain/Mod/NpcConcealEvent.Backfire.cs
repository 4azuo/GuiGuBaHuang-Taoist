using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, step 4 (design section 5): a close look (NPC within the spirit sense range) at someone far above
    /// (D &lt;= -6) may backfire, every look rolling again: B1 the NPC only notices, B2..B5 the player loses HP / SP / MP
    /// (softened by the spirit sense, HP never under 1), B3+ wounds the spirit sense for months (perception -1, no scan),
    /// B4+ costs spirit sense exp. The window closes and a drama tells it. A NPC that noticed reacts by its inner trait
    /// (intimacy lost, hatred, a duel / an attack as a stalker, a bounty), x the level and its outer traits.
    /// </summary>
    public partial class NpcConcealEvent
    {
        /// <summary>The spirit sense of the player is wounded until this month (game total month).</summary>
        public int WoundedUntil { get; set; } = -1;

        public static bool IsSenseWounded => Enabled && Instance != null && Instance.WoundedUntil > GameHelper.GetGameTotalMonth();
        public static int WoundedMonthsLeft => IsSenseWounded ? Instance.WoundedUntil - GameHelper.GetGameTotalMonth() : 0;

        /// <summary>The roll of the autotests: never a backfire, never an attack (AutoTestEvent; TG-77 sets its own).</summary>
        public const float NO_BACKFIRE_ROLL = 100f;

        /// <summary>Tests: a fixed roll 0..100 for the backfire (null: random), and the attack / bounty roll.</summary>
        public static float? TestBackfireRoll { get; set; }
        public static float? TestReactionRoll { get; set; }
        /// <summary>Tests: the level of the last backfire (0: none) and what the NPC did.</summary>
        public static int LastBackfire { get; set; }
        public static string LastReaction { get; set; }

        /// <summary>Opening the NPC info: the backfire roll of a close look. True when it backfired (the window is closed).</summary>
        private static bool Backfire(UINPCInfo ui)
        {
            var npc = ui?.unit;
            if (!Enabled || npc == null || TestView != null) return false;
            var v = ViewOf(npc);
            if (v.Full || !v.Close) return false;
            var level = NpcConceal.BackfireLevel(v.D);
            if (level <= 0) return false;
            var chance = NpcConceal.BackfireChance(level, SpiritSenseEvent.Level(npc), Player.GetDynProperty(UnitDynPropertyEnum.Luck).value);
            var roll = TestBackfireRoll ?? CommonTool.Random(0f, 100f);
            if (roll >= chance) return false;
            ApplyBackfire(npc, level, v);
            g.ui.CloseUI(ui);
            return true;
        }

        /// <summary>The backfire of a level: losses, wound, reaction, log and drama.</summary>
        public static void ApplyBackfire(WorldUnitBase npc, int level, View v = null)
        {
            if (Instance == null || npc == null || level <= 0) return;
            level = Math.Min(5, level);
            LastBackfire = level;
            var p = Player;
            var guard = NpcConceal.BackfireGuard(SpiritSenseEvent.Level(p));
            Lose(p, UnitPropertyEnum.Hp, UnitPropertyEnum.HpMax, NpcConceal.BACKFIRE_HP[level] * guard, 1);
            Lose(p, UnitPropertyEnum.Sp, UnitPropertyEnum.SpMax, NpcConceal.BACKFIRE_SP[level] * guard, 0);
            Lose(p, UnitPropertyEnum.Mp, UnitPropertyEnum.MpMax, NpcConceal.BACKFIRE_MP[level] * guard, 0);
            var months = NpcConceal.BACKFIRE_WOUND_MONTHS[level];
            if (months > 0) Instance.WoundedUntil = Math.Max(Instance.WoundedUntil, GameHelper.GetGameTotalMonth() + months);
            var exp = NpcConceal.BACKFIRE_SENSE_EXP[level];
            var sense = SpiritSenseEvent.Get(p);
            if (exp > 0 && sense != null) sense.Exp = Math.Max(0, sense.Exp - (long)Math.Round(sense.Exp * exp));
            if (ActiveTalisman == TalismanKind.HeavenVeiling) EndTalisman(true);
            var remark = React(npc, level);
            var name = (v ?? ViewOf(npc)).Name ? npc.GetName() : GameTool.LS("conceal_unknown");
            TaoistLogEvent.Log("log_conceal_backfire", name, GameTool.LS("conceal_backfire_name" + level));
            var text = string.Format(GameTool.LS("conceal_backfire_b" + level), name);
            if (months > 0) text += "\n" + string.Format(GameTool.LS("conceal_backfire_wound"), months);
            if (!string.IsNullOrEmpty(remark)) text += "\n" + remark;
            try { DramaHelper.OpenDrama2(text, new List<string> { GameTool.LS("enc_leave") }, null, "hundengshangren"); }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        private static void Lose(WorldUnitBase w, UnitPropertyEnum cur, UnitPropertyEnum max, double share, int floor)
        {
            if (share <= 0) return;
            var m = w.GetProperty<int>(max);
            var c = w.GetProperty<int>(cur);
            w.SetProperty<int>(cur, Math.Max(floor, c - (int)Math.Round(m * share)));
        }

        /// <summary>Inner trait group of the reaction: 0 kind, 1 Middle Way, 2 Wicked / Selfish, 3 Evil.</summary>
        public static int TraitGroup(int inTrait)
        {
            switch ((UnitTraitEnum)inTrait)
            {
                case UnitTraitEnum.Middle_Way: return 1;
                case UnitTraitEnum.Wicked: case UnitTraitEnum.Selfish: return 2;
                case UnitTraitEnum.Evil: return 3;
                default: return 0;
            }
        }

        /// <summary>The NPC noticed the look: intimacy / hatred, then maybe a duel / an attack (stalker) or a bounty. Returns the remark of the drama.</summary>
        private static string React(WorldUnitBase npc, int level)
        {
            var pd = npc.data.unitData.propertyData;
            var outs = new[] { pd.outTrait1, pd.outTrait2 };
            var factor = outs.Contains((int)UnitTraitEnum.Vengeful) ? 1.5 : outs.Contains((int)UnitTraitEnum.Carefree) ? 0.5 : 1;
            var group = TraitGroup(pd.inTrait);
            var (intimLoss, hate, attack) = NpcConceal.Reaction(group, level, factor);
            if (outs.Contains((int)UnitTraitEnum.Glory_Hound) || outs.Contains((int)UnitTraitEnum.Power_hungry)) attack = Math.Min(100, attack * 2);
            var r = npc.data.unitData.relationData;
            var pid = Player.GetUnitId();
            if (intimLoss > 0) Intim(r, pid, -intimLoss);
            // hatred is a fall of the intimacy (the game's AddHate / AddIntim with a negative value do not change it)
            if (hate > 0) Intim(r, pid, -hate);
            if (outs.Contains((int)UnitTraitEnum.Protective) || outs.Contains((int)UnitTraitEnum.Family_Oriented))
                foreach (var id in FamilyEvent.Blood(npc))
                {
                    var fr = FamilyEvent.Unit(id)?.data.unitData.relationData;
                    if (fr != null) Intim(fr, pid, -20);
                }
            LastReaction = "none";
            var key = "conceal_react_" + group;
            if (attack > 0 && !(SMLocalConfigsEvent.Instance?.Configs?.NoStalker ?? false))
            {
                var roll = TestReactionRoll ?? CommonTool.Random(0f, 100f);
                if (roll < attack)
                {
                    BattleAfterEvent.AddStalker(StalkReasonEnum.Peeked, npc);
                    LastReaction = "stalker";
                    key += "_attack";
                }
                else if (group == 3 && Bounty(npc))
                {
                    LastReaction = "bounty";
                    key += "_bounty";
                }
            }
            return GameTool.LS(key);
        }

        /// <summary>Changes the intimacy toward a unit in the game's table (the game's AddHate / AddIntim / SetIntim with a
        /// negative change leave it as it was; GetIntim reads this table), and the copy kept toward the player.</summary>
        public static void Intim(DataUnit.RelationData r, string toId, float delta)
        {
            if (r == null || string.IsNullOrEmpty(toId)) return;
            var d = r.intimToUnit;
            var v = (d.ContainsKey(toId) ? d[toId] : 0f) + delta;
            d[toId] = v;
            if (Player != null && toId == Player.GetUnitId()) r.intimToPlayerUnit = v;
        }

        /// <summary>An Evil town master posts a bounty on the player (the minimum reward).</summary>
        private static bool Bounty(WorldUnitBase npc)
        {
            if (WantedEvent.Instance == null || !MapBuildPropertyEvent.IsTownGuardian(npc)) return false;
            var town = MapBuildPropertyEvent.GetGuardTown(npc);
            if (town == null || !MapBuildPropertyEvent.IsTownMaster(town, npc)) return false;
            return WantedEvent.Instance.Post(town, npc, Player, WantedEvent.MinReward(Player)) == null;
        }
    }
}
