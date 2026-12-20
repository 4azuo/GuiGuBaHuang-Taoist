using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The chatter of a council (6.6.6): what a member says while it votes (by the matter, its vote, the master, a proud
    /// one) or while it sits (the policy it wants, the one it would repeal, small talk). Shown under the portraits of the
    /// ring of the ballots, of the council in session, of the Policies window and in the Guardian hall, in speech bubbles
    /// popping up over the speakers by turns (UIChatterHelper of ModLib).
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>The matter of a vote, for the chatter of its voters.</summary>
        public enum ChatKind { Vote, Seat, Depose, Trial, Elect, War }

        // the lines of each pool: politics_chat_<pool>_<0..n-1>
        private const int CHAT_VOTE = 5, CHAT_SEAT = 3, CHAT_DEPOSE = 3, CHAT_TRIAL = 3, CHAT_ELECT = 3, CHAT_MASTER = 2, CHAT_PROUD = 2, CHAT_IDLE = 8, CHAT_OPINION = 3, CHAT_WAR = 3;

        private static readonly System.Random chatRnd = new System.Random();

        private static string ChatLine(string pool, int count) => GameTool.LS($"politics_chat_{pool}_{chatRnd.Next(count)}");

        /// <summary>What a voter says with its ballot (null: the player).</summary>
        public static string VoteChatter(WorldUnitBase u, ChatKind kind, bool yes, bool master)
        {
            if (u == null || u.IsPlayer()) return null;
            var yn = yes ? "yes" : "no";
            if (kind == ChatKind.Elect) return ChatLine("elect", CHAT_ELECT);
            if (kind == ChatKind.Vote && master && chatRnd.NextDouble() < 0.6) return ChatLine($"master_{yn}", CHAT_MASTER);
            if (kind == ChatKind.Vote && IsProud(u) && chatRnd.NextDouble() < 0.6) return ChatLine($"proud_{yn}", CHAT_PROUD);
            switch (kind)
            {
                case ChatKind.Seat: return ChatLine($"seat_{yn}", CHAT_SEAT);
                case ChatKind.Depose: return ChatLine($"depose_{yn}", CHAT_DEPOSE);
                case ChatKind.Trial: return ChatLine($"trial_{yn}", CHAT_TRIAL);
                case ChatKind.War: return ChatLine($"war_{yn}", CHAT_WAR);
                default: return ChatLine($"vote_{yn}", CHAT_VOTE);
            }
        }

        /// <summary>What a member says while it sits: about the policy it wants or would repeal (names), else small talk.</summary>
        public static string IdleChatter(WorldUnitBase u, string wants, string hates)
        {
            if (u == null || u.IsPlayer()) return null;
            var r = chatRnd.NextDouble();
            if (wants != null && r < 0.4) return string.Format(ChatLine("want", CHAT_OPINION), wants);
            if (hates != null && r < 0.75) return string.Format(ChatLine("hate", CHAT_OPINION), hates);
            return ChatLine("idle", CHAT_IDLE);
        }

        /// <summary>What a member of the council of a town / sect says while it sits (IdleChatter with its opinion of the policies).</summary>
        public static string TalkOf(MapBuildBase b, WorldUnitBase u)
        {
            if (b == null || u == null) return null;
            var active = PoliciesOf(b.buildData.id);
            var want = (IsSect(b) ? Rules.SECT_POLICIES : Rules.TOWN_POLICIES).Where(x => !active.Contains(x)).Select(k => (k, f: FitOf(u, k))).OrderByDescending(x => x.f).FirstOrDefault();
            var hate = active.Select(k => (k, f: FitOf(u, k))).OrderBy(x => x.f).FirstOrDefault();
            return IdleChatter(u, want.k != null && want.f > 0.1 ? PolicyName(want.k) : null, hate.k != null && hate.f < -0.1 ? PolicyName(hate.k) : null);
        }

        /// <summary>The chatter of a window: bubbles popping up over the speakers by turns (2 at once), fading away.</summary>
        private static void Chatter(UICustom1 ui, IList<UIChatterHelper.Speaker> speakers)
        {
            if (speakers.Count == 0) return;
            UIChatterHelper.Start(ui, speakers, new UIChatterHelper.Options { Width = 210f, Size = 11, MaxLines = 3, AtOnce = speakers.Count >= 4 ? 2 : 1 });
        }
    }
}
