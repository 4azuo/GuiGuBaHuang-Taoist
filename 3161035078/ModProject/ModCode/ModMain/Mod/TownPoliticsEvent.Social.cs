using ModLib.Helper;
using MOD_nE7UL2.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;
using Social = MOD_nE7UL2.Helper.SocialRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// 6.6.4: the life of the towns between their cultivators.
    /// - Meetings (SocialMonth): each month an NPC standing in a town meets another one there with SocialRules.MEET_CHANCE
    ///   (at most MEETINGS_A_TOWN a town): a chat, a drink, a talk on the Dao (+), a quarrel, a brawl (-), by their sides,
    ///   their natures and their intimacy (SocialRules.BadChance); the intimacy moves both ways.
    /// - Conflicts (ConflictBonds): a town war / a siege of a sect: the members of the two sides hate each other
    ///   (CONFLICT_ENEMY), the members of a side hold together (CONFLICT_ALLY).
    /// - The clans' goods (ClanGoodsYear): each year every clan of a town gives its stocks goods by the districts of its
    ///   houses (PoliticsRules.ClanGoods); the stones of a clan go through the house tax only (EstateEvent.MonthTown).
    /// </summary>
    public partial class TownPoliticsEvent
    {
        private static bool Npc(WorldUnitBase u) => Alive(u) && !u.IsPlayer();

        /// <summary>A month of meetings in every town (roll: 0..1).</summary>
        public static int SocialMonth(Func<double> roll)
        {
            var chance = ModLib.Mod.ModMaster.ChanceOver((float)(Social.MEET_CHANCE * 100), ModLib.Mod.ModMaster.MonthsPassed) / 100.0;
            var byTown = new Dictionary<string, List<WorldUnitBase>>();
            foreach (var u in ModMain.Store?.WUnits ?? new WorldUnitBase[0])
            {
                if (!Npc(u)) continue;
                var t = u.GetMapBuild<MapBuildTown>();
                if (t == null) continue;
                if (!byTown.TryGetValue(t.buildData.id, out var l)) byTown[t.buildData.id] = l = new List<WorldUnitBase>();
                l.Add(u);
            }
            var n = 0;
            foreach (var units in byTown.Values)
            {
                if (units.Count < 2) continue;
                var met = 0;
                foreach (var a in units)
                {
                    if (met >= Social.MEETINGS_A_TOWN) break;
                    if (roll() >= chance) continue;
                    var b = units[(int)(roll() * units.Count) % units.Count];
                    if (b.GetUnitId() == a.GetUnitId()) continue;
                    Meet(a, b, roll(), roll());
                    met++;
                }
                n += met;
            }
            if (n > 0) DebugHelper.WriteLine($"TownPoliticsEvent: {n} meetings in the towns");
            return n;
        }

        /// <summary>Two cultivators meet (rolls 0..1): the meeting, and the intimacy both ways.</summary>
        public static Social.Meeting Meet(WorldUnitBase a, WorldUnitBase b, double roll, double kind)
        {
            var intim = a.data.unitData.relationData.GetIntim(b);
            var badA = ClanElderEvent.BadNature(a); var badB = ClanElderEvent.BadNature(b);
            var bad = Social.BadChance(MeritEvent.Side(a), MeritEvent.Side(b), badA, badB, intim);
            var m = Social.Pick(roll, kind, bad, badA || badB);
            var d = Social.IntimOf(m);
            FamilyEvent.ChangeIntim(a.data.unitData.relationData, b.GetUnitId(), d);
            FamilyEvent.ChangeIntim(b.data.unitData.relationData, a.GetUnitId(), d);
            return m;
        }

        /// <summary>The members of a side of a conflict: a town's council, a sect's council (NPCs).</summary>
        public static List<WorldUnitBase> SideOf(MapBuildBase b)
        {
            if (b == null) return new List<WorldUnitBase>();
            var t = b.TryCast<MapBuildTown>();
            if (t != null && !IsSect(b)) return MapBuildPropertyEvent.GetTownGuardians(t).Where(Npc).ToList();
            var s = b.TryCast<MapBuildSchool>();
            return s == null ? new List<WorldUnitBase>() : SectCouncil(s).Select(x => x.Unit).Where(Npc).ToList();
        }

        /// <summary>A conflict between two towns / a town and a sect: the sides hate each other, each side holds together.</summary>
        public static void ConflictBonds(MapBuildBase a, MapBuildBase b)
        {
            var sa = SideOf(a); var sb = SideOf(b);
            foreach (var x in sa)
                foreach (var y in sb)
                {
                    FamilyEvent.ChangeIntim(x.data.unitData.relationData, y.GetUnitId(), Social.CONFLICT_ENEMY);
                    FamilyEvent.ChangeIntim(y.data.unitData.relationData, x.GetUnitId(), Social.CONFLICT_ENEMY);
                }
            foreach (var side in new[] { sa, sb })
                foreach (var x in side)
                    foreach (var y in side)
                        if (x.GetUnitId() != y.GetUnitId())
                            FamilyEvent.ChangeIntim(x.data.unitData.relationData, y.GetUnitId(), Social.CONFLICT_ALLY);
        }

        /// <summary>The goods a clan gives its town this year: its houses there (main plots of its head), by their districts (PoliticsRules.ClanGoods).</summary>
        public static long[] ClanGoods(MapBuildTown town, string headId)
        {
            var rs = new long[Rules.RES_COUNT];
            if (town == null || headId == null || EstateEvent.Instance == null || !EstateEvent.Instance.Towns.TryGetValue(town.buildData.id, out var e))
                return rs;
            var area = Area(town);
            foreach (var p in e.Plots.Where(x => x.OwnerId == headId && x.Level > 0 && x.MainIndex == null && !EstateEvent.IsRuin(x)))
            {
                var cg = Rules.ClanGoods(EstateEvent.DistrictOf(p.District).Code, p.Level, area);
                for (var i = 0; i < rs.Length; i++) rs[i] += cg[i];
            }
            return rs;
        }

        /// <summary>The goods as a text: "45 Timber, 2 Pearls".</summary>
        public static string GoodsText(long[] goods) =>
            string.Join(", ", Enumerable.Range(0, goods.Length).Where(i => goods[i] > 0).Select(i => $"{goods[i]:#,##0} {ResName((Res)i)}"));

        /// <summary>Each year: every clan of every town gives the goods of its houses (by district) to the town's stocks (the
        /// player's clan too: a Taoist log line). Returns the units given.</summary>
        public static long ClanGoodsYear()
        {
            long total = 0;
            foreach (var town in ModMain.Store?.Towns ?? new MapBuildTown[0])
            {
                if (town == null) continue;
                foreach (var hid in ClanEvent.Heads(town))
                {
                    var goods = ClanGoods(town, hid);
                    if (goods.Sum() <= 0) continue;
                    for (var i = 0; i < goods.Length; i++) if (goods[i] > 0) AddStock(town, (Res)i, goods[i]);
                    total += goods.Sum();
                    var head = FamilyEvent.Unit(hid);
                    if (ClanEvent.Members(head).Any(x => x.IsPlayer()))
                        TaoistLogEvent.Log("log_clan_goods", ClanEvent.ClanName(head), town.name, GoodsText(goods));
                }
            }
            if (total > 0) DebugHelper.WriteLine($"TownPoliticsEvent: clans' goods {total:#,##0}");
            return total;
        }
    }
}
