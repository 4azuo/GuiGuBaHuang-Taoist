# HirePeopleEvent

`3161035078/ModProject/ModCode/ModMain/Mod/HirePeopleEvent.cs` - cache key `ModConst.HIRE_PEOPLE_EVENT` - group: World and NPCs

Teams: the player and NPCs can hire NPCs. Members follow their master and are paid every month (friends serve for free); unpaid members leave. NPC friends team up by themselves. Teams also matter in battles ([BattleEvent](BattleEvent.md): members join and may betray; whole teams join or stalk together).

## Saved data

| Property | Meaning |
|---|---|
| `TeamData` | `Dictionary<masterId, List<unitId>>`: the members of each team (the master first) |

Membership is also marked by the luck `TEAM_LUCK_ID` 420041121 on every member and master (`IsHired` = has this luck). Static UI flags: `isShowHirePeopleUI`, `isShowManageTeamUI`.

## Switch

`battle_configs.json` > `DifferenceRighteous` (80, team-up rule 3).

## Constants

| Name | Value |
|---|---|
| `FRIEND_INTIM` | 180 (a friend: intimacy toward the master >= 180) |
| `FRIEND_JOIN_RATE` | 10 % a month |
| `MONTHLY_PAYMENT_RATIO` | 10 (monthly pay = hiring price / 10) |

## Prices

`k` = current team size + 1 (1 when no team).

```
hiring price = (2^grade x 1000 x k + AbilityPoint x grade) x (2 if hero)
monthly pay  = hiring price / 10                      (0 for friends)
reputation   = 2^k x 100 + 2^grade x 10               (required)
```

## UI

| UI | What is added |
|---|---|
| Bounty board (`TownBounty`) | "Hire people" (`team420041131`) -> NPC search window with the hirable units within 4 (not hired, not town guardians, grade < player grade + 2) |
| Hire list ([NpcConcealEvent](NpcConcealEvent.md)) | every cultivator around who can be hired, known or not: each shown as the player perceives it (a stranger masked); the player hires whom he likes |
| NPC info (action column of the left panel, [NpcConcealEvent](NpcConcealEvent.md)) | the button alone (its info lines ran over the portrait): the price / pay / team are in its confirmation (`ConfirmText`); see the 2 rows below |
| NPC info of a hired unit | "Dismiss" (own team or manage window); its confirmation shows the team name (`ui_team_info`) and the monthly pay (`other500020043`, own team, not a friend). Another team's member: nothing |
| NPC info of a free unit (not a town guardian) | Button "Hire" (`team420041133`), greyed only when the NPC is dead (`CanHire`); 6.6.2: the other reasons are told by the NPC in a drama when clicked (`HireRefusal`, option `hire_refuse_o1`): the player a member of another team (`hire_refuse_member`), not a friend (intimacy < `FRIEND_INTIM` 180) without the stones asked (`hire_refuse_stones`: asked, carried, the intimacy of a friend), not the reputation asked, friends too (`hire_refuse_reputation`; 6.6.2: none asked between two evil cultivators, `BattleEvent.IsEvil`); confirmation with the price and monthly pay (`ui_team_hire_cost`) and reputation (`ui_reputations`), for a friend "free" (`team420041132`); pays (non-friends) |
| Player info (in a team) | "Disband team" (`team420041126`, master only), "Manage team" (`team420041127`: NPC search with the members, team name, total monthly pay), team name |
| Sky tip of the team luck | replaced by the team name |

The search windows set the flags; closing `NPCSearch` resets them.

## Monthly (`OnMonthlyForEachWUnit`)

1. **Team up** (NPC not hired): for every unit it likes (intimacy >= 180), on its [growth turn](SMGlobalConfigsEvent.md#growth-turns-growupspeed) only, chance `ChanceOver(10 %, Months(turns))`, if: (1) the other is a friend, or (2) intimacy >= 30 % of 180 and same sect, or (3) `BattleEvent.IsFriendlyUnit` and the same way (6.6.2 `BattleEvent.IsSameWay`: the stands `StandUp - StandDown` of both not opposite and apart less than 80 x (1 + intimacy / 250), x0.5 to x2). The other becomes its master: the player gets a drama (`420041123`, option `420041124` = accept); an NPC accepts at once.
2. **Payment** (unit is a master): dead master -> team disbanded. For each member: gone -> removed; dead -> removed and luck removed; not a friend -> pay `monthly pay x MonthsPassed`; not enough money -> dismissed and +50 hate; paid -> the member is moved to the master. Team empty -> removed.

## API

`Hire(master, member)` (no duplicates, BUG-06), `Dismiss`, `DismissTeam`, `IsHired`, `IsTeamMaster`, `IsTeam`, `IsFriend(a, b, r)`, `GetTeamData`, `GetTeamDetailData` (master, members; the unit alone when not in a team), `GetTeamMember`, `GetTeamMaster`, `GetTeamInfoStr` (master's name), `GetTotalMonthlyPayment`.

## Related

- [BattleEvent](BattleEvent.md): members join battles (5 %/s), betray (0.2 %/s, less the closer, never a friend: 6.6.2), rob the spoils of level 5+ and leave (6.6.2), grow closer by fighting together.
- [BattleRewardEventV2](BattleRewardEventV2.md): members may take loot; 10 % quit after a lost battle.

## Tests

TG-09, TM-10.
