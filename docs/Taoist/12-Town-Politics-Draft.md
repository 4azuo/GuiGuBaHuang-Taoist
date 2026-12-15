# Town politics — design (approved 2026-12-12, in progress)

Asked on 2026-12-12: (1) become a guardian of a town through relations, the guardian's own tasks (a window to take
them, contribution points to the town), then the master hands the seat over or plots against the player; (2) become
master by force (kill the master and every guardian; the righteous NPCs help them; later the towns around join to
destroy the usurper); (3) town wars, policy votes of the council (the master's vote counts 2), vassal towns (tribute,
rebellions), building resources besides spirit stones, towns occupying mine veins and herb valleys, a map of the
territories, sects and towns occupying each other, town levels with pictures on the world map; other features and
dramas around them.

## 1. Today (6.6.3)

| What | Where | Note for this design |
|---|---|---|
| Council: master + guardians (`TownMasters`), salaries, yearly hiring by an NPC master, the most famous guardian succeeds a dead master | [MapBuildPropertyEvent](Features/MapBuildPropertyEvent.md) | the base of everything here; the player is hired only when the NPC master picks it (drama `420041114`) or from the manage window when already master |
| Town wars (NPC masters, the player helps a side), a town master player **declares war** from the guardians window | [MapBuildBattleEvent](Features/MapBuildBattleEvent.md) | already there (point 3 "tuyên chiến"): extended with war goals (section 6) |
| Massacre of a town (karma -1, real battle, the town a ruin 10 years) | [MeritEvent](Features/MeritEvent.md) | the evil way that **destroys** a town; the usurpation (section 4) **takes** it instead |
| Town map, palace levels 1-5, city walls, mortals, population | [EstateEvent](Features/EstateEvent.md) | the town levels (section 9) build on the palace and the upgrade to city |
| War council of a clan: weighted votes (`ClanElderEvent.Vote`, the head has more votes) | [ClanElderEvent](Features/ClanElderEvent.md) | the same vote for the council policies (section 5) |
| Mine veins and herb valleys (2 + 2 an area, moved every year, markers on the world map) | [ArtisanEvent](Features/ArtisanEvent.md) | the spots the towns occupy (section 7); a held spot stops moving |
| Merit / karma: StandUp / StandDown +10 a level, karma bounties by the righteous town masters | [MeritEvent](Features/MeritEvent.md) | how NPCs judge the player (succession, alliances) |

**Sects occupying towns in the base game: no.** The game (`Assembly-CSharp`: `ConfSchoolTerritory`, `ConfSchoolProsperous`,
`ConfSchoolStable`, `ConfSchoolTerritoryEvent`, `manorData`, `AddManor` / `LoseManor`, `captureManorSize`,
`SchoolWar*`) gives a sect a **territory of manors** (cells around the sect, prosperity and stability), taken from each
other in **sect wars**; towns are never owned by a sect. Section 10 adds it.

## 2. Guardian through relations (point 1)

### 2.1 Asking for a seat

"Ask for a seat" in the guardians window of a town (`OpenUITownGuardians`), once a year a town:

- **Conditions**: intimacy with the master >= 150; no guardian at -100 or below; reputation >= the guardian reputation
  of today's hiring (`2^(council size + 1) x 100 + 3^grade x 10`); grade >= the town's area - 1; not in karma -2 or
  below (backlog: "no town council seat while in karma"); a free seat (section 9: seats by the town level).
- **The council votes** (section 3.1): the master 2 votes, every guardian 1; yes chance of a voter
  `50 + intimacy / 10 + 10 (same side: righteous / evil) - 20 (the player is stronger than it, jealous trait) ...`,
  clamped 5..95 %. More yes than no: hired (salary from the budget as today).
- **Gifts / favours** raise it: a gift to the master or a guardian before the vote (the game's gift intimacy), a
  guardian task done as an "aspirant" (2 small tasks offered to a petitioner turned down by 1-2 votes).

### 2.2 The guardian's tasks (Guardian hall)

"Guardian hall" button in the manage window: a board of 3 tasks a month (more with the town level), take 1-2 at once,
a deadline each (1-6 months). Each gives **contribution** (cống hiến) to this town, a reward from the budget, and
intimacy with the master; failing or expiring: -contribution, -intimacy with the master.

| Task | What the player does | Built on |
|---|---|---|
| Patrol / clear the lair | kill N monsters within 8 cells | the game's monster points |
| Escort a caravan | travel to a town of the area with the caravan; a bandit ambush battle on the way (chance) | `Pursuit`, the ambush battle |
| Collect the tax | find an evader NPC (left the town unpaid), pay or fight | `TaxStats` leavers |
| Hold the mine | stay 1-3 months at a spot the town holds (section 7), a raid battle possible | ArtisanEvent spots |
| Hunt a criminal | a bounty of the town board, done for the town | WantedEvent |
| Defend the walls | join a wave / war on this town (always counts, big) | MapBuildBattleEvent |
| Investigate a guardian | drama chain: proof of embezzlement -> a vote to dismiss | section 3 |
| Donate resources | give spirit stones / resources to the budget (small contribution a 1 % of the budget) | section 7 |

Contribution ranks (in this town): Guardian (0), Senior guardian (500), Right hand (1,500), Heir (3,000):
salary +20 % a rank, a vote +0 / 0 / +0 / +1 (the Heir votes 2 as the master), task rewards +10 % a rank. NPC guardians
gain contribution too (a monthly roll by their power), so the player competes with them for the Heir rank.

### 2.3 The master decides: hand over or plot

Once a year, when the player is Heir (or the top contributor with 3,000+), the NPC master judges the player:

```
yield = 40 + intimacy / 10 + StandUp of the master / 20 - StandDown / 20
        + 20 (old: less than 10 % of the life left) + 15 (the player's merit level >= 2)
        + traits: Kind / Honest / Humble +15, Power-hungry / Glory Hound -25, Jealous / Evil -20
        - 10 a grade the player is above the master (feels threatened)
plot  = 100 - yield; nothing happens this year when both rolls fail (chance 1/3).
```

- **Hands over** (drama "The old master steps down"): the player becomes master, the old master stays as a guardian
  (or retires to a house of the town) and gives a farewell gift; the council +50 intimacy.
- **Plots** (one of, by its traits and strength):
  - **Duel**: stronger than the player, proud -> a "spar" in the hall that is a real battle (drama, the player can
    refuse: -contribution, the master hates more).
  - **Poison** (drama "The banquet"): the wine is poisoned; noticed with chance by the spirit sense level, the
    alchemy rank (Artisan), poison-resistant constitution; not noticed: HP -40 %, a poison debuff (lifespan -1 year,
    stats -20 % for 12 months) curable by a pill of the grade or a Master Alchemist; noticed: options "drink it anyway",
    "expose him" (needs proof: section 3 vote to depose), "kill him now" (battle, the council judges after).
  - **Ambush task** (drama "A job at the mine"): a special task leads to a spot where hired killers (2-4 NPCs +
    bounty hunters of [WantedEvent](Features/WantedEvent.md)) wait; the spirit sense may sense it (as hunters today).
    Survived: a **proof** (the killers' letter) -> "Depose the master" vote, or vengeance.
  - **Frame the player**: a forged crime -> a bounty in this town and a vote to dismiss the player (fight it by tasks).
- **Deposed master** (vote passed): leaves the council, the player becomes master; he may come back later
  (storyline seed: the exiled master gathers killers).

## 3. Votes and policies (point 3: vote policy)

### 3.1 The vote

`Vote(town, proposer, policy)`: every council member votes; the master 2 votes, the Heir 2 (section 2.2), the others 1
(like `ClanElderEvent.Vote`). An NPC votes yes with
`50 + fit(policy, its traits / side) + intimacy with the proposer / 10 + 20 (proposer is the master)`, 5..95 %.
A tie: the master's choice. The player may lobby before (gifts, a task for a guardian) and sees the expected votes
(green / red / grey by intimacy and the concealment of [NpcConcealEvent](Features/NpcConcealEvent.md)).

Proposals: the player (as guardian or master) from the manage window, once a quarter; an NPC master once a year by its
traits. A policy lasts until repealed; a town has slots by its level (section 9).

### 3.2 Policies (first list)

| Policy | Effect | NPCs who like it |
|---|---|---|
| Light taxes / Heavy taxes | tax x0.6 / x1.6; population and NPC mood up / down | Kind / Greedy |
| Open gates | refugees: population target +20 %, stability -5 | Kind, righteous |
| Martial law | stability +20, no karma visitors (they are attacked), trade -20 % | Stern, righteous |
| Merchant guild | market prices -10 % in the town, budget +10 % of the tax, caravans | Greedy, Merchant role |
| Conscription | town war lives +30 %, population growth -30 % | Power-hungry |
| Hunt the demons | the town pays karma bounties itself, evil NPCs leave | righteous |
| Shelter the outcasts | evil NPCs stay, black market, merit-side visitors pay double | evil |
| Patronage of the crafts | artisan exam / craft exp +10 % in the town, budget -5 % a year | Scholar, artisan |
| Fortify | walls +1 level of defense, resources taken yearly (section 7) | Cautious |
| Expansion | +1 spot claim range, war goals vassal / annex cheaper, neighbours hate +1 a month | Power-hungry |

Votes also decide: declaring a war (section 5), accepting vassalage, the tribute rate of vassals, dismissing a
guardian, deposing the master (needs 2/3).

## 4. Master by force: usurpation (point 2)

"Seize <town>" (the guardians window, any merit; karma is not needed as for the massacre):

- **Battle**: like the massacre (real, dungeon of the town), the defenders: the master + **every guardian** + the
  town guards (2 + 2 a palace level) + **reinforcement waves of the righteous NPCs** of the town and within 8 cells
  (StandUp above StandDown, grade >= the player - 2): one wave every 20 s, up to 3 waves. Evil NPCs of the town may
  side with the player (chance by intimacy).
- **Won** (master and every guardian dead): the player is master of an empty council; the town is **not** ruined, but
  stability 10 (section 11), half of the budget gone in the fighting, the mortals flee (population -30 %); karma -1,000,
  log, the towns of the world learn it. **Lost**: karma -200, a bounty, the council hates the player.
- **The righteous alliance** (Liên minh tru ác): `3..36 months` later (sooner with lower karma and more righteous
  masters around: `36 - 6 x righteous masters within 2 areas`, at least 3), the righteous towns of the area and the next
  ones gather. Warnings first: a spy drama ("The alliance meets at X", 2-3 months before), the marching host on the map
  (section 8). Then **drama "Purge the usurper"** (Tru diệt ác đồ): an envoy reads the charge; options:
  - **Fight**: a town war with several attackers (their lives summed, each master + guardians), the player's council
    and hired NPCs and allied evil towns / sects defend; the walls (EstateEvent) and Conscription help.
  - **Pay / submit**: a ransom (half the budget + resources) and become their vassal (section 6), or step down (exile:
    the town returns to a righteous master, the bounty stays).
  - **Flee**: the town is lost, a big bounty.
- **Won the defense**: renown among the evil (evil NPCs +intimacy), the alliance comes back stronger after
  5-10 years, unless the player buys legitimacy: 20 years without losing + merit back to 0 or above -> the alliance ends
  ("The world forgets").

## 5. Town wars with goals (point 3: tuyên chiến, chiếm lĩnh)

Today's war (pillage) stays; the declaration (player master, or an NPC master as today) picks a **goal**, voted by the
council (section 3):

| Goal | Won by the attacker |
|---|---|
| Pillage (today) | half of the budget shared |
| Take a spot | a mine / herb valley the defender holds passes to the attacker |
| Vassalize | the defender becomes a vassal (section 6) |
| Annex (small towns only, level <= 2, area <= the attacker's) | the defender's council is dismissed, the attacker's master names a new master (the player picks one of its guardians / hired NPCs) |
| Liberate | a vassal is freed from its overlord (helping a rebellion) |

**Casus belli**: without one (hate <= -200 between masters, a held spot of the target in claim range, a vassal
rebellion, the target sheltering a usurper), every other town of the area hates the attacker +50 and stability -10.

## 6. Vassal towns (point 3: chiếm lĩnh thành khác)

- A vassal keeps its master and guardians, pays **tribute** every year to the overlord: `rate x its yearly income`
  (spirit stones) + the same share of its resources (section 7); rate 10-40 %, set by a vote of the overlord's council.
- The overlord must defend it: a war on a vassal calls the overlord (as `CallToDefend` today, for the player master).
- A vassal cannot declare war without the overlord, can be "requested" troops (its guardians join the overlord's wars).
- **Loyalty** 0..100 a year: `+ overlord power / vassal power x 10, - tribute rate x 1, + intimacy between masters / 20,
  - 15 Power-hungry / Proud master, + 10 same side, - 10 overlord in karma, - 20 the overlord lost a war this year,
  + 5 a year of peace`; **rebellion** when loyalty < 20, chance `(20 - loyalty) x 3 %` a year: the tribute stops, a war
  of independence (goal Liberate); other overlords may incite it (drama with an envoy for the player's vassal).
- The player can be on both sides: a guardian of a vassal town may push the rebellion (vote) or betray it to the
  overlord (contribution with the overlord).
- Vassal slots by the overlord's level (section 9). A vassal of a vassal pays its overlord only.

## 7. Building resources (point 3: tài nguyên)

Spirit stones stay the budget. New town stocks (saved a town, shown in the manage window), suggested five:

| Kind | Name (vi / en) | From | Used for |
|---|---|---|---|
| Common | **Linh Mộc** / Spirit Timber | every town, by population (woods of the town map count) | buildings, palace levels, houses of the town |
| Common | **Thanh Cương Thạch** / Azure Granite | every town, more in the mountains (game terrain) | walls, palace, roads; city upgrade |
| Strategic | **Huyền Thiết** / Mystic Iron | mine veins held by the town only | walls defense, guard count, town war lives (Conscription), siege formations |
| Strategic | **Linh Thảo** / Spirit Herb | herb valleys held by the town only | healing of the defenders (lives back after a war), population growth, plague cure (section 11) |
| Trade only | **Tinh Hải Châu** / Star Sea Pearl (alt.: Long Huyết Ngọc / Dragon Blood Jade) | never produced: caravans of far areas, the auction, a tribute of a far vassal, a trade task | town level 5-6, the protective grand formation, prestige policies |

- **Spots**: the Artisan spots a town holds **stop moving** (`MakeSpots` keeps them) and give `200 x area` strategic a
  year; a town claims a free spot within `6 + 2 x level` cells by posting a guardian there for 3 months (a guardian task
  "Hold the mine"); held spots can be taken by war (goal "Take a spot") or a raid (a small battle on the spot).
- **Trade**: the market window of a town sells / buys its resources at a price set by stock and policies; the
  "Escort a caravan" task moves resources between towns; a vassal's tribute includes them.
- The player gets them too (a guardian's reward, the spots by seclusion) and can donate them (contribution).

## 8. The territories map

- **Window "Territories"** (Thiên hạ đồ; a button on the Taoist panel [QuickPanelEvent](Features/QuickPanelEvent.md)):
  a drawn picture of the world (a pixel a cell, `Texture2D`), each town's territory colored (the cells closer to it than
  to any other town, within `6 + 2 x level`), vassals in a lighter shade of the overlord with a line to it, the spots
  with their owner, sect manors (from the game) in grey, wars (crossed swords), the righteous alliance's host
  (section 4); hover: town, master, level, policies, vassals, stocks (by what the player knows).
- **On the world map**: a banner sprite of the owner's color by every town and held spot (like the Artisan markers:
  under `mapRoot`, `PointToWorld`), the level picture of the town (section 9).

## 9. Town levels (point 3: nâng cấp thành trì)

| Level | Name (vi) | Needs (budget, resources, population, palace) | Gives |
|---|---|---|---|
| 1 | Trấn (Town) | start | 3 seats, 1 policy |
| 2 | Đại trấn | timber, granite, palace 2 | 4 seats, 2 policies, 1 vassal |
| 3 | Thành (City: today's upgrade) | + the city cost, palace 3 | 5 seats, 2 policies, 2 vassals, walls |
| 4 | Đại thành | + Mystic Iron, palace 4 | 6 seats, 3 policies, 3 vassals |
| 5 | Hùng thành (Capital) | + Spirit Herb, Star Sea Pearl, palace 5 | 7 seats, 4 policies, 5 vassals, grand formation |
| 6 | Tiên thành (Immortal city) | + a lot of pearls, the master grade >= 8 | 8 seats, 5 policies, 8 vassals |

Pictures on the world map: the game has only the town and the city pictures; a level adds an overlay: level 2 a
palisade, 4 a walled ring with towers, 5 a wider wall + banners, 6 a glow (the game's effects). To be picked from the
extracted pictures of the game (`GuiGuBaHuang-ModLib/docs/GameAssets/`: buildings, the big map points of the main
cities and sects), a gallery to approve first.

## 10. Sects and towns (point 3)

- **Sect protectorate** (sect -> town): a sect may take a town of its area under protection: the town pays a tribute
  (the sect budget `school.buildData.money`), the sect's elders join the defense of its town wars and waves; a righteous
  sect only protects a righteous master. Shown in the territory map in the sect's color. NPC sects do it by the sect
  power and the town's level (strong sect, small town).
- **Town over a sect**: a town of level 4+ may war a weakened sect (a sect war lost, few elders, low stability of the
  game): a battle at the sect gate (the sect members of the area defend, as the monster wave on a sect); won: the sect is
  a **vassal sect** (pays tribute: spirit stones + pills of its pill output, `SchoolPillOutput`), its manors stay
  (the game's), it may rebel as a vassal town. A sect is never destroyed by this (the game's sect data stays sound).
- The player in a sect: a sect member who is also a guardian / master is torn when its sect and town fight (a drama:
  pick a side, the other hates you).

## 11. More features and dramas (suggestions)

| Idea | Drama / content |
|---|---|
| Stability of a town (0..100) | low: riots (a battle in the street), the tax collected falls, rebellions of vassals; up by Martial law, festivals, victories |
| Succession crisis | a master dies without an Heir: the guardians vote instead of "the most famous" (the player campaigns) |
| Coup of the guardians | an NPC council plots against its NPC master: the player is asked to join (either side) |
| Spies | plant an NPC in another council (gift + task); intel on its stocks and plots; a spy caught: hate and a war reason |
| Political marriage | a master's child marries another master's (FamilyEvent): an alliance, the vassal loyalty up |
| Embezzling guardian | the budget leaks; investigation task, a trial vote, a duel |
| Assassins of rival towns | at a player master, a few times a year in wartime |
| Plague / famine | a town without Spirit Herb: population falls; a task to bring herbs from a held valley |
| Festival of the town | a policy / a yearly event: mood up, a tournament (the game's TownFight) won for contribution |
| Refugees after a war | the winner town grows, open gates decide |
| The exiled master returns | the deposed / fled master comes back with killers after years (storyline) |
| Achievements | first seat, heir, master by succession / by force, survived the alliance, 3 / 8 vassals, Immortal city |

Dramas to write (each with its options): Asking for a seat, The old master steps down, The banquet (poison), A job at
the mine (ambush), The frame-up, The vote (results), Purge the usurper, The alliance meets (spy), The tribute envoy, The
rebellion, The sect's protection, Torn between sect and town, The political marriage, The spy unmasked.

## 12. Sect policies (asked 2026-12-12)

A sect votes policies as a town (section 3): the sect master 2 votes, the elders (the game's posts of the sect: great
elders, elders) 1. Sect policies act **outside** the sect too: on the world around it and on its vassals and
protectorates (section 10).

| Policy | Effect in the sect | Effect around |
|---|---|---|
| Open recruitment | more disciples (the game's recruiting) | the towns of its area lose 5 % population a year to it |
| Closed gates | stability +20, no visitor tax | its protectorates lose the help of its elders |
| Crusade against demons | sect missions to kill evil cultivators | evil NPCs of the area flee; evil sects / towns of the area hate it |
| Blood rituals (evil sects) | cultivation +10 % of the members | the towns of its area: mortals -10 % a year, righteous masters hate it |
| Pill trade | budget +, its pill output sold | the markets of its protectorates / vassals -10 % pill prices |
| Heavy tribute | tribute of its vassals / protectorates +10 % | their loyalty -10 a year |
| Missionary work | its stand spreads: NPCs of the area +StandUp (righteous) / +StandDown (evil) a year | towns of the other stand hate it |
| Hold the manors | the game's manor stability + | no expansion of its protectorates |

## 13. The alliance leader of an area (Minh chủ; asked 2026-12-12)

Areas 2, 4, 6 and 8 each have an **alliance leader**: the head of the masters of the towns and the sects of the area.

- **Chosen** every 10 years (and when the leader dies or loses its seat) by an **assembly** of the area: every town
  master and sect master of the area votes; votes by weight: a town its level (section 9), a sect 3, a vassal votes as
  its overlord says (with chance by loyalty). Candidates: the 3 strongest masters by power + reputation, the player when it
  is a master of the area and asks to stand (a campaign: gifts, a task for the masters). The leader is shown in the
  territory map (a crown on its town / sect).
- **General management, not imposing** (point 9 of the request): the leader
  - decrees **area policies** (below), each voted by the assembly (more yes weight than no) - not by the leader alone;
  - keeps an **area fund**: a levy of 2 % of every budget of the area a year (a town / sect may refuse: loyalty to
    the leader -20, a ground for the leader's next decree against it);
  - **arbitrates** wars inside the area: a war between two members of the area may be called off by the leader
    (both sides may ignore it: the other masters of the area hate the one that ignored it +30);
  - calls the area to a **common war** (a monster wave of the area, the righteous alliance of section 4, a war on
    another area), the members join with chance by loyalty;
  - **cannot**: dismiss a master or a guardian, take a town or a sect, set a town's taxes or its own policies, ask more
    than the levy. A leader using the area fund on its own town only loses loyalty of the assembly.
- **Removed** by the assembly (2/3 of the weight), or by its death; a usurper (section 4) is never accepted as leader
  unless the evil weight of the area is more than half.

### Area policies

| Policy | Effect |
|---|---|
| **Seal the borders** (cấm di chuyển giữa khu vực) | the leader of area N seals the way to the odd areas next to it (3 for 2 and 4, 5 for 4 and 6, 7 for 6 and 8): see below |
| Common defense | waves and wars in the area: the nearest towns send guardians (as `CallToDefend` for NPCs) |
| Free trade | caravans of the area, prices of the resources (section 7) the same in every town; tariffs of other areas +20 % |
| Area bounty on demons | the area fund pays karma bounties |
| Truce | no war between members for 5 years (a breaker: hated by every master of the area) |
| Tournament of the area | a yearly tournament (the game's TownFight), the winner's town / sect +reputation |
| Hunt the outlaws (truy nã liên khu) | the karma bounties of one town are posted in every town of the area; the hunters of the area take them |
| Ban on demonic arts | the sect policies Blood Rituals and Shelter the Outcasts cannot be enacted in the area (repealed when the decree passes) |
| Disaster relief | the area fund pays half of the losses of a town hit by a monster wave or a plague |
| Joint caravans | escort tasks between the towns of the area pay +50 %; the resources (step 4) move between them each year |
| Portal network | the portals of the area are free and reach every town of the area (the game's teleport) |
| Spirit vein accord | no war over a mine / herb valley of the area (goal "Take a spot" refused); the spots pay 10 % to the area fund |
| Census of cultivators | the spirit sense scan and the information commission cost half in the area; the hidden NPC info (concealment) is harder |
| Heroes' call | the leader hires wandering cultivators for the common wars: the area's defense +20 % lives, the fund pays them |
| Sect-town concord | a sect and a town of the area cannot war each other; protectorates (section 10) pay 5 % less tribute |
| Martial tribute to the leader | the leader's own town / sect gets 1 % more of the levy (an imposing decree: the assembly's loyalty -10 a year) |

**Points for step 7** (asked 2026-12-12, "more policies to be varied"): the leader's decrees are proposed by the leader
or any member of the assembly and voted by weight; at most 3 at once (4 for a leader of a level 6 town / a great
sect); the assembly may repeal one (2/3 when the leader votes no).

### Seal the borders

- **Guards**: when the player (or an NPC) steps into area 3 / 5 / 7 from a sealed area, border guards stop it (a drama
  "The border is sealed"): options **turn back** (moved back one cell into the area it came from) or **fight through**
  (a battle with the border guards: 2-4 NPCs of the leader's area of grade = area + 1, the leader's guardians first;
  won: the player goes on, the leader and the assembly hate it +50, a bounty of the leader's town; lost: moved back).
  Exempt: the leader itself, a holder of a pass (a reward of the leader: an item "Border pass" given to its council,
  allies, or sold by the leader's town).
- **Portals**: the portals (town buildings, the game's `Build2003` teleport) of a sealed area refuse a destination in
  another area (the list greys them, "The border is sealed by <leader>"); inside the area they work.
- NPCs do not cross either (their travels to other areas are stopped by the game's move hooks: to check the hooks of
  the NPC movement), so an area sealed long enough grows apart (a seed for storylines: smugglers, a pass on the black
  market).

## 14. Steps (each with its autotests, as the town estates)

1. **Guardian through relations**: the seat request + the council vote (`Vote` shared with section 3), the Guardian
   hall with 4 tasks (patrol, escort, tax, defend), contribution ranks, the master's judgement (hand over / duel /
   poison / ambush), depose vote. **Done 2026-12-12** ([TownPoliticsEvent](Features/TownPoliticsEvent.md), rules
   `Helper/PoliticsRules.cs`, TG-117, `PoliticsRulesTests`; the reference is the feature page). Differences from
   section 2: seats 4 a town / 6 a city until the town levels of step 4; the frame-up plot and the bandits on an escort
   left for later; the deposed master does not come back yet (section 11).
2. **Policies** (towns, then sects with their effects around): the proposal window, the policies, NPC proposals,
   stability. **Done 2026-12-12** ([TownPoliticsEvent](Features/TownPoliticsEvent.md#policies-step-2-townpoliticseventpolicycs),
   TG-118; the reference is the feature page). Differences from sections 3.2 and 12: the town policy Expansion waits
   for the held spots and the war goals (steps 4-5); the sect policies Heavy Tribute and Hold the Manors wait for the
   vassals (step 5); conscription lowers the mortals (x0.85) instead of their growth; the effects of a low stability
   (riots: after step 7, 7b; rebellions: step 5); the slots stay 2 / 3 until the town levels (step 4).
3. **Usurpation + the righteous alliance**. **Done 2026-12-12**
   ([TownPoliticsEvent](Features/TownPoliticsEvent.md#usurpation-and-the-righteous-alliance-step-3-townpoliticseventusurpcs),
   TG-119; the reference is the feature page). Differences from section 4: evil NPCs of the town do not side with the
   player yet; the alliance is a real battle against its strongest members (not a town war with summed lives); the
   "submit and become their vassal" answer waits for the vassals (step 5), the ransom alone is offered; the allied
   evil towns / sects do not defend yet.
4. **Resources + held spots + town levels** (+ the level overlays on the world map, the pictures to approve).
   **Done 2026-12-13** ([TownPoliticsEvent](Features/TownPoliticsEvent.md#resources-and-town-levels-step-4-townpoliticseventresourcescs),
   TG-120; the reference is the feature page). The pictures of the levels were chosen in a gallery
   (https://claude.ai/artifact/DYPXxyWKR5bwAEyNA5HEgc, 2026-12-13): 1 shenmicunluo, 2 shounancunzhuang, 3 danzongyizhi,
   4 the game's own city (`map/unit/10404`), 5 danzongjianzhu, 6 shenlou. Differences from sections 7 and 9: no terrain bonus for
   the granite; the resources were used by the levels only (walls, guards, plagues: done after step 7; caravans moving them: later);
   the vassal slots of the levels come with step 5.
5. **War goals + vassals + rebellions** (towns and sects both ways: protectorate, vassal sects). **Done 2026-12-13**
   ([TownPoliticsEvent](Features/TownPoliticsEvent.md#war-goals-and-vassals-step-5-townpoliticseventvassalcs), TG-121;
   the reference is the feature page). Differences from sections 5, 6 and 10: no casus belli rule yet (a war without one
   costs nothing more); a vassal sends troops to its overlord's wars since 7b (lives, not its units); other overlords
   do not incite rebellions; the sect-town drama "torn between sect and town" and the pills of a vassal sect wait;
   the usurper's "submit and become their vassal" answer is still the ransom.
6. **Territories map** (towns, sects, vassals, protectorates, spots, area leaders). **Done 2026-12-13**
   ([TownPoliticsEvent](Features/TownPoliticsEvent.md#territories-step-6-townpoliticseventmapcs), TG-122). Shown over the game's own world map (a veil with strong borders, on / off), not a drawn picture in a window.
   Differences from section 8: no hover (the window lists the owners); no wars nor alliance host drawn; the area leaders come with
   step 7; the owner banners on the world map wait for the pictures (the gallery of step 4).
7. **Alliance leaders of the areas 2 / 4 / 6 / 8**: the assembly, the area policies, Seal the borders (guards, portals). **Done 2026-12-13**
   ([TownPoliticsEvent](Features/TownPoliticsEvent.md#alliance-leaders-of-the-areas-step-7-townpoliticseventareacs), TG-123).
   Differences from section 13: 9 of the 16 area policies (Seal the borders, Common defense, Heroes' call, Truce, Spirit
   vein accord, Ban on demonic arts, Disaster relief, Portal network, Joint caravans); the others (Free trade, Area bounty,
   Tournament, Hunt the outlaws, Census, Sect-town concord, Martial tribute), the arbitration, the common war, the
   removal by 2/3 and the border pass item are in the backlog.
7b. **The resources at work and the unrest** (asked 2026-12-14, before step 8). **Done 2026-12-14**
   ([TownPoliticsEvent](Features/TownPoliticsEvent.md#the-resources-at-work-and-the-unrest-after-step-7-townpoliticseventupkeepcs), TG-124):
   the city wall takes Azure Granite; Mystic Iron arms the guards (x1.5 guards, x1.1 lives defending); the mortals need
   Spirit Herbs (a plague when short); riots under 25 stability (crush / appease / let it burn); the vassals send troops
   to their overlord's wars (+10 % lives each, loyalty spent); the NPCs are stopped at a sealed border. Differences: a riot
   is a drama, not a battle in the street; the herbs task of section 11 came with step 8.
8. Section 11, one by one. **First part done 2026-12-14** ([TownPoliticsEvent](Features/TownPoliticsEvent.md#intrigue-step-8-townpoliticseventintriguecs), TG-126):
   the succession crisis (the council elects), the coup of the guardians, the embezzling guardian (the trial), the
   refugees after a war, the exiled master who comes back, the assassins in wartime, the achievements; the stability
   (step 2) and the plague (7b) were done before. **Second part done 2026-12-14** (TG-127): the spies, the political marriage, the festival's tournament, the
   herbs task of a plague. Section 11 is done; the town levels also decide the sub-buildings and the city wall. Also done then: the sieges on the world map (MapBuildBattleEvent, TG-125).

9. **The depth** (asked 2026-12-15: the simplifications of the steps done fully). **Done 2026-12-15** (6.6.4,
   [TownPoliticsEvent](Features/TownPoliticsEvent.md#the-depth-of-the-politics-664-townpoliticseventschemescs), TG-130):
   the frame-up (section 2.3), the bandits of an escort (section 2.2), the evil NPCs beside a usurper and the submission to
   the alliance (section 4), the casus belli (section 5), torn between sect and town and the pills of a vassal sect
   (section 10). Left: [05-Backlog](05-Backlog.md) "Town politics: left".

New code: a `TownPoliticsEvent` (partial classes `.Seat`, `.Tasks`, `.Succession`, `.Policy`, `.Usurp`, `.Vassal`,
`.Resources`, `.Map`, `.Area`), its config `town_politics_configs.json`, texts in its own LocalText file and id block
(`02-Configs.md`); the war goals in MapBuildBattleEvent; a page `Features/TownPoliticsEvent.md` when step 1 is done.

## 15. Decisions (2026-12-12)

1. The five resources of section 7: as written.
2. Usurpation: with any merit.
3. Poison: HP -40 %, lifespan -1 year, stats -20 % for 12 months.
4. Town levels: 6, today's city upgrade is level 3.
5. Sects and towns: both ways (protectorate and vassal sects), with a window of the territories and vassals of
   towns and sects.
6. Start with step 1.
7. Sects get policies like the towns, acting on the world and their vassals (section 12).
8. - 10. Alliance leaders of the areas 2 / 4 / 6 / 8, general management without imposing on a town or a sect, the
   policy sealing the borders (guards at the entry of the areas 3 / 5 / 7: turn back or fight through; the portals
   refuse other areas) (section 13).
