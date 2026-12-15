using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The rules of the town politics, step 1 (design docs/Taoist/12-Town-Politics-Draft.md section 2), pure (unit tests):
    /// - a seat in a council asked by the player: the conditions, the vote of the council (the master 2 votes);
    /// - the contribution to a town and its ranks (Guardian, Senior guardian, Right hand, Heir): salary, rewards, votes;
    /// - the guardian tasks: contribution and reward by kind;
    /// - the master's judgement of its heir: hand the seat over or plot (duel, poison, ambush), the poison noticed;
    /// - the vote to depose a master (2/3).
    /// </summary>
    public static class PoliticsRules
    {
        // ------------------------------------------------------------------ the seat

        /// <summary>Intimacy of the master with the player needed to ask for a seat.</summary>
        public const int SEAT_MASTER_INTIM = 150;
        /// <summary>A guardian at this intimacy with the player or below blocks the request.</summary>
        public const int SEAT_HATE = -100;
        /// <summary>A merit level at or below this (karma) bars a seat.</summary>
        public const int SEAT_KARMA = -2;
        /// <summary>Seats of a council (the master included): a town, a city.</summary>
        public const int SEATS_TOWN = 4, SEATS_CITY = 6;
        public const int MASTER_VOTES = 2;

        public static int Seats(bool city) => city ? SEATS_CITY : SEATS_TOWN;

        /// <summary>The realm needed for a seat in a town of the area: the area - 1, at least 1.</summary>
        public static int SeatGrade(int area) => Math.Max(1, area - 1);

        /// <summary>
        /// Chance (0.05..0.95) that a council member votes for the player: 50 % + intimacy / 10 %, +10 % the same side
        /// (righteous / evil), -20 % a jealous one (Glory Hound, Power-hungry) facing a stronger player.
        /// </summary>
        public static double YesChance(float intim, bool sameSide, bool jealousOfStronger) =>
            Clamp(0.5 + intim / 1000.0 + (sameSide ? 0.1 : 0) - (jealousOfStronger ? 0.2 : 0), 0.05, 0.95);

        /// <summary>More yes votes than no; a tie: the master's own vote decides.</summary>
        public static bool Passes(int yes, int all, bool masterYes) => yes * 2 > all || (yes * 2 == all && masterYes);

        // ------------------------------------------------------------------ contribution

        /// <summary>Contribution from which each rank starts: Guardian, Senior guardian, Right hand, Heir.</summary>
        public static readonly int[] RANKS = { 0, 500, 1500, 3000 };
        public static int HEIR => RANKS.Length - 1;

        public static int RankOf(int contribution)
        {
            var r = 0;
            for (var i = 0; i < RANKS.Length; i++) if (contribution >= RANKS[i]) r = i;
            return r;
        }

        /// <summary>The salary of a guardian: +20 % a rank.</summary>
        public static double SalaryRate(int rank) => 1 + 0.2 * Math.Max(0, rank);

        /// <summary>The reward of a task: +10 % a rank.</summary>
        public static double RewardRate(int rank) => 1 + 0.1 * Math.Max(0, rank);

        /// <summary>Votes in the council: the master and the Heir 2, the others 1.</summary>
        public static int VotesOf(int rank, bool master) => master || rank >= HEIR ? 2 : 1;

        /// <summary>A month of an NPC guardian: 3..12 contribution (roll 0..1), +1 a realm above the area.</summary>
        public static int NpcMonthly(double roll, int grade, int area) => 3 + (int)Math.Floor(Clamp(roll, 0, 0.999) * 10) + Math.Max(0, grade - area);

        /// <summary>A gift to the budget: a contribution a 10 base taxes.</summary>
        public static int DonateContribution(long amount, int baseTax) => baseTax <= 0 ? 0 : (int)Math.Min(int.MaxValue, Math.Max(0, amount) / (10L * baseTax));

        // ------------------------------------------------------------------ tasks

        public enum TaskKind { Patrol = 1, Escort = 2, Tax = 3, Defend = 4, Herbs = 5, Ambush = 9 }

        /// <summary>Contribution of a task done: Patrol 60, Escort 120, Tax 100, Defend 400; x (1 + area / 5).</summary>
        public static int TaskContribution(TaskKind kind, int area)
        {
            int b;
            switch (kind)
            {
                case TaskKind.Patrol: b = 60; break;
                case TaskKind.Escort: b = 120; break;
                case TaskKind.Tax: b = 100; break;
                case TaskKind.Defend: b = 400; break;
                case TaskKind.Herbs: b = 150; break;
                default: b = 0; break;
            }
            return (int)Math.Round(b * (1 + Math.Max(0, area) / 5.0));
        }

        /// <summary>Reward of a task (spirit stones from the budget), in base taxes: Patrol 20, Escort 40, Tax 30, Defend 120.</summary>
        public static long TaskReward(TaskKind kind, int baseTax, int rank)
        {
            int b;
            switch (kind)
            {
                case TaskKind.Patrol: b = 20; break;
                case TaskKind.Escort: b = 40; break;
                case TaskKind.Tax: b = 30; break;
                case TaskKind.Defend: b = 120; break;
                case TaskKind.Herbs: b = 50; break;
                default: b = 0; break;
            }
            return (long)Math.Round((double)b * Math.Max(1, baseTax) * RewardRate(rank));
        }

        /// <summary>Months to do a task: Patrol 2, Escort 4, Tax 3, Defend 12.</summary>
        public static int TaskMonths(TaskKind kind) => kind == TaskKind.Patrol ? 2 : kind == TaskKind.Escort || kind == TaskKind.Herbs ? 4 : kind == TaskKind.Tax ? 3 : 12;

        /// <summary>A task failed or given up: half of its contribution lost.</summary>
        public static int FailContribution(int contribution) => contribution / 2;

        /// <summary>Tasks on the board of a month, at most 2 taken at once.</summary>
        public const int BOARD_SIZE = 3, MAX_TAKEN = 2;

        /// <summary>The patrol point: 5..10 cells from the town.</summary>
        public const int PATROL_MIN = 5, PATROL_MAX = 10;

        /// <summary>
        /// The tax evader pays when asked: 30 % + 40 % x the player's share of the power + intimacy / 10 %, 5..95 %.
        /// </summary>
        public static double PayChance(double playerPower, double targetPower, float intim) =>
            Clamp(0.3 + 0.4 * Share(playerPower, targetPower) + intim / 1000.0, 0.05, 0.95);

        // ------------------------------------------------------------------ the master's judgement

        /// <summary>In a year, nothing happens with this chance (then the master hands over with YieldChance, else plots).</summary>
        public const double JUDGE_IDLE = 1.0 / 3;

        /// <summary>
        /// Chance (0.05..0.95) that the master hands the seat to its heir: 40 % + intimacy / 10 % + StandUp / 20 % -
        /// StandDown / 20 % + 20 % old (less than 10 % of its life left) + 15 % the heir's merit level 2+ + 15 % a kind
        /// nature (Selfless, Upstanding, Kind) - 20 % a wicked one (Wicked, Selfish, Evil) - 25 % a proud one (Glory Hound,
        /// Power-hungry) - 10 % a realm the heir is above the master.
        /// </summary>
        public static double YieldChance(float intim, int standUp, int standDown, bool old, int heirMerit, bool kind, bool wicked, bool proud, int gradesAbove) =>
            Clamp(0.4 + intim / 1000.0 + (standUp - standDown) / 2000.0 + (old ? 0.2 : 0) + (heirMerit >= 2 ? 0.15 : 0)
                + (kind ? 0.15 : 0) - (wicked ? 0.2 : 0) - (proud ? 0.25 : 0) - 0.1 * Math.Max(0, gradesAbove), 0.05, 0.95);

        public enum PlotKind { None = 0, Duel = 1, Poison = 2, Ambush = 3, Frame = 4 }

        /// <summary>How a plotting master acts: a proud one stronger than the heir (power x1.2) duels, a wicked one poisons or
        /// (half the time, roll under 0.5) frames the heir for a crime, the others set an ambush.</summary>
        public static PlotKind PlotOf(bool proud, bool wicked, double masterPower, double heirPower, double roll = 1) =>
            proud && masterPower >= heirPower * 1.2 ? PlotKind.Duel : wicked ? (roll < 0.5 ? PlotKind.Frame : PlotKind.Poison) : PlotKind.Ambush;

        /// <summary>The poison is noticed: 10 % + 15 % a spirit sense level + 10 % an alchemy rank, 5..95 %.</summary>
        public static double NoticePoison(int senseLevel, int alchemyRank) => Clamp(0.1 + 0.15 * senseLevel + 0.1 * alchemyRank, 0.05, 0.95);

        /// <summary>The poison: HP -40 %, life -12 months, a destiny of -20 % attack / defense / max HP for 12 months.</summary>
        public const double POISON_HP = 0.4;
        public const int POISON_LIFE = 12, POISON_MONTHS = 12;

        /// <summary>Killers of the ambush: 2, 3 from the area 4, 4 from the area 7.</summary>
        public static int Killers(int area) => area >= 7 ? 4 : area >= 4 ? 3 : 2;

        // ------------------------------------------------------------------ deposing the master

        /// <summary>
        /// Chance (0.05..0.95) that a guardian votes to depose the master on the player's proof: 40 % + 30 % the proof +
        /// (its intimacy with the player - with the master) / 10 %.
        /// </summary>
        public static double DeposeChance(float intimPlayer, float intimMaster, bool proof) =>
            Clamp(0.4 + (proof ? 0.3 : 0) + (intimPlayer - intimMaster) / 1000.0, 0.05, 0.95);

        /// <summary>Deposing needs two thirds of the votes (the master votes against with its 2).</summary>
        public static bool DeposePasses(int yes, int all) => all > 0 && yes * 3 >= all * 2;

        /// <summary>The player's proof against the master is good for 24 months.</summary>
        public const int PROOF_MONTHS = 24;

        // ------------------------------------------------------------------ policies (step 2)

        /// <summary>The policies of a town (TOWN_POLICIES) and of a sect (SECT_POLICIES), by key (saved).</summary>
        public static readonly string[] TOWN_POLICIES = { "light_tax", "heavy_tax", "open_gates", "martial_law", "merchant_guild", "conscription", "hunt_demons", "shelter_outcasts", "craft_patronage", "fortify",
            "tax_amnesty", "open_market", "guard_patrols", "generous_stipends", "festival", "war_chest", "isolation" };
        public static readonly string[] SECT_POLICIES = { "open_recruit", "closed_gates", "crusade", "blood_rituals", "pill_trade", "missionary",
            "beast_hunts", "alliance_pact", "wandering_disciples", "secret_arts", "sect_retreat" };

        /// <summary>Policies that cannot stand together.</summary>
        public static readonly string[][] EXCLUSIVE =
        {
            new[] { "light_tax", "heavy_tax" }, new[] { "open_gates", "martial_law" }, new[] { "hunt_demons", "shelter_outcasts" },
            new[] { "crusade", "blood_rituals" }, new[] { "open_recruit", "closed_gates" }, new[] { "open_market", "isolation" },
            new[] { "light_tax", "war_chest" }, new[] { "secret_arts", "missionary" },
        };

        public static bool IsSectPolicy(string key) => Array.IndexOf(SECT_POLICIES, key) >= 0;

        /// <summary>Every policy that cannot stand with this one.</summary>
        public static string[] Opposites(string key)
        {
            var rs = new System.Collections.Generic.List<string>();
            foreach (var p in EXCLUSIVE)
            {
                if (p[0] == key) rs.Add(p[1]);
                else if (p[1] == key) rs.Add(p[0]);
            }
            return rs.ToArray();
        }

        /// <summary>The first policy that cannot stand with this one, null when none.</summary>
        public static string Opposite(string key)
        {
            foreach (var p in EXCLUSIVE)
            {
                if (p[0] == key) return p[1];
                if (p[1] == key) return p[0];
            }
            return null;
        }

        /// <summary>Policies at once: a town 2, a city 3, a sect 3 (the town levels of step 4 will raise them).</summary>
        public static int PolicySlots(bool sect, bool city) => sect || city ? 3 : 2;

        /// <summary>A proposal of the player in a town / sect: once every PROPOSE_MONTHS.</summary>
        public const int PROPOSE_MONTHS = 3;
        /// <summary>An NPC master proposes a policy (or repeals one) with this chance a year.</summary>
        public const double NPC_PROPOSE = 0.25;

        /// <summary>
        /// How much a member likes a policy (-0.4..0.4) by its nature: kind (Selfless, Upstanding, Kind), wicked (Wicked,
        /// Selfish, Evil), proud (Glory Hound, Power-hungry), its side (1 righteous, -1 evil, 0 between), a merchant, an
        /// artisan (a craft rank).
        /// </summary>
        public static double Fit(string key, bool kind, bool wicked, bool proud, int side, bool merchant, bool artisan)
        {
            double f;
            switch (key)
            {
                case "light_tax": f = (kind ? 0.2 : 0) - (wicked ? 0.1 : 0); break;
                case "heavy_tax": f = (wicked ? 0.2 : 0) - (kind ? 0.2 : 0); break;
                case "open_gates": f = (kind ? 0.2 : 0) + 0.1 * side; break;
                case "martial_law": f = 0.1 * side + (proud ? 0.1 : 0) - (kind ? 0.1 : 0); break;
                case "merchant_guild": f = (merchant ? 0.25 : 0) + (wicked ? 0.1 : 0); break;
                case "conscription": f = (proud ? 0.25 : 0) - (kind ? 0.15 : 0); break;
                case "hunt_demons": f = 0.3 * side; break;
                case "shelter_outcasts": f = -0.3 * side; break;
                case "craft_patronage": f = (artisan ? 0.2 : 0) + (kind ? 0.05 : 0); break;
                case "fortify": f = 0.05 + (proud ? -0.05 : 0); break;
                case "open_recruit": f = proud ? 0.15 : 0; break;
                case "closed_gates": f = 0.05 * side - (proud ? 0.1 : 0); break;
                case "crusade": f = 0.3 * side; break;
                case "blood_rituals": f = -0.4 * Math.Max(0, side) + (side < 0 ? 0.2 : 0) + (wicked ? 0.2 : 0) - (kind ? 0.2 : 0); break;
                case "pill_trade": f = merchant || artisan ? 0.2 : 0; break;
                case "missionary": f = proud ? 0.1 : 0; break;
                case "tax_amnesty": f = (kind ? 0.25 : 0) - (wicked ? 0.15 : 0); break;
                case "open_market": f = (merchant ? 0.2 : 0) + (kind ? 0.05 : 0) - (proud ? 0.05 : 0); break;
                case "guard_patrols": f = 0.05 + 0.05 * side; break;
                case "generous_stipends": f = 0.15 + (wicked ? 0.05 : 0) - (kind ? 0.05 : 0); break;
                case "festival": f = (kind ? 0.15 : 0) + (proud ? 0.05 : 0); break;
                case "war_chest": f = (proud ? 0.25 : 0) - (kind ? 0.15 : 0); break;
                case "isolation": f = -0.05 - (proud ? 0.1 : 0) - (merchant ? 0.2 : 0); break;
                case "beast_hunts": f = 0.1 + 0.05 * side; break;
                case "alliance_pact": f = (kind ? 0.1 : 0) - (proud ? 0.05 : 0); break;
                case "wandering_disciples": f = 0.15 * side; break;
                case "secret_arts": f = (proud ? 0.15 : 0) + (merchant ? 0.1 : 0) - (kind ? 0.1 : 0); break;
                case "sect_retreat": f = 0.05 - (proud ? 0.05 : 0); break;
                default: f = 0; break;
            }
            return Clamp(f, -0.4, 0.4);
        }

        /// <summary>
        /// Chance (0.05..0.95) that a member votes yes on a proposal: 50 % + its liking (repeal: the opposite) +
        /// intimacy with the proposer / 10 % + 20 % when the master proposes.
        /// </summary>
        public static double PolicyYesChance(double fit, bool repeal, float intimWithProposer, bool masterProposes) =>
            Clamp(0.5 + (repeal ? -fit : fit) + intimWithProposer / 1000.0 + (masterProposes ? 0.2 : 0), 0.05, 0.95);

        // ------------------------------------------------------------------ stability (towns)

        public const int STABILITY_START = 50, STABILITY_MAX = 100;
        /// <summary>A war won / lost by the town.</summary>
        public const int STABILITY_WAR_WON = 5, STABILITY_WAR_LOST = -15;

        /// <summary>A year of a policy: light taxes +5, heavy -10, open gates -5, martial law +15, hunting demons +5, sheltering outcasts -5, fortify +5.</summary>
        public static int StabilityOf(string key)
        {
            switch (key)
            {
                case "light_tax": return 5;
                case "heavy_tax": return -10;
                case "open_gates": return -5;
                case "martial_law": return 15;
                case "hunt_demons": return 5;
                case "shelter_outcasts": return -5;
                case "fortify": return 5;
                case "tax_amnesty": return 5;
                case "festival": return 10;
                case "war_chest": return -5;
                case "isolation": return 5;
                default: return 0;
            }
        }

        /// <summary>A year: a tenth of the way back to 50, then the policies; 0..100.</summary>
        public static int StabilityYear(int s, int policyDelta) =>
            (int)Clamp(s + Math.Round((STABILITY_START - s) * 0.1, MidpointRounding.AwayFromZero) + policyDelta, 0, STABILITY_MAX);

        /// <summary>The tax a stable town collects: x (0.75 + stability / 200), x1 at 50.</summary>
        public static double StabilityTaxRate(int s) => 0.75 + Clamp(s, 0, STABILITY_MAX) / 200.0;

        /// <summary>The base tax by a policy: light x0.6, heavy x1.6, martial law x0.8 (trade).</summary>
        public static double PolicyTaxRate(string key) =>
            key == "light_tax" ? 0.6 : key == "heavy_tax" ? 1.6 : key == "martial_law" ? 0.8 : key == "tax_amnesty" ? 0.9 : key == "open_market" ? 0.9 : key == "isolation" ? 0.7 : 1;

        /// <summary>The mortals of a town by a policy: open gates x1.2, conscription x0.85, heavy taxes x0.9, light taxes x1.05.</summary>
        public static double PolicyPopulationRate(string key) =>
            key == "open_gates" ? 1.2 : key == "conscription" ? 0.85 : key == "heavy_tax" ? 0.9 : key == "light_tax" ? 1.05 : key == "open_market" ? 1.1 : key == "isolation" ? 0.9 : 1;

        /// <summary>The lives of the town in a war: conscription x1.3 (both sides), fortify x1.2 (defending).</summary>
        public static double PolicyLivesRate(string key, bool defending) =>
            key == "conscription" ? 1.3 : key == "fortify" && defending ? 1.2 : key == "war_chest" && !defending ? 1.2 : 1;

        /// <summary>Fortify: the city wall costs x0.7 (WallCostRate).</summary>
        public const double FORTIFY_WALL_COST = 0.7;
        /// <summary>Fortify: an NPC master raises the wall once the budget holds this x its cost (else EstateEvent's NpcPalaceBudget, 1.5): built sooner.</summary>
        public const double FORTIFY_NPC_WALL_BUDGET = 1.0;

        /// <summary>The cost of the city wall by the policies of the town (fortify x0.7).</summary>
        public static double WallCostRate(bool fortify) => fortify ? FORTIFY_WALL_COST : 1;

        /// <summary>The budget an NPC master keeps before raising the wall, in walls (fortify: 1, else the config).</summary>
        public static double NpcWallBudget(bool fortify, double configured) => fortify ? Math.Min(configured, FORTIFY_NPC_WALL_BUDGET) : configured;

        /// <summary>Craft exp in a town of craft patronage: +10 %.</summary>
        public const double PATRONAGE_EXP = 1.1;

        /// <summary>The yearly budget of a policy, in shares of the yearly income (merchant guild +15 %) or of the budget (patronage, fortify -5 %).</summary>
        public static long PolicyBudget(string key, long yearlyIncome, long budget)
        {
            switch (key)
            {
                case "merchant_guild": return (long)Math.Round(yearlyIncome * 0.15);
                case "craft_patronage":
                case "fortify": return -(long)Math.Round(Math.Max(0, budget) * 0.05);
                case "guard_patrols":
                case "festival": return -(long)Math.Round(Math.Max(0, budget) * 0.03);
                default: return 0;
            }
        }

        /// <summary>Sects: the mortals of the towns of the area a year (open recruitment -5 %, blood rituals -10 %).</summary>
        public static double SectAreaPopulationRate(string key) => key == "open_recruit" ? 0.95 : key == "blood_rituals" ? 0.9 : 1;

        /// <summary>Sects: the yearly budget (pill trade + 200 base taxes, blood rituals +10 % of the budget).</summary>
        public static long SectBudget(string key, int baseTax, long budget) =>
            key == "pill_trade" ? 200L * Math.Max(1, baseTax) : key == "blood_rituals" ? (long)Math.Round(Math.Max(0, budget) * 0.1)
            : key == "beast_hunts" ? -(long)Math.Round(Math.Max(0, budget) * 0.03) : 0;

        /// <summary>Monster waves on a town / sect: guard patrols x0.5 (the town), beast hunts x0.5 (the sect) and x0.75 (the towns of its area).</summary>
        public static double WaveRate(string key, bool ownSect) => key == "guard_patrols" ? 0.5 : key == "beast_hunts" ? (ownSect ? 0.5 : 0.75) : 1;

        /// <summary>Town wars against a town of isolation: x0.5.</summary>
        public static double WarTargetRate(string key) => key == "isolation" ? 0.5 : 1;

        /// <summary>The salary of the guardians under generous stipends: x1.3.</summary>
        public const double STIPEND_RATE = 1.3;

        /// <summary>Sects: the visitor tax under secret arts x3.</summary>
        public const double SECRET_ARTS_TAX = 3;

        /// <summary>Sects: an alliance pact moves the intimacy of the masters of the area (same side +30, the other -30) a year; wandering disciples the stability of the towns of the area (+5 righteous, -5 evil).</summary>
        public const int PACT_INTIM = 30, DISCIPLES_STABILITY = 5;

        /// <summary>Sects: missionary work moves the stand of the NPCs of the area by 5 a year; crusade drives 20 % of the evil ones away.</summary>
        public const int MISSION_STAND = 5;
        public const double CRUSADE_FLEE = 0.2;
        /// <summary>The NPCs a sect policy reaches: within this range of the sect.</summary>
        public const int SECT_REACH = 15;

        // ------------------------------------------------------------------ usurpation and the righteous alliance (step 3)

        /// <summary>Taking a town by force: karma won / lost, the stability left, the budget and the mortals kept.</summary>
        public const int USURP_KARMA = -1000, USURP_FAIL_KARMA = -200, USURP_STABILITY = 10;
        public const double USURP_BUDGET_KEPT = 0.5, USURP_MORTALS_KEPT = 0.7;
        /// <summary>The righteous cultivators of the town who come to its help: from this range, realm at least the player's - 2, a wave every WAVE_SECONDS, WAVE_SIZE each, WAVES at most.</summary>
        public const int HELP_RANGE = 8, HELP_GRADE_BELOW = 2, WAVE_SECONDS = 20, WAVE_SIZE = 3, WAVES = 3;

        /// <summary>A cultivator comes to the help of the town: righteous (StandUp above StandDown), strong enough, not the player's kin or hired.</summary>
        public static bool Helps(int side, int grade, int playerGrade, bool family, bool hired) => !family && !hired && side > 0 && grade >= playerGrade - HELP_GRADE_BELOW;

        /// <summary>
        /// Months before the righteous alliance comes for the usurper: 36 - 6 a righteous master around (2 areas) - 3 a
        /// karma level (merit below 0), at least 3.
        /// </summary>
        public static int AllianceDelay(int righteousMasters, int meritLevel) =>
            Math.Max(3, 36 - 6 * Math.Max(0, righteousMasters) - 3 * Math.Max(0, -meritLevel));

        /// <summary>The alliance is foretold (a spy) this many months before it comes.</summary>
        public const int ALLIANCE_WARN = 2;
        /// <summary>The towns of the alliance: from the usurped town's area - 1 to + 1.</summary>
        public const int ALLIANCE_AREAS = 1;

        /// <summary>Cultivators of the alliance: 3 + 2 a defense the usurper won, at most 8.</summary>
        public static int AllianceSize(int defenses) => Math.Min(8, 3 + 2 * Math.Max(0, defenses));

        /// <summary>Months before the alliance comes back after it was beaten: 60 + 12 a defense (at most 120).</summary>
        public static int AllianceReturn(int defenses) => Math.Min(120, 60 + 12 * Math.Max(0, defenses));

        /// <summary>The ransom: half of the town budget; the alliance comes back 10 years later.</summary>
        public const double RANSOM_BUDGET = 0.5;
        public const int RANSOM_MONTHS = 120;

        /// <summary>The usurper is accepted after LEGIT_YEARS holding the town with a merit level of 0 or more.</summary>
        public const int LEGIT_YEARS = 20;

        // ------------------------------------------------------------------ resources and town levels (step 4)

        /// <summary>The building resources of a town: commons (timber, granite), strategic (iron, herbs: held spots only), trade only (pearls).</summary>
        public enum Res { Timber = 0, Granite = 1, Iron = 2, Herb = 3, Pearl = 4 }
        public const int RES_COUNT = 5;

        /// <summary>A year of a town: timber 100 x area + mortals / 100, granite 60 x area + mortals / 200; iron / herbs 150 x area a held mine vein / herb valley.</summary>
        public static long Production(Res r, int area, long mortals, int heldMines, int heldHerbs)
        {
            area = Math.Max(1, area);
            switch (r)
            {
                case Res.Timber: return 100L * area + Math.Max(0, mortals) / 100;
                case Res.Granite: return 60L * area + Math.Max(0, mortals) / 200;
                case Res.Iron: return 150L * area * Math.Max(0, heldMines);
                case Res.Herb: return 150L * area * Math.Max(0, heldHerbs);
                default: return 0;
            }
        }

        /// <summary>The price of a unit in base taxes: timber 2, granite 3, iron 10, herbs 8, pearls 2,000; bought at x1.5, sold at x1 (pearls: bought only).</summary>
        public static long Price(Res r, int baseTax, bool buy)
        {
            double b;
            switch (r)
            {
                case Res.Timber: b = 2; break;
                case Res.Granite: b = 3; break;
                case Res.Iron: b = 10; break;
                case Res.Herb: b = 8; break;
                default: b = 2000; break;
            }
            return (long)Math.Round(b * Math.Max(1, baseTax) * (buy ? 1.5 : 1));
        }

        /// <summary>
        /// The goods a clan house gives its town a year (6.6.4, TownPoliticsEvent.ClanGoodsYear), by the district of the
        /// house, x house level x area: craftsmen (C) iron 3 + granite 6, noble quarter (N) herbs 4, residential (R) and
        /// outskirts (O) timber 15; market (M) a pearl from house level 4 (not by the area).
        /// </summary>
        public static long[] ClanGoods(char district, int level, int area)
        {
            var rs = new long[RES_COUNT];
            if (level <= 0) return rs;
            var k = (long)level * Math.Max(1, area);
            switch (district)
            {
                case 'C': rs[(int)Res.Iron] = 3 * k; rs[(int)Res.Granite] = 6 * k; break;
                case 'N': rs[(int)Res.Herb] = 4 * k; break;
                case 'M': rs[(int)Res.Pearl] = level >= 4 ? 1 : 0; break;
                default: rs[(int)Res.Timber] = 15 * k; break;
            }
            return rs;
        }

        /// <summary>Pearls a town with an auction house sells a year.</summary>
        public const int PEARLS_A_YEAR = 2;
        /// <summary>A trade of the window: this many units at once (pearls: 1).</summary>
        public const int TRADE_LOT = 100;

        public const int MAX_LEVEL = 6;
        /// <summary>The level a town starts at: a city (the game's main town) 3, else 1.</summary>
        public static int StartLevel(bool city) => city ? 3 : 1;

        /// <summary>
        /// The levels the towns of an area start at (6.6.4, once a world, TownPoliticsEvent.SeedLevels): area 1 all 1, areas
        /// 9+ all 6; areas 2-8: one town 5-6, two towns 3-4, the others 1-2 (roll 0..1 picks the level in each pair and the
        /// towns; the cities of the game first for the high places, a city never under 3).
        /// </summary>
        public static int[] StartLevels(int area, bool[] cities, Func<double> roll)
        {
            var n = cities?.Length ?? 0;
            var rs = new int[n];
            if (n == 0) return rs;
            if (area <= 1) { for (var i = 0; i < n; i++) rs[i] = cities[i] ? 3 : 1; return rs; }
            if (area >= 9) { for (var i = 0; i < n; i++) rs[i] = MAX_LEVEL; return rs; }
            // the order of the places: the cities first, then the towns, each group shuffled
            var order = Enumerable.Range(0, n).Select(i => new { i, k = (cities[i] ? 0 : 1) + roll() }).OrderBy(x => x.k).Select(x => x.i).ToList();
            for (var j = 0; j < n; j++)
            {
                var i = order[j];
                var lvl = j == 0 ? (roll() < 0.5 ? 5 : 6) : j <= 2 ? (roll() < 0.5 ? 3 : 4) : (roll() < 0.5 ? 1 : 2);
                rs[i] = cities[i] ? Math.Max(3, lvl) : lvl;
            }
            return rs;
        }

        /// <summary>
        /// The town level from which a feature of the mod shows in the town (6.6.4; the game's own buildings and their
        /// services are not touched): levels 1-2 only the game's own; the bounty board's notices and the hiring of a team
        /// from 3; the commissions, the information commission and the hiring of a hunter from 4; the cultivators' market
        /// from 5; the jobs of the board for a famed hunter from 6. Unknown: 1.
        /// </summary>
        public static readonly Dictionary<string, int> FEATURE_LEVELS = new Dictionary<string, int>
        {
            ["wanted"] = 3, ["hire_team"] = 3,
            ["commission"] = 4, ["intel"] = 4, ["hunter_hire"] = 4,
            ["real_market"] = 5,
            ["board_jobs"] = 6,
        };

        /// <summary>Mine veins (and herb valleys) of an area a year (6.6.4): area 1 one, areas 2 / 4 / 6 / 8 two, the others
        /// none (the areas of the map with towns are 1, 2, 4, 6, 8 and 9; none in 9 and above).</summary>
        public static int SpotsOfArea(int area) => area == 1 ? 1 : area >= 2 && area <= 8 && area % 2 == 0 ? 2 : 0;

        /// <summary>No town conflicts in an area of a single town (6.6.4): area 1 and 9+ (wars, sieges, usurpation between
        /// towns, a town subjugating a sect); the sects of 9+ fight their own wars as the game makes them.</summary>
        public static bool TownConflicts(int area) => area >= 2 && area <= 8;

        /// <summary>The highest palace of a town by its level (6.6.4): the level + 1 (the palace the next level needs), at most palaceMax.</summary>
        public static int PalaceMaxOf(int townLevel, int palaceMax) => Math.Max(1, Math.Min(palaceMax, townLevel + 1));

        /// <summary>The highest house (a clan's mansion included) of a town by its level (6.6.4): the level + 2 (a small
        /// town 3, a great town 4, a city 5, a great city and above 6), at most houseMax.</summary>
        public static int HouseMaxOf(int townLevel, int houseMax) => Math.Max(1, Math.Min(houseMax, townLevel + 2));

        public static int FeatureLevel(string feature) => feature != null && FEATURE_LEVELS.TryGetValue(feature, out var l) ? l : 1;

        /// <summary>Seats of a council by the town level: 4, 5, 6, 7, 8, 9.</summary>
        public static int SeatsOf(int level) => 3 + Math.Max(1, Math.Min(MAX_LEVEL, level));

        /// <summary>Policies at once by the town level: 2, 2, 3, 3, 4, 5.</summary>
        public static int PolicySlotsOf(int level) => new[] { 2, 2, 3, 3, 4, 5 }[Math.Max(1, Math.Min(MAX_LEVEL, level)) - 1];

        /// <summary>What a town needs to reach a level (2..6): budget, resources, the palace level, the master's realm.</summary>
        public class LevelCost
        {
            public long Budget;
            public long[] Res = new long[RES_COUNT];
            public int Palace;
            public int MasterGrade;
        }

        private static readonly double[] BUDGET_MULT = { 0, 0, 0.2, 1, 3, 8, 20 };
        private static readonly long[][] RES_NEED =
        {
            // timber, granite, iron, herbs (x area), pearls
            null, null,
            new long[] { 300, 200, 0, 0, 0 },
            new long[] { 800, 600, 0, 0, 0 },
            new long[] { 2000, 1500, 300, 0, 0 },
            new long[] { 5000, 4000, 1000, 500, 3 },
            new long[] { 12000, 10000, 3000, 2000, 10 },
        };

        /// <summary>
        /// The cost of a level (2..6): budget 3^area x 1,000,000 x 0.2 / 1 / 3 / 8 / 20 (level 3 = today's city upgrade);
        /// timber, granite, iron, herbs by the table x area, pearls 3 / 10; the palace 2, 3, 4, 5, 5; the master realm 8 for 6.
        /// </summary>
        public static LevelCost CostOf(int level, int area)
        {
            level = Math.Max(2, Math.Min(MAX_LEVEL, level));
            area = Math.Max(1, area);
            var c = new LevelCost { Budget = (long)Math.Round(Math.Pow(3, area) * 1000000 * BUDGET_MULT[level]), Palace = Math.Min(5, level), MasterGrade = level >= MAX_LEVEL ? 8 : 0 };
            for (var i = 0; i < RES_COUNT; i++)
                c.Res[i] = i == (int)Res.Pearl ? RES_NEED[level][i] : RES_NEED[level][i] * area;
            return c;
        }

        /// <summary>The sub-buildings of a town from level 4: -10 % a level above 3 (x0.9, x0.8, x0.7).</summary>
        public static double LevelBuildRate(int level) => 1 - 0.1 * Math.Max(0, Math.Min(MAX_LEVEL, level) - 3);

        /// <summary>The highest city wall of a town level: the level - 1 (a city of level 3: 2 ... level 6: 5), at most the config.</summary>
        public static int WallMaxOf(int level, int configMax) => Math.Min(configMax, Math.Max(1, level - 1));

        /// <summary>The range of a town for claiming a mine vein / herb valley: 6 + 2 a level.</summary>
        public static int ClaimRange(int level) => 6 + 2 * Math.Max(1, level);
        /// <summary>The cost of a claim, in base taxes; an NPC town claims a free spot in range with this chance a year.</summary>
        public const int CLAIM_COST = 100;
        public const double NPC_CLAIM = 0.2, NPC_UPGRADE = 0.3;

        // ------------------------------------------------------------------ war goals, vassals, protectorates (step 5)

        /// <summary>The goals of a town war: pillage (the old war), take a held spot, make a vassal, annex a small town, free the vassals of the loser.</summary>
        public static readonly string[] WAR_GOALS = { "pillage", "spot", "vassal", "annex", "liberate" };

        /// <summary>A town can be annexed at this level or below (and an area not above the winner's).</summary>
        public const int ANNEX_MAX_LEVEL = 2;

        /// <summary>
        /// The goal of an NPC attacker: a proud master makes a vassal (annexes a small town of its area or below), a greedy
        /// (wicked) one takes a spot when the defender holds one, else pillages; a kind one frees the vassals of an overlord.
        /// </summary>
        public static string NpcGoal(bool proud, bool wicked, bool kind, bool canAnnex, bool defenderHoldsSpot, bool defenderHasVassals)
        {
            if (kind && defenderHasVassals) return "liberate";
            if (proud) return canAnnex ? "annex" : "vassal";
            if (wicked && defenderHoldsSpot) return "spot";
            return "pillage";
        }

        /// <summary>Vassals (towns and sects) an overlord keeps by its level: 0, 1, 2, 3, 5, 8; a sect protects 3 towns.</summary>
        public static int VassalSlots(int level) => new[] { 0, 1, 2, 3, 5, 8 }[Math.Max(1, Math.Min(MAX_LEVEL, level)) - 1];
        public const int SECT_PROTECTORATES = 3;

        /// <summary>The tribute of a new vassal (share of its yearly income and production), of a protectorate.</summary>
        public const double TRIBUTE_RATE = 0.2, PROTECTORATE_RATE = 0.1, TRIBUTE_MIN = 0.1, TRIBUTE_MAX = 0.4;
        public const int LOYALTY_START = 50, LOYALTY_REBEL = 20;

        /// <summary>A yearly tribute: the rate x the vassal's income, at most its budget.</summary>
        public static long Tribute(double rate, long yearlyIncome, long budget) => Math.Max(0, Math.Min(Math.Max(0, budget), (long)Math.Round(Clamp(rate, 0, 1) * Math.Max(0, yearlyIncome))));

        /// <summary>
        /// A year of a vassal's loyalty: + the overlord's power over its own x 10 (at most +20), - the tribute rate x 50, +
        /// the intimacy of its master with the overlord's / 20 (-10..10), -15 a proud master, +10 the same side, -10 an
        /// overlord in karma, -20 the overlord lost a war this year, -5 the vassal's stability under 25, +5 a year of peace.
        /// </summary>
        public static int LoyaltyYear(double powerRatio, double rate, float intim, bool proud, bool sameSide, bool overlordKarma, bool overlordLostWar, bool lowStability)
        {
            var d = Math.Min(20, Math.Max(0, powerRatio) * 10) - rate * 50 + Clamp(intim / 20.0, -10, 10)
                - (proud ? 15 : 0) + (sameSide ? 10 : 0) - (overlordKarma ? 10 : 0) - (overlordLostWar ? 20 : 0) - (lowStability ? 5 : 0) + 5;
            return (int)Math.Round(d - 10, MidpointRounding.AwayFromZero); // a vassal's grudge: -10 a year
        }

        /// <summary>A vassal under LOYALTY_REBEL rebels with (20 - loyalty) x 3 % a year.</summary>
        public static double RebelChance(int loyalty) => loyalty >= LOYALTY_REBEL ? 0 : Clamp((LOYALTY_REBEL - Math.Max(0, loyalty)) * 0.03, 0, 0.6);

        /// <summary>The lives of a defender with an overlord or a protector: x1.3 (its overlord's guardians come).</summary>
        public const double PROTECTION_LIVES = 1.3;

        /// <summary>A sect takes a small town of its area under protection with this chance a year (NPC); a town of level 4+ subjugates a weak sect with this one (power x2).</summary>
        public const double SECT_PROTECT = 0.1, TOWN_SUBJUGATE = 0.05, SUBJUGATE_POWER = 2, SUBMIT_POWER = 1.5;

        // ------------------------------------------------------------------ alliance leaders of the areas (step 7)

        /// <summary>The areas with an alliance leader (Minh chủ).</summary>
        public static readonly int[] LEADER_AREAS = { 2, 4, 6, 8 };
        public static bool IsLeaderArea(int area) => Array.IndexOf(LEADER_AREAS, area) >= 0;

        /// <summary>The odd areas next to a leader area: the ways Seal the borders closes (2: 3; 4: 3, 5; 6: 5, 7; 8: 7).</summary>
        public static int[] SealedWays(int area) =>
            !IsLeaderArea(area) ? new int[0] : new[] { area - 1, area + 1 }.Where(a => a == 3 || a == 5 || a == 7).ToArray();

        /// <summary>A leader is chosen again every ASSEMBLY_YEARS years (and when it dies or loses its seat).</summary>
        public const int ASSEMBLY_YEARS = 10;
        /// <summary>The candidates of an assembly: the strongest masters of the area (and the player standing).</summary>
        public const int CANDIDATES = 3;
        /// <summary>The weight of a sect in the assembly; a town weighs its level (1..6).</summary>
        public const int SECT_WEIGHT = 3;

        public static int AssemblyWeight(bool sect, int level) => sect ? SECT_WEIGHT : Math.Max(1, level);

        /// <summary>
        /// How much a voter likes a candidate: its intimacy, the same side (righteous / evil), its power share among the
        /// candidates; itself above all.
        /// </summary>
        public static double CandidateScore(bool self, float intim, bool sameSide, double powerShare) =>
            self ? 1000 : intim / 100.0 + (sameSide ? 1 : 0) + powerShare * 2;

        /// <summary>A vassal votes as its overlord with its loyalty as the chance (else as it likes).</summary>
        public static double FollowsOverlord(int loyalty) => Clamp(loyalty / 100.0, 0, 1);

        /// <summary>The area policies (saved by key).</summary>
        public static readonly string[] AREA_POLICIES = { "seal_borders", "common_defense", "heroes_call", "truce", "vein_accord",
            "ban_demonic_arts", "disaster_relief", "portal_network", "joint_caravans" };

        /// <summary>Area policies at once: 3, 4 for a leader of a level 6 town or a sect.</summary>
        public static int AreaSlots(bool leaderSect, int leaderLevel) => leaderSect || leaderLevel >= MAX_LEVEL ? 4 : 3;

        /// <summary>The town / sect policies the Ban on demonic arts forbids in the area.</summary>
        public static readonly string[] DEMONIC_POLICIES = { "blood_rituals", "shelter_outcasts" };

        /// <summary>The levy of the area fund: 2 % of every budget of the area a year.</summary>
        public const double LEVY = 0.02;
        /// <summary>A member refuses the levy with this chance when its master dislikes the leader (intimacy below 0).</summary>
        public const double LEVY_REFUSE = 0.5;
        /// <summary>Common defense / Heroes' call: lives of a defender of the area.</summary>
        public const double COMMON_DEFENSE_LIVES = 1.2, HEROES_LIVES = 1.2;
        /// <summary>Heroes' call: the fund pays this a year (spirit stones), else the call lapses for the year.</summary>
        public const long HEROES_COST = 5000;
        /// <summary>Disaster relief: the fund pays half of a lost war's losses, at most this share of the fund.</summary>
        public const double RELIEF_SHARE = 0.5, RELIEF_FUND_MAX = 0.25;
        /// <summary>Joint caravans: escort tasks of the area pay x1.5.</summary>
        public const double CARAVAN_REWARD = 1.5;
        /// <summary>Spirit vein accord: the held spots of the area pay 10 % of their production's value to the fund.</summary>
        public const double VEIN_SHARE = 0.1;
        /// <summary>A breaker of the truce (an attacker of a member of its area): the masters of the area hate it +30.</summary>
        public const int TRUCE_HATE = 30;
        /// <summary>A crossing of a sealed border by force: the leader hates the player +50.</summary>
        public const int BORDER_HATE = 50;
        /// <summary>Border guards of a fight through: 2 .. 4.</summary>
        public const int BORDER_GUARDS_MIN = 2, BORDER_GUARDS_MAX = 4;
        /// <summary>An NPC leader proposes an area policy with this chance a year.</summary>
        public const double AREA_PROPOSE = 0.3;
        /// <summary>A repeal against the leader's vote needs 2/3 of the weight.</summary>
        public static bool AreaPasses(int yes, int all, bool repeal, bool leaderYes) =>
            repeal && !leaderYes ? yes * 3 >= all * 2 && yes > 0 : yes * 2 > all;

        /// <summary>
        /// The chance a master votes yes on an area policy: 50 %, its fit (-1..1) x 40 %, its intimacy with the leader /
        /// 1000; a repeal the other way.
        /// </summary>
        public static double AreaYesChance(double fit, bool repeal, float intimWithLeader) =>
            Clamp(0.5 + (repeal ? -fit : fit) * 0.4 + intimWithLeader / 1000.0, 0.05, 0.95);

        /// <summary>
        /// How much a master likes an area policy (-1..1): a righteous one the ban and the relief, an evil one less; a proud
        /// one dislikes the truce and the vein accord; everyone a bit the common defense.
        /// </summary>
        public static double AreaFit(string key, int side, bool proud, bool kind)
        {
            switch (key)
            {
                case "ban_demonic_arts": return side * 0.8;
                case "disaster_relief": return kind ? 0.6 : 0.2;
                case "common_defense": return 0.3;
                case "heroes_call": return 0.1;
                case "truce": return proud ? -0.5 : kind ? 0.5 : 0.1;
                case "vein_accord": return proud ? -0.4 : 0.2;
                case "seal_borders": return proud ? 0.3 : -0.2;
                case "portal_network": return 0.3;
                case "joint_caravans": return 0.2;
                default: return 0;
            }
        }

        // ------------------------------------------------------------------ the resources at work (after step 7)

        /// <summary>The city wall: Azure Granite for a level, 150 x area x the new level (from the town's stock).</summary>
        public const int WALL_GRANITE = 150;
        public static long WallGranite(int area, int nextLevel) => (long)WALL_GRANITE * Math.Max(1, area) * Math.Max(1, nextLevel);

        /// <summary>Armed guards: Mystic Iron a year, 25 x area a guard; armed, the guards are x1.5 and the defense x1.1 lives.</summary>
        public const int GUARD_IRON = 25;
        public const double ARMED_GUARDS = 1.5, ARMED_LIVES = 1.1;
        public static long GuardIron(int area, int guards) => (long)GUARD_IRON * Math.Max(1, area) * Math.Max(0, guards);
        public static int ArmedGuards(int guards, bool armed) => armed ? (int)Math.Round(guards * ARMED_GUARDS, MidpointRounding.AwayFromZero) : guards;

        /// <summary>Spirit Herbs a town needs a year: one a HERB_MORTALS mortals (at least 1); short of them, a plague with PLAGUE_CHANCE.</summary>
        public const int HERB_MORTALS = 2000;
        public static long HerbNeed(long mortals) => Math.Max(1, Math.Max(0, mortals) / HERB_MORTALS);
        /// <summary>A plague: the mortals x0.85, the stability -10.</summary>
        public const double PLAGUE_CHANCE = 0.1, PLAGUE_MORTALS = 0.85;
        public const int PLAGUE_STABILITY = -10;
        /// <summary>A town buys the herbs it lacks (at the buy price) only when its budget holds this many times their price.</summary>
        public const double BUY_RESERVE = 4;

        /// <summary>A riot: a town under RIOT_BELOW stability riots with (25 - stability) x 4 % a year.</summary>
        public const int RIOT_BELOW = 25;
        public static double RiotChance(int stability) => stability >= RIOT_BELOW ? 0 : Clamp((RIOT_BELOW - Math.Max(0, stability)) * 0.04, 0, 1);
        /// <summary>Riot answers: crush it (mortals x0.95, stability +10), appease it (10 % of the budget, stability +15), let it burn (the budget -10 %, the mortals x0.98).</summary>
        public const double CRUSH_MORTALS = 0.95, APPEASE_COST = 0.1, RIOT_LOOT = 0.1, RIOT_MORTALS = 0.98;
        public const int CRUSH_STABILITY = 10, APPEASE_STABILITY = 15;

        public enum RiotAnswer { Crush = 0, Appease = 1, Ignore = 2 }

        /// <summary>An NPC master: a kind one appeases when the budget can pay, a proud or wicked one crushes, the others too.</summary>
        public static RiotAnswer NpcRiotAnswer(bool kind, long budget) => kind && budget > 0 ? RiotAnswer.Appease : RiotAnswer.Crush;

        /// <summary>
        /// The troops of the vassals in a war of their overlord (attacking or defending): +10 % lives a vassal of loyalty
        /// TROOPS_LOYALTY or more, at most +30 %; each called loses TROOPS_CALL loyalty.
        /// </summary>
        public const int TROOPS_LOYALTY = 40, TROOPS_CALL = 3;
        public const double TROOPS_LIVES = 0.1, TROOPS_MAX = 0.3;
        public static double TroopsRate(int vassalsSending) => 1 + Math.Min(TROOPS_MAX, TROOPS_LIVES * Math.Max(0, vassalsSending));

        /// <summary>An NPC stopped at a sealed border slips through with this chance (else sent back where it was the month before).</summary>
        public const double BORDER_SLIP = 0.2;

        // ------------------------------------------------------------------ intrigue (step 8, design section 11)

        /// <summary>Succession crisis: a master dead without an heir - the council elects one of its CANDIDATES strongest (and the player).</summary>
        public static int ElectionWinner(int[] votes, double[] power)
        {
            var best = -1;
            for (var i = 0; i < votes.Length; i++)
                if (best < 0 || votes[i] > votes[best] || (votes[i] == votes[best] && power[i] > power[best])) best = i;
            return best;
        }

        /// <summary>A coup: a council whose mean intimacy with its master is under COUP_INTIM, with COUP_PLOTTERS members at COUP_HATE or less; COUP_CHANCE a year.</summary>
        public const int COUP_INTIM = -50, COUP_HATE = -100, COUP_PLOTTERS = 2;
        public const double COUP_CHANCE = 0.2;
        public static bool CoupBrews(double meanIntim, int plotters) => meanIntim < COUP_INTIM && plotters >= COUP_PLOTTERS;
        /// <summary>The plotters win with their share of the power.</summary>
        public static bool CoupWins(double plotPower, double loyalPower, double roll) => roll < Share(plotPower, loyalPower);
        /// <summary>The player warned the master / joined the winners: contribution; bought them off: a fifth of the budget.</summary>
        public const int COUP_WARN_CONTRIBUTION = 300, COUP_JOIN_CONTRIBUTION = 500, COUP_STABILITY = -10;
        public const double COUP_BRIBE = 0.2;

        /// <summary>An embezzling guardian (a wicked one): EMBEZZLE_CHANCE a year, EMBEZZLE_SHARE of the budget; an NPC council catches it with EMBEZZLE_CAUGHT.</summary>
        public const double EMBEZZLE_CHANCE = 0.15, EMBEZZLE_SHARE = 0.05, EMBEZZLE_CAUGHT = 0.1;
        public const int EMBEZZLE_KARMA = -100, EMBEZZLE_CONTRIBUTION = 200;
        /// <summary>The trial of an embezzler (the player's ledgers): each member yes with 50 % + 30 % the proof + (intimacy with the player - with the accused) / 10 %.</summary>
        public static double TrialChance(float intimPlayer, float intimAccused) => Clamp(0.8 + (intimPlayer - intimAccused) / 1000.0, 0.05, 0.95);

        /// <summary>Refugees after a war: the loser's mortals x0.9; the winner takes them, half to the towns of open gates of the loser's area.</summary>
        public const double REFUGEES = 0.1;
        public static (long toWinner, long toOpen) Refugees(long loserMortals, bool openGatesNear)
        {
            var n = (long)Math.Round(Math.Max(0, loserMortals) * REFUGEES);
            return openGatesNear ? (n - n / 2, n / 2) : (n, 0);
        }

        /// <summary>The exiled master returns: after EXILE_YEARS, EXILE_CHANCE a year, with EXILE_KILLERS killers.</summary>
        public const int EXILE_YEARS = 5, EXILE_KILLERS = 2;
        public const double EXILE_CHANCE = 0.2;

        /// <summary>Assassins: a player master whose town was at war within WARTIME_MONTHS, ASSASSIN_CHANCE a month (ASSASSINS_A_YEAR at most).</summary>
        public const int WARTIME_MONTHS = 12, ASSASSINS_A_YEAR = 3, ASSASSIN_REPUTATION = 200;
        public const double ASSASSIN_CHANCE = 0.05;

        /// <summary>Herbs task (a town struck by a plague within HERBS_TASK_YEARS): gather at a herb valley, bring them back - the town's stock + HERBS_TASK_STOCK years of need, stability +5.</summary>
        public const int HERBS_TASK_YEARS = 2, HERBS_TASK_STOCK = 3, HERBS_TASK_STABILITY = 5;

        /// <summary>A spy: a guardian of another town liking the player (SPY_INTIM), paid SPY_COST of its base taxes; caught with SPY_CAUGHT a year (its master hates the player SPY_HATE); its warning of a war gives the player's town SPY_LIVES defending.</summary>
        public const int SPY_INTIM = 50, SPY_COST = 50, SPY_HATE = 100;
        public const double SPY_CAUGHT = 0.1, SPY_LIVES = 1.1;

        /// <summary>A political marriage: an NPC master marries its grown child (MARRIAGE_AGE) to another master's of its area with MARRIAGE_CHANCE a year; the masters +MARRIAGE_INTIM, a bond +MARRIAGE_LOYALTY; refused by the player: hate.</summary>
        public const int MARRIAGE_AGE = 16, MARRIAGE_INTIM = 100, MARRIAGE_LOYALTY = 20, MARRIAGE_REFUSE_HATE = 30;
        public const double MARRIAGE_CHANCE = 0.1;

        /// <summary>The tournament of a festival (a town of the policy Festivals, yearly): won - contribution (a member), reputation, a prize of base taxes from the budget.</summary>
        public const int TOURNAMENT_CONTRIBUTION = 300, TOURNAMENT_REPUTATION = 300, TOURNAMENT_PRIZE = 50, TOURNAMENT_RANGE = 10;

        // ------------------------------------------------------------------ helpers

        // ------------------------------------------------------------------ the depth of the politics (6.6.4, TownPoliticsEvent.Schemes.cs)

        /// <summary>A frame-up: the evidence of the forged crime at first (0..100), the months to the trial, the bounty (x the
        /// least reward of the player), a bribe of a witness (base taxes; -BRIBE_EVIDENCE, karma), 2 at most; the forger caught
        /// (-FORGER_EVIDENCE and a proof against the master), escaped (+10).</summary>
        public const int FRAME_EVIDENCE = 60, FRAME_MONTHS = 4, FRAME_BOUNTY = 2, BRIBE_TAXES = 40, BRIBE_EVIDENCE = 20, BRIBES_MAX = 2,
            BRIBE_KARMA = -60, FORGER_EVIDENCE = 50, FORGER_ESCAPED = 10, CONFESS_CONTRIBUTION_PCT = 50, CONFESS_FINE_PCT = 10;

        /// <summary>A judge finds the player guilty: the evidence, its intimacy with the accuser against the player's / 10 %, 5..95 %.</summary>
        public static double GuiltyChance(int evidence, float intimAccuser, float intimPlayer) =>
            Clamp(evidence / 100.0 + (intimAccuser - intimPlayer) / 1000.0, 0.05, 0.95);

        /// <summary>Guilty: more than half of the votes.</summary>
        public static bool Guilty(int guiltyVotes, int allVotes) => allVotes > 0 && guiltyVotes * 2 > allVotes;

        /// <summary>Bandits on the road of an escort (once, half way): 35 % (+5 % an area above 4), 20 % under the area's
        /// Joint caravans; their number by the area (2..3); won: the reward x1.5 and +30 % contribution.</summary>
        public static double BanditChance(int area, bool jointCaravans) => jointCaravans ? 0.2 : Math.Min(0.6, 0.35 + 0.05 * Math.Max(0, area - 4));
        public static int Bandits(int area) => area >= 6 ? 3 : 2;
        public const double BANDIT_REWARD = 1.5, BANDIT_CONTRIBUTION = 1.3;

        /// <summary>An outcast (evil) sides with the player who seizes a town: 15 % + intimacy / 10 % + 10 % a karma level of
        /// the player (merit level -1 .. -3), 0 for a righteous one, 5..80 %; at most EVIL_ALLIES; standing at the end: a seat.</summary>
        public static double EvilJoinChance(int side, float intim, int playerMeritLevel) =>
            side >= 0 ? 0 : Clamp(0.15 + intim / 1000.0 + 0.1 * Math.Max(0, -playerMeritLevel), 0.05, 0.8);
        public const int EVIL_ALLIES = 3;

        /// <summary>The usurper submits to the alliance: a vassal of its strongest town, tribute SUBMIT_RATE (fixed), loyalty
        /// SUBMIT_LOYALTY; the bond broken (a rebellion, a liberation): the alliance back in SUBMIT_BROKEN_MONTHS.</summary>
        public const double SUBMIT_RATE = 0.4;
        public const int SUBMIT_LOYALTY = 30, SUBMIT_BROKEN_MONTHS = 6, SUPERVISION_KARMA_LOYALTY = 10;

        /// <summary>A just cause of a war (casus belli): none, a deep hatred of the masters (-200), a spot of the target in the
        /// attacker's claim range, a vassal that rebelled from the attacker, the target attacked the attacker (a grudge of
        /// GRUDGE_YEARS), the target is a usurper's town (a righteous attacker).</summary>
        public enum Cause { None = 0, Hatred = 1, Spot = 2, Rebel = 3, Grudge = 4, Usurper = 5 }
        public const int GRUDGE_YEARS = 10, NO_CAUSE_HATE = 50, NO_CAUSE_STABILITY = -10;
        /// <summary>An NPC town without a just cause goes to war only with this chance (the others: always).</summary>
        public const double NO_CAUSE_NPC = 0.3;

        public static Cause CauseOf(float masterIntim, bool spotInRange, bool rebelled, bool grudge, bool usurperTarget, bool righteousAttacker)
        {
            if (rebelled) return Cause.Rebel;
            if (usurperTarget && righteousAttacker) return Cause.Usurper;
            if (grudge) return Cause.Grudge;
            if (masterIntim <= -200) return Cause.Hatred;
            if (spotInRange) return Cause.Spot;
            return Cause.None;
        }

        /// <summary>The player of a sect and of the council of a town at war with it: side with the sect (out of the town's
        /// council, its members hate +TORN_HATE), with the town (out of the sect, its council hates +TORN_HATE) or neither
        /// (both -TORN_NEUTRAL intimacy).</summary>
        public const int TORN_HATE = 100, TORN_LOVE = 50, TORN_NEUTRAL = 30;

        /// <summary>The pills of a vassal sect a year to the player overlord: 1 + rate x 10 (5 at 40 %); an NPC overlord's town
        /// gets herbs: 50 x area x (1 + rate x 10).</summary>
        public static int SectPills(double rate) => 1 + (int)Math.Round(rate * 10);
        public static long SectHerbs(double rate, int area) => 50L * Math.Max(1, area) * SectPills(rate);

        private static double Share(double a, double b) => a <= 0 && b <= 0 ? 0.5 : a / Math.Max(1.0, a + b);
        private static double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(max, v));
    }
}
