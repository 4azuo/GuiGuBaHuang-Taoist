using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// A night with the dao companion (6.6.2), rules in MarriageRules:
    /// - "Intimacy" button of the NPC info of the player's NPC companion, shown only when both stand on the same cell of
    ///   the map (6.6.2: also a member of the team elsewhere has none), usable when not in a battle nor a time skip and
    ///   while neither of the two is pregnant; a player without the stamina of a night (MarriageRules.NightEnergy): the
    ///   companion says so (family_night_noenergy), nothing happens;
    /// - a night: stamina of both down (NightEnergy: 20 + 10 a fatigue level), intimacy (less when tired, annoyed when
    ///   drained), mood; fatigue for both (destinies Weary / Exhausted / Drained, lower stats), taken away month by month;
    /// - one roll of conception a month for the couple (a couple of opposite sexes, the mother not pregnant): the yearly
    ///   birth chance + the strongest fertility pill in the player's bag (swallowed by itself: +2 / +4 / +6 points);
    /// - an NPC couple (opposite sexes, the mother not pregnant) whose man or woman carries a fertility pill swallows the
    ///   strongest now and then (MarriageRules.NPC_PILL_RATE % a month): a roll of conception of its own with the pill;
    /// - a fertility pill given to an NPC (Harmony postfix of the game's gift, FamilyPatches.GiftPatch): MarriageRules.GiftIntim.
    /// </summary>
    public partial class FamilyEvent
    {
        /// <summary>Destinies of the fatigue, level 1..3 (family_roleCreateFeature.json).</summary>
        public static readonly int[] FATIGUE_LUCK_IDS = { 420308002, 420308003, 420308004 };

        /// <summary>Fatigue of the units (player and companions), MarriageRules.</summary>
        public Dictionary<string, float> Fatigue { get; set; } = new Dictionary<string, float>();
        /// <summary>The month of the last roll of conception of a couple ("fatherId|motherId").</summary>
        public Dictionary<string, int> ConceptionRolls { get; set; } = new Dictionary<string, int>();
        /// <summary>Nights of the player (statistics).</summary>
        public int Nights { get; set; }

        public float FatigueOf(string unitId) => unitId != null && Fatigue.TryGetValue(unitId, out var f) ? f : 0f;
        public int FatigueLevelOf(string unitId) => MarriageRules.FatigueLevel(FatigueOf(unitId));

        /// <summary>The player's living NPC companion (null: none, or the companion is the player itself).</summary>
        public static WorldUnitBase PlayerSpouse()
        {
            var s = Unit(Spouse(Player));
            return Alive(s) && !s.IsPlayer() ? s : null;
        }

        /// <summary>The unit is the player's companion or one of its lovers.</summary>
        public static bool IsPartnerOfPlayer(WorldUnitBase u)
        {
            if (u == null || Player == null) return false;
            var id = u.GetUnitId();
            return Spouse(Player) == id || (Rel(Player).lover?.Contains(id) ?? false);
        }

        /// <summary>The companion stands on the same cell of the map as the player.</summary>
        public static bool IsSameCell(WorldUnitBase u)
        {
            if (u == null || Player == null) return false;
            var a = Player.GetUnitPos();
            var b = u.GetUnitPos();
            return a.x == b.x && a.y == b.y;
        }

        /// <summary>The button can be used (the stamina is told by the companion when clicked).</summary>
        public static bool CanSpendNight(WorldUnitBase spouse) =>
            !Disabled && IsPlayerSpouse(spouse) && !Quiet && IsSameCell(spouse) && !PregnantCouple(spouse);

        public static int Energy(WorldUnitBase u) => u.GetProperty<int>(UnitPropertyEnum.Energy);

        /// <summary>Stamina a night asks of the player now (its fatigue level).</summary>
        public int NightEnergyOf(WorldUnitBase u) => MarriageRules.NightEnergy(FatigueLevelOf(u.GetUnitId()));

        /// <summary>The unit is the player's living NPC companion (by id: two wrappers of one unit are not equal).</summary>
        public static bool IsPlayerSpouse(WorldUnitBase u) => u != null && PlayerSpouse()?.GetUnitId() == u.GetUnitId();

        /// <summary>The companion or the player carries a child: no night until the birth.</summary>
        public static bool PregnantCouple(WorldUnitBase spouse) =>
            Instance != null && (Instance.PregnancyOf(spouse?.GetUnitId()) != null || Instance.PregnancyOf(Player?.GetUnitId()) != null);

        /// <summary>The button on the NPC info of the player's companion (not in the lists of the market, bounties, hires).</summary>
        private void IntimacyButton(UIBase uiBase)
        {
            if (RealMarketEvent3.IsOpenMarket || RealMarketEvent3.IsOpenMySellingList || HirePeopleEvent.isShowHirePeopleUI
                || MapBuildPropertyEvent.isShowHirePeopleUI || WantedEvent.IsOpenWantedList || WantedEvent.IsOpenIntelList)
                return;
            var cover = new UICover<UINPCInfo>(uiBase);
            var npc = cover.UI.unit;
            if (!IsPlayerSpouse(npc) || !IsSameCell(npc)) return;
            NpcInfoBar.Button(cover, () => SpendNight(npc), GameTool.LS("family_night_btn"), () => CanSpendNight(npc));
        }

        /// <summary>
        /// A night with the companion: fatigue, intimacy and mood, maybe a conception (the pill swallowed then), a drama.
        /// Returns the result (tests).
        /// </summary>
        public NightResult SpendNight(WorldUnitBase spouse, bool drama = true)
        {
            var rs = new NightResult();
            if (spouse == null || Player == null || PregnantCouple(spouse)) return rs;
            var pid = Player.GetUnitId();
            var sid = spouse.GetUnitId();
            // not the stamina of a night: the companion sends the player to sleep
            var need = NightEnergyOf(Player);
            if (Energy(Player) < need)
            {
                rs.NoEnergy = true;
                rs.Text = string.Format(GameTool.LS("family_night_noenergy"), spouse.GetName(), need, Energy(Player));
                if (drama) DramaHelper.OpenDrama1(rs.Text, new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player);
                return rs;
            }
            Nights++;
            // stamina of both
            foreach (var u in new[] { Player, spouse })
                u.AddProperty<int>(UnitPropertyEnum.Energy, -Math.Min(Energy(u), NightEnergyOf(u)));
            rs.Energy = need;
            // a night: the longing of the companion is gone
            AddLonging(sid, -MarriageRules.MAX_LONGING);

            // fatigue of both: the level reached after this night
            foreach (var id in new[] { pid, sid })
            {
                Fatigue[id] = MarriageRules.AddFatigue(FatigueOf(id));
                ApplyFatigue(Unit(id));
            }
            rs.Fatigue = Math.Max(FatigueLevelOf(pid), FatigueLevelOf(sid));

            // intimacy (both ways) and the player's mood
            rs.Intim = MarriageRules.FATIGUE_INTIM[rs.Fatigue];
            ChangeIntim(Rel(spouse), pid, rs.Intim);
            ChangeIntim(Rel(Player), sid, rs.Intim);
            if (rs.Fatigue < 3) AddMood(Player, 10 - 3 * rs.Fatigue);

            // the roll of conception of the month
            rs.Conceived = TryConceive(spouse, out rs.Chance, out rs.PillTier, out rs.Rolled);

            var text = GameTool.LS("family_night_" + rs.Fatigue);
            if (rs.PillTier > 0) text += "\n" + string.Format(GameTool.LS("family_night_pill"), GameTool.LS("family_pill_n" + rs.PillTier));
            if (rs.Fatigue > 0) text += "\n" + string.Format(GameTool.LS("family_night_tired"), GameTool.LS("family_fatigue_" + rs.Fatigue));
            rs.Text = string.Format(text, spouse.GetName());
            if (rs.Fatigue > 0) TaoistLogEvent.Log("log_family_fatigue", GameTool.LS("family_fatigue_" + rs.Fatigue));
            DebugHelper.WriteLine($"FamilyEvent: a night with {spouse.GetName()}: fatigue {rs.Fatigue}, intimacy {rs.Intim:+0;-0}, conception {(rs.Rolled ? $"{rs.Chance:0.0} % -> {rs.Conceived}" : "already rolled this month")}, pill {rs.PillTier}");
            // the conception opens its own drama (Conceive) after this one
            if (drama) DramaHelper.OpenDrama1(rs.Text, new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player);
            return rs;
        }

        public class NightResult
        {
            public int Fatigue, Intim, PillTier;
            public float Chance;
            public bool Rolled, Conceived, NoEnergy;
            /// <summary>Stamina the night took from the player.</summary>
            public int Energy;
            public string Text;
        }

        /// <summary>
        /// The roll of conception of the player's couple for this month (once a month a couple): a couple of opposite sexes,
        /// the mother not pregnant. The strongest fertility pill of the player's bag is swallowed for the roll.
        /// </summary>
        private bool TryConceive(WorldUnitBase spouse, out float chance, out int pillTier, out bool rolled)
        {
            chance = 0f; pillTier = 0; rolled = false;
            if (IsMan(spouse) == IsMan(Player)) return false;
            var father = IsMan(Player) ? Player : spouse;
            var mother = IsMan(Player) ? spouse : Player;
            if (PregnancyOf(mother.GetUnitId()) != null) return false;
            var key = father.GetUnitId() + "|" + mother.GetUnitId();
            var cur = GameHelper.GetGameTotalMonth();
            if (ConceptionRolls.TryGetValue(key, out var last) && last == cur) return false;
            var lived = Math.Max(AgeYears(father) / (float)Math.Max(1, LifeYears(father)), AgeYears(mother) / (float)Math.Max(1, LifeYears(mother)));
            var born = Children.Count(x => x.FatherId == father.GetUnitId() && x.MotherId == mother.GetUnitId());
            var yearly = BirthChance(lived, (father.GetGradeLvl() + mother.GetGradeLvl()) / 2f, born);
            // no more children for this couple: no roll, no pill wasted
            var can = born < MAX_CHILDREN && lived < 0.8f;
            if (!can) return false;
            rolled = true;
            ConceptionRolls[key] = cur;
            pillTier = SwallowPill();
            var rules = PregnancyRules.Of(father.GetUnitId(), mother.GetUnitId());
            var fatigue = Math.Max(FatigueLevelOf(father.GetUnitId()), FatigueLevelOf(mother.GetUnitId()));
            chance = MarriageRules.ActChance(yearly, pillTier, rules.ChanceMultiplier, fatigue, true);
            if (!CommonTool.Random(0f, 100f).IsBetween(0f, chance)) return false;
            Conceive(father, mother, cur, rules);
            return true;
        }

        /// <summary>
        /// Monthly: the NPC couples with a fertility pill (in the bag of either) swallow it with NpcPillChance(months), then
        /// roll a conception with it (the yearly chance + the pill, the providers' multiplier). Returns the pills swallowed.
        /// </summary>
        public int NpcPills(int cur, int months = 1)
        {
            if (Disabled || Children.Count(x => !x.Grown) + Pregnancies.Count >= MAX_PENDING) return 0;
            var chance = MarriageRules.NpcPillChance(months);
            var done = new HashSet<string>();
            var used = 0;
            foreach (var u in Npcs().Where(x => !string.IsNullOrEmpty(Spouse(x))).ToList())
            {
                if (done.Contains(u.GetUnitId())) continue;
                var s = Unit(Spouse(u));
                if (!Alive(s) || s.IsPlayer() || IsMan(u) == IsMan(s)) continue;
                done.Add(u.GetUnitId()); done.Add(s.GetUnitId());
                // the roll first: the bags are read only for the couples that may swallow one
                if (!CommonTool.Random(0f, 100f).IsBetween(0f, chance)) continue;
                var tier = NpcConceive(IsMan(u) ? u : s, IsMan(u) ? s : u, cur);
                if (tier > 0) used++;
            }
            if (used > 0) DebugHelper.WriteLine($"FamilyEvent: {used} NPC couples swallowed a fertility pill");
            return used;
        }

        /// <summary>An NPC couple swallows its strongest fertility pill (the man's or the woman's bag) and rolls a conception;
        /// returns the tier swallowed (0: no pill, or the mother pregnant / no more children).</summary>
        public int NpcConceive(WorldUnitBase father, WorldUnitBase mother, int cur)
        {
            if (PregnancyOf(mother.GetUnitId()) != null) return 0;
            var lived = Math.Max(AgeYears(father) / (float)Math.Max(1, LifeYears(father)), AgeYears(mother) / (float)Math.Max(1, LifeYears(mother)));
            var born = Children.Count(x => x.FatherId == father.GetUnitId() && x.MotherId == mother.GetUnitId());
            if (born >= MAX_CHILDREN || lived >= 0.8f) return 0;
            var tier = 0;
            for (var t = MarriageRules.PILL_IDS.Length; t >= 1 && tier == 0; t--)
            {
                var id = MarriageRules.PILL_IDS[t - 1];
                var holder = mother.GetUnitPropCount(id) > 0 ? mother : father.GetUnitPropCount(id) > 0 ? father : null;
                if (holder == null) continue;
                holder.RemoveUnitProp(id, 1);
                tier = t;
            }
            if (tier == 0) return 0;
            var rules = PregnancyRules.Of(father.GetUnitId(), mother.GetUnitId());
            var yearly = BirthChance(lived, (father.GetGradeLvl() + mother.GetGradeLvl()) / 2f, born);
            var fatigue = Math.Max(FatigueLevelOf(father.GetUnitId()), FatigueLevelOf(mother.GetUnitId()));
            var chance = MarriageRules.ActChance(yearly, tier, rules.ChanceMultiplier, fatigue, true);
            if (CommonTool.Random(0f, 100f).IsBetween(0f, chance))
                Conceive(father, mother, cur, rules);
            return tier;
        }

        /// <summary>The strongest fertility pill of the player's bag swallowed: its tier (0: none).</summary>
        public static int SwallowPill()
        {
            for (var tier = MarriageRules.PILL_IDS.Length; tier >= 1; tier--)
            {
                var id = MarriageRules.PILL_IDS[tier - 1];
                if (Player.GetUnitPropCount(id) <= 0) continue;
                Player.RemoveUnitProp(id, 1);
                TaoistLogEvent.Log("log_family_pill", GameTool.LS("family_pill_n" + tier));
                return tier;
            }
            return 0;
        }

        /// <summary>The destiny of the fatigue level of a unit (none at 0; one level at a time).</summary>
        public void ApplyFatigue(WorldUnitBase u)
        {
            if (u == null) return;
            var lvl = FatigueLevelOf(u.GetUnitId());
            try
            {
                for (var i = 0; i < FATIGUE_LUCK_IDS.Length; i++)
                {
                    var want = i + 1 == lvl;
                    var has = u.GetLuck(FATIGUE_LUCK_IDS[i]) != null;
                    if (want && !has) u.AddLuck(FATIGUE_LUCK_IDS[i]);
                    else if (!want && has) u.DelLuck(FATIGUE_LUCK_IDS[i]);
                }
            }
            catch (Exception ex) { DebugHelper.WriteLine($"FamilyEvent.ApplyFatigue: {ex.Message}"); }
        }

        /// <summary>Months of rest: the fatigue of everybody goes down, the destinies follow.</summary>
        public void RestMonthly(int months)
        {
            foreach (var id in Fatigue.Keys.ToList())
            {
                var f = MarriageRules.Rest(Fatigue[id], months);
                if (f <= 0f) Fatigue.Remove(id); else Fatigue[id] = f;
                ApplyFatigue(Unit(id));
            }
        }

        /// <summary>Mood of a unit up (or down), within 0..MoodMax.</summary>
        public static int AddMood(WorldUnitBase u, int delta)
        {
            if (u == null || delta == 0) return 0;
            var max = u.GetProperty<int>(UnitPropertyEnum.MoodMax);
            var mood = u.GetProperty<int>(UnitPropertyEnum.Mood);
            var add = Math.Max(-mood, Math.Min(max - mood, delta));
            if (add != 0) u.AddProperty<int>(UnitPropertyEnum.Mood, add);
            return add;
        }

        // ------------------------------------------------------------------ the pill as a gift

        /// <summary>The player gave items to an NPC (FamilyPatches.GiftPatch): the fertility pills among them change its
        /// intimacy (MarriageRules.GiftIntim), with a message.</summary>
        /// <summary>The last fertility pills given (tests, TX-17): (NPC id, intimacy change), null: none since the reset.</summary>
        public static (string npcId, int intim)? LastGift { get; set; }

        public static void OnGift(WorldUnitBase npc, IEnumerable<KeyValuePair<int, int>> items)
        {
            if (npc == null || npc.IsPlayer() || Player == null) return;
            var total = 0;
            var maxTier = 0;
            foreach (var kv in items)
            {
                var tier = MarriageRules.PillTier(kv.Key);
                if (tier == 0 || kv.Value <= 0) continue;
                total += MarriageRules.GiftIntim(IsMan(npc), IsPartnerOfPlayer(npc), tier) * kv.Value;
                maxTier = Math.Max(maxTier, tier);
            }
            if (maxTier == 0 || total == 0) return;
            ChangeIntim(Rel(npc), Player.GetUnitId(), total);
            LastGift = (npc.GetUnitId(), total);
            var key = total < 0 ? "family_gift_offended" : IsPartnerOfPlayer(npc) ? "family_gift_partner" : "family_gift_man";
            var text = string.Format(GameTool.LS(key), npc.GetName(), total);
            TaoistLogEvent.Log(key, npc.GetName(), total);
            DebugHelper.WriteLine($"FamilyEvent: fertility pill given to {npc.GetName()}: intimacy {total:+0;-0}");
            ModLib.Mod.ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(text, new List<string> { GameTool.LS("family_night_o1") }, null, npc, Player), 300);
        }
    }
}
