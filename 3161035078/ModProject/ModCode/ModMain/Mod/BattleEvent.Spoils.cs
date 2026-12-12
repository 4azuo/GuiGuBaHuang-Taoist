using EGameTypeData;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// 6.6.2: the spoils tempt the team. After a won battle with an item of level 5 or more in the spoils, a member who is
    /// not loyal (IsBetrayUnit: a hater, a bad trait or evil, the other way) may rob the best one and leave the team
    /// (LootBetrayChance: an evil member the full rate, whatever the intimacy; the others less the closer they are). Even a
    /// friend who never turns on the player in a battle may be tempted here. The drama tells who, what and why, back on the map.
    /// </summary>
    public partial class BattleEvent
    {
        public const int SPOILS_MIN_LEVEL = 5;
        public const int SPOILS_HATE = 200;

        /// <summary>The dramas of the robberies of the last battle, shown back on the map (the battle end screen first).</summary>
        private static readonly List<Action> _pendingSpoils = new List<Action>();

        /// <summary>The members of the player's team rob the spoils of a won battle (BattleRewardEventV2, before the team takes its share).</summary>
        public static void SpoilsBetrayal()
        {
            var spoils = ModBattleEvent.SceneBattle?.battleData?.allDropRewardItem;
            var player = g.world.playerUnit;
            if (spoils == null || player == null || !HirePeopleEvent.IsTeamMaster(player))
                return;
            foreach (var member in HirePeopleEvent.GetTeamDetailData(player).Item2.Where(x => x != null && !x.isDie && !x.IsPlayer()).ToList())
            {
                var best = BestSpoil(spoils.ToArray());
                if (best == null)
                    return;
                var kind = IsBetrayUnit(player, member);
                if (kind < 0)
                    continue;
                var evil = IsEvil(member);
                var intim = member.data.unitData.relationData.GetIntim(player);
                var chance = LootBetrayChance(best.propsInfoBase.level, evil, intim, Configs.LootBetrayRate5, Configs.LootBetrayRate6);
                if (!CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, chance))
                    continue;
                spoils.Remove(best);
                RobSpoil(player, member, best, evil ? 3 : kind);
            }
        }

        /// <summary>The best item of level 5 or more of the spoils (null: none).</summary>
        private static DataProps.PropsData BestSpoil(IEnumerable<DataProps.PropsData> spoils)
        {
            DataProps.PropsData best = null;
            foreach (var p in spoils)
            {
                if (p?.propsInfoBase == null || p.propsInfoBase.level < SPOILS_MIN_LEVEL)
                    continue;
                if (best == null || p.propsInfoBase.level > best.propsInfoBase.level ||
                    (p.propsInfoBase.level == best.propsInfoBase.level && p.GetItemValue() > best.GetItemValue()))
                    best = p;
            }
            return best;
        }

        /// <summary>
        /// The member takes the item and leaves: dismissed, hatred both ways, a log, the drama on the map.
        /// <paramref name="why"/>: 0 hater, 1 bad trait, 2 the other way, 3 evil.
        /// </summary>
        private static void RobSpoil(WorldUnitBase player, WorldUnitBase member, DataProps.PropsData item, int why)
        {
            var itemName = item.propsInfoBase.name;
            var level = item.propsInfoBase.level;
            member.AddUnitProp(item);
            HirePeopleEvent.Dismiss(player, member);
            member.data.unitData.relationData.AddHate(player.GetUnitId(), SPOILS_HATE);
            player.data.unitData.relationData.AddHate(member.GetUnitId(), SPOILS_HATE);
            DebugHelper.WriteLine($"Team-member spoils betrayal ({why}): {member.GetName()} ({member.GetUnitId()}) took {itemName} (level {level})");
            TaoistLogEvent.Log("log_team_spoils", member.GetName(), itemName);
            var speech = GameTool.LS($"team_spoils_say{why}");
            var note = string.Format(GameTool.LS("team_spoils_note"), member.GetName(), itemName, level, GameTool.LS($"team_spoils_why{why}"), SPOILS_HATE);
            _pendingSpoils.Add(() => DramaHelper.OpenDrama1($"{speech}\n\n{note}", new List<string> { GameTool.LS("team_spoils_o1") }, null, member, player));
        }

        /// <summary>
        /// A member turned on the player in a battle: the drama of the map tells who and why (<paramref name="why"/>: 0
        /// hater, 1 bad trait, 2 the other way, 3 evil), the rule and the hatred.
        /// </summary>
        public static void BattleBetrayalNote(WorldUnitBase member, int why)
        {
            var player = g.world.playerUnit;
            var note = string.Format(GameTool.LS("team_betray_note"), member.GetName(), GameTool.LS($"team_spoils_why{why}"), SPOILS_HATE);
            TaoistLogEvent.Log("log_team_betray", member.GetName());
            _pendingSpoils.Add(() => DramaHelper.OpenDrama1(note, new List<string> { GameTool.LS("team_spoils_o1") }, null, member, player));
        }

        /// <summary>Back on the map: the dramas of the betrayals and robberies, one after the other.</summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (_pendingSpoils.Count == 0 || e.uiType.uiName != UIType.MapMain.uiName)
                return;
            var list = _pendingSpoils.ToList();
            _pendingSpoils.Clear();
            // DramaHelper queues the dramas: one after the other
            ModDelayEvent.Instance.DelayEvent(this, () =>
            {
                foreach (var open in list)
                {
                    try { open(); } catch (Exception ex) { DebugHelper.WriteLine(ex); }
                }
            }, 600);
        }
    }
}
