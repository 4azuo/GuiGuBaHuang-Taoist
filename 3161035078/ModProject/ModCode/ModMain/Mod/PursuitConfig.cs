using MOD_nE7UL2.Object;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hunts on the map and their fights, read from ModConf/pursuit_configs.json; the defaults below are the same as the file:
    /// the trail of the hunters (Helper/Pursuit: clan hunts of ClanElderEvent, bounties of WantedEvent), the bounties
    /// (WantedEvent), the town master and the guards stepping into a fight in their town (BattleEvent.TownLaw), the
    /// outcomes of a Qi transfer (QiCulEvent.Transfer).
    /// </summary>
    public class PursuitConfig : JsonConfig<PursuitConfig>
    {
        public const string FILE = "pursuit_configs.json";
        public override string FileName => FILE;

        public class _Trail
        {
            /// <summary>Chance a month (0..1) that a tracker moves toward where the target was the month before; at most TrackStep cells.</summary>
            public double TrackChance { get; set; } = 0.4;
            public int TrackStep { get; set; } = 8;
            /// <summary>Near the target the chance of an attack x InTownRate in a town or a sect, x OutsideRate outside, x SpottedRate more when spotted; at most MaxChance.</summary>
            public double InTownRate { get; set; } = 2;
            public double OutsideRate { get; set; } = 3;
            public double SpottedRate { get; set; } = 1.5;
            public double MaxChance { get; set; } = 0.6;
            /// <summary>In a town / sect the hunters attack only with a realm above the target, DarePower x its power, and so strong that the town does not step in (TownLaw).</summary>
            public double DarePower { get; set; } = 2;
        }

        public class _Wanted
        {
            public int ExpireMonths { get; set; } = 36;
            /// <summary>Chance in % of a hunt a month at the minimum reward (x3 at most), x HuntDecay a month since the posting.</summary>
            public double HuntRate { get; set; } = 5;
            public double HuntDecay { get; set; } = 0.95;
            /// <summary>Chance in % a year that an NPC town master posts from the budget / any other NPC from its purse.</summary>
            public double NpcPostRate { get; set; } = 20;
            public double NpcPersonalRate { get; set; } = 1;
            /// <summary>Intimacy at or under -NpcPostHate: the NPC posts on that unit.</summary>
            public int NpcPostHate { get; set; } = 100;
            /// <summary>The player clears its name by paying ClearNameRate x the reward.</summary>
            public double ClearNameRate { get; set; } = 1.5;
            /// <summary>A personal bounty: DepositRate of the reward held for the hunter, FeeRate to the town (kept); the rest owed after the kill.</summary>
            public double DepositRate { get; set; } = 0.3;
            public double FeeRate { get; set; } = 0.05;
            /// <summary>An NPC poster of a bad nature refuses to pay the rest with this chance (0..1).</summary>
            public double RefuseBad { get; set; } = 0.5;
            /// <summary>Hunters attack from HunterRange cells, a tracker takes the job from TrackerRange cells; both want the target dead (not its kin, intimacy under HunterWillingIntim).</summary>
            public int HunterRange { get; set; } = 12;
            public int TrackerRange { get; set; } = 40;
            public int HunterWillingIntim { get; set; } = 100;
            /// <summary>The loser of a hunt dies with base x (2 x the winner's share of the power)^2, DeathMin..DeathMax: the target TargetDeath, the hunter HunterDeath.</summary>
            public double TargetDeath { get; set; } = 0.5;
            public double HunterDeath { get; set; } = 0.2;
            public double DeathMin { get; set; } = 0.02;
            public double DeathMax { get; set; } = 0.95;
            /// <summary>6.5.3: a bounty is taken only by a cultivator standing in its town: AcceptRate % a month that one of
            /// the willing ones there takes it (never one of a realm under the target's; a rich one - money over
            /// RichFactor x the reward - only for the glory: Glory Hound, Power-hungry, Vengeful).</summary>
            public double AcceptRate { get; set; } = 10;
            public double RichFactor { get; set; } = 20;
            /// <summary>6.6.x: nor one more than MaxRealmGap realm steps (NpcConceal.Realm: 3 a grade) above the target
            /// (a master of the ninth realm does not track a Foundation cultivator for its small reward); below 0: no limit.</summary>
            public int MaxRealmGap { get; set; } = 6;
            /// <summary>6.5.3: the poster chooses how long the bounty stays (MinMonths..ExpireMonths); the fee grows with it:
            /// FeeRate + FeeMonthRate a month of the reward (a town's bounty: the fee leaves the budget).</summary>
            public int MinMonths { get; set; } = 3;
            public double FeeMonthRate { get; set; } = 0.01;
            /// <summary>6.6.4: the public notices: a town with an NPC master and fewer than PublicBoardMin bounties on its board
            /// posts, with PublicPostRate % a month, from its budget on the most infamous evil cultivator within PublicRange
            /// cells (no hatred needed: the boards were empty in a young world).</summary>
            public double PublicPostRate { get; set; } = 15;
            public int PublicBoardMin { get; set; } = 2;
            public int PublicRange { get; set; } = 30;
        }

        public class _TownLaw
        {
            /// <summary>The player attacks a cultivator in a town / sect: the town master and the guards (a sect: its members) around step in for the victim.</summary>
            public bool Enabled { get; set; } = true;
            /// <summary>They stay out when the attacker's side has OverwhelmPower x their power or more (too strong to stop).</summary>
            public double OverwhelmPower { get; set; } = 3;
            /// <summary>Defenders within Range cells of the fight, at most MaxDefenders (the strongest), JoinSeconds after the start.</summary>
            public int Range { get; set; } = 12;
            public int MaxDefenders { get; set; } = 4;
            public int JoinSeconds { get; set; } = 3;
            /// <summary>After a fight they stepped into: the town master's intimacy with the player -MasterHate.</summary>
            public int MasterHate { get; set; } = 100;
        }

        public class _Qi
        {
            /// <summary>Qi a giver keeps without strain: Reserve x its grade; under 1 x: strain, under StrainVeryLow x: very low.</summary>
            public long Reserve { get; set; } = 20000;
            public double StrainVeryLow { get; set; } = 0.3;
            public int DevotedIntim { get; set; } = 300;
            public int EmpowerIntim { get; set; } = 200;
            public double EmpowerRate { get; set; } = 1.5;
            public int BackfireTalent { get; set; } = 50;
            public double BackfireKeep { get; set; } = 0.3;
            public double SchemeBase { get; set; } = 0.3;
            public double SchemeEvil { get; set; } = 0.1;
            public double SchemeMax { get; set; } = 0.6;
            /// <summary>Shares of the max HP lost: a strained giver, an injured giver, a backfire.</summary>
            public double StrainHp { get; set; } = 0.3;
            public double InjuryHp { get; set; } = 0.8;
            public double BackfireHp { get; set; } = 0.5;
            public int TaintHeart { get; set; } = 120;
            /// <summary>Chance in % a year that an NPC master passes Qi to a student (Taoist log only).</summary>
            public double NpcTransferRate { get; set; } = 2;
            /// <summary>Shares of its Qi the player may pass to an NPC: a little, as usual, all it can spare.</summary>
            public double[] GiveRates { get; set; } = { 0.05, 0.10, 0.25 };
        }

        public _Trail Trail { get; set; } = new _Trail();
        public _Wanted Wanted { get; set; } = new _Wanted();
        public _TownLaw TownLaw { get; set; } = new _TownLaw();
        public _Qi Qi { get; set; } = new _Qi();

        private static double Unit(double v) => Math.Max(0, Math.Min(1, v));
        private static double Pct(double v) => Math.Max(0, Math.Min(100, v));

        protected override void Fix(PursuitConfig d)
        {
            Trail = Trail ?? d.Trail;
            Wanted = Wanted ?? d.Wanted;
            TownLaw = TownLaw ?? d.TownLaw;
            Qi = Qi ?? d.Qi;
            Trail.TrackChance = Unit(Trail.TrackChance);
            Trail.TrackStep = Math.Max(1, Trail.TrackStep);
            Trail.MaxChance = Unit(Trail.MaxChance);
            Trail.InTownRate = Math.Max(0, Trail.InTownRate);
            Trail.OutsideRate = Math.Max(0, Trail.OutsideRate);
            Trail.SpottedRate = Math.Max(0, Trail.SpottedRate);
            Wanted.ExpireMonths = Math.Max(1, Wanted.ExpireMonths);
            Wanted.HuntRate = Pct(Wanted.HuntRate);
            Wanted.HuntDecay = Unit(Wanted.HuntDecay);
            Wanted.NpcPostRate = Pct(Wanted.NpcPostRate);
            Wanted.NpcPersonalRate = Pct(Wanted.NpcPersonalRate);
            Wanted.PublicPostRate = Pct(Wanted.PublicPostRate);
            Wanted.PublicBoardMin = Math.Max(0, Wanted.PublicBoardMin);
            Wanted.PublicRange = Math.Max(0, Wanted.PublicRange);
            Wanted.DepositRate = Unit(Wanted.DepositRate);
            Wanted.FeeRate = Unit(Wanted.FeeRate);
            Wanted.RefuseBad = Unit(Wanted.RefuseBad);
            Wanted.HunterRange = Math.Max(0, Wanted.HunterRange);
            Wanted.TrackerRange = Math.Max(Wanted.HunterRange, Wanted.TrackerRange);
            Wanted.DeathMin = Unit(Wanted.DeathMin);
            Wanted.DeathMax = Math.Max(Wanted.DeathMin, Unit(Wanted.DeathMax));
            TownLaw.OverwhelmPower = Math.Max(1, TownLaw.OverwhelmPower);
            TownLaw.Range = Math.Max(0, TownLaw.Range);
            TownLaw.MaxDefenders = Math.Max(0, TownLaw.MaxDefenders);
            TownLaw.JoinSeconds = Math.Max(1, TownLaw.JoinSeconds);
            Qi.Reserve = Math.Max(1, Qi.Reserve);
            Qi.NpcTransferRate = Pct(Qi.NpcTransferRate);
            if (Qi.GiveRates == null || Qi.GiveRates.Length != 3) Qi.GiveRates = d.Qi.GiveRates;
        }
    }
}
