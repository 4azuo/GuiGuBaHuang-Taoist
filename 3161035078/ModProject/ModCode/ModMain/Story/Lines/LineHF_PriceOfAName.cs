using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HF "The Price of a Name" (docs/Taoist/Storylines/HF-Price-Of-A-Name.md): opens once the player posted 3
    /// anonymous bounties (WantedEvent.AnonPosted). Roles {I} the informant who sold the names, {B} the blackmailer. Acts
    /// HF0-HF2: the letter (pay, or find who sold you), the informant (silence it for good, or spare it), the second price.
    /// Endings Silenced Informant (karma) / Bought Silence (paid twice) / Exposed (the player's anonymous bounties show its
    /// name, -30 % hunter fame, karma).
    /// </summary>
    public class LineHF_PriceOfAName : HunterLine
    {
        public override string Id => "HF";
        public override int Acts => 3;
        public const int MIN_ANON = 3, PRICE = 20, PRICE2 = 40, SILENCE_KARMA = 300, EXPOSED_KARMA = 300;
        public const float EXPOSED_FAME = 0.3f;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "I", MinLived = 0.2f, MaxLived = 0.8f, MinGradeOffset = -2, MaxGradeOffset = 0 },
            new StoryRole { Name = "B", MinLived = 0.3f, MaxLived = 0.9f, Righteous = false, MinGradeOffset = 0, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && WantedEvent.Instance.AnonPosted >= MIN_ANON;
        public override IEnumerable<string> VitalRoles => new string[0];

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HF0_1", null, _ => Next(s)); break;
                case 2:
                    var price = EncounterEvent.Cost(PRICE);
                    SayOrTell(s, "B", "HF0_2", new[] { "HF0_o1", "HF0_o2" }, i =>
                    {
                        if (i == 0) { if (Pay(s, price)) SayOrTell(s, "B", "HF0_paid", null, _ => Act(s, 2, 6)); }
                        else Act(s, 1, 1);
                    }, price);
                    break;

                case 101: Tell(s, "HF1_1", null, _ => Next(s)); break;
                case 102:
                    SayOrTell(s, "I", "HF1_2", new[] { "HF1_o1", "HF1_o2" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "I"), "HF1");
                        else SayOrTell(s, "I", "HF1_spared", null, _ => Act(s, 2, 6));
                    });
                    break;

                case 201:
                    var price2 = EncounterEvent.Cost(PRICE2);
                    SayOrTell(s, "B", "HF2_1", new[] { "HF2_o1", "HF2_o2" }, i =>
                    {
                        if (i == 0) { if (Pay(s, price2)) SayOrTell(s, "B", "endHF_Bought", null, _ => End(s, "HF_Bought")); }
                        else Tell(s, "endHF_Exposed", null, _ => { Expose(); End(s, "HF_Exposed"); });
                    }, price2);
                    break;
            }
        }

        /// <summary>The player's name on its anonymous bounties; its hunter fame and karma lowered.</summary>
        public static void Expose()
        {
            foreach (var b in WantedEvent.Instance.Bounties.Where(x => x.Anonymous && x.PosterId == Player.GetUnitId())) b.Anonymous = false;
            Fame(Player, -(int)(WantedEvent.FameOf(Player) * EXPOSED_FAME));
            Karma(-EXPOSED_KARMA);
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag != "HF1") { Next(s); return; }
            Tell(s, "endHF_Silenced", null, _ =>
            {
                Karma(-SILENCE_KARMA);
                End(s, "HF_Silenced");
                var i = U(s, "I");
                if (i != null && !i.isDie) i.Die();
            });
        }
    }
}
