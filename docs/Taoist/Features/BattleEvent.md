# BattleEvent

`3161035078/ModProject/ModCode/ModMain/Mod/BattleEvent.cs` - cache key `ModConst.BATTLE_EVENT` - group: Battle

Battles are not closed rooms: cultivators near the player may join during the fight (enemies, friends, stalkers, sect members, town guards), team members join the player and may betray. Members who fought beside the player grow closer.

## Saved data

`AvgGrade` (private set, rebuilt every battle). Runtime only (`[JsonIgnore]`): `AroundUnits` (candidates), `TeamMembers` (not joined yet), `JointTeamMembers` (joined battle units).

## Switch

`battle_configs.json` (`BattleConfig`) (rates in % **per second**):

| Key | Value |
|---|---|
| `JoinRange` | 6 (map cells around the player) |
| `RandomNpcJoinRate` | 0.10 (enemy roll and friend roll, separate) |
| `SectNpcJoinRate` / `TownGuardNpcJoinRate` | 1.00 / 3.00 |
| `TeamMemberJoinRate` | 5.00 per member |
| `TeamMemberStartJoinRate` | 50.00 per member, once at the start of the battle (6.6.0, no drama) |
| `TeamMemberBetrayRate` | 0.20 per joined member |
| `StalkerJoinRate` | 1.00 |
| `FriendlyIntim` / `EnemyIntim` | 160 / -160 |
| `DifferenceRighteous` | 80 |
| `EvilStandRatio` / `EvilStandGap` | 2.0 / 30 (6.6.2: an evil cultivator, `IsEvil`) |
| `LootBetrayRate5` / `LootBetrayRate6` | 10.00 / 20.00 % (6.6.2: the spoils robbed, see below) |

## Which battles

`IsJoinableBattle()` is false for: town wars and monster waves ([MapBuildBattleEvent](MapBuildBattleEvent.md)), the sneaky-catch dungeon, the realm dungeons 3901-3911, sect position 4601, Mind Demon 5016850, arena (24), challenge, spar, trial of lightning, bamboo challenge, sect events 120-125, the new game battle 15, the three-legged crow battle. The battle must also be a real battle (`isRealBattle`).

## Flow

| Hook | What happens |
|---|---|
| `OnBattleStart` | `AvgGrade = player grade - 1`. Joinable: `AroundUnits` = units within 6 that pass `CondJoinBattle` and are friendly, enemy, a town guardian, a member of the battle's sect, or a stalker; `TeamMembers` = the player's living team members ([HirePeopleEvent](HirePeopleEvent.md)). |
| `OnTimeUpdate1000ms` (battle started, player alive and visible) | The rolls below. |
| `OnBattleEndHandler` | Every joined member alive: `TeamBond` (+20 intimacy both ways on a win, +10 on a loss; log `log_team_friend` when it becomes a friend). Every team member who is a friend: 20 % (`ARGUE_RATE`) to gain 5 hate. |

`CondJoinBattle`: alive, grade >= `AvgGrade`, HP > 70 %, MP > 50 %, SP > 30 %.

Each join brings the unit's **whole team**, placed at one of 4 points 16 away from the room center, and raises `AvgGrade = (AvgGrade + grade) / 2 + 0.1` (later joiners must be stronger).

### Rolls each second

| Roll | Who | Side | Drama |
|---|---|---|---|
| `StalkerJoinRate` | first stalker around; its team leaves `Stalkers` | enemy | by reason: `battleevent480110600` (drop), `601` (market, stones), `602` (market, items); options fight / pay |
| `RandomNpcJoinRate` | first enemy (`IsEnemyUnit >= 0`) | enemy | type 2 (alignment): `480110501` righteous / `480110502` evil; else `480110100` |
| `RandomNpcJoinRate` | first friend (`IsFriendlyUnit >= 0`) | player | `480110200` |
| `SectNpcJoinRate` (battle on a sect: `ModBattleEvent.School`) | sect member | player if friendly / same sect, else enemy | `480110300` |
| `TownGuardNpcJoinRate` (battle in a town: `ModBattleEvent.Town`) | town guardian | same rule | `480110400` |
| `TeamMemberJoinRate` per member | team member | player | - |
| `TeamMemberBetrayRate` per joined member, x `BattleBetrayFactor` (6.6.2: `(180 - intimacy) / 180`, at most 2; 0 for a friend: intimacy 180+) | if `IsBetrayUnit >= 0` | switches to enemy, dismissed from the team, +200 hate both ways | type 2: righteous / evil drama, else `480110500` |

No town guardian or sect member joins the massacre of a town ([MeritEvent](MeritEvent.md) `IsMassacreBattle`: it has its own defenders and guards; a guardian friendly to the player joined on his side and killed the town master, TG-82).

Drama texts use ModLib `LocalTextHelper.RandomLS` (random variants of a key).

### Relations

| Function | Result |
|---|---|
| `IsFriendlyUnit` | 1: inner trait Selfless, or intimacy >= 160, or sect intimacy >= 160 either way; 2: same sect; -1 otherwise |
| `IsEnemyUnit` | 1: intimacy <= -160 (or sect intimacy); 0: inner trait Wicked / Selfish / Evil; 2: opposite alignment with stand value apart > 80; -1 |
| `IsBetrayUnit` | 0: hater; 1: inner Selfish / Evil or outer Power-hungry, or evil (6.6.2); 2: the other way (6.6.2: `IsOtherWay`); -1: loyal |

### The stand of a team (6.6.2)

The stand of one cultivator is `StandScore = StandUp - StandDown` (above 0 righteous, below 0 evil). **Evil** (`IsEvil`): StandDown at least `EvilStandRatio` x StandUp and `EvilStandGap` above it. Two cultivators walk **the same way** (`IsSameWay`, team-up rule 3 of [HirePeopleEvent](HirePeopleEvent.md)) when their scores are not of opposite signs and differ less than `StandTolerance`; **the other way** (`IsOtherWay`, betrayal type 2) when the signs are opposite and they differ more. `StandTolerance = DifferenceRighteous x (1 + intimacy / 250)`, from x0.5 (intimacy -125 or less) to x2 (250): a bond bridges a gap of ways. `IsEnemyUnit` (NPCs joining a battle) keeps the older rule.

### The spoils (6.6.2, `BattleEvent.Spoils.cs`)

After a won battle (`BattleRewardEventV2`, before the team takes its share), with an item of level 5 or more in the spoils, each member of the player's team who is not loyal (`IsBetrayUnit >= 0`) may rob the best one (the highest level, then the value): `LootBetrayChance` = `LootBetrayRate5` (level 5) / `LootBetrayRate6` (level 6+); less the closer the member: an evil one x `(1 - intimacy / 500)` (half at 250: the bond holds it back less), the others x `(1 - intimacy / 250)`, at least a quarter. Even a friend, who never turns on the player in a battle, may be tempted here. The member takes the item, is dismissed, +200 hate both ways, log `log_team_spoils`; back on the map a drama (`OpenDrama1`, queued) with its words by the reason (`team_spoils_say0..3`: a grudge, a greedy trait, the other way, evil) and the note `team_spoils_note` (who, what, the level, why `team_spoils_why0..3`, the rule, the hatred).

A member who turns on the player in a battle (the betray loop) gets a drama back on the map too (`BattleBetrayalNote`, queued with the spoils): `team_betray_note` (who, why `team_spoils_why0..3`, the rule of the battle, the hatred), log `log_team_betray`; the short drama of the battle stays.

### Paying off a stalker

`StalkerFee = max(CalculateInflationary(500 x grade), player money / 10)`. Option 2 of the drama: enough money -> the money goes to the stalker, its joined units are removed from the battle (no kill rewards), log `log_stalker_paid`, drama `battleevent480110612`; not enough -> `battleevent480110613` and the fight goes on.

## The law of the towns (`BattleEvent.TownLaw.cs`, 6.5.0)

Settings: `pursuit_configs.json`, `TownLaw` (`Enabled`, `OverwhelmPower` 3, `Range` 12, `MaxDefenders` 4, `JoinSeconds` 3, `MasterHate` 100).

- `TownLawStart` (OnBattleStart): a real, joinable battle against a world NPC (`g.world.battle.data.npcUnit`) while the player stands in a town or a sect is the player's attack only when the player chose it: the game's fight action (`UnitActionRoleBattle.PlayerToNPCAction`, Harmony `TownLawAttackPatch`) marks its target (`MarkPlayerAttack`), and the battle must be against that unit the same month (`IsPlayerAttack`; read and cleared at every battle start). A battle of the game, a DLC or an event (a friend's adventure at the turn of a month, the story of Lan You after reading a manual) is not an attack. Also never when the mod that started it set `TownLawExempt` (the hunters of a clan ambushing the player, a clan war, a story fight, the massacre of a town) or an autotest runs (`TownLawInTests` turns it on). The defenders: the town's master and guardians (a sect: its members) within `Range` cells of the player, not the victim nor the player's team, the strongest `MaxDefenders`. They step in when `Intervenes(attackers, defenders)`: they exist and the player's side (the player and its team) has less than `OverwhelmPower` x their power; a far stronger player is left alone.
- `TownLawSecond` (each second): `JoinSeconds` after the start the defenders join on the enemy side (`NPCJoin`), drama `town_law_intervene` ("Fight on"; TG-102 answers it through `AutoTestRunner.AnswerDramas`: no step runs while the drama pauses the battle).
- `TownLawEnd` (battle end): the master of the town of the fight (not a guardian who is the master of another town; nobody in a sect) loses `MasterHate` intimacy with the player; Taoist log `log_town_law`.
- NPC hunters (clan hunts, bounties) attack a target in a town only when `Pursuit.DaresInTown`: a realm above it, `Trail.DarePower` x its power and so strong that the defenders would not step in; otherwise they wait outside. So the law only ever catches the player.

## Notes

- `ModBattleEvent.School` / `Town` are the sect / town at the player's map position when the battle starts. Until 2026-11-19 these two rolls also required `DungeonHelper.IsArena()` (dungeon 24), which `IsJoinableBattle()` excludes, so they never happened.
- `NPCJoin` skips units already in the battle.

## Concealment of the player

[NpcConcealEvent](NpcConcealEvent.md#the-players-concealment-npcconcealeventplayercs-design-8-and-9): a stalker or an enemy around joins the player's battle only after a roll of its find factor. Stalkers of the reasons `Peeked` / `Constitution` come with the dramas `conceal_stalker_peek` / `conceal_stalker_body`.

## Tests

TB-07, TG-102 (the law of the towns); `FormulaTests.Pursuit_Formulas` (`Intervenes`), `FormulaTests.Team_StandAndBetrayal` (6.6.2: the stand of a team, the betrayals).
