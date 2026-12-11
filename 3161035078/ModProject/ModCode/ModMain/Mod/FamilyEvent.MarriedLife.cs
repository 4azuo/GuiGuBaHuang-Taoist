using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Scenes of married life (6.6.2): the player with a living NPC companion, LIFE_RATE % a month (MarriageRules), at least
    /// LIFE_MIN_GAP months apart, never the same scene twice in a row; not in a battle nor a time skip. A scene is a small
    /// branching dialogue of everyday life (2-3 choices in a row, tender and funny): its nodes are in LifeNodes
    /// (FamilyEvent.LifeScripts.cs), the texts family_life_&lt;node&gt; / _o&lt;n&gt;. An option leads to the next node; it may cost the
    /// spirit stones of the scene (SceneCost; no money: its noMoney node), roll the trust of a jealous companion
    /// (MarriageRules.ExplainChance; failed: its fail node) or lead elsewhere when one of the two is pregnant. An end node
    /// moves the intimacy (both ways) and maybe the mood, the companion's lifespan, exp for both (a dual cultivation, with
    /// fatigue), the rival's intimacy, or ends in a night (SpendNight). Scenes: Meal, Quarrel, Jealousy (a lover or a warm
    /// bond of the player: Rival), Illness, Anniversary, Dual cultivation, Stars, Cravings (the companion carrying the
    /// player's child). Every end is written in the Taoist log.
    /// </summary>
    public partial class FamilyEvent
    {
        public enum LifeScene { Meal, Quarrel, Jealousy, Illness, Anniversary, DualCultivation, Stars, Cravings }

        /// <summary>An option of a node.</summary>
        public class LifeOpt
        {
            public string Next, NoMoney, Fail, Pregnant;
            public bool Cost, Explain;
        }

        /// <summary>A node of a scene: options (leads on) or none (an end with its effects).</summary>
        public class LifeNode
        {
            public string Id;
            public List<LifeOpt> Opts = new List<LifeOpt>();
            public int Intim, Mood, Life;
            public bool Exp, Rival, Night;
            public bool IsEnd => Opts.Count == 0;
            public LifeNode(string id, params LifeOpt[] opts) { Id = id; Opts.AddRange(opts); }
        }

        private static LifeOpt Opt(string next, bool cost = false, string noMoney = null, bool explain = false, string fail = null, string pregnant = null) =>
            new LifeOpt { Next = next, Cost = cost, NoMoney = noMoney, Explain = explain, Fail = fail, Pregnant = pregnant };

        private static LifeNode End(string id, int intim = 0, int mood = 0, int life = 0, bool exp = false, bool rival = false, bool night = false) =>
            new LifeNode(id) { Intim = intim, Mood = mood, Life = life, Exp = exp, Rival = rival, Night = night };

        private static Dictionary<string, LifeNode> Nodes(params LifeNode[] nodes) => nodes.ToDictionary(x => x.Id);

        public int LastLifeMonth { get; set; } = -999;
        public string LastLifeScene { get; set; }
        /// <summary>Scenes of married life seen (statistics).</summary>
        public int LifeScenes { get; set; }

        private static string NodeKey(string node) => "family_life_" + node;
        private static int OptIndex(ConfDramaOptionsItem x) => x.id % 10;

        /// <summary>Monthly: maybe a scene with the companion.</summary>
        private void MarriedLifeMonthly(int cur)
        {
            if (Disabled || Quiet || cur - LastLifeMonth < MarriageRules.LIFE_MIN_GAP) return;
            var spouse = PlayerSpouse();
            if (spouse == null || !CommonTool.Random(0f, 100f).IsBetween(0f, MarriageRules.LIFE_RATE)) return;
            var possible = PossibleScenes(spouse);
            if (possible.Count == 0) return;
            OpenScene(possible[CommonTool.Random(0, possible.Count * 1000) % possible.Count], spouse);
        }

        /// <summary>The scenes that can come now (the last one left out).</summary>
        public List<LifeScene> PossibleScenes(WorldUnitBase spouse)
        {
            var rs = new List<LifeScene> { LifeScene.Meal, LifeScene.Quarrel, LifeScene.Illness, LifeScene.Anniversary, LifeScene.DualCultivation, LifeScene.Stars };
            if (Rival(spouse) != null) rs.Add(LifeScene.Jealousy);
            if (CarriesPlayersChild(spouse)) rs.Add(LifeScene.Cravings);
            rs.RemoveAll(x => x.ToString() == LastLifeScene);
            return rs;
        }

        private bool CarriesPlayersChild(WorldUnitBase spouse)
        {
            var p = PregnancyOf(spouse.GetUnitId());
            return p != null && p.FatherId == Player.GetUnitId();
        }

        /// <summary>The one the companion is jealous of: a lover of the player, else the living NPC of the other sex of the
        /// player with the player's warmest bond (intimacy 100+, not of its family); null: none.</summary>
        public static WorldUnitBase Rival(WorldUnitBase spouse)
        {
            var sid = spouse.GetUnitId();
            var lover = (Rel(Player).lover?.ToArray() ?? new string[0]).Select(Unit).FirstOrDefault(x => Alive(x) && x.GetUnitId() != sid && !x.IsPlayer());
            if (lover != null) return lover;
            var playerMan = IsMan(Player);
            WorldUnitBase best = null;
            var bestIntim = 100f;
            foreach (var kv in Rel(Player).intimToUnit)
            {
                if (kv.Key == sid || kv.Value < bestIntim) continue;
                var u = Unit(kv.Key);
                if (!Alive(u) || u.IsPlayer() || IsMan(u) == playerMan || IsFamilyOfPlayer(u)) continue;
                best = u; bestIntim = kv.Value;
            }
            return best;
        }

        /// <summary>Spirit stones a paying option of the scene asks.</summary>
        public static int SceneCost(LifeScene s)
        {
            switch (s)
            {
                case LifeScene.Quarrel: return EncounterEvent.Cost(3);
                case LifeScene.Illness: return EncounterEvent.Cost(3);
                case LifeScene.Anniversary: return EncounterEvent.Cost(2);
                case LifeScene.Cravings: return EncounterEvent.Cost(1);
                default: return 0;
            }
        }

        /// <summary>Exp of a dual cultivation for each of the two (200 x the grade).</summary>
        public static int DualExp(WorldUnitBase u) => 200 * Math.Max(1, u.GetGradeLvl());

        private static bool PayStones(int cost)
        {
            if (Player.GetUnitMoney() < cost) return false;
            Player.AddUnitMoney(-cost);
            return true;
        }

        /// <summary>What a scene being played knows.</summary>
        private class LifeRun
        {
            public LifeScene Scene;
            public WorldUnitBase Spouse, Rival;
            public int Cost;
        }

        private static LifeRun NewRun(LifeScene s, WorldUnitBase spouse) =>
            new LifeRun { Scene = s, Spouse = spouse, Rival = s == LifeScene.Jealousy ? Rival(spouse) : null, Cost = SceneCost(s) };

        /// <summary>Opens a scene: its first node.</summary>
        public void OpenScene(LifeScene s, WorldUnitBase spouse)
        {
            LastLifeMonth = GameHelper.GetGameTotalMonth();
            LastLifeScene = s.ToString();
            LifeScenes++;
            DebugHelper.WriteLine($"FamilyEvent: married life {s} with {spouse.GetName()}");
            ShowNode(NewRun(s, spouse), LifeStart[s]);
        }

        private static string NodeText(LifeRun run, string key, object extra = null) =>
            string.Format(GameTool.LS(key), run.Spouse.GetName(), run.Rival?.GetName() ?? "?", extra ?? string.Empty);

        /// <summary>A node shown: its options lead on; an end applies its effects and closes the scene.</summary>
        private void ShowNode(LifeRun run, string id)
        {
            var node = LifeNodes[id];
            if (node.IsEnd)
            {
                var (intim, extra) = ApplyEnd(run, node);
                var text = NodeText(run, NodeKey(id), extra) + "\n" + string.Format(GameTool.LS("family_life_intim"), run.Spouse.GetName(), intim);
                DramaHelper.OpenDrama1(text, new List<string> { GameTool.LS("family_night_o1") },
                    x => { if (node.Night) ModDelayEvent.Instance.DelayEvent(Instance, () => SpendNight(run.Spouse), 300); }, run.Spouse, Player);
                return;
            }
            var opts = node.Opts.Select((o, i) => string.Format(GameTool.LS(NodeKey(id) + "_o" + (i + 1)), run.Cost)).ToList();
            DramaHelper.OpenDrama1(NodeText(run, NodeKey(id)), opts, x =>
            {
                var next = NextOf(run, node, Math.Max(0, Math.Min(node.Opts.Count - 1, OptIndex(x))));
                ModDelayEvent.Instance.DelayEvent(Instance, () => ShowNode(run, next), 300);
            }, run.Spouse, Player);
        }

        /// <summary>The node an option leads to (the stones paid, the trust rolled, the pregnancy looked at).</summary>
        private string NextOf(LifeRun run, LifeNode node, int opt)
        {
            var o = node.Opts[opt];
            if (o.Pregnant != null && PregnantCouple(run.Spouse)) return o.Pregnant;
            if (o.Cost && !PayStones(run.Cost)) return o.NoMoney ?? o.Next;
            if (o.Explain && !(CommonTool.Random(0f, 100f) < MarriageRules.ExplainChance(Rel(run.Spouse).GetIntim(Player.GetUnitId()))))
                return o.Fail ?? o.Next;
            return o.Next;
        }

        /// <summary>The effects of an end: intimacy both ways, mood, lifespan, exp, the rival; logged. Returns the intimacy
        /// change and the extra value of the text (the exp).</summary>
        private (int intim, object extra) ApplyEnd(LifeRun run, LifeNode node)
        {
            var spouse = run.Spouse;
            var pid = Player.GetUnitId();
            object extra = null;
            ChangeIntim(Rel(spouse), pid, node.Intim);
            ChangeIntim(Rel(Player), spouse.GetUnitId(), node.Intim);
            if (node.Mood != 0) AddMood(Player, node.Mood);
            if (node.Intim > 0) Relieve(spouse, MarriageRules.SCENE_RELIEF);
            if (node.Life != 0) spouse.AddProperty<int>(UnitPropertyEnum.Life, node.Life);
            if (node.Rival && run.Rival != null)
            {
                ChangeIntim(Rel(run.Rival), pid, -30f);
                ChangeIntim(Rel(Player), run.Rival.GetUnitId(), -30f);
            }
            if (node.Exp)
            {
                var exp = DualExp(Player);
                Player.AddExp(exp);
                spouse.AddExp(DualExp(spouse));
                extra = exp;
                foreach (var u in new[] { Player, spouse })
                {
                    Fatigue[u.GetUnitId()] = MarriageRules.AddFatigue(FatigueOf(u.GetUnitId()));
                    ApplyFatigue(u);
                }
            }
            TaoistLogEvent.Log(NodeKey(node.Id), spouse.GetName(), run.Rival?.GetName() ?? "?", extra ?? string.Empty);
            DebugHelper.WriteLine($"FamilyEvent: married life {run.Scene} -> {node.Id}, intimacy {node.Intim:+0;-0}");
            return (node.Intim, extra);
        }

        /// <summary>
        /// A scene played with the choices given, without dramas (tests): the end node reached (its effects applied; a
        /// night: SpendNight without its drama). A choice missing: the first option.
        /// </summary>
        public string PlayScene(LifeScene s, WorldUnitBase spouse, params int[] choices)
        {
            var run = NewRun(s, spouse);
            var id = LifeStart[s];
            for (var step = 0; step < 10 && !LifeNodes[id].IsEnd; step++)
            {
                var node = LifeNodes[id];
                var c = step < (choices?.Length ?? 0) ? choices[step] : 0;
                id = NextOf(run, node, Math.Max(0, Math.Min(node.Opts.Count - 1, c)));
            }
            var end = LifeNodes[id];
            ApplyEnd(run, end);
            if (end.Night) SpendNight(spouse, false);
            return id;
        }
    }
}
