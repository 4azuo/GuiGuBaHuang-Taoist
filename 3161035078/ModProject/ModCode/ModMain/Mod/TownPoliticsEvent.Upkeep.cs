using MOD_nE7UL2.Helper;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The resources at work and the unrest (after step 7, design sections 7, 3 and 13):
    /// - the city wall costs Azure Granite (EstateEvent.UpgradeWall);
    /// - Mystic Iron arms the town guards every year (more guards in a seize or a massacre, more lives defending);
    /// - the mortals need Spirit Herbs every year: a town short of them buys them when rich, else a plague may come;
    /// - a town of low stability riots: its master crushes it, appeases it or lets it burn (the player is asked);
    /// - the vassals send troops to the wars of their overlord (more lives, a little loyalty spent);
    /// - the NPCs are stopped at a sealed border too (sent back, a few slip through).
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>Town ids whose guards are armed this year (their iron paid).</summary>
        public List<string> Armed { get; set; } = new List<string>();
        /// <summary>Town id -> the game year of its last plague.</summary>
        public Dictionary<string, int> Plagues { get; set; } = new Dictionary<string, int>();
        /// <summary>Town id -> the game year of its last riot.</summary>
        public Dictionary<string, int> Riots { get; set; } = new Dictionary<string, int>();

        // ------------------------------------------------------------------ queries

        public static bool IsArmed(MapBuildBase b) => Enabled && b != null && Instance.Armed.Contains(b.buildData.id);

        /// <summary>The guards of a town: 2 + 2 a palace level (MeritEvent.GuardCount), x1.5 armed.</summary>
        public static int GuardsOf(MapBuildTown town) =>
            Rules.ArmedGuards(MeritEvent.GuardCount(EstateEvent.Get(town)?.PalaceLevel ?? 1), IsArmed(town));

        /// <summary>The iron a town spends a year on its guards.</summary>
        public static long GuardIronOf(MapBuildTown town) => Rules.GuardIron(Area(town), MeritEvent.GuardCount(EstateEvent.Get(town)?.PalaceLevel ?? 1));

        /// <summary>The herbs a town needs a year.</summary>
        public static long HerbNeedOf(MapBuildTown town) => Rules.HerbNeed(Mortals(town));

        /// <summary>The granite of the next level of the city wall (0 without the politics).</summary>
        public static long WallGraniteOf(MapBuildTown town, int nextLevel) => !Enabled || town == null ? 0 : Rules.WallGranite(Area(town), nextLevel);

        /// <summary>The town holds the granite of the next wall level.</summary>
        public static bool HasWallGranite(MapBuildTown town, int nextLevel) => !Enabled || StockOf(town, Res.Granite) >= WallGraniteOf(town, nextLevel);

        /// <summary>The wall was raised: its granite taken from the stock.</summary>
        public static void PayWallGranite(MapBuildTown town, int nextLevel)
        {
            if (Enabled) AddStock(town, Res.Granite, -WallGraniteOf(town, nextLevel));
        }

        /// <summary>The lives of a town's side by its armed guards (defending) and its vassals' troops (both ways).</summary>
        public static double UpkeepLivesRate(MapBuildBase b, bool defending)
        {
            if (!Enabled || b == null || IsSect(b)) return 1;
            var r = defending && IsArmed(b) ? Rules.ARMED_LIVES : 1;
            return r * Rules.TroopsRate(TroopsOf(b).Count);
        }

        /// <summary>The vassal towns that send troops to their overlord's wars (loyalty 40 or more; not the protectorates of a sect).</summary>
        public static List<MapBuildBase> TroopsOf(MapBuildBase overlord) =>
            VassalsOf(overlord).Where(v => !IsSect(v) && BondOf(v) is Vassal bond && !bond.Protectorate && bond.Loyalty >= Rules.TROOPS_LOYALTY).ToList();

        /// <summary>A war of the overlord ended: the vassals that sent troops lose a little loyalty.</summary>
        public static void TroopsCalled(MapBuildBase overlord)
        {
            if (!Enabled || overlord == null) return;
            foreach (var v in TroopsOf(overlord)) BondOf(v).Loyalty = Math.Max(0, BondOf(v).Loyalty - Rules.TROOPS_CALL);
        }

        // ------------------------------------------------------------------ the year

        /// <summary>A year of the towns: herbs (a plague when short), iron for the guards, riots; after ResourcesYear (the stocks made).</summary>
        public static void UpkeepYear(Func<double> roll)
        {
            var years = Math.Max(1, ModLib.Mod.ModMaster.YearsPassed);
            foreach (var town in ModMain.Store.Towns)
            {
                try
                {
                    HerbsYear(town, years, roll);
                    GuardsYear(town, years);
                    if (roll() < Rules.RiotChance(StabilityOf(town))) Riot(town);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.UpkeepYear {town?.name}: {ex.Message}"); }
            }
        }

        /// <summary>The herbs of a year: from the stock, the lack bought when the budget is rich (BUY_RESERVE), else a plague with PLAGUE_CHANCE.</summary>
        public static void HerbsYear(MapBuildTown town, int years, Func<double> roll)
        {
            var need = HerbNeedOf(town) * years;
            var have = StockOf(town, Res.Herb);
            var used = Math.Min(have, need);
            AddStock(town, Res.Herb, -used);
            var lack = need - used;
            if (lack <= 0) return;
            var price = Rules.Price(Res.Herb, MapBuildPropertyEvent.GetBaseTax(town), true) * lack;
            if (MapBuildPropertyEvent.GetBuildProperty(town) > price * Rules.BUY_RESERVE)
            {
                MapBuildPropertyEvent.AddBuildProperty(town, -price);
                return;
            }
            if (roll() < Rules.PLAGUE_CHANCE) Plague(town);
        }

        /// <summary>A plague: the mortals fall, the stability too; a log when the player is in the town or its council.</summary>
        public static void Plague(MapBuildTown town)
        {
            var e = EstateEvent.Instance == null ? null : EstateEvent.Get(town);
            if (e != null) e.Population = (long)Math.Round(e.Population * Rules.PLAGUE_MORTALS);
            AddStability(town, Rules.PLAGUE_STABILITY);
            Instance.Plagues[town.buildData.id] = Year;
            TaoistLogEvent.LogIf(Related(town), "log_politics_plague", town.name);
        }

        /// <summary>The iron of the guards: paid in full from the stock, the guards are armed for the year; else not.</summary>
        public static void GuardsYear(MapBuildTown town, int years)
        {
            var cost = GuardIronOf(town) * years;
            var id = town.buildData.id;
            if (StockOf(town, Res.Iron) >= cost && cost > 0)
            {
                AddStock(town, Res.Iron, -cost);
                if (!Instance.Armed.Contains(id)) Instance.Armed.Add(id);
            }
            else Instance.Armed.Remove(id);
        }

        /// <summary>A riot: the player master is asked (crush, appease, let it burn); an NPC master answers by its nature; no master: it burns.</summary>
        public static void Riot(MapBuildTown town)
        {
            Instance.Riots[town.buildData.id] = Year;
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (Alive(master) && master.IsPlayer() && CanAsk())
            {
                AskRiot(town);
                return;
            }
            var answer = !Alive(master) || master.IsPlayer() ? Rules.RiotAnswer.Ignore : Rules.NpcRiotAnswer(IsKind(master), MapBuildPropertyEvent.GetBuildProperty(town));
            AnswerRiot(town, answer);
        }

        public static string RiotOption(MapBuildTown town, Rules.RiotAnswer a) =>
            a == Rules.RiotAnswer.Crush ? string.Format(GameTool.LS("politics_riot_crush"), (int)Math.Round((1 - Rules.CRUSH_MORTALS) * 100), Rules.CRUSH_STABILITY)
            : a == Rules.RiotAnswer.Appease ? string.Format(GameTool.LS("politics_riot_appease"), AppeaseCost(town), Rules.APPEASE_STABILITY)
            : string.Format(GameTool.LS("politics_riot_ignore"), (int)Math.Round(Rules.RIOT_LOOT * 100));

        /// <summary>The player, master of the town, answers the riot (a drama): crush, appease, let it burn.</summary>
        public static void AskRiot(MapBuildTown town)
        {
            var opts = new List<string> { RiotOption(town, Rules.RiotAnswer.Crush), RiotOption(town, Rules.RiotAnswer.Appease), RiotOption(town, Rules.RiotAnswer.Ignore) };
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_riot_ask"), town.name, StabilityOf(town)), opts,
                x => AnswerRiot(town, (Rules.RiotAnswer)Math.Max(0, Math.Min(2, x.id % 10))));
        }

        public static long AppeaseCost(MapBuildTown town) => (long)Math.Round(Math.Max(0, MapBuildPropertyEvent.GetBuildProperty(town)) * Rules.APPEASE_COST);

        /// <summary>The answer to a riot applied: crush (mortals x0.95, +10), appease (10 % of the budget, +15), let it burn (the budget -10 %, mortals x0.98).</summary>
        public static void AnswerRiot(MapBuildTown town, Rules.RiotAnswer answer)
        {
            var e = EstateEvent.Instance == null ? null : EstateEvent.Get(town);
            switch (answer)
            {
                case Rules.RiotAnswer.Crush:
                    if (e != null) e.Population = (long)Math.Round(e.Population * Rules.CRUSH_MORTALS);
                    AddStability(town, Rules.CRUSH_STABILITY);
                    break;
                case Rules.RiotAnswer.Appease:
                    MapBuildPropertyEvent.AddBuildProperty(town, -AppeaseCost(town));
                    AddStability(town, Rules.APPEASE_STABILITY);
                    break;
                default:
                    MapBuildPropertyEvent.AddBuildProperty(town, -(long)Math.Round(Math.Max(0, MapBuildPropertyEvent.GetBuildProperty(town)) * Rules.RIOT_LOOT));
                    if (e != null) e.Population = (long)Math.Round(e.Population * Rules.RIOT_MORTALS);
                    break;
            }
            TaoistLogEvent.LogIf(Related(town), $"log_politics_riot_{(int)answer}", town.name);
        }

        // ------------------------------------------------------------------ the NPCs at a sealed border

        // the point and area of each NPC at the last month (plain ints: no Unity type in a static field, see LastPoint)
        private static readonly Dictionary<string, int[]> npcLast = new Dictionary<string, int[]>();

        /// <summary>The NPCs seen at the last month are forgotten (a load).</summary>
        public static void ResetNpcBorder() => npcLast.Clear();

        /// <summary>
        /// A month of an NPC: when it stepped from a sealed area into an odd area next to it, it is sent back where it was
        /// (BORDER_SLIP: it slips through). Exempt: the leader and its council, a unit going home (its town or sect there),
        /// the player's family and hired people.
        /// </summary>
        public static void NpcBorderMonth(WorldUnitBase u, Func<double> roll)
        {
            if (!Alive(u) || u.IsPlayer()) return;
            var id = u.GetUnitId();
            var pos = u.GetUnitPos();
            var area = u.GetUnitPosAreaId();
            npcLast.TryGetValue(id, out var last);
            npcLast[id] = new[] { pos.x, pos.y, area };
            if (last == null || last[2] == area || last[2] <= 0) return;
            var sealedBy = SealedBy(last[2], area);
            if (sealedBy == 0 || NpcExempt(u, sealedBy, area) || roll() < Rules.BORDER_SLIP) return;
            u.SetUnitPos(new UnityEngine.Vector2Int(last[0], last[1]));
            npcLast[id] = last;
        }

        /// <summary>An NPC that may cross a sealed border: the leader, its council, one going home, the player's people.</summary>
        public static bool NpcExempt(WorldUnitBase u, int sealedArea, int toArea)
        {
            if (LeaderUnit(sealedArea)?.GetUnitId() == u.GetUnitId()) return true;
            var b = LeaderBuild(sealedArea);
            if (b != null && InCouncil(b, u)) return true;
            if (AreaOf(MapBuildPropertyEvent.GetGuardTown(u)) == toArea) return true;
            try { if (u.data.school != null && AreaOf(u.data.school) == toArea) return true; } catch { }
            return FamilyEvent.IsFamilyOfPlayer(u) || HirePeopleEvent.IsHired(u);
        }
    }
}
