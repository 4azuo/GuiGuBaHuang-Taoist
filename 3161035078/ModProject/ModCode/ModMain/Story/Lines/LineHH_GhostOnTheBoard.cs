using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HH "Ghost on the Board" (docs/Taoist/Storylines/HH-Ghost-On-The-Board.md): opens with a bounty on the player
    /// and a spirit sense of level 2+. Role {G} a hunter nobody has seen: it takes every bounty on the player (OnCast,
    /// and those posted later while the line runs) and never strikes. Acts HH0-HH2: the presence felt three times, the
    /// trap (a spar), the promise to someone dead. Endings Guardian Shadow ({G} joins the player in every ambush of a
    /// hunter: GuardianId) / Debt Paid ({G} drops the bounties) / The Last Hunt ({G} killed: the bounties open again).
    /// </summary>
    public class LineHH_GhostOnTheBoard : HunterLine
    {
        public override string Id => "HH";
        public override int Acts => 3;
        public const int MIN_SENSE = 2, LAST_HUNT_FAME = 200;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "G", MinLived = 0.3f, MaxLived = 0.8f, MinGradeOffset = 1, MaxGradeOffset = 2 },
        };

        public override bool CanOpen(StoryState s) =>
            BountiesOn && SpiritSenseEvent.Level(Player) >= MIN_SENSE && WantedEvent.Instance.Bounties.Any(x => x.OnPlayer);

        public override IEnumerable<string> VitalRoles => new[] { "G" };

        public override void OnCast(StoryState s) => TakeAll(s);

        /// <summary>{G} takes every bounty on the player (the line running).</summary>
        private static void TakeAll(StoryState s)
        {
            var g0 = U(s, "G");
            if (g0 == null || WantedEvent.Instance == null) return;
            foreach (var b in WantedEvent.Instance.Bounties.Where(x => x.OnPlayer && x.TrackerId != g0.GetUnitId()))
            {
                b.TrackerId = g0.GetUnitId();
                b.TakenMonth = Now;
                b.Party.Clear();
            }
        }

        /// <summary>{G} drops every bounty on the player for good.</summary>
        private static void DropAll(StoryState s)
        {
            var id = s.Roles.TryGetValue("G", out var g0) ? g0 : null;
            if (id == null || WantedEvent.Instance == null) return;
            foreach (var b in WantedEvent.Instance.Bounties.Where(x => x.OnPlayer && x.TrackerId == id))
            {
                b.TrackerId = null;
                if (!b.Refused.Contains(id)) b.Refused.Add(id);
            }
        }

        /// <summary>The ending Guardian Shadow: the unit id of the guardian (it joins the player's battles with hunters), else null.</summary>
        public static string GuardianId
        {
            get
            {
                var st = StoryEvent.Instance?.State("HH");
                return st?.Ending == "HH_Guardian" && st.Roles.TryGetValue("G", out var id) ? id : null;
            }
        }

        public override void Run(StoryState s)
        {
            TakeAll(s);
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HH0_1", null, _ => Next(s, 3)); break;
                case 2: Tell(s, "HH0_2", null, _ => Next(s, 3)); break;
                case 3: Tell(s, "HH0_3", null, _ => Act(s, 1, 3)); break;

                case 101: Tell(s, "HH1_1", new[] { "HH1_o1" }, _ => Spar(s, U(s, "G"), "HH1")); break;

                case 201:
                    SayOrTell(s, "G", "HH2_1", new[] { "HH2_o1", "HH2_o2", "HH2_o3" }, i =>
                    {
                        if (i == 0) Tell(s, "endHH_Guardian", null, _ => { DropAll(s); AddIntim(s, "G", 500); End(s, "HH_Guardian"); });
                        else if (i == 1) SayOrTell(s, "G", "endHH_DebtPaid", null, _ => { DropAll(s); End(s, "HH_DebtPaid"); });
                        else Fight(s, U(s, "G"), "HH2");
                    });
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "HH1") SayOrTell(s, "G", "HH1_2", null, _ => Act(s, 2, 1));
            else if (tag == "HH2")
            {
                if (won)
                    Tell(s, "endHH_LastHunt", null, _ =>
                    {
                        DropAll(s);
                        Fame(Player, LAST_HUNT_FAME);
                        End(s, "HH_LastHunt");
                        var g0 = U(s, "G");
                        if (g0 != null && !g0.isDie) g0.Die();
                    });
                else SayOrTell(s, "G", "HH2_lost", null, _ => Wait(s, 12));
            }
            else Next(s);
        }
    }
}
