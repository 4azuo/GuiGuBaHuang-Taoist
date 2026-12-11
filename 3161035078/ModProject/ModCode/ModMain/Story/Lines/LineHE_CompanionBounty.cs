using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HE "The Bounty on My Companion" (docs/Taoist/Storylines/HE-Bounty-On-My-Companion.md): opens when a bounty is
    /// posted on the player's dao companion. Roles {P} the companion (once a hunter), {Q} the kin of the one it killed.
    /// Acts HE0-HE2: the notice, the past (together, bury it: the player pays the town to clear the name, or the lie
    /// resented), the poster. Endings Together (the poster faced: the bounty torn, the companion a hunter again: fame) /
    /// Past Buried (paid) / Lost (the fight lost: the companion taken).
    /// </summary>
    public class LineHE_CompanionBounty : HunterLine
    {
        public override string Id => "HE";
        public override int Acts => 3;
        public const int MATE_FAME = 300, CLEAR_PRICE = 20;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "P", Filter = FamilyEvent.IsPlayerSpouse },
            new StoryRole { Name = "Q", MinLived = 0.4f, MaxLived = 0.9f, MinGradeOffset = -1, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s)
        {
            var mate = FamilyEvent.PlayerSpouse();
            return BountiesOn && mate != null && WantedEvent.On(mate).Any();
        }

        public override IEnumerable<string> VitalRoles => new[] { "P" };

        /// <summary>The price to clear the companion's name: the bounties on it, or a sum when there is none (the tests).</summary>
        private static int ClearPrice(StoryState s)
        {
            var b = WantedEvent.On(U(s, "P")).ToList();
            return b.Count > 0 ? b.Sum(WantedEvent.ClearNamePrice) : EncounterEvent.Cost(CLEAR_PRICE);
        }

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HE0_1", null, _ => Next(s)); break;
                case 2: SayOrTell(s, "P", "HE0_2", new[] { "HE0_o1", "HE0_o2" }, _ => Act(s, 1, 1)); break;

                case 101:
                    var price = ClearPrice(s);
                    SayOrTell(s, "P", "HE1_1", new[] { "HE1_o1", "HE1_o2", "HE1_o3" }, i =>
                    {
                        if (i == 0) { s.Set("together"); Act(s, 2, 3); }
                        else if (i == 1) { if (Pay(s, price)) Tell(s, "HE1_buried", null, _ => Tell(s, "endHE_Buried", null, __ => { CancelBounties(U(s, "P")); End(s, "HE_Buried"); })); }
                        else SayOrTell(s, "P", "HE1_cold", null, _ => { AddIntim(s, "P", -300); s.Set("cold"); Act(s, 2, 3); });
                    }, price);
                    break;

                case 201:
                    SayOrTell(s, "Q", "HE2_1", new[] { "HE2_o1", "HE2_o2" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "Q"), "HE2");
                        else Tell(s, "HE2_spoke", null, _ => Together(s));
                    });
                    break;
            }
        }

        private void Together(StoryState s) => SayOrTell(s, "P", "endHE_Together", null, _ =>
        {
            CancelBounties(U(s, "P"));
            Fame(U(s, "P"), MATE_FAME);
            AddIntim(s, "P", 500);
            End(s, "HE_Together");
        });

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag != "HE2") { Next(s); return; }
            if (won) { Together(s); return; }
            Tell(s, "HE2_lost", null, _ => Tell(s, "endHE_Lost", null, __ =>
            {
                var p = U(s, "P");
                var b = WantedEvent.On(p).FirstOrDefault();
                End(s, "HE_Lost");
                if (b != null) { p.Die(); WantedEvent.Instance.Claim(b, U(s, "Q")); }
                else p?.Die();
            }));
        }
    }
}
