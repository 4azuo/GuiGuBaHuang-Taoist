using ModLib.Attributes;
using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Settings of the town estates, read from ModConf/estate_configs.json (pictures, sizes, rates, prices); the defaults
    /// below are the same as the file, used when it is missing or a value is left out.
    /// Pictures: "Atlas/Sprite" of the game (GuiGuBaHuang-ModLib/docs/GameAssets, Buildings tab).
    /// </summary>
    public class EstateConfig
    {
        public const string FILE = "estate_configs.json";

        public class _Population
        {
            /// <summary>Base population by the town level 1..6 (TownPoliticsEvent; without it: a town 1, a city 3).</summary>
            public List<long> LevelBase { get; set; } = new List<long> { 3000, 4500, 7000, 10500, 15500, 23000 };
            /// <summary>The base + this share per area above 1, at most AreaMax times the base.</summary>
            public float PerArea { get; set; } = 0.10f;
            public float AreaMax { get; set; } = 2.0f;
            /// <summary>Residents attracted by the budget: budget / base tax x this (at most the base population).</summary>
            public long BudgetBonus { get; set; } = 5;
            /// <summary>Share of the gap to the target the population moves a month.</summary>
            public float MoveRate { get; set; } = 0.05f;
            /// <summary>Mortal tax = population x base tax / this.</summary>
            public long MortalTaxDivisor { get; set; } = 1000;
            /// <summary>
            /// Tax factor of the population = TaxBase - TaxSlope x tax rate (TaxMin - TaxMax). The mortal tax grows with
            /// rate x factor: the defaults make it best at a rate about 2 (x1.4 of rate 1); rate 4 is x0.4, rate 10 x0.3.
            /// </summary>
            public float TaxBase { get; set; } = 1.3f;
            public float TaxSlope { get; set; } = 0.3f;
            public float TaxMin { get; set; } = 0.03f;
            public float TaxMax { get; set; } = 1.15f;
            /// <summary>Tax rate an NPC town master sets every year (random between the two).</summary>
            public float[] NpcTaxRate { get; set; } = { 0.5f, 3.5f };
            public int PerHouseLevel { get; set; } = 300;
            public float PerPalaceLevel { get; set; } = 0.20f;
            /// <summary>The palace also raises the yearly budget of the town (MapBuildPropertyEvent): + this a level above 1.</summary>
            public float PalaceYearlyBudget { get; set; } = 0.25f;
            /// <summary>Every sub-building of the town (portal, auction, factory, markets, bounty board): target + this share.</summary>
            public float PerTownBuilding { get; set; } = 0.08f;
            /// <summary>Every sub-building of the town: the monthly move toward the target + this.</summary>
            public float MoveRatePerTownBuilding { get; set; } = 0.01f;
        }

        /// <summary>
        /// Prices. Houses, land and rooms: in "price taxes" = HouseTax x area x AreaWeight (area 10: x5), x2 in a city,
        /// inflation applied, the same for every buyer. The palace and the wall: in plain base taxes of the town (5 x 2^area,
        /// x2 in a city), paid from its budget.
        /// </summary>
        public class _Prices
        {
            public float HouseTax { get; set; } = 100f;
            public float AreaWeight { get; set; } = 0.5f;
            public float Land { get; set; } = 400;
            /// <summary>House level 1; x BuildGrowth every level.</summary>
            public float Build { get; set; } = 1200;
            public float BuildGrowth { get; set; } = 2.0f;
            /// <summary>Palace level 2 in plain base taxes; x PalaceGrowth every level (paid from the town budget).</summary>
            public float Palace { get; set; } = 7000;
            public float PalaceGrowth { get; set; } = 1.35f;
            /// <summary>An NPC master expands the palace when the budget is this many times its cost.</summary>
            public float NpcPalaceBudget { get; set; } = 1.5f;
            /// <summary>City wall level 2 (from the town budget); x WallGrowth every level.</summary>
            public float Wall { get; set; } = 3000;
            public float WallGrowth { get; set; } = 1.5f;
            /// <summary>Room level 1; x RoomGrowth every level.</summary>
            public float Room { get; set; } = 1500;
            public float RoomGrowth { get; set; } = 2.0f;
            /// <summary>Mortals bought out of a plot a bigger house takes: this share of their building.</summary>
            public float BuyOutMortals { get; set; } = 0.5f;
            /// <summary>Moving a house or the palace (6.6.4, EstateEvent.Move.cs): a fee of this share of the building of its level.</summary>
            public float MoveFee { get; set; } = 0.5f;
            /// <summary>Sub-buildings of the towns (BuildingArrangeEvent, paid from the town budget): x this (not the sects').</summary>
            public float TownBuildingCost { get; set; } = 5f;
            /// <summary>
            /// The towns and sects of the NPCs build a sub-building (BuildingArrangeEvent) only when the budget is this many
            /// times its cost: a reserve is kept (a third of the budget at 1.5). The player builds with the cost alone.
            /// </summary>
            public float NpcBuildingBudget { get; set; } = 1.5f;
            /// <summary>
            /// The most the player pays for one thing (land, building, room, upgrade). Big prices are paid with spirit
            /// notes (SpiritNoteEvent): his spirit stones are an int (at most 2,147,483,647), the notes are not limited so.
            /// </summary>
            public long MaxPrice { get; set; } = 1000000000000;
        }

        public class _House
        {
            public string Sprite { get; set; }
            /// <summary>Plots taken (width x height cells of the town map).</summary>
            public int Width { get; set; } = 1;
            public int Height { get; set; } = 1;
            /// <summary>Monthly tax, in base taxes of the town (x the price of the district).</summary>
            public float Tax { get; set; } = 1;
            /// <summary>Cultivation grade needed to build it.</summary>
            public int Grade { get; set; } = 1;
        }

        public class _District
        {
            public int Prosperity { get; set; }
            /// <summary>Factor of the land price and of the house tax.</summary>
            public float Price { get; set; } = 1;
            /// <summary>Level of the mortals' houses (their buy-out price).</summary>
            public int MortalLevel { get; set; } = 1;
            /// <summary>Ground of the plots, "#RRGGBBAA".</summary>
            public string Color { get; set; }
            /// <summary>Pictures of the mortals' houses.</summary>
            public List<string> Sprites { get; set; } = new List<string>();
        }

        public class _Map
        {
            /// <summary>Size of the town map (cells w, h) by the town level 1..6 (TownPoliticsEvent; without it: a town 1, a
            /// city 3): more and smaller plots a level. A town that rises grows its map around the old one (ExpandMap).</summary>
            public List<int[]> LevelSizes { get; set; } = new List<int[]> { new[] { 26, 17 }, new[] { 29, 18 }, new[] { 32, 20 }, new[] { 35, 22 }, new[] { 38, 24 }, new[] { 42, 26 } };
            public int[] TownPalace { get; set; } = { 4, 3 };
            public int[] CityPalace { get; set; } = { 5, 3 };
            /// <summary>Every plot is at most this many cells from a road (alleys are cut until it is so).</summary>
            public int RoadReach { get; set; } = 3;
            /// <summary>Plots of a district block that gets its name on the map.</summary>
            public int LabelBlock { get; set; } = 6;
            /// <summary>Names of a district shown on the map at most (its biggest blocks).</summary>
            public int MaxLabels { get; set; } = 3;
            /// <summary>Width of the roads drawn on the map, share of a cell's height (the rest of the cell: ground).</summary>
            public float MainRoadWidth { get; set; } = 0.5f;
            public float AlleyWidth { get; set; } = 0.25f;
            /// <summary>Decoration: pictures of the trees of the woods cells, of the people on the main roads (a share of them).</summary>
            public List<string> Trees { get; set; } = new List<string>
            {
                "CommonMapGrid/linggendashu", "CommonMapGrid/linggendashu2", "CommonMapGrid/lingguoshu1", "CommonMapGrid/zhulin",
            };
            public List<string> People { get; set; } = new List<string>
            {
                "VillageCommon/cunzhuangNPC03", "VillageCommon/cunzhuangNPC04", "VillageCommon/cunzhuangNPC05", "VillageCommon/cunzhuangNPC06",
            };
            public float PeopleChance { get; set; } = 0.12f;
            /// <summary>City walls: highest level; defense of the defenders: + WallDefense at level 1, + WallDefensePerLevel a level above.</summary>
            public int WallMax { get; set; } = 5;
            public float WallDefense { get; set; } = 0.10f;
            public float WallDefensePerLevel { get; set; } = 0.05f;
            /// <summary>A wall around the cities (not the towns), gates where the main roads leave it.</summary>
            public bool Wall { get; set; } = true;
            /// <summary>Chances of the landscape of a town, any mix: a river, a lake, woods (outside the town).</summary>
            public float RiverChance { get; set; } = 0.4f;
            public float LakeChance { get; set; } = 0.35f;
            public float WoodsChance { get; set; } = 0.5f;
            /// <summary>
            /// How wild a town is by its level 1..6 (1 .. 0): the chances above x (0.4 + 1.2 x wild); woods on more sides and
            /// deeper, a wider river, a bigger lake; Groves / Ponds x wild little groves and ponds among the houses.
            /// </summary>
            public List<float> Wild { get; set; } = new List<float> { 1f, 0.8f, 0.6f, 0.4f, 0.2f, 0f };
            public int Groves { get; set; } = 6;
            /// <summary>The share of a town map left to woods and water by the town level 1..6: woods grow in from the edge
            /// until it is so (a young town in the wilds, a big one in open land).</summary>
            public List<float> Nature { get; set; } = new List<float> { 0.60f, 0.55f, 0.48f, 0.40f, 0.30f, 0.15f };
            public int Ponds { get; set; } = 3;
            /// <summary>Chance weights of the main roads: crossroads, T crossing, ring road, two streets.</summary>
            public float[] RoadWeights { get; set; } = { 1, 1, 1, 1 };
            /// <summary>Colors "#RRGGBBAA": Ground, MainRoad, Alley, Water, Woods, Mine (the player's plots), Owned (an NPC's house), Palace.</summary>
            public Dictionary<string, string> Colors { get; set; } = new Dictionary<string, string>
            {
                ["Ground"] = "#E0D9C28C",
                ["MainRoad"] = "#6B6154D9",
                ["Alley"] = "#A89C85B3",
                ["Water"] = "#6194B3CC",
                ["Woods"] = "#668C5CA6",
                ["Mine"] = "#FFCC33E6",
                ["Owned"] = "#8FA8C7B3",
                ["Ruin"] = "#6E625AB3",
                ["Palace"] = "#BF4D3373",
                ["Wall"] = "#5C4F42F2",
                ["Wave"] = "#C9E2EEB3",
                ["Rail"] = "#4A3B2EF2",
            };
        }

        public class _Rooms
        {
            public int MaxLevel { get; set; } = 3;
            /// <summary>Quiet room: cultivation exp a month, share of the phase a level.</summary>
            public float QuietExp { get; set; } = 0.02f;
            /// <summary>Training ground: body refining exp a month a level.</summary>
            public int TrainingExp { get; set; } = 40;
            /// <summary>Herb garden: herbs a month a level, at most GardenCap a level.</summary>
            public int GardenHerbs { get; set; } = 1;
            public int GardenCap { get; set; } = 12;
            /// <summary>Spirit gathering array: Qi gathered in the town, + a level.</summary>
            public float ArrayQi { get; set; } = 0.15f;
            /// <summary>Ancestral hall: household upkeep, - a level.</summary>
            public float HallUpkeep { get; set; } = 0.10f;
        }

        /// <summary>The town map lives: the mortals' houses grow, NPC cultivators buy and upgrade houses.</summary>
        public class _Growth
        {
            /// <summary>A month, the chance that one mortal house of a town grows a level (or shrinks back when over its cap).</summary>
            public float MortalChance { get; set; } = 0.05f;
            /// <summary>Levels a mortal house can grow above its district's: +1 when the population is at least
            /// MortalPopulation x the base, +1 on a plot of prosperity MortalProsperity or more.</summary>
            public int MortalMaxBonus { get; set; } = 2;
            public float MortalPopulation { get; set; } = 1.0f;
            public int MortalProsperity { get; set; } = 70;
            /// <summary>Residents a grown level of a mortal house adds to the target population.</summary>
            public int PerMortalLevel { get; set; } = 30;
            /// <summary>NPC cultivators buy houses (paid in spirit stones, at most NpcSpend of theirs; one house each).</summary>
            public bool Npc { get; set; } = true;
            /// <summary>A month, the chance an NPC staying in a town without a house buys one, or upgrades the one it has.</summary>
            public float NpcBuyChance { get; set; } = 0.02f;
            public float NpcUpgradeChance { get; set; } = 0.03f;
            public float NpcSpend { get; set; } = 0.5f;
            /// <summary>At most this share of the plots of a town owned by NPCs (the rest for the mortals and the player).</summary>
            public float NpcShare { get; set; } = 0.25f;
            /// <summary>An NPC buys in a town of the area where it is; from this grade it prefers a city, below a small town.</summary>
            public int NpcCityGrade { get; set; } = 5;
            /// <summary>A month, the chance that an NPC with a home (its house, or its family's) goes back to its town.</summary>
            public float NpcHomeChance { get; set; } = 0.03f;
        }

        /// <summary>
        /// Cultivator clans of a town (ClanEvent): a cultivator with a house there and the living family (spouse, children,
        /// grandchildren). Two clans of a town have a relation -100..100: a base (random at first, StartRelation) moved by
        /// their fights, + MemberWeight x the mean intimacy between their members, + MarriageBonus a marriage between them.
        /// Yearly, hostile clans (HostileAt or less) brawl with the chance BrawlChance (a descendant against another; the loser
        /// hurt, dead with BrawlDeath); bitter enemies (WarAt or less) go to war with WarChance (every member fights; the
        /// losers die with WarDeath, lose their house; a clan without members is wiped out). The player's family is a clan
        /// when the player has a house; the player is asked to step in (a real battle) when it or an ally (AllyAt) is in it.
        /// </summary>
        public class _Clans
        {
            public bool Enabled { get; set; } = true;
            public int MinMembers { get; set; } = 2;
            public int[] StartRelation { get; set; } = { -40, 40 };
            public float MemberWeight { get; set; } = 0.5f;
            public int MarriageBonus { get; set; } = 25;
            public int HostileAt { get; set; } = -30;
            public int WarAt { get; set; } = -70;
            public int AllyAt { get; set; } = 50;
            public float BrawlChance { get; set; } = 0.01f;
            public float WarChance { get; set; } = 0.002f;
            public float BrawlDeath { get; set; } = 0.05f;
            public float WarDeath { get; set; } = 0.25f;
            /// <summary>Base relation after a brawl, a death in it, a war.</summary>
            public int BrawlRelation { get; set; } = -15;
            public int DeathRelation { get; set; } = -40;
            public int WarRelation { get; set; } = -50;
            /// <summary>Age (years) a child or grandchild needs to head the clan after the head's death (a younger one only when no one else is left).</summary>
            public int HeirAge { get; set; } = 16;
            /// <summary>A mansion with no one left to carry on its clan falls into ruin for RuinMonths, then is split into plots for the mortals; meanwhile, each year with RuinTakeChance, a clan of the town that can pay RuinPrice x its land price takes it as its seat.</summary>
            public int RuinMonths { get; set; } = 36;
            public float RuinTakeChance { get; set; } = 0.2f;
            public float RuinPrice { get; set; } = 0.5f;
        }

        /// <summary>
        /// Clan elders (ClanElderEvent): cultivators of no kin who guard a clan, paid by it; they vote on its wars.
        /// </summary>
        public class _Elders
        {
            public bool Enabled { get; set; } = true;
            /// <summary>Grade an elder needs: the area of the clan's town + this (1..10).</summary>
            public int GradeOverArea { get; set; } = 1;
            /// <summary>Elders a clan can keep, by the level of its house (1..6).</summary>
            public int[] MaxElders { get; set; } = { 1, 1, 2, 2, 3, 4 };
            /// <summary>
            /// Monthly salary of an elder (spirit stones) by its grade (1..10): 5 x 3^grade, the income yardstick of the
            /// estates (3^grade x 1,000 a year) x 6 %: an elder one grade above the player costs about 21 % of the player's
            /// income with its yearly offering of OfferingMonths salaries, at every grade.
            /// </summary>
            public int[] Salary { get; set; } = { 15, 45, 135, 405, 1215, 3645, 10935, 32805, 98415, 295245 };
            public int OfferingMonths { get; set; } = 2;
            /// <summary>Loyalty 0..100: at first StartLoyalty + the intimacy with the head x LoyaltyPerIntim; a month paid +PaidLoyalty, unpaid -UnpaidLoyalty (0: the elder leaves); a war won / lost +- WarLoyalty.</summary>
            public int StartLoyalty { get; set; } = 40;
            public float LoyaltyPerIntim { get; set; } = 0.1f;
            public int PaidLoyalty { get; set; } = 1;
            public int UnpaidLoyalty { get; set; } = 15;
            public int WarLoyalty { get; set; } = 10;
            /// <summary>Loyalty the elders lose when a new head takes over the clan.</summary>
            public int SuccessionLoyalty { get; set; } = 10;
            /// <summary>Votes of the head in a war council (an elder: 1); a war needs more than half of all the votes.</summary>
            public int HeadVotes { get; set; } = 3;
            /// <summary>An elder whose loyalty is under FleeLoyalty may flee a war: chance (FleeLoyalty - loyalty) / FleeLoyalty.</summary>
            public int FleeLoyalty { get; set; } = 40;
            /// <summary>An elder dies in a lost war with WarDeath x ElderDeath.</summary>
            public float ElderDeath { get; set; } = 0.5f;
            /// <summary>A traitor (deserter, turncoat) is hunted by the clan until HuntMonths pass without a hunter killed (a hunter killed starts them again).
            /// Each month an attack with HuntChance x HuntDecay^(months of the hunt) x (1 + HuntKillBonus x hunters killed), at most HuntChanceMax.</summary>
            public int HuntMonths { get; set; } = 60;
            public float HuntChance { get; set; } = 0.05f;
            public float HuntDecay { get; set; } = 0.97f;
            public float HuntKillBonus { get; set; } = 0.5f;
            public float HuntChanceMax { get; set; } = 0.25f;
            /// <summary>The loser of an attack dies with HuntDeath x (2 x winner power share)^2 (HuntDeathMin..HuntDeathMax): even powers HuntDeath; else hurt.</summary>
            public float HuntDeath { get; set; } = 0.3f;
            public float HuntDeathMin { get; set; } = 0.02f;
            public float HuntDeathMax { get; set; } = 0.9f;
            /// <summary>Hunters of an attack: 1 + the attacks the target beat off, at most HuntPartyMax (the strongest of the clan, then of its allied clans).</summary>
            public int HuntPartyMax { get; set; } = 4;
            /// <summary>An attack needs hunters near the target (HuntRange cells) who want it dead: not its kin, intimacy with it under HuntWillingIntim.</summary>
            public int HuntRange { get; set; } = 12;
            public int HuntWillingIntim { get; set; } = 100;
            /// <summary>The player ends the hunt on it by paying CompensationMonths salaries.</summary>
            public int CompensationMonths { get; set; } = 24;
            /// <summary>An NPC clan takes an NPC elder with RecruitChance a year.</summary>
            public float RecruitChance { get; set; } = 0.25f;
            /// <summary>An NPC clan invites the player (InviteChance a year) when its head's intimacy with the player is InviteIntim or more and the player's reputation InviteReputation or more.</summary>
            public float InviteChance { get; set; } = 0.5f;
            public int InviteIntim { get; set; } = 150;
            public int InviteReputation { get; set; } = 300;
            /// <summary>An NPC accepts the player's invitation with AcceptBase + intimacy / AcceptIntim + reputation / AcceptReputation + AcceptHouse a house level above 1 - AcceptGrade a grade the NPC has above the player (at most 95 %); asked once a year.</summary>
            public float AcceptBase { get; set; } = 0.1f;
            public float AcceptIntim { get; set; } = 200f;
            public float AcceptReputation { get; set; } = 2000f;
            public float AcceptHouse { get; set; } = 0.05f;
            public float AcceptGrade { get; set; } = 0.15f;
            /// <summary>In the real battle of a clan war, the elders of both clans join on their side JoinSeconds after it starts.</summary>
            public bool BattleJoin { get; set; } = true;
            public int JoinSeconds { get; set; } = 3;
            /// <summary>
            /// An elder in that battle may betray its clan and fight for the other side, when all hold: BetrayAfterSeconds
            /// passed; loyalty under BetrayLoyalty; served less than BetrayLoyalMonths; a motive (a selfish, evil or
            /// power-hungry nature, unpaid months, or an intimacy with the other head BetrayIntimGap above the one with its
            /// own); its side's leader (the player, or the enemy's champion) at BetrayLeaderHp of its HP or less; the other
            /// side at least BetrayPowerRatio x its side's power. Then each second BetrayRate x (BetrayLoyalty - loyalty) /
            /// BetrayLoyalty; BetrayMax a battle (0: never).
            /// </summary>
            public int BetrayAfterSeconds { get; set; } = 10;
            public int BetrayLoyalty { get; set; } = 30;
            public int BetrayLoyalMonths { get; set; } = 120;
            public int BetrayIntimGap { get; set; } = 100;
            public float BetrayLeaderHp { get; set; } = 0.5f;
            public float BetrayPowerRatio { get; set; } = 0.8f;
            public float BetrayRate { get; set; } = 0.05f;
            public int BetrayMax { get; set; } = 1;
        }

        /// <summary>Spirit notes (SpiritNoteEvent): an item worth Value spirit stones, changed at the bank for a fee.</summary>
        public class _Notes
        {
            public long Value { get; set; } = 10000;
            /// <summary>Share of every exchange kept by the bank (to the town budget), both ways; + the S&amp;M bank fee.</summary>
            public float ExchangeFee { get; set; } = 0.01f;
        }

        public _Notes Notes { get; set; } = new _Notes();
        public _Population Population { get; set; } = new _Population();
        public _Prices Prices { get; set; } = new _Prices();
        public int MaxUnpaidMonths { get; set; } = 6;
        /// <summary>Months of building of a house upgrade, by the level built (index 0 unused): the old house stays,
        /// under scaffolding, until done (6.6.0).</summary>
        public int[] BuildMonths { get; set; } = { 0, 0, 1, 2, 3, 6, 12 };

        /// <summary>The player's house, levels 1-6.</summary>
        public List<_House> Houses { get; set; } = new List<_House>
        {
            new _House { Sprite = "CommonMapGrid/cunzhuangmaowu1", Width = 1, Height = 1, Tax = 1.0f, Grade = 1 },
            new _House { Sprite = "TownCommon/Build2005", Width = 1, Height = 1, Tax = 1.5f, Grade = 1 },
            new _House { Sprite = "TownCommon/Build2004", Width = 2, Height = 1, Tax = 2.0f, Grade = 2 },
            new _House { Sprite = "TownCommon/Build2002", Width = 2, Height = 1, Tax = 3.0f, Grade = 3 },
            new _House { Sprite = "TownCommon/Build2015", Width = 2, Height = 2, Tax = 4.5f, Grade = 4 },
            new _House { Sprite = "CommonMapGrid/wurenfangshi", Width = 3, Height = 2, Tax = 6.0f, Grade = 5 },
        };

        /// <summary>Pictures of the town master's palace, levels 1-5.</summary>
        public List<string> Palace { get; set; } = new List<string>
        {
            "TownCommon/Build2015",
            "SchoolCommon/BuildUp1003_3",
            "SchoolCommon/BuildUp1003_4",
            "CommonMapGrid/shixindian3",
            "CommonMapGrid/shenlou",
        };

        /// <summary>M market, N noble quarter, R residential, C craftsmen, O outskirts.</summary>
        public Dictionary<string, _District> Districts { get; set; } = new Dictionary<string, _District>
        {
            ["M"] = new _District { Prosperity = 90, Price = 2.0f, MortalLevel = 3, Color = "#EDA86199",
                Sprites = new List<string> { "TownCommon/Build2001", "TownCommon/Build2009", "TownCommon/Build2013", "TownCommon/Build2001_1", "TownCommon/Build2009_1" } },
            ["N"] = new _District { Prosperity = 78, Price = 1.6f, MortalLevel = 3, Color = "#E6CC808C",
                Sprites = new List<string> { "TownCommon/Build2004", "TownCommon/Build2004_1" } },
            ["R"] = new _District { Prosperity = 52, Price = 1.0f, MortalLevel = 2, Color = "#D1C29E80",
                Sprites = new List<string> { "TownCommon/Build2005", "CommonMapGrid/chuzhuangmaowu2", "TownCommon/Build2005" } },
            ["C"] = new _District { Prosperity = 38, Price = 0.8f, MortalLevel = 2, Color = "#AD9E8C80",
                Sprites = new List<string> { "TownCommon/Build2008", "TownCommon/Build2008_1" } },
            ["O"] = new _District { Prosperity = 15, Price = 0.5f, MortalLevel = 1, Color = "#949E8573",
                Sprites = new List<string> { "CommonMapGrid/cunzhuangmaowu1", "CommonMapGrid/chuzhuangmaowu2" } },
        };

        /// <summary>Effects of the district of a house (EstateEvent.Districts.cs): what it gives, what it costs.</summary>
        public _DistrictFx DistrictFx { get; set; } = new _DistrictFx();

        public class _DistrictFx
        {
            /// <summary>Market: shop rent a month = this share of the house tax (the shop on the ground floor).</summary>
            public float MarketIncome { get; set; } = 0.6f;
            /// <summary>Market: chance a month of a thief, who takes TheftShare of the owner's spirit stones.</summary>
            public float TheftChance { get; set; } = 0.04f;
            public float TheftShare { get; set; } = 0.02f;
            /// <summary>Noble quarter: reputation a month a house level (the player); lost x NobleShame a month unpaid.</summary>
            public int NobleReputation { get; set; } = 2;
            public int NobleShame { get; set; } = 5;
            /// <summary>Noble quarter: chance a month a noble family sends a gift (an item of the owner's grade).</summary>
            public float NobleGiftChance { get; set; } = 0.03f;
            /// <summary>Residential: the household upkeep (FamilyFundEvent) x (1 - this) with a house there.</summary>
            public float ResidentialUpkeep { get; set; } = 0.2f;
            /// <summary>Residential: chance a month the neighbours bring a meal or herbs (mood, a herb of grade 1).</summary>
            public float NeighbourChance { get; set; } = 0.05f;
            /// <summary>Craftsmen: exp a month a house level of the best craft of the player, share of its rank's need.</summary>
            public float CraftShare { get; set; } = 0.01f;
            /// <summary>Craftsmen: chance a month of a fire of the workshops next door (a room loses a level).</summary>
            public float FireChance { get; set; } = 0.01f;
            /// <summary>Outskirts: the quiet room gives this much more exp (far from the noise).</summary>
            public float QuietBonus { get; set; } = 0.5f;
            /// <summary>Outskirts: chance a month of a raid of bandits / beasts (the herbs of the garden, RaidShare of the stones).</summary>
            public float RaidChance { get; set; } = 0.03f;
            public float RaidShare { get; set; } = 0.01f;
        }

        public _Map Map { get; set; } = new _Map();
        public _Rooms Rooms { get; set; } = new _Rooms();
        public _Growth Growth { get; set; } = new _Growth();
        public _Clans Clans { get; set; } = new _Clans();
        public _Elders Elders { get; set; } = new _Elders();

        /// <summary>Reads a config (missing values: the defaults) and makes it safe to use.</summary>
        public static EstateConfig Parse(string json)
        {
            var c = string.IsNullOrWhiteSpace(json)
                ? new EstateConfig()
                : JsonConvert.DeserializeObject<EstateConfig>(json, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace }) ?? new EstateConfig();
            c.Fix();
            return c;
        }

        /// <summary>Fills what is missing or wrong with the defaults (counts of levels, districts, sizes).</summary>
        public void Fix()
        {
            var d = new EstateConfig();
            Population = Population ?? d.Population;
            Notes = Notes ?? d.Notes;
            Notes.Value = Math.Max(1, Notes.Value);
            Notes.ExchangeFee = Math.Max(0f, Math.Min(0.5f, Notes.ExchangeFee));
            Prices = Prices ?? d.Prices;
            Map = Map ?? d.Map;
            Rooms = Rooms ?? d.Rooms;
            DistrictFx = DistrictFx ?? d.DistrictFx;
            Growth = Growth ?? d.Growth;
            Clans = Clans ?? d.Clans;
            if (Clans.StartRelation == null || Clans.StartRelation.Length != 2 || Clans.StartRelation[0] > Clans.StartRelation[1])
                Clans.StartRelation = d.Clans.StartRelation;
            Clans.MinMembers = Math.Max(1, Clans.MinMembers);
            Clans.BrawlChance = Math.Max(0f, Math.Min(1f, Clans.BrawlChance));
            Clans.WarChance = Math.Max(0f, Math.Min(1f, Clans.WarChance));
            Clans.BrawlDeath = Math.Max(0f, Math.Min(1f, Clans.BrawlDeath));
            Clans.WarDeath = Math.Max(0f, Math.Min(1f, Clans.WarDeath));
            Elders = Elders ?? d.Elders;
            if (Elders.MaxElders == null || Elders.MaxElders.Length == 0) Elders.MaxElders = d.Elders.MaxElders;
            if (Elders.Salary == null || Elders.Salary.Length == 0) Elders.Salary = d.Elders.Salary;
            Elders.HeadVotes = Math.Max(1, Elders.HeadVotes);
            Elders.HuntChance = Math.Max(0f, Math.Min(1f, Elders.HuntChance));
            Elders.HuntDeath = Math.Max(0f, Math.Min(1f, Elders.HuntDeath));
            Elders.HuntDecay = Math.Max(0f, Math.Min(1f, Elders.HuntDecay));
            Elders.HuntKillBonus = Math.Max(0f, Elders.HuntKillBonus);
            Elders.HuntChanceMax = Math.Max(0f, Math.Min(1f, Elders.HuntChanceMax));
            Elders.HuntDeathMin = Math.Max(0f, Math.Min(1f, Elders.HuntDeathMin));
            Elders.HuntDeathMax = Math.Max(Elders.HuntDeathMin, Math.Min(1f, Elders.HuntDeathMax));
            Elders.HuntPartyMax = Math.Max(1, Elders.HuntPartyMax);
            Elders.HuntRange = Math.Max(1, Elders.HuntRange);
            Elders.RecruitChance = Math.Max(0f, Math.Min(1f, Elders.RecruitChance));
            Elders.InviteChance = Math.Max(0f, Math.Min(1f, Elders.InviteChance));
            Elders.ElderDeath = Math.Max(0f, Elders.ElderDeath);
            Elders.FleeLoyalty = Math.Max(1, Elders.FleeLoyalty);
            Elders.AcceptIntim = Math.Max(1f, Elders.AcceptIntim);
            Elders.AcceptReputation = Math.Max(1f, Elders.AcceptReputation);
            Growth.MortalChance = Math.Max(0f, Math.Min(1f, Growth.MortalChance));
            Growth.MortalMaxBonus = Math.Max(0, Growth.MortalMaxBonus);
            Growth.NpcBuyChance = Math.Max(0f, Math.Min(1f, Growth.NpcBuyChance));
            Growth.NpcUpgradeChance = Math.Max(0f, Math.Min(1f, Growth.NpcUpgradeChance));
            Growth.NpcSpend = Math.Max(0f, Math.Min(1f, Growth.NpcSpend));
            Growth.NpcShare = Math.Max(0f, Math.Min(1f, Growth.NpcShare));
            Growth.NpcHomeChance = Math.Max(0f, Math.Min(1f, Growth.NpcHomeChance));
            Houses = Pad(Houses, d.Houses, EstateEvent.MAX_LEVEL);
            for (var i = 0; i < Houses.Count; i++)
            {
                Houses[i] = Houses[i] ?? d.Houses[i];
                Houses[i].Width = Math.Max(1, Math.Min(4, Houses[i].Width));
                Houses[i].Height = Math.Max(1, Math.Min(4, Houses[i].Height));
            }
            Palace = Pad(Palace, d.Palace, EstateEvent.PALACE_MAX);
            Districts = Districts ?? new Dictionary<string, _District>();
            foreach (var k in d.Districts.Keys)
                if (!Districts.TryGetValue(k, out var v) || v == null)
                    Districts[k] = d.Districts[k];
            foreach (var v in Districts.Values)
            {
                v.MortalLevel = Math.Max(1, Math.Min(EstateEvent.MAX_LEVEL, v.MortalLevel));
                if (v.Sprites == null || v.Sprites.Count == 0) v.Sprites = d.Districts["O"].Sprites;
            }
            Population.LevelBase = Pad(Population.LevelBase, d.Population.LevelBase, MOD_nE7UL2.Helper.PoliticsRules.MAX_LEVEL);
            for (var i = 0; i < Population.LevelBase.Count; i++)
                Population.LevelBase[i] = Math.Max(i == 0 ? 100 : Population.LevelBase[i - 1], Population.LevelBase[i]);
            Population.PerArea = Math.Max(0f, Population.PerArea);
            Population.AreaMax = Math.Max(1f, Population.AreaMax);
            Map.Wild = Pad(Map.Wild, d.Map.Wild, MOD_nE7UL2.Helper.PoliticsRules.MAX_LEVEL).Select(x => Math.Max(0f, Math.Min(1f, x))).ToList();
            Map.Groves = Math.Max(0, Map.Groves);
            Map.Nature = Pad(Map.Nature, d.Map.Nature, MOD_nE7UL2.Helper.PoliticsRules.MAX_LEVEL).Select(x => Math.Max(0f, Math.Min(0.8f, x))).ToList();
            Map.Ponds = Math.Max(0, Map.Ponds);
            Map.LevelSizes = Pad(Map.LevelSizes, d.Map.LevelSizes, MOD_nE7UL2.Helper.PoliticsRules.MAX_LEVEL);
            for (var i = 0; i < Map.LevelSizes.Count; i++)
            {
                Map.LevelSizes[i] = Size(Map.LevelSizes[i], d.Map.LevelSizes[i], 16, 10);
                // never smaller than the level below (a town only grows)
                if (i > 0) Map.LevelSizes[i] = new[] { Math.Max(Map.LevelSizes[i][0], Map.LevelSizes[i - 1][0]), Math.Max(Map.LevelSizes[i][1], Map.LevelSizes[i - 1][1]) };
            }
            Map.TownPalace = Size(Map.TownPalace, d.Map.TownPalace, 1, 1);
            Map.CityPalace = Size(Map.CityPalace, d.Map.CityPalace, 1, 1);
            Map.RoadReach = Math.Max(1, Map.RoadReach);
            Map.WallMax = Math.Max(1, Map.WallMax);
            Map.MainRoadWidth = Math.Max(0.1f, Math.Min(1f, Map.MainRoadWidth));
            Map.AlleyWidth = Math.Max(0.1f, Math.Min(1f, Map.AlleyWidth));
            Map.Trees = Map.Trees ?? new List<string>();
            Map.People = Map.People ?? new List<string>();
            Map.PeopleChance = Math.Max(0f, Math.Min(1f, Map.PeopleChance));

            if (Map.RoadWeights == null || Map.RoadWeights.Length != EstateEvent.ROAD_COUNT || Map.RoadWeights.Sum() <= 0)
                Map.RoadWeights = d.Map.RoadWeights;
            Map.Colors = Map.Colors ?? new Dictionary<string, string>();
            foreach (var kv in d.Map.Colors)
                if (!Map.Colors.ContainsKey(kv.Key)) Map.Colors[kv.Key] = kv.Value;
            Rooms.MaxLevel = Math.Max(1, Rooms.MaxLevel);
            MaxUnpaidMonths = Math.Max(1, MaxUnpaidMonths);
            if (BuildMonths == null || BuildMonths.Length != d.BuildMonths.Length) BuildMonths = d.BuildMonths;
            BuildMonths = BuildMonths.Select(x => Math.Max(0, x)).ToArray();
            Population.MortalTaxDivisor = Math.Max(1, Population.MortalTaxDivisor);
            if (Population.NpcTaxRate == null || Population.NpcTaxRate.Length != 2 || Population.NpcTaxRate[0] > Population.NpcTaxRate[1])
                Population.NpcTaxRate = d.Population.NpcTaxRate;
            Population.TaxMin = Math.Max(0f, Population.TaxMin);
            Population.TaxMax = Math.Max(Population.TaxMin, Population.TaxMax);
        }

        private static List<T> Pad<T>(List<T> list, List<T> defaults, int count)
        {
            var rs = (list ?? new List<T>()).Take(count).ToList();
            while (rs.Count < count) rs.Add(defaults[rs.Count]);
            return rs;
        }

        private static int[] Size(int[] v, int[] d, int minW, int minH) =>
            v != null && v.Length == 2 ? new[] { Math.Max(minW, v[0]), Math.Max(minH, v[1]) } : d;

        /// <summary>"Atlas/Sprite" -> (atlas, sprite); null when empty.</summary>
        public static string[] SplitSprite(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            var i = s.IndexOf('/');
            return i <= 0 ? new[] { "TownCommon", s.Trim() } : new[] { s.Substring(0, i).Trim(), s.Substring(i + 1).Trim() };
        }

        /// <summary>"#RRGGBB" or "#RRGGBBAA" -> r, g, b, a (0-1); null when not a color.</summary>
        public static float[] ParseColor(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.TrimStart('#');
            if (s.Length != 6 && s.Length != 8) return null;
            try
            {
                var rs = new float[4];
                for (var i = 0; i < 4; i++)
                    rs[i] = i * 2 < s.Length ? Convert.ToInt32(s.Substring(i * 2, 2), 16) / 255f : 1f;
                return rs;
            }
            catch (FormatException) { return null; }
        }
    }

    public partial class EstateEvent
    {
        /// <summary>The settings (ModConf/estate_configs.json); the defaults until the mod loads it.</summary>
        public static EstateConfig Conf { get; private set; } = EstateConfig.Parse(null);

        /// <summary>Loads ModConf/estate_configs.json (a broken file: the defaults, and a line in the log).</summary>
        public override void OnLoadClass(bool isNew, string modId, CacheAttribute attr)
        {
            base.OnLoadClass(isNew, modId, attr);
            try
            {
                SetConf(EstateConfig.Parse(ConfHelper.ReadConfData(modId, EstateConfig.FILE)));
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"EstateEvent: {EstateConfig.FILE} not read, defaults used: {ex.Message}");
                SetConf(EstateConfig.Parse(null));
            }
        }

        /// <summary>Uses a config (unit tests, the loader).</summary>
        public static void SetConf(EstateConfig conf)
        {
            Conf = conf ?? EstateConfig.Parse(null);
            _districts = null;
        }
    }
}
