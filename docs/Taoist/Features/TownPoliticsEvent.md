# TownPoliticsEvent

`3161035078/ModProject/ModCode/ModMain/Mod/TownPoliticsEvent*.cs` - cache key `ModConst.TOWN_POLITICS_EVENT` - group: Economy

Town politics, steps 1-2 of [12-Town-Politics-Draft.md](../12-Town-Politics-Draft.md) (sections 2, 3 and 12): a seat in a
town council by relations, the guardian's tasks and contribution, the heir, the master handing its seat over or
plotting, deposing the master; the policies of the towns and the sects voted by their councils, the stability of the towns;
a town taken by force and the righteous alliance against the usurper; resources, held mine veins / herb valleys and town levels; war goals, vassal towns and sects, protectorates, rebellions. Built on the councils of [MapBuildPropertyEvent](MapBuildPropertyEvent.md) (`TownMasters`, the lucks of the
master and the guardians). The rules are pure in `Helper/PoliticsRules.cs` (unit tests `PoliticsRulesTests`). Texts
`politics_localText.json`.

## Saved data

| Property | Meaning |
|---|---|
| `Contribution` | town id -> unit id -> contribution to the town (council members only: dropped yearly for the others) |
| `SeatAsked` | town id -> the year the player last asked it for a seat |
| `Judged` | town id -> the year its master last judged the player |
| `Proof` | town id -> the month the player got a proof of a plot of its master (good for 24 months) |
| `Tasks` | the tasks the player took (`GuardTask`: kind, town, point / town / evader, deadline, reward, contribution) |
| `Board`, `BoardMonth`, `BoardTown` | the board of the month of the last town whose hall was opened |
| `PendingFight` | a fight of the politics running (tax, duel, strike, ambush), resolved in `OnBattleEndHandler` |
| `Policies` | town / sect id -> its policies in force |
| `Stability` | town id -> stability 0..100 (50 when missing) |
| `Proposed` | town / sect id -> the month the player last proposed there |
| `PendingVote` | an NPC master's proposal waiting for the player's vote |
| `Stocks`, `Levels`, `HeldSpots`, `PearlsSold` / `PearlYear` | resources, levels, held spots, pearls sold this year (step 4) |
| `Vassals`, `WarGoals`, `LostThisYear` | bonds, goals of the wars under way, towns that lost a war this year (step 5) |
| `Spies`, `Warned` | town id -> the player's spy there (unit, the player's town, since); town id -> the month its spy warned it |
| `Exiles`, `LastWar`, `LastEnemy`, `Assassins` / `AssassinYear` | masters driven out of a town the player rules; the month of a town's last war and its enemy; assassins sent this year (step 8) |
| `Armed`, `Plagues`, `Riots` | towns whose guards are armed this year; the year of the last plague / riot of a town (the resources at work) |

## A seat (`CannotAsk`, `AskSeat`)

"Ask for a seat" in the guardians window of a town (`OpenUITownGuardians`, the player in no council). Conditions, in
order (the first one failing is told): no seat elsewhere, a living master, not asked this year, a free seat (4 a town,
6 a city), realm >= area - 1, merit level above -2 (karma), reputation >= the hiring reputation of the town
(`GetRequiredReputations`), the master's intimacy >= 150, no guardian at -100 or below.

The council votes (`VoteSeat`): each member yes with `YesChance` = 50 % + intimacy / 10 % + 10 % the same side
(StandUp vs StandDown) - 20 % a Glory Hound / Power-hungry one against a stronger player, 5..95 %; the master and the
Heir 2 votes, the others 1; more yes than no passes, a tie goes the master's way. Passed: a guardian (`Hire`), log; the
ballots are shown.

## Contribution and ranks

| Rank | From | Salary | Task rewards | Votes |
|---|---|---|---|---|
| Guardian | 0 | +0 % | +0 % | 1 |
| Senior Guardian | 500 | +20 % | +10 % | 1 |
| Right Hand | 1,500 | +40 % | +20 % | 1 |
| Heir | 3,000 | +60 % | +30 % | 2 |

The salary rate is applied to the yearly pay of MapBuildPropertyEvent. Sources: tasks (below), a defense of the town
in a war or a wave (`OnDefended` from MapBuildBattleEvent: half of a Defend task, a quarter when lost), a gift to the
budget ("Deposit": 1 a 10 base taxes). NPC guardians: 3..12 a month (+1 a realm above the area). The **heir** of a town
is the guardian of rank Heir with the most contribution; a dead master is succeeded by it first (then the most famous
guardian, as before).

## Guardian hall (`OpenHall`)

"Guardian Hall" in the town management window (every council member), in two columns. Left: the player's standing (rank,
a bar of the contribution to the next rank, salary bonus and votes), the council (the master's portrait, its favour
toward the player, the heir; a table of the 5 first guardians by contribution: rank, contribution, votes - the player
highlighted) and "Overheard in the hall": a row of the other guardians' portraits; what they (and the master) say pops up
over them. Right: the board of the month as
cards (3 tasks, 2 taken at most, "Take"); the tasks taken ("Give up": half of the contribution lost); a charge on the
player; "Depose the master" with a proof; the rules at the bottom.

## Policies window (`OpenPolicies`)

"Policies" of a town or a sect, the council beside them. Left: a card a member (portrait, master, votes, the policy it
wants or would repeal; what it says pops up over it; as many as fit) and "The council" (the ring). Right: the state (master, member or
not, "?" the rules; a town's stability bar and the bar of the policies in force of the slots; its overlord / vassals;
for a member when it may propose again), the policies in force as cards ("Repeal"), the other policies as a table:
effect (what it replaces), the members for / against it by their nature (+n / -n), for a member the votes it may
expect as a bar (green: a majority) and "Propose".

| Task | Done when | Contribution (x (1 + area / 5)) | Reward (base taxes) | Months |
|---|---|---|---|---|
| Patrol | the player on the point (5..10 cells from the town, its area) | 60 | 20 | 2 |
| Escort | the player enters the target town (one of the 3 nearest of the area) | 120 | 40 | 4 |
| Tax | the evader met on the map (1 cell): demand - it pays with `PayChance` (30 % + 40 % x power share + intimacy / 10 %), else a real fight (won: paid); let it go - given up | 100 | 30 | 3 |
| Defend | the player defends the town in its next war or wave and it holds | 400 | 120 | 12 |

The reward is paid from the budget (as far as it goes), x the rank; done: the master +10 intimacy. Late (checked
monthly) or given up: half of the contribution lost, the master -10. The map checks run every second on the world map
with no drama or window open (`CanAsk`, `MapSecond`).

## The master's judgement (`Judge`, yearly)

For a town where the player is the heir of an NPC master, once a year (one town a year): nothing with 1/3; else the
master hands its seat over with `YieldChance` = 40 % + intimacy / 10 % + (StandUp - StandDown) / 20 % + 20 % old (less
than 10 % of its life left) + 15 % the player's merit level 2+ + 15 % Selfless / Upstanding / Kind - 20 % Wicked /
Selfish / Evil - 25 % Glory Hound / Power-hungry - 10 % a realm the player is above it (5..95 %), else it plots.

- **Hands over** (drama, the master speaking): accept - the player is master, the old master a guardian, its farewell
  gift (a tenth of its money), the council +50 intimacy; decline - asked again next year.
- **Plots** (`PlotOf`): a proud master 1.2 x the player's power - a **duel** in the hall (accept: a real fight - won:
  the master steps down, hated, the player master; lost: expelled, the contribution lost; refuse: -30 % contribution,
  the master hates +50); a wicked one - **poison** at a banquet (noticed with 10 % + 15 % a spirit sense level + 10 % an
  alchemy rank: drink anyway, expose it - a proof, strike first - a duel after which the council dislikes the player
  -50; not noticed: poisoned); the others - an **errand** to a point where 2-4 killers wait (the strongest NPCs of the
  area, wicked first; decline: -10 % contribution; sensed by the spirit sense: a proof without a fight; else a real
  fight, the others join after 3 s - won: a proof, lost: hurt, not killed).
- **Poison**: HP -40 % of the max (1 left at least), life -12 months, the destiny `420313001` (attack, defense, max HP
  -20 %) for 12 months.

## Deposing (`Depose`)

With a proof (24 months): every council member votes - the master 2 against, the player its votes for, the others
yes with `DeposeChance` = 40 % + 30 % (the proof) + (intimacy with the player - with the master) / 10 %; two thirds
pass. Passed: the old master leaves the council (hates +300), the player is master. Failed: the master hates +200 and
judges the player again this year. The proof is spent either way.

## Policies (step 2, `TownPoliticsEvent.Policy.cs`)

**Councils** (`CouncilOf`): a town - its master (2 votes) and guardians (the Heir 2, the others 1); a sect - its master
(the post `SchoolMain`, 2 votes) and its elders (a post named with "Elder": `Elders`, `BigElders`; 1 vote), or the 4
strongest members holding a post when it has no elder. **Slots**: a town 2, a city 3, a sect 3; two policies of a pair
cannot stand together (light / heavy taxes, open gates / martial law, hunt the demons / shelter the outcasts, crusade /
blood rituals, open recruitment / closed gates, open market / isolation, light taxes / war chest, secret arts /
missionary work): enacting one repeals the others.

**The vote** (`VotePolicy`): the proposer yes, the player its own vote, the others yes with `PolicyYesChance` = 50 % +
`Fit` (repeal: minus) + intimacy with the proposer / 10 % + 20 % when the master proposes, 5..95 %; more yes than no
(a tie: the master's vote). `Fit` (-0.4..0.4) by the nature of the member: kind (Selfless, Upstanding, Kind), wicked
(Wicked, Selfish, Evil), proud (Glory Hound, Power-hungry), its side (StandUp vs StandDown), a Merchant, an artisan.

**Who proposes**: the player as a member of the council, once every 3 months a town / sect ("Policies" window: from the
manage window, the guardians window of a town - read only for an outsider - and the sect window; the votes to expect per
policy). An NPC master, once a year with 25 %, the policy it likes most (fit above 0.1, a free slot), else the repeal of
the one it dislikes most (below -0.1); the player of its council is asked its vote (a drama), else the vote is rolled.

| Town policy | Effect |
|---|---|
| Light Taxes | base tax x0.6, mortals x1.05, stability +5 a year |
| Heavy Taxes | base tax x1.6, mortals x0.9, stability -10 a year |
| Open Gates | mortals x1.2, stability -5 a year |
| Martial Law | stability +15 a year, base tax x0.8; a player of merit level -1 or below (not of the council) is refused at the gate (no tax, the town window closes) |
| Merchant Guild | budget + 15 % of the yearly income (base tax x 300) a year |
| Conscription | lives of the town in a war x1.3 (both sides), mortals x0.85 |
| Hunt the Demons | every month an evil NPC (not of the council) in the town is driven out; stability +5 a year |
| Shelter the Outcasts | an evil NPC pays half the tax, the player of merit level 1+ double; stability -5 a year |
| Craft Patronage | craft exp +10 % for a unit crafting in the town (ArtisanEvent); budget -5 % a year |
| Fortify | lives of the town defending x1.2; stability +5, budget -5 % a year; the city wall (EstateEvent) costs x0.7 (`WallCostRate`), an NPC master raises it once the budget holds one wall instead of 1.5 (`NpcWallBudget`) |
| Tax Amnesty | an NPC that cannot pay stays (no hate, not driven out); base tax x0.9; stability +5 a year |
| Open Market | no entry tax for the player (the tax button "free"); base tax x0.9; mortals x1.1 |
| Guard Patrols | monster waves on the town x0.5; budget -3 % a year |
| Generous Stipends | the guardians' salary x1.3; they like their master +10 a year |
| Festivals | stability +10 a year; budget -3 % a year |
| War Chest | lives of the town attacking x1.2; stability -5 a year |
| Isolation | town wars against it x0.5; base tax x0.7; mortals x0.9; stability +5 a year |

| Sect policy | Effect |
|---|---|
| Open Recruitment | the towns of the sect's area lose 5 % of their mortals a year |
| Closed Gates | a player not of the sect is refused (the sect window closes), no visitor tax from anyone |
| Crusade Against Demons | a righteous sect: each evil NPC within 15 cells flees (20 % a year) and hates its master +30 |
| Blood Rituals | sect budget +10 % a year; the towns of the area lose 10 % of their mortals |
| Pill Trade | sect budget + 200 base taxes a year |
| Missionary Work | the NPCs within 15 cells (not its members): StandUp (righteous master) / StandDown (evil) +5 a year |
| Beast Hunts | monster waves on the sect x0.5 and on the towns of its area x0.75; sect budget -3 % a year |
| Alliance Pact | the masters of the towns / sects of the area on the master's side +30 intimacy a year (both ways), the others +30 hate |
| Wandering Disciples | the towns of the area: stability +5 a year (righteous master) or -5 (evil) |
| Secret Arts | an outsider pays the visitor tax x3 |
| Sect Retreat | every year the members (not the player) come back to the sect |

**Stability** (towns, 0..100, 50 at the start): each year a tenth of the way back to 50, then the policies' deltas; a town
war won +5, lost -15 (played and simulated); the base tax is x (0.75 + stability / 200): x1 at 50. Shown in the Policies
window. Under 25 a town riots (below: the resources at work); a vassal under 25 loses loyalty (step 5).

Hooks: `MapBuildPropertyEvent.GetBaseTax` (x `TaxRate`), `GetTax` (x `UnitTaxRate`), the entry checks and the school tax
of the NPCs; `EstateEvent.Target` (x `PopulationRate`); `MapBuildBattleEvent` (the lives x `LivesRate`, `OnWar`, the chance of a wave x `WaveRate`, of a war against the town x `WarTargetRate`); the salary x `SalaryRate`; the NPCs unable to pay (`Amnesty`), the entry tax (`FreeEntry`);
`ArtisanEvent` craft exp (x `CraftExpRate`).

## Usurpation and the righteous alliance (step 3, `TownPoliticsEvent.Usurp.cs`)

**Seize the town** (the guardians window of a town, the player in no council; any merit): a drama (who fights, who may
come, the karma), then a real battle (`IsSeizeBattle`: no town guard or passer-by joins at random): the master (the
opponent), every guardian and the town guards (`GuardsOf`: 2 + 2 a palace level, x1.5 armed) at the start; every 20 s
a wave of 3 righteous cultivators of the town (8 cells, StandUp above StandDown, realm at least the player's - 2, not
its kin or hired; 3 waves at most).

- **Won** (the player stands, the master and every guardian fell - noted as they die, `Seize.Fallen`, `FallenOf`: the list
  of the battle does not keep all its dead): they die and leave the council; the player is the
  master of an empty council; stability 10, half of the budget gone, the mortals x0.7, karma -1,000
  (`merit_src_usurp`); the helpers still standing hate the player +200; the alliance is scheduled
  (`AllianceDelay` = 36 - 6 a righteous master within an area of it - 3 a karma level, at least 3 months).
- **Lost**: karma -200, the same hatred of the helpers.
- **Nobody left in the council** (all dead: no master is elected any more): the drama offers to claim the town without a
  battle (`OfferClaim`, `politics_claim_*`), at the same price as a town won (`ApplyUsurpation`).

**The righteous alliance** (monthly, a usurped town the player still holds):

- 2 months before: a spy's message (where it gathers, when) and a log.
- Due (on the map, no drama open): the envoy's drama with the host (the righteous masters of the towns within one area
  of the town and their righteous guardians, the strongest first, 3 + 2 a defense, at most 8):
  - **Fight**: the player is moved to the town, a real battle against the host (the strongest the opponent), the
    player's guardians on its side. Won: one more defense, the alliance comes back in 60 + 12 a defense months (at most
    120) and bigger, stability +5. Lost: the town is lost (below), bounties.
  - **Pay the ransom**: half of the budget; back in 10 years.
  - **Step down**: the town is lost, no bounty. **Flee**: the town is lost, karma bounties, moved 12 cells away.
- **The town lost**: the player leaves the council; the strongest free righteous cultivator within 12 cells becomes its
  master (when the town has none).
- **Forgotten**: 20 years held with a merit level of 0 or more: no alliance any more (a message).

Saved: `CurrentSeize` (the battle; dropped by a load outside a battle), `Usurpations` (town, since, the alliance's
month, warned, defenses, legit). Texts on the map after a battle: `PendingMessage`.

## Resources and town levels (step 4, `TownPoliticsEvent.Resources.cs`)

**Stocks** of every town (`Stocks`, Res order): Spirit Timber, Azure Granite (made every year by the town: timber 100 x
area + mortals / 100, granite 60 x area + mortals / 200), Mystic Iron, Spirit Herb (150 x area a year for each mine vein /
herb valley the town holds, nothing else), Star Sea Pearl (never made: bought at a town with an auction house, 2 a
year a town; an NPC town of level 4+ buys one a year when rich).

**Held spots** (`HeldSpots`, "x,y" -> town): a council member claims a free mine vein / herb valley of
[ArtisanEvent](ArtisanEvent.md) within 6 + 2 x level cells (100 base taxes from the budget); an NPC town claims one in range
with 20 % a year. A held spot stays where it is (and stays rich) when the spots move every year (`ArtisanEvent.PlaceSpots`
keeps it); a spot gone or a town gone: dropped.

**Trade** (a council member, the Resources window): a lot of 100 bought at 1.5 x / sold at 1 x the price (timber 2,
granite 3, iron 10, herbs 8 base taxes a unit) for the budget; pearls one at a time, 2,000 base taxes, bought only.

**Levels** (`Levels`, 1..6; a city of the game is 3): Town, Great Town, City, Great City, Capital, Immortal City; the sub-buildings a town builds by its level and their cost, the highest city wall: [BuildingArrangeEvent](BuildingArrangeEvent.md), [EstateEvent](EstateEvent.md). Seats
of the council 4..9 (`SeatsOf`), policies 2, 2, 3, 3, 4, 5 (`SlotsOf`). The next level needs (`Rules.CostOf`): budget
3^area x 1,000,000 x 0.2 / 1 / 3 / 8 / 20 (level 3 is the old upgrade to a city, `isMainTown` set), timber / granite /
iron / herbs by the table x area, pearls 3 / 10 for levels 5 / 6, the palace level 2, 3, 4, 5, 5, a master of realm 8
for level 6. The master raises the town from the Resources window; an NPC town rises with 30 % a year when it can.

**Features of the mod by level** (6.6.4, `FeatureOpen(town, key)` with `Rules.FEATURE_LEVELS`; the game's own buildings
and services untouched; without the politics: always): levels 1-2 only the game's own; the bounty board's wanted list /
"Post a bounty" (`wanted`) and "Hire People" (`hire_team`) from 3; the commissions (`commission`, MissionDeclareEvent),
the information commission (`intel`) and the hiring of a hunter (`hunter_hire`) from 4; the cultivators' market
(`real_market`, RealMarketEvent3) from 5; the jobs of the board for a famed hunter (`board_jobs`) from 6. Unit test
`FeatureLevels`.

**Start levels** (6.6.4, `SeedLevels`, once a world - a save of before at its next load; `LevelsSeeded`;
`Rules.StartLevels`): area 1 level 1; areas 9+ level 6 (their world map pictures stay the game's own: no marker there);
areas 2-8 one town 5-6, two towns 3-4, the others 1-2 (the cities of the game first for the high places, a city never
under 3; seeded by the area's first town). A level reached already stays when higher; a town of 3+ becomes a city of the
game, as an upgrade makes it. Unit test `StartLevels`.

**Areas of a single town** (6.6.4, `Rules.TownConflicts`): area 1 and 9+ have no town conflicts - no town war
(`MapBuildBattleEvent.ConflictsAllowed`: the monthly roll, `TownWar`, the player's "attack" button), no subjugation of a
sect by a town (`SubjugateYear`, `CannotSubjugate`: `politics_err_no_conflicts`); the sects there fight their own wars
as the game makes them.

**The life of the towns** (6.6.4, `TownPoliticsEvent.Social.cs`, `Helper/SocialRules.cs`):
- Meetings (`SocialMonth`, monthly): an NPC standing in a town meets another one there with 15 % (at most 30 a town a
  month): a chat +10, a drink +20, a talk on the Dao +15, a quarrel -15, a brawl -40 (intimacy both ways). The chance of
  a bad one (`BadChance`): 25 %, +30 % opposite sides, -10 % the same side, +15 % for each bad nature, -20 % friends
  (100+), +20 % enemies (-100 or less), 5..90 %.
- Conflicts (`ConflictBonds`): a town war (`OnWar`), a siege of a sect (`EndSectSiege`, `JoinSectSiege`): the councils
  of the two sides -60 to each other, each side +20 among itself.
- The clans' goods (`ClanGoodsYear`, yearly): every clan of a town (ClanEvent.Heads) gives the town's stocks goods by the
  district of each of its houses there, x house level x area (`PoliticsRules.ClanGoods`): craftsmen iron 3 + granite 6,
  noble quarter herbs 4, residential and outskirts timber 15, market a pearl from house level 4 (the player's clan too:
  `log_clan_goods`). Their spirit stones go to the town through the house tax only (EstateEvent).

**The Resources window** ("Resources & level": the manage window replaces "Upgrade to city"; the guardians window for
anyone), in two columns (6.6.6). Left: the level (its picture, seats, policy slots, claim range, budget) and what the next
level needs, a bar each (budget, every resource, the palace, the master's realm: green when enough; "Raise to ..."). Right:
the stocks as a table (icon, stock, a year, the buy / sell price of a lot; Buy / Sell), the upkeep, the held spots, the
free spots in range (Claim). Pictures (6.6.4): the level's picture top left, an icon
a resource (`ResIcon`: `ModImg/res_0..4.png`, the game's item pictures kunlunshenmu, zhenshanqingshi, kuang3,
jiutianlingzhi, donghaimingzhu) and a spot (iron / herb) before its line.

**On the world map** (`UpdateLevelMarkers`, every second on the map): the picture of the level **in place of** the
game's own picture of the town (6.6.4: the game's pictures of the town - the "Map|Unit|104xx" objects under the map
root within 2.5 cells of its point, found again every 2 s or at once when one is gone - have their renderers off, ours
takes their place (kept from the town's point), size and depth; shown again when no longer under a marker; before 6.6.4:
above the town) (`ModImg/map_level{n}.png`), only for the levels that have one
(chosen 2026-12-13, pictures of the game's map buildings `commonmapgrid`): 1 shenmicunluo, 2 shounancunzhuang,
3 danzongyizhi, 4 the game's own city (the world map picture `map/unit/10404` of the game's resources: the city
decoration, type 4 of `WorldTerrainDecorate`; the 2-cell ids are the towns), 5 danzongjianzhu, 6 shenlou.

## War goals and vassals (step 5, `TownPoliticsEvent.Vassal.cs`)

**War goals** (`WarGoals`, "attacker>defender" -> goal, set when the war starts: `MapBuildBattleEvent.TownWar` calls
`OnWarDeclared`): pillage (the old war), spot (a mine vein / herb valley the defender holds passes to the attacker),
vassal (the defender becomes a vassal; room: vassal slots 0, 1, 2, 3, 5, 8 by level), annex (a defender of level 2 or
less, of an area not above the attacker's: its council dismissed - they hate the winner's master - and the strongest NPC
guardian of the winner becomes its master; a vassal at loyalty 80), liberate (the defender's vassals are freed). The
player, master of a town, picks the goal in a drama before the war ("Declare war" of the guardians window); an NPC picks
by its nature (`Rules.NpcGoal`: kind - liberate, proud - annex / vassal, wicked - spot, else pillage). Applied when the
attacker wins (`OnWar` -> `ApplyGoal`, played and simulated wars).

**Vassals** (`Vassals`, vassal id -> overlord, rate, loyalty, protectorate): a vassal keeps its council; every year it
pays `rate x` its yearly income (base tax x 300 a town, x 500 a sect) from its budget and `rate x` its production (towns)
to its overlord (`VassalsYear`); it starts no war and its overlord does not attack it (`CanAttack`: the NPC war picks
skip them, the player is refused); attacked, it is defended (lives x1.3, `ProtectionRate`). Its own vassals are freed
when it becomes one (one overlord a chain). **Loyalty** 0..100 (50 at first; `Rules.LoyaltyYear`: power ratio, tribute
rate, the masters' intimacy, a proud master, the same side, an overlord in karma, a war lost this year, stability under
25, a year of peace, a yearly grudge): under 20 it rebels with (20 - loyalty) x 3 % a year - an NPC overlord wins by
power (loyalty 40) or loses it; the player overlord is asked: crush it (a war, goal vassal) or let it go.

**Sects**: an NPC sect takes the weakest free small town (level 2 or less) of its area under protection (10 % a year,
3 at most, power x2; the player master of the town is asked: accept or refuse - the sect master hates). An NPC town of
level 4+ with a proud master makes a weak sect of its area its vassal (5 % a year, power x2): a siege of the sect on the world map first ([MapBuildBattleEvent](MapBuildBattleEvent.md#sieges-on-the-world-map-664-mapbuildbattleeventsiegecs); `EndSectSiege` by the share of the power, `JoinSectSiege` when the player steps in). The player, master of a town
of level 4+, demands a sect of its area submit ("Vassals" window of the sect): it submits when the town is 1.5 x
stronger, else a real battle against its council (a seize battle with `SectId`; won: its vassal).

**The Vassals window** (manage window, guardians window, sect window), in two columns (6.6.6). Left: its own bond (free,
or the overlord: tribute, a bar of the loyalty), a bar of the vassal slots used, the rules, "Demand submission". Right:
the vassals and protectorates as cards (kind and rank, tribute and its stones a year, a bar of the loyalty - red under
the rebel line; a council member of the overlord: -5 / +5 % between 10 and 40 %, set free).

## Territories (step 6, `TownPoliticsEvent.Map.cs`)

Each town holds the cells within its claim range (6 + 2 a level) nearer to it than to any other town, each sect its
grounds (4 cells) (`Claims`), in the colour of its top overlord (`OwnerColor`: its id hashed to a hue).

- **On the game's world map** (2026-12-13, after the player found a drawn picture in a window ugly next to the game's
  map): one picture laid over the map under `mapRoot` (`UpdateTerritoryOverlay`, every second on the map; made again a
  month, when the map scene is new, a bond or a level changed: `TerritoriesChanged`), `OverlayTexture`: `OVERLAY_PX` (6)
  pixels a cell, not smoothed (6.6.7: a pixel a cell smoothed, the borders ran into a haze): a faint veil inside (a
  vassal / protectorate fainter), along each side of a cell held by another top owner (or nobody) a line of a pixel in a
  strong shade; the game's own map, towns and units show through. On / off from the window (`ShowTerritories`, not
  saved: off at every load). While on, the Taoist panel (`QuickPanelEvent`) shows under its title the land the player
  stands on (`LandHere`, by the holders of the last overlay `OwnerAt`): "Land of X (rank)" (`politics_land_of`), a vassal
  "X (rank), vassal of Y" (`politics_land_vassal`), nobody's land (`politics_land_none`); autotest TG-122 (steps "the land
  here", "at a border").
- **The Territories window** (row 1014 of the Taoist panel of the world map, `QuickPanelEvent`; a hotkey too): on the
  left the map of the territories over the picture of the world of the game's map window (hotkey M: `Texture/BG/ditu`,
  `WorldMapSprite`; the grid 200 x 200 on it measured by autotest TI-14: the centres of the cells (0, 0) .. (199, 199) at
  9.9 .. 966.9 px across and 9.9 .. 956.9 px up of its 984 x 966; 6.6.7) - the overlay's picture, lighter there and the
  land of nobody clear, the towns dotted, the 8 largest domains
  named, the player a red star), the rules and "Show on the world map" / "Hide from the world map"; on the right the
  world (towns, sects, domains, share of the land held), the assemblies of the areas 2 / 4 / 6 / 8 (a card each: its
  button, its leader, its towns and sects) and the largest domains as many as fit, 14 at most (rank, vassals, land,
  share of the land held).
## Alliance leaders of the areas (step 7, `TownPoliticsEvent.Area.cs`)

Saved: `AreaLeaders` (area -> `AreaLeader`: BuildId, MasterId, Since, Fund, Policies, HeroesPaid), `Standing` (the areas
where the player stands), `AreaProposed`, `BorderPass` (area -> the year the player fought through), `PendingAreaVote`
(dropped at a load).

- **The assembly** of the areas 2 / 4 / 6 / 8 (`AreasYear`, yearly; due without a leader, when the leader died or lost
  its seat - `LeaderValid` - or after `ASSEMBLY_YEARS` 10): the masters of its towns and sects (`AreaMembers`,
  `MasterOf`); a town weighs its level, a sect 3 (`WeightOf`). Candidates: the 3 strongest NPC masters, and the player
  when it is a master there and stands (button of the window); a usurper's town only when the evil weight is more than
  half. Each master votes for its best candidate (`CandidateScore`: itself first, then intimacy, the same side, the power
  share); a vassal follows its overlord's choice with its loyalty as the chance. The most weight wins (a tie: the
  stronger). The player, a master of the area, chooses in a drama (`AskElection`) and sees the ballots.
- **The fund**: the levy (`Levy`) of 2 % of every budget of the area a year (a master who dislikes the leader refuses with
  50 %); Heroes' call costs 5,000 a year; the vein accord brings 10 % of the held spots.
- **Area policies** (`AREA_POLICIES`, `politics_area_<key>`): proposed by a member of the assembly (the player every 3
  months; an NPC leader with 30 % a year: the one it likes most, `AreaFit`), voted by weight (`VoteArea`, `AreaYesChance`:
  its fit, its intimacy with the leader); more than half passes, a repeal against the leader's vote needs 2/3
  (`AreaPasses`); 3 at once, 4 for a leader of a level 6 town or a sect. The leader orders nothing to a town or a sect.

| Policy | Effect (hook) |
|---|---|
| Seal the borders | guards at the ways into the odd areas next to it (`SealedWays`: 2 -> 3, 4 -> 3 / 5, 6 -> 5 / 7, 8 -> 7); the portals of the area refuse another area |
| Common defense | a defender of the area x1.2 lives (`LivesRate` -> `AreaLivesRate`) |
| Heroes' call | x1.2 more when the fund paid its 5,000 this year |
| Truce | no NPC war between two members (`TruceBetween` in the attacker's pick of `MapBuildBattleEvent`); the player declaring one: every master of the area hates it +30 (`BreakTruce`) |
| Spirit vein accord | no war goal "take a spot" in the area (`GoalsAgainst`); the held spots pay to the fund |
| Ban on demonic arts | Blood rituals and Shelter the outcasts repealed in the area and refused (`Banned` in `CannotPropose`) |
| Disaster relief | the loser of a war of the area gets half of a quarter of its yearly income back from the fund (at most a quarter of it) (`Relief` in `OnWar`) |
| Portal network | the portals inside the area are free (`GetTownTransmitCost` / `GetSchoolTransmitCost` postfix) |
| Joint caravans | escort tasks of the area pay x1.5 (`Complete`) |

- **Seal the borders**: every second on the map (`BorderSecond`) the player's last point and area are kept; stepping from
  a sealed area into an odd area next to it opens the guards' drama (`StopAtBorder`): turn back (moved back to its last
  point) or fight through (`StartFight("border")`: the leader's council, else the strongest NPCs of the area, 2..4; won:
  a pass for the year, the leader hates the player +50; lost: moved back). Exempt: the leader, its council, a pass of the
  year. The portals (`MapBuildTownTransfer.OpenTransfer`, Harmony prefixes `PortalSealPatch`): the check of a destination
  in another area is false, its tip "The border is sealed by <leader>". The NPCs too: below.
- **Window**: "Assembly of area N" (4 buttons of the Territories window, the leader of each under it), in two columns
  (6.6.6). Left: the leader (portrait - its chatter pops up -, its town or sect, the next assembly, the fund), stand /
  withdraw, the members as a table (domain, master, weight; the player's highlighted), "The members" (the ring). Right:
  the summary ("?": the rules), a bar of the area policies in force, those in force as cards (repeal) and the others as
  a table (effect, the masters for / against by their nature; propose).
## The resources at work and the unrest (after step 7, `TownPoliticsEvent.Upkeep.cs`)

Every year after the production (`UpkeepYear`, rules in `PoliticsRules`):

| What | Rule |
|---|---|
| City wall | a level needs Azure Granite: 150 x area x the new level (`WallGranite`) besides the budget (`EstateEvent.UpgradeWall`: `NoResource` without it, the NPC master waits for it too; the confirmation shows the granite) |
| Armed guards | Mystic Iron 25 x area a guard a year (the guards: `MeritEvent.GuardCount`, 2 + 2 a palace level); paid in full from the stock: armed for the year (`Armed`) - the guards of a seize battle and of a massacre x1.5 (`GuardsOf`), the lives defending a town war x1.1; else not armed |
| Herbs and plagues | the mortals need a Spirit Herb a 2,000 a year (at least 1, `HerbNeed`) from the stock; short: the town buys the lack at the buy price when its budget holds 4 x that, else a plague with 10 %: the mortals x0.85, stability -10, a log (`log_politics_plague`) |
| Riots | stability under 25: a riot with (25 - stability) x 4 % a year; the player master answers in a drama (`AskRiot`): crush (the mortals x0.95, stability +10), appease (10 % of the budget, +15), let it burn (the budget -10 % looted, the mortals x0.98); an NPC master: a kind one appeases (a budget), the others crush; no master: it burns; a log (`log_politics_riot_<answer>`) |
| Vassals' troops | a town at war (attacking or defending): +10 % lives a vassal town of loyalty 40+ (not a sect's protectorate), at most +30 % (`TroopsRate`, in `LivesRate`); each war ended costs them 3 loyalty (`TroopsCalled` in `OnWar`) |
| NPCs at a sealed border | every month (`NpcBorderMonth`, `OnMonthlyForEachWUnit`): an NPC that stepped from a sealed area into an odd area next to it is sent back where it was the month before; 20 % slip through (`BORDER_SLIP`). Exempt (`NpcExempt`): the leader and its council, one going home (its town or sect in that area), the player's family and hired people. The points are kept in memory (a load starts again) |

The Resources window shows the upkeep of the year (herbs, iron, the guards, armed or not).

## Intrigue (step 8, `TownPoliticsEvent.Intrigue.cs`)

| What | Rule |
|---|---|
| Succession crisis | a master dead without an heir (`Successor`): the council elects one of the 3 strongest guardians (and the player when it sits there) - each member votes with its votes for the one it likes most (itself, then `CandidateScore`); the most votes win, a tie the stronger (`Elect`); a player of the council sees the ballots and a log (`log_politics_elected`); no council: the most famous guardian as before |
| Coup | yearly 20 % a town whose NPC council's mean intimacy with the master is under -50 with 2+ plotters (-100 or less, `Plotters`): the player master is warned (strike first: a real fight with the plotters - won, they are out and exiled; lost, the strongest takes the seat, the player stays a guardian; or buy them off with a fifth of the budget, +100 intimacy); a player of the council is asked (join: rolled with its power, won +500 contribution, lost: expelled; warn the master: the plotters out, they hate it +100, the master +100, +300 contribution; stay out); else rolled by the power share (`ResolveCoup`: won - the strongest plotter master, the old one out, stability -10; lost - the plotters out) |
| Embezzler | yearly 15 % the strongest wicked guardian (not the master, not the player) takes 5 % of the budget; a player of the council finds the ledgers: accuse (`Trial`: every member votes, 80 % + (intimacy with the player - with the accused) / 10 %, the master 2 votes; convicted - out, the money back, +200 contribution; acquitted - it hates the player +100), take half for silence (karma -100, `merit_src_embezzle`), say nothing; an NPC council catches it with 10 % (out) |
| Refugees | a town war lost (`OnWar`): a tenth of the loser's mortals flee - to the winner, half of them to the towns of open gates of the loser's area (`log_politics_refugees`) |
| The exile returns | a master deposed by the player or a plotter it struck down is exiled (`AddExile`); after 5 years, 20 % a year, while the player rules the town and the exile lives: it comes back with 2 killers (`Killers`) - a real fight: won, it is gone for good; lost, it takes the seat back and the player leaves the council |
| Assassins | a player master whose town fought a war within 12 months (`OnWarFought`): 5 % a month (3 a year at most) the strongest NPC guardian of the enemy town strikes on the map - a real fight: won +200 reputation, lost: hurt |
| Herbs task | a town struck by a plague within 2 years puts a task on the Guardian hall board: gather at the nearest herb valley (its own first), bring them back - the town's stock + 3 years of need, stability +5 (contribution 150, reward 50 base taxes, 4 months) |
| Spies | a player master, in the guardians window of another town: "Plant a spy" - its guardian friend (intimacy 50+, not the master) paid 50 base taxes of the town; "Intelligence" then shows its master, budget, stability, stocks, policies, vassals, a plot brewing; a war it declares on the player's town is told (log) and that defense gets x1.1 lives this month; caught with 10 % a year - out of the council, its master hates the player +100 (`Spies`, `Warned`) |
| Political marriage | yearly 10 % (one an area) an NPC master seeks a match for a grown unmarried child (16+) among the masters of its area (opposite sex, no blood): married (`FamilyEvent.SetMarried`), the masters +100 intimacy, a vassal bond between them +20 loyalty; the player master is asked (refused: +30 hate) |
| Festival tournament | yearly a town of the policy Festivals where the player sits on the council or stands within 10 cells: the drama - fight its champion (its strongest NPC guardian, not the master): won +300 reputation, a prize of 50 base taxes from the budget, +300 contribution for a member |
| Achievements | `TaoistOwnAchievements`: a seat (`pol_seat`), heir or master (`pol_heir`), usurper, the alliance beaten off, 3 / 8 vassals, a town of level 6, an alliance leader |

## The depth of the politics (6.6.4, `TownPoliticsEvent.Schemes.cs`)

| What | Rule |
|---|---|
| Frame-up | a wicked master who plots frames its heir half the time (`PlotOf` with a roll; else poison): the accuser (the guardian who likes the player least, else the master), the forger (a wicked / evil NPC of the area, `Killers`) hiding 5..10 cells away; a bounty of the town on the player (`WantedEvent.Post`, 2 x its least reward); the trial in 4 months (`Charges`). The Guardian hall shows the charge (accuser, evidence 60 / 100, months), "Bribe a witness" (40 base taxes, -20 evidence, karma -60, twice at most), "Confess" (a tenth of the stones to the budget, half of the contribution; the seat kept, the bounty back). At the forger's place (once a month) a drama, then a real fight (`forger`): won - -50 evidence and a proof against the master (`Expose`); lost - +10, it hides elsewhere. The trial (`Trial`): the master (2 votes) and the accuser guilty, the player not, the others with `GuiltyChance` (evidence / 100 + (intimacy with the accuser - with the player) / 10 %); more than half guilty - expelled, the bounty stays; else acquitted - the bounty back, the accuser hates +50, evidence 30 or less: a proof against the master |
| Bandits | an escort sets out from its town; half way to the target (once) bandits with 35 % (+5 % an area above 4, at most 60 %; 20 % under Joint caravans): the strongest outcasts of the area (2, 3 from area 6); fight (`bandits`: won - the reward x1.5, the contribution x1.3, done at the target; lost - the cargo lost) or hand the cargo over (the task failed, its reward lost from the budget) |
| Outcasts beside a usurper | evil NPCs within 8 cells of the town (not of its council, not hired) join with `EvilJoinChance` (15 % + intimacy / 10 % + 10 % a karma level of the player, 5..80 %), 3 at most; named in the drama, on the player's side from the start; those standing at a win take the free seats (+100 intimacy) |
| Submission to the alliance | a 5th answer to the alliance's envoy: a vassal of the town of the alliance's strongest master, tribute 40 % (kept there every year), loyalty 30; no alliance while the bond stands (`StillSubmitted`); no demonic policy (`Banned`); each year with a merit level of -2 or below the overlord fines a tenth of the budget (refused: the bond broken). The bond broken (refused, a rebellion, a liberation): the alliance in 6 months |
| Just causes | `CauseOf`: a vassal that rebelled from the attacker (10 years), the target a usurper's town (a righteous attacker), a grudge (the target attacked the attacker within 10 years, kept at every war: `Grudges`), the masters' hatred (-200), a held spot of the target in the attacker's claim range. A war without one (`OnCause`): the other masters of the area hate the attacker's +50, its stability -10; an NPC town attacks without one with 30 % only (`NpcWouldAttack`); the player sees the cause (or its price) in the declaration drama |
| Torn between sect and town | a siege of a sect by a town (`SubjugateYear`) where the player is of the sect and of the town's council: a drama (kept until no drama is open, `PendingTorn`) - the sect (out of the council; the town's council hates +100, the sect's +50 intimacy), the town (out of the sect: `UnitActionSchoolExit`; the reverse), neither (both -30) |
| A vassal sect's pills | every year with the tribute: 1 + rate x 10 pills of the sect's area grade to the player overlord's bag (`EncounterEvent.GiveItem`), herbs (50 x area x that) to an NPC overlord's stock |

## The council in session (6.6.6, `TownPoliticsEvent.Ring.cs`)

The votes and councils are shown as a ring of seats, not as a list (`DrawRing`): each member's portrait (a click opens
its information; the hidden NPC info of `NpcConcealEvent` applies to the portrait and the name), its name, its seat
and its lines; the matter and the result in the middle, on a table (a framed parchment). What the members say pops up
over them in speech bubbles (`TownPoliticsEvent.Chatter.cs`, `UIChatterHelper` of ModLib): by turns (2 at once in a
council of 4+), above the portrait to its right or left, the tail down to it; each fades in, stays about 3.6 s and fades
away, taking no room in the layout.

Chatter (`politics_chat_*`): a voter's line by the matter (`ChatKind`: a policy, a seat, deposing, a trial, an
election, a war council of a clan) and its ballot, a master or a proud member (`IsProud`) often its own lines; a sitting member (the council,
the Policies window, the Guardian hall) speaks of the policy it wants or would repeal, else small talk (`IdleChatter`).
The player says nothing.

| Window | Seats | Middle |
|---|---|---|
| The ballots of a vote (`ShowBallots`: a seat, a policy, an area policy, deposing, a trial, a succession election) | the voters: votes and for (green) / against (red), or the one chosen in an election; the master / leader framed | the matter, a bar of for / against, passed or failed |
| The result of an assembly (`ShowAssembly`) | the masters of the area: their town or sect, their weight, the candidate they chose (a colour a candidate); the winner framed | the new leader's portrait, the result, the votes of each candidate |
| The council (`OpenCouncilRing`, button "The council" of the Policies window) | the members: master, votes, the policy each one wants (its best fit not in force) and the one it would repeal (its worst fit in force), else content | the policies in force, members and votes, a town's stability |
| The members (`OpenAssemblyRing`, button "The members" of the Assembly window) | the masters of the area: their town or sect, weight, the area policy each one wants / would repeal | the leader, the area policies in force, members and votes |


## Other

- The player who goes on as its child (`FamilyEvent.Inherit`): the contributions of the child are the player's, the
  old player's end; the tasks are dropped.

## Tests

TG-117 .. TG-126 (autotests), `PoliticsRulesTests` (unit tests).
