# FamilyEvent

`3161035078/ModProject/ModCode/ModMain/Mod/FamilyEvent.cs` (+ `FamilyEvent.Intimacy.cs`, `FamilyEvent.MarriedLife.cs`; rules `Helper/MarriageRules.cs`) - cache key `ModConst.FAMILY_EVENT` - group: World

Families: NPCs (and the player) marry and have children; a child becomes a grade-1 NPC at 16. A family tree on the game's kinship screen. Relatives who are town masters put a bounty on the player who kills a family member. When the player dies of old age (or of one-life), the player can continue as a grown-up child or grandchild.

The money side of the household is [FamilyFundEvent](FamilyFundEvent.md).

## Saved data

| Property | Meaning |
|---|---|
| `Children` | `List<Child>`: Id, FatherId, MotherId, FatherName, MotherName, BirthMonth, UnitId (null until grown, "-" when creation failed), Name (the name parts, given at birth), Sex (1 male, 2 female, at birth) |
| `Marriages` | marriages made by the mod |
| `InheritDeclinedMonth` | month the player last refused to pass on (-1 none) |
| `Generation` | generation of the player (1 at start) |
| `Pregnancies` | the mothers carrying a child (`Pregnancy`: father / mother, `Conceived`, `Due`, `Twins`) |
| `Fatigue` | unit id -> fatigue points of the nights (6.6.2) |
| `ConceptionRolls` | "fatherId\|motherId" -> the month of the last roll of a night (one a month) |
| `Nights`, `LifeScenes`, `LastLifeMonth`, `LastLifeScene` | statistics and the last scene of married life |

## Switches (S&M)

`NoFamily` (all off), `ChildSurname` (0 father, 1 mother, 2 random), `ContinueAsDescendant`.

## Constants

| Name | Value |
|---|---|
| `ADULT_YEARS` | 16 |
| `MARRY_MIN_YEARS` / `MARRY_MIN_LIFE_LEFT_YEARS` | 18 / 20 |
| `MARRY_RATE` | 8 % a year at the peak |
| `BIRTH_RATE` | 3 % a year (young couple, grade 1; 6 % before 6.6.2) |
| `MAX_CHILDREN` | 4 per couple |
| `MAX_MARRIAGES_A_YEAR` / `MAX_BIRTHS_A_YEAR` | 30 / 20 |
| `MAX_PENDING` | 300 unborn records (no births above) |

## Formulas

```
MarryChance(age, life) = 0 if age < 18 or life - age < 20
                       = 8 x min(1, (age - 17) / 12) x clamp01(1.2 - 1.5 x age / life)          (% a year)

BirthChance(lived, avgGrade, born) = 0 if born >= 4 or lived >= 0.8
                       = 6 x clamp01(1.4 - 1.75 x lived) / (1 + 0.35 x (avgGrade - 1)) / (1 + born)
```

`lived` = the larger share of lifespan lived of the two parents.

## Flow

| Hook | What happens |
|---|---|
| `OnYearly` (x years passed) | `Marry()` then `Births()` |
| `OnMonthly` | children 16 years old -> `GrowUp`; not in battle: `CheckOldAge()` |
| `OnBattleUnitDie` | clan revenge (below) |

**Marry**: single NPCs (never a special NPC of the game: `SpecialNpcHelper.IsSpecialNpc` of ModLib, the heroines of Five Blooms and the named characters of NpcSpecial) in random order, each with `MarryChance`; `FindPartner`: same area, single, of age with 20+ years left, grade within 2, not of the same blood (the unit and its ancestors, 3 generations), the opposite sex (the S&M option of same-sex companions removed in 6.6.2: a couple of one sex made before stays); best by `intimacy + 50 if same alignment + Random(0, 30)`. `SetMarried`: the game's Married relation both ways; log `log_family_married` when the player or the player's family is involved.

**Pregnancy** (6.6.0, `PregnancyRules`, pure: unit tests `PregnancyTests`, autotest TX-15): a successful roll of `Births` makes the mother pregnant (`Conceive`: a `Pregnancy` record in `Pregnancies`: father / mother ids and names, `Conceived`, `Due`, `Twins` rolled now) - one at a time; destiny `PREGNANT_LUCK_ID` 420308001 "Pregnant" (`family_roleCreateFeature.json` / `family_roleEffect.json`: attack -20 %, defense -15 %, max HP -10 %, max MP -10 %); log `log_family_pregnant`, the player's: drama `family_pregnant_self` / `family_pregnant_news`. `DeliverDue(month)` (monthly, and before each yearly round of a time skip: the month that round stands for) -> `Deliver`: the destiny taken away, one child (or two: `log_family_twins`, drama `family_birth[_self]_twins`) born at `Due`; a dead mother: nothing born. Gestation 10 months, twins 3 %; other mods change the chance, the gestation and the twins of a couple (`TaoistApi.RegisterBirthProvider`, Myriad Races by race) and hear of a grown child (`RegisterChildCallback`). Continue as a descendant: the old player's pregnancy ends, the heir's follows the player (destiny set again).

**Births**: couples of opposite sex (NPCs and the player), each couple once, a mother not pregnant: `BirthChance` x the providers' multiplier roll -> `Conceive` (above); `Birth` (a child at once: tests, old saves): a `Child` record; log `log_family_birth`; the player's child: drama `family_birth` (not during a skip / battle). The child is **named at birth** (`NameChild`: a sex rolled, a given name of the game `g.conf.npcNameFirst.RandomName(sex)`, the surname by `ChildSurname`; the drama tells the name, `family_child_named`); the records of an old save get their name on the first month (`OnMonthly`).

**GrowUp** (16 years later): `g.world.run.npc.AddUnit(1, 1)` (a grade-1 NPC) of the sex given at birth (`ForcedSex`: Harmony postfix on `ConfRoleAttributeCoefficient.UnitRandomSex`, `FamilyPatches`), the name given at birth; age 16; Talent = parents' average +-10; alignment = parents' average; placed within 3 of a living parent; `LinkParents` (parent array, parents' children lists); the player's child: +200 intimacy toward the player and drama `family_grown`; log `log_family_grown`.

`IsFamilyOfPlayer(u)`: the player's companion or a grown child of the player. `Family(u)`: parents, spouse, children (game + mod records), unborn, siblings (game brothers + other children of the parents).

## Married life of the player (6.6.2, `FamilyEvent.Intimacy.cs`, `FamilyEvent.MarriedLife.cs`, `MarriageRules`)

**A night** (`SpendNight`): button **Intimacy** (`family_night_btn`) on the NPC info of the player's living NPC companion
(not in the lists of the market / hires / bounties), **shown only when both stand on the same cell of the map**
(`IsSameCell`), usable (`CanSpendNight`) when not in a battle / time skip and **neither of the two is pregnant**. The
player without the stamina of a night (`MarriageRules.NightEnergy`: 20, +10 a fatigue level): the companion sends it to
sleep (`family_night_noenergy`), nothing else happens. A night:

- stamina (`Energy`) of both down by `NightEnergy` of each (the game gives it back with time / rest);
- fatigue `+1` to both (`MarriageRules.AddFatigue`, at most 15); `-2` a month (`RestMonthly`, the months of a skip
  too). Level by the points: 3 **Weary** (420308002: attack, defense, max MP -5 %), 6 **Exhausted** (420308003: attack,
  defense, max HP / MP -10 %), 10 **Drained** (420308004: -20 %); one destiny at a time on the unit
  (`family_roleCreateFeature.json`, group 420308100);
- intimacy both ways `FATIGUE_INTIM` by the level (8 / 5 / 2 / -5), mood `10 - 3 x level` (none when drained);
- **one roll of conception a month** for the couple (`ConceptionRolls`; opposite sexes, the mother not pregnant, fewer
  than `MAX_CHILDREN`, under 80 % of life lived): the strongest fertility pill of the player's bag is swallowed for it
  (`SwallowPill`, log `log_family_pill`); chance `MarriageRules.ActChance` = (yearly `BirthChance` + pill 2 / 4 / 6) x
  the providers' multiplier x the fatigue (1 / 0.8 / 0.5 / 0.2); a success -> `Conceive` (its drama);
- drama `family_night_<level>` (+ `family_night_pill`, `family_night_tired`), log `log_family_fatigue` when tired.

**Fertility pills** (`family_itemProps.json`, sold in the towns `family_townMarketItem.json`): 484410601 Spring
Blossom (+2), 484410602 Twin Lotus (+4), 484410603 Hundred Children (+6). Given to an NPC (Harmony postfix of
`UnitActionRoleGive.PlayerToNPCAction`, `FamilyPatches.GiftPatch`, refused items left out): `MarriageRules.GiftIntim` a
pill - a woman not the player's companion / lover -15 x tier (`family_gift_offended`), a man +8 x tier
(`family_gift_man`), the companion / a lover +10 x tier (`family_gift_partner`). **NPC couples** (`NpcPills`, monthly):
a couple of opposite sexes whose man or woman carries a pill swallows the strongest with `NPC_PILL_RATE` (10 %) a month
(a skip of N months: `1 - 0.9^N`), then rolls `ActChance` with it (`NpcConceive`).

**Scenes of married life** (`MarriedLifeMonthly`, `FamilyEvent.MarriedLife.cs`): the player with a living NPC
companion, `LIFE_RATE` (6 %) a month, at least `LIFE_MIN_GAP` (4) months apart, never the same scene twice in a row,
not in a battle / skip. A scene is a small branching dialogue of everyday life, tender and funny (2-3 choices in a row,
the companion speaking, `DramaHelper.OpenDrama1`): nodes `LifeNodes` / `LifeStart` (`FamilyEvent.LifeScripts.cs`,
generated with their texts `family_life_<node>` / `_o<n>` by `scripts/content/married-life-scenes.py`; the whole
script: [Storylines/MarriedLife.md](../Storylines/MarriedLife.md)). An option leads to the next node; it may pay the
stones of the scene (`SceneCost`: Quarrel / Illness 3, Anniversary 2, Cravings 1 x `EncounterEvent.Cost`; no money:
its `noMoney` node), roll the trust of a jealous companion (`ExplainChance`: 40 + intimacy / 10, 20..90; failed: its
`fail` node) or go elsewhere while one of the two is pregnant (`pregnant`: no night). An end node: intimacy both ways
(-30..+25), mood, the companion's lifespan (Illness neglected: -12 months), exp 200 x grade for both + fatigue (Dual
cultivation), the rival -30 both ways (Jealousy, swear), or a night (Stars, a kiss: `SpendNight`); its text +
`family_life_intim`, written in the Taoist log. Scenes: Meal, Quarrel, Jealousy (a lover of the player, or an NPC of the
other sex with the player's intimacy 100+: `Rival`), Illness, Anniversary, Dual cultivation, Stars, Cravings (the
companion carries the player's child). `PlayScene(scene, spouse, choices...)`: a scene played without dramas (tests).

**Longing** (`FamilyEvent.Longing.cs`, `MarriageRules`): the player's NPC companion longs for the player month by month:
`LongingGain` = 1 a month x the character (outer traits Faithful, Romantic, Vengeful x1.3; Carefree, Self-centred
x0.7) x1.2 with 3+ realms between them, +0.5 a month in another town, +0.5 a month in a seclusion / time skip; on the
same cell -2 a month; a night: 0; a happy scene -2; a sulk made up -3. Stages (`LONGING_STAGES` 6 / 12 / 24 / 36,
`log_family_longing`), each event once until the longing falls below its stage:

| Stage | Event |
|---|---|
| 1 Missing | the companion comes to the player (`family_long_visit`): stay (a night; pregnant: +10 intimacy) / busy (-5) |
| 2 Sulking | the Quarrel scene at once; then -2 intimacy a month and a sulk every 3 months (`family_sulk_1..3`: robes hidden, a salty dinner, a letter; made up +5, ignored -5) |
| 3 Quarrel | the big quarrel (`family_fight_1`): a spar (a real battle nobody dies of; the player losing: +30 intimacy, -10 longing; winning: -20), an apology (-10, -6 longing), walking out (-30) |
| 4 Rift | an affair (never for an outer trait Faithful, Family-Oriented or Traditional; else half the time, a single NPC of the other sex in the area: forgive / challenge the lover - a real battle / part) or a divorce demand (let them go / "give me a chance": the quest of [line X "Mending the Bond"](../Storylines/X-Mending-Bond.md), `StartMending`) |

S&M "No divorce or affairs" (`NoDivorce`): stage 4 is a big quarrel again, once a year. `Divorce` ends the marriage
both ways (`log_family_divorce`). Saved: `Longing`, `LongingStage`, `LastSulkMonth`, `LastRiftMonth`.

## Family tree (`OpenFamily(u)`)

Opened from the household accounts window ([FamilyFundEvent](FamilyFundEvent.md)). The game's `NPCInfoRelation` screen (it shows the relations set by the mod), plus a note bottom left with what only the mod knows: unborn children (`family_unborn`, years to adult) and siblings (`family_siblings`, `family_dead` for the dead).

## Descendants on the NPC info (`FamilyTree`)

The family tab of the NPC info (`OnOpenUIEnd` NPCInfo -> `FamilyTree.Draw`): a tree of texts on the free top right part of
the game's tree (no portraits): the unit, its children (NPCs and the children not grown up yet, greyed, `family_tree_young`)
and their children, eldest first, each "name (age)" (`family_tree_node`), lines joining a parent to its children; at most
18 rows (`family_tree_more` below). Hidden NPC info ([NpcConcealEvent](NpcConcealEvent.md)): the children from I3, the
grandchildren from I4 (full view: all).

## Clan revenge

The player kills a world unit (bounties on): every town whose NPC master is a parent, child, sibling or spouse of the dead posts a bounty on the player: `max(min reward, budget / 5)` ([WantedEvent](WantedEvent.md)); log `log_family_revenge`.

## Continue as a descendant

`CanInherit` = family on and `ContinueAsDescendant`. Heirs = living grown-up children and grandchildren of the player, strongest first (grade, then exp).

- **Old age** (`CheckOldAge`): 2 months of lifespan left, not skipping, not refused in the last 24 months -> `OfferInherit`.
- **One-life death**: [BattleRewardEventV2](BattleRewardEventV2.md) calls `OfferInherit(die)` before killing the player.

`OfferInherit`: drama `family_inherit` with up to 3 heirs (name, age, realm) and "No" (`family_inherit_no`: refusal recorded, `onDecline`). Then `AskSkills`: keep the old player's techniques or take the heir's. Then `Inherit(heir, keepSkills)`:

| Step | What happens |
|---|---|
| 0 | Bounties on the old player end (refunded, `log_wanted_heir`); bounties on the heir move to the player |
| 1 | Every writable base property of the heir (name, look, sex, age, lifespan, grade, exp, bases, talent, reputation...) is copied to the player unit, except unit links and acquired destinies (`addLuck`) |
| 2 | Heir's techniques (learned martial arts and slots) if chosen |
| 3 | Sect: the old player leaves; the player joins the heir's sect with the heir's post |
| 4 | Town master seats: the old player's end, the heir's go to the player |
| 5 | `InheritRelations`: the player takes the heir's parents, companion, children, siblings (+ the old player's other children as siblings), lovers, master, students; the old companion is single again; intimacies merged by `InheritIntim` (old friendships halved, enmities in full; an enmity on either side wins); every other unit's links to the heir point to the player |
| 6 | Child records: the old player becomes `ancestor{Generation}_{id}`; the heir's records become the player's |
| 7 | S&M score < 0: the player keeps `SMScoreEvent.InheritShare` of the spirit stones (`log_score_inherit`) |
| end | heir unit removed, model and portrait refreshed, `Generation + 1`, log `log_family_inherit`, drama `family_inherited`, then the game saves |

The player unit keeps its id, items, spirit stones, acquired destinies and Taoist loans ([BankLoanEvent](BankLoanEvent.md)).

## The family window and the notices (6.6.7)

`FamilyEvent.Watch.cs`, `OpenWindow()`: the quick panel feature 1016 "Family". `Lineage()` = the player and its grown
descendants of every generation (the children records), `Household()` = the lineage and the companions of its members.
Left: the summary (generation, living descendants, children not grown up, houses; the clan and its members when the
player has a house), who of the household is expecting (mother, father, a bar of the months carried, due in N months
and its date; gold when 2 months or less), the children not grown up (name, parents, age, years to come of age).
Right: the members (relation: you / companion / child / grandchild / generation +n, name, age, realm, "[expecting]"; the
dead greyed), then the latest 6 news of the family and the clans of the Taoist log.

Notices: `Tell(family, mine, key, args)` replaces the log lines of the marriages, pregnancies, births and grown children:
the Taoist log line when it concerns the player's family (`IsFamilyOfPlayer` or the household: the grandchildren too
since 6.6.7), and a tip on the map for the family's news that is not the player's own (that one has its drama), not in
a battle or a time skip, unless Taoist Settings `NotifyFamily` is off. `WatchMonthly`: a birth of the household due next
month, log `log_family_due_soon` and a tip.

## Tests

TX-08, TX-10, TX-15 (pregnancy), TX-16 (married life). Unit tests `FamilyFormulaTests`, `PregnancyTests`, `MarriageRulesTests`.
