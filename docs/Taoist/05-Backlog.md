# Taoist - Backlog

Open work collected from the TODO notes of the code (the notes were removed, this file replaces them) and from the
features not finished yet. Remove an item once it is done.

## Game loader errors: 14 NullReferenceException of GGBH_MOD at every start per mod of Dao of Creation / Myriad Races

Checked again on 2026-12-04 (slot game log, Myriad Races installed too): **28** errors, 14 right after the DLLs of the
mods before Taoist and 14 after Taoist's: one per DLL of Dao of Creation (3844723387, 14 DLLs) and of Myriad Races
(3849553033, 14 DLLs), whose DLLs are never listed as loaded by MelonLoader (every other mod's are: "No Compatibility
Layer for ..."); both have a `ModAssets` folder that Taoist and ModLib do not have. To fix in those two repositories
(their export from the mod editor).


Every game start logs 14 `NullReferenceException` at `GGBH_MOD.ModMain.OnGameCMDMelonLoader` (the game's
`Mods\GGBH_MOD.dll`). They are **not Taoist's**: they come between the mod 2989358025 and Taoist in the load order, one
per DLL of **Dao of Creation** (`<workshop>/3844723387/ModCode/dll`, 14 files, none of them loaded by MelonLoader, while
Taoist's 14 DLLs are). The IL of that method (offset 0x37): `values[1].ToString()` of the `LoadDll` command, the
namespace of the mod sent by the game is null. Dao of Creation still runs: ModLib loads its `MOD_rLvJjS.dll` itself
("rLvJjS: Loaded!!!" in ModLib's debug log).

Checked on 2026-12-01 (each a game run, then restored): Taoist in the former Workshop layout (`debug/Mod_<id>`): still
14; Dao of Creation without its `debug/Mod_rLvJjS` folder (left by the mod editor's export): still 14; its root
`ModExportData.cache` (2026-11-28) replaced by the newer one of that folder (2026-11-30): still 14. Left to check in
the Dao of Creation repository: what of its export makes the game send no namespace (export again from the mod editor
with the DLLs in place, compare with ModLib's export).

## Windows of another shape than 16:9 (checked 2026-12-10 at 1440x900 and 1920x822)

The buttons of Taoist on the screens of the game checked at 16:10 and 21:9 (77 scenarios with their screenshots). Done
in ModLib 2.4.5: the grids of `UICover` and `UICustom1` / `UICustom2` and the steps `GetUIDeltaX / Y` in the 16:9 box
of the canvas (the panels of the game keep it): the rows of the windows no longer spread out on 16:10 (the title of S&M
Configs ran over its first section, OK / Cancel over the red line, the rails over the title and OK), nor the columns on
21:9 (the Skip buttons of the map drifted apart), and the Cultivate button of the cultivation screen no longer runs over
the realm (no fix a screen). Open: an item of a `UICover` placed by the grid next to a part of the game anchored to an
edge of the screen (the map HUD at the bottom left) stays in the box: on 21:9 / 16:10 it is a little away from that part.

## Features not finished

- NPC storylines: coded in `ModMain/Story/` (lines A-S, tests TS-01..TS-19; Q and R only with Dao of Creation).
  Reviewed against the design on 2026-12-04 (fixed then: a role's death that closes a line is written in the Taoist
  log; A3 lost: Old Lu dies; C3 the duel with the guild master is a spar; B4 tribute taken 5 years; H2 the husband
  dies in the fire; I Gu's death inside the tomb no longer closes the line; S1 late = the village left, S2 no
  "let him test it" once he died). Still simplified, to extend:
  - Done 2026-12-04 (6.6.0): bounties (A ledger theft by `{M}`, A Fallen by her, I Looted by Gu, K the reborn lied
    to: `StoryLine.Bounty`); B Bought Peace ending (`B_Tribute`); F allies of G / J / P and the enemies of the bad
    endings at the pavilion; L the lake's answers decide L3 / L4; J freedom asks in J4, Righteous joins the team, the
    black fire costs the town, the hunters come back; K the platform's words, the lie, Guided = lightning at 70 %,
    the reborn NPC; G Friend with 1 debt of life (design changed).
  - Done 2026-12-05 (6.6.0), every line on its script (`Storylines/`), one drama a step, the approved dialogue in 12
    languages: A Blue Silk (story item), the sword into her bag, Sect Master hires 2 disciples (no yearly pill); B the
    siege a real town war, the Red Ledger (story item: F gate easier), the debt doubles when vanished, Merchant Prince
    -10 % prices in his town, Fallen Town's guards attack; C C2 on the next spring, the exam answers per script, Master
    Alchemist -30 % pill prices; D "Ox Fist" a fist technique, Ge of Rivals joins the enemy of town wars; E the visits
    of A Li (missed after 12 months, 3 missed: Lost Child), Granny's life shorter when A Li stays; F Kneel rules the
    fallen towns, the Red Lotus Mirror; G the Pouch Token, the G5 trial a real trial of lightning, Eternal Rival a spar
    every 10 years (a technique a win), Grave: his disciple calls the player "uncle"; H the son born at H2 and the
    grandchild at H4 (born of her), the steps H1-H5 of the script, K3 hosts the feast; I "by force" in I0, the night
    before the tomb, spare / end Gu, the poisoned treasure (half health and HP), Gu returns; J the lessons per moment,
    missed visits: he runs away, "I heard voices", "I wanted to be like you"; K opens within 2 months of a
    breakthrough or a trial of lightning, the Thunder Scar, {V2} = Su Wan, K4 a trial of lightning, the last words; L
    opens after the first seclusion / time skip of 5+ years at a realm (or 1 % a month), the dreams of A / B / G / H,
    the 3 regrets read from the endings reached, the ghosts named, the copy with the player's looks, stats and arts
    (`WorldUnitData.SetModelData` on clones, the techniques studied and equipped), Scarred: the copy again every 20
    years. Unit tests `StoryScriptTests`; TS-01..TS-12 to run again.
  - **Lines for realms 9-10**: scripts written 2026-12-10, **to approve** before coding: T "The Heavenly Ledger"
    (grade 9) and U "The First Blood" (grade 10), with branches for Myriad Races (`06-Storylines-Draft.md` section 8,
    `Storylines/T-Heavenly-Ledger.md`, `Storylines/U-First-Blood.md`). Needs from Myriad Races: an API to read / change
    the relation of two races.
  - "Stories" window in Taoist Settings: done 2026-12-05 (`Story/StoryHistoryWindow.cs`: its dialogue as a
    chat, NPCs left in their colours, the player right, dated; checked by every TS-xx). 6.6.1: a rail with every line met
    (name and state, the latest first, scrolled; a click shows its history), beside the window on its left (ModLib
    `UISideRail`; first inside the window, the chat now has the whole width) instead of a page a line (the
    Page buttons were off: only the first line could be read); a text of several lines wrapped line by line (it
    overlapped the date above it). Saves older than 6.6.0 have no
    dialogue recorded.
- Seclusion: the "Stop" button of the time skip and the coma instead of the exp loss are done (6.6.0); a manual
  seclusion from Taoist Settings was dropped (2026-12-04).
- Time skip (measured, TX-09): the mods run every N months for N years (12 runs + 4 month runs of the game whatever the length): 1 year ~1.5 min, 10 years ~2.3 min; 100 years not measured (a run of the mods gets heavier with the months it stands for: 3.6 s for 1 month, 6.5 s for 10). The run end call of the game (`AddRunEndCall`) never came in tests: `WatchRun` goes on when `g.world.run.isRunning` turns false, 20 s after the save of the run, or after 2 min (a run stuck by an error of the game's AI).

- Continue as a descendant **by switching the player unit** (instead of copying the heir onto the player, the current way). Possible with the game data, not done because of the risks:
  - the player unit is `g.data.world.playerUnitID` (`DataWorld.World`) and `g.world.playerUnit` (`WorldMgr`, settable), `WorldUnitMgr.InitPlayer()` builds the player; set both to the heir, save, then reload the save (many systems cache the player);
  - ModLib keys the mod data of a save by the player unit id (`saves/<id>`, `<id>_configs.json`, save index): copy them to the new id before the reload;
  - an NPC lacks the data only the player has (tasks, player log, map fog, sect contributions, school tasks...): to be checked one by one; the old player unit stays as a dead unit;
  - then apply the legacy on the heir (items, spirit stones, debts, techniques option, intimacies of the old player halved / enmities in full) instead of copying the heir's base properties.

## Town politics: left (updated 2026-12-15, after 6.6.4; design [12-Town-Politics-Draft](12-Town-Politics-Draft.md), reference [TownPoliticsEvent](Features/TownPoliticsEvent.md))

Done since the last list: the NPCs stopped at a sealed border (TG-124); the frame-up, the bandits of an escort, the
outcasts beside a usurper, the usurper's submission, the just causes of a war, torn between sect and town, the pills of
a vassal sect (6.6.4, `TownPoliticsEvent.Schemes.cs`, TG-130). Left, by priority (the user decides what goes in the
next update):

1. **The leader's powers** (draft section 13; `TownPoliticsEvent.Area.cs`, saved `AreaLeaders`):
   - **Arbitration of the wars of the area**: when a town war starts between two members of a leader's area
     (`MapBuildBattleEvent.TownWar` -> `OnWarDeclared`), the leader may call it off: an NPC leader with a chance by its
     nature (kind +, proud -) and its intimacy with both masters; the player leader is asked in a drama (call it off /
     let it be). A side that ignores the call: every other master of the area hates its master +30 (`AreaMembers`,
     `MasterOf`); the player's town ignoring it is asked (obey: the war is cancelled, `WarGoals` removed, the
     `LastYearEventHappen` of both towns kept; ignore: the hate). Also a just cause (`Rules.Cause`) makes ignoring it
     cheaper (+15 only). Tests: a war between two members, the leader's call, both answers; a log `log_politics_arbitrate_*`.
   - **The common war of the area**: the leader calls the members to a war: a monster wave on a town of the area
     (`MapBuildBattleEvent` waves), the righteous alliance against a usurper (`AllianceHost` + members of the leader's
     area), or a war on another area's town. Each member joins with its loyalty to the leader as the chance (a loyalty
     value of the assembly to add: 50 at the election, +5 a year of peace, -20 a refused levy, -10 a year under Martial
     tribute); the joined members add their councils' lives (`LivesRate`) or their strongest guardians to the real
     battle (`Seize.Allies`). The player as a member is asked (join: contribution with the leader; refuse: loyalty -20).
   - **Removal by the assembly**: any member may call a vote of removal (the player every 3 months, an NPC master
     whose intimacy with the leader is under -100 once a year); weight as the election (`WeightOf`), 2/3 of the weight
     removes the leader and a new assembly is held at once (`AreasYear` path with `LeaderValid` false). The leader hates
     every yes voter +50. Window: a "Call a vote of removal" button in the Assembly window.
   - **The player's campaign** for the election: before an assembly (the next one in the window), gifts to the
     masters (spirit stones: +intimacy, `CandidateScore` uses it) and a "task for the masters" (an escort or a patrol
     task of `Tasks.cs` given by a master: done = +100 intimacy and its vote leaning); the crown of the leader on the
     world map (a small sprite over its town / sect, as the level markers `UpdateLevelMarkers`).
2. **The 7 area policies not coded** (`AREA_POLICIES`, `politics_area_<key>`, `AreaFit` for the NPCs' liking):
   - **Free trade**: the resources (`Rules.Price`) cost the same in every town of the area (the cheapest buy price of
     the area), the towns of another area +20 % (a tariff) when trading with a member; liked by Merchants.
   - **Area bounty on demons**: the fund pays the karma bounties of the area (`MeritEvent.PostKarmaBounties` reward
     from `AreaLeader.Fund`, the towns' budgets spared); liked by righteous masters.
   - **Tournament of the area**: once a year a tournament (the festival tournament of `Intrigue.cs` as the model): the
     champions of each member fight (simulated by power, the player's town: a real fight of its champion or the
     player); the winner's town / sect +reputation, +5 stability, a prize from the fund.
   - **Hunt the outlaws** (truy nã liên khu): a karma bounty posted in one town of the area is posted in every town of
     the area (`WantedEvent.Post` for each, the reward split); the hunters of the area take them (`WantedEvent.Hunters`).
   - **Census of cultivators**: the spirit sense scan and the information commission (`intel`) cost half in the area;
     the hidden NPC info (`NpcConcealEvent`) needs one tier more to hide (harder concealment).
   - **Sect-town concord**: no war, siege or subjugation between a sect and a town of the area (`SubjugateYear`,
     `SectYear`, `DemandSubmission` refused: `politics_err_concord`); protectorates pay 5 % less tribute.
   - **Martial tribute to the leader**: the leader's own town / sect keeps 1 % more of the levy (`Levy`); an imposing
     decree: the assembly's loyalty to the leader -10 a year (the loyalty value of point 1).
3. **Seal the borders: the border pass** - an item "Border pass" (a new item id in the mod's item config, a year of
   validity in its data): given by the leader to its council and its allies (a button of the Assembly window), sold by
   the leader's town market (`family_townMarketItem.json`-like group of the politics); the guards' drama checks it
   (`StopAtBorder`: exempt with a pass of the year), the NPCs carrying one slip through (`NpcExempt`).
4. **Unrest and caravans**:
   - **A riot as a battle in the street**: under 25 stability the "crush" answer of `AskRiot` starts a real battle in
     the town (rioters: 4-8 mortal monsters of the wave table at the town's level, `MapBuildBattleEvent.WaveMonster`,
     their leader an evil NPC of the town); won: stability +10 as now, lost: the budget looted and stability -10.
   - **Caravans moving the resources**: under Joint caravans (or a trade of the Resources window between two towns) a
     caravan unit walks on the world map from one town to the other (a map unit or a marker moved a cell a day, as the
     sieges' markers); it can be raided by bandits (the bandits of `Schemes.cs`), the player may escort it (the escort
     task) or raid it (karma, the stock taken).
5. **The simplifications left of the steps** (each a small step):
   - **Evil allies of a usurper in the alliance's battle**: the allied evil towns / sects (`SideOf(master) < 0` within
     `ALLIANCE_AREAS`) send their strongest guardians to the player's side (`Seize.Allies` of `OnAlliance` case 0).
   - **The deposed master does not come back as a guardian**; the frame-up has no "dismiss the player" vote separate
     from the trial (the trial is the vote).
   - **No terrain bonus** for the Azure Granite of a town (mountains: x1.5, the game's terrain of the town's cell).
   - **The sect-town drama the other way**: the player's sect protects a town the player's town attacks (a town war
     with a sect's protectorate): the same torn choice (`Torn`), today only the sieges of a sect ask it.
   - **Other overlords inciting a rebellion**: an NPC overlord with a proud master sends an envoy to a vassal of another
     overlord (loyalty -10 a year; the player's vassal: a drama telling it); a vassal pushed by a guardian player
     (a vote of rebellion in the vassal's council).
   - **The war on another area's town** (point 1's common war) and the "liberate" goal led by the leader.
## Married life (6.6.2, FamilyEvent.Intimacy / MarriedLife): left

- The gift of a fertility pill through the game's gift window (Harmony postfix `UnitActionRoleGive.PlayerToNPCAction`,
  `FamilyPatches.GiftPatch`) is not driven by TX-16 (it calls `FamilyEvent.OnGift`): check once by hand that the game
  lets the pills (type 6, `sale` -1) be given and that `giveProps` / `refuseProps` hold what was given / refused.
- The fertility pills in the town markets (`family_townMarketItem.json`, group 99 as the ward pills): to see in a game.
- Nights only for the player's couple: NPC couples have the yearly roll and their pills (no fatigue of their own).

## Ideas for later (to discuss before coding)

- **Custom skills**: let the player create / edit skills.
- **Clans: betrayal and trust (asked 2026-12-01, after the 6.5.0 hunts)**: today only elders betray (in the battle of a clan war) or desert (flee a war; the player: stay out of a war of the clan it guards); the player cannot betray its clan actively, a head never betrays or flees, and the only trust value is the elders' loyalty (0..100; members and the clan's view of the player: intimacy and the relation of the clans only). To discuss: the player betraying in a war battle (switch sides) or selling out its clan; a head who flees a lost war (the heir takes over, the clan hunts the head?); a trust score of the clan for its members and the player (what moves it, what it opens: votes, posts, the inheritance).
- **Demonic possession (đoạt xá)**: a demonic art to take over the body of another cultivator; usable by the player and by NPCs; can be discovered, then the whole world hunts the possessor (bounties in every town, sects and families hostile). Conditions to use it (art, realm, target weaker / dying, cost...) to be discussed. Technically close to "continue as a descendant" (`FamilyEvent.Inherit` copies the base properties of a unit onto the player).
- **Hidden NPC info ([NpcConcealEvent](Features/NpcConcealEvent.md), design `09-NpcInfo-Concealment-Draft.md`): left**: the tooltips of the worn items masked line by line (now: no tooltip below I3 / D +6: the tooltip of the game opens on hover, not patched); the "public events" of the log at I2 (the game does not mark them: "with me" only below I3).
- **Hidden NPC info: the names outside the NPC window and the lists (2026-12-02)**: the NPC window, the NPC lists (search, the player's cell, hire lists, bounty board, clan elders, spirit sense scan) and the market follow the hidden NPC info, but the real name of a stranger is still shown by the game and by other features of the mod: the name over a unit on the map and in battle, the dialogues of the game (`DramaTool` with the unit as speaker: its name in the title), the monthly log of the game and the Taoist log (`TaoistLogEvent`: every `log_*` text with a unit name, e.g. battles, bounties, clan, family), the dramas of the mod with a unit (`DramaHelper.OpenDrama1` with wunitLeft / wunitRight). To do: one helper (`NpcConcealEvent.NameOf`) for the texts the mod builds (log, dramas, messages); a Harmony postfix on the name of a map / battle unit (to find: the text of the unit's name above its model); the game's own dialogues and monthly log are written by the game (out of reach, or patched text by text). Test: an NPC not greeted, its name in a log line, a drama, on the map.
- **Hidden item info (ItemConceal, surveyed 2026-12-02, feasible; off by default: an S&M toggle like `NoNpcConceal`; on hold: it touches many features, decide the scope before coding)**: every item is shown masked (name "???", no description / effects / value) until the player knows it. Hooks of the game: `UIPropInfo.UpdateUI` / `InitData` (the tooltip: `textName`, `textType`, `textGrade`, `ptextInfo`, `goEffectRoot`, `textSell` of `UIPropInfoBase`), `UIMartialPropInfo.UpdateUI` (technique books), `UIPropInfoHorse` / `UIPropInfoLotusSword` / `UIPropInfoSoulDevourSword` (special items), `UIIconPropItem.UpdateUI` (the icon of the bag / shops / rewards: dark picture, grade frame), the same postfix pattern as `NpcConcealPatches`; the tiers of the worn items of `NpcConceal.Worn` (kind / grade / full) reused. Known items: a set of item ids in the cache of the save (by id, not by `PropsData`: one copy known = all). Ways to know an item: use it once; appraise it (a bag option, spirit sense or spirit stones, chance by the item grade vs the realm); the crafts (alchemy knows the pills of its grade, refining the equipment, talisman art the talismans, geomancy the formation flags); items far below the realm known at once; buying it in a town market shows its kind and grade; grade 1 common items, quest / breakthrough / storyline items and the mod's own items always known. To decide: what the NPCs see (only the player's view is masked), the item names in the texts of dramas / logs / reward tips (the game writes the name into the text: masked only where the mod builds the text), the mod's own lists (RealMarket, auction, contribution exchange, estate) masked through one helper.

## Achievements (done 2026-12-05, 6.6.0: [AchievementEvent](Features/AchievementEvent.md), ModLib AchievementHelper)

- Custom achievements of Taoist of their own: done 2026-12-05 (`Helper/TaoistOwnAchievements.cs`: storylines,
  crafts, estates, town masters, merit, constitutions, family, team; `Features/AchievementEvent.md`). Left: the
  game's achievements read by reflection (TG-112 prints the members found: check them after a game update).

## Karma and bounties: ideas not done (2026-12-03, after the 6.5.3 karma rework)

- Karma: righteous sects refuse entry and their services (school shops, tasks); merchants of righteous towns charge
  more; a higher heart-demon chance at breakthroughs; righteous stalkers joining the player's battles; no town council
  seat while in karma; the evil sects welcome the player (cheaper services, tasks).

## Cultivation paths (decided 2026-11-20: body refining first, the rest later)

Body refining, merit, Artisan Dao, Dao heart and spirit sense are done (`BodyCulEvent`, `MeritEvent`, `ArtisanEvent`,
`DaoHeartEvent`, `SpiritSenseEvent`). Left:

- **Dao heart / spirit sense**: the game's own breakthrough chance from the Dao heart and a wider map view from the
  spirit sense (both need a Harmony patch).
- **Other paths**: beast taming, formations (protect the estate).
- A shared "Paths" frame (levels, exp sources, bottleneck, bonuses) and at most 1-2 side paths a character.

## Town estates, mortals and the clan (decided 2026-11-20, step by step with autotests)

- **B1 town mortals and plots**: done (`EstateEvent`, TG-63): town map with districts and roads, the town master's palace
  (5 levels, TG-64). NPCs buy houses too (`EstateEvent.NpcHouse`). Done since: the building time (6.6.0), moving a
  house or the palace (6.6.4, TG-129), the maps by the town level (6.6.4, TG-128). To extend: selling / renting the
  house (the town buys it back at its land price + half its building; a tenant NPC pays a rent a month), the town
  master setting the plot prices of a district (x0.5..x2, the budget earns, the mortals' target moves).
- **District effects**: done 2026-12-04 (6.6.0, `EstateEvent.Districts.cs`, TG-107): market rent / thieves, noble
  reputation / gifts / shame, residential upkeep -20 % / neighbours, craftsmen craft exp / fires, outskirts quiet room
  +50 % / raids. Not done of the proposal below: more NPC visitors, marriage proposals, higher NPC grades, forge /
  alchemy discounts, district events (market fire, festival, banquet).
  Proposal (2026-11-20): market - a house there earns rent / shop income, more NPC
  visitors, thieves; noble quarter - reputation every month, NPC nobles visit with gifts / marriage proposals, higher
  NPC grades nearby; residential - neutral, cheap upkeep of the family living there; craftsmen - discounts at the forge
  / alchemy of the town, crafting exp (Artisan Dao); outskirts - cheap, beast and bandit raids (B3), quiet seclusion
  bonus. District events: a market fire, a festival in the market, the noble quarter's banquet.
- **B2 house interior**: done (`EstateEvent.Rooms.cs`, TG-64): quiet room, training ground, herb garden, spirit
  gathering array, ancestral hall. Still to add: alchemy / forge room, guest rooms (team), protective formation (B3
  raids) and:
  - Private storage (decided 2026-11-20): its own items, kept apart from the bank storage (not a bank without fees:
    the bank always takes its fee).
  - Other ideas: exp bonus of a seclusion at home by house level, reputation per house level, the family living there
    (lower upkeep), friends visiting with gifts, auction priority / market discount in that town, a big house helps to
    become town master, renting the house out.
- **B3 mortals of the estate**: groups (farmers, craftsmen, servants, guards, merchants) with loyalty, wages and food;
  output (food, herbs, ores, rent, building speed); events: a child with spiritual roots (a new NPC, disciple / adopted
  child), bandits, famine, plague, too high taxes (they leave or rise up), merit when treated well; generations over time
  skips.
- **B4 clan**: clan rank (small clan -> notable family -> great family) by assets, members and grades; clan rules
  (buffs / maluses); descendants managing estates; NPC clans buying land, land disputes (bounties), marriages for
  alliances; the heir inherits the estates.
- **Land outside towns**: a big tract in the wilds (map point), cleared by battles, roads / wells / walls / formation
  raise its price, cut into plots sold to NPCs; risks: beast tides, confiscation for unpaid taxes, mortgage at the bank
  (`BankLoanEvent`).

## Promotion pictures (SteamImg, run-promo.ps1)

- TR-02 (2026-11-18) develops the character for the pictures (restored after the run): ring / outfit / weapon with
  random refine levels 120-360, 4 techniques of grade ~5 moved from cultivators of the world (the game's book study
  `StudyActionMartialProp` throws outside its window) with random mastery, sample recent foes for the damage
  calculation. The realm stays Qi Refining (ATK 30): a trainer level-up before the pictures is still possible.
- TR-01 turns the trainer toggle off in the window before the S&M pictures (score without the -1,000,000 P of the
  trainer the test settings use); Cancel at the end, nothing saved.
- `family-fund` is skipped when the character has no family; `taoist-log` when it has fewer than 5 entries.
- Battle pictures (NPCs joining, monster waves, trial of lightning) are not in TR-02: a staged battle (camera centred
  on the fight, `PlayerMask` off, a hand-picked moment) to add as TM-03.
- `promo_story_cold_sword`: the drama reads "Disciples of ? follow" (the `{S}` sect of line A not found when TS-01
  forces the opening, `StoryLine` place token `S`).

## Damage calculation window (DamageInfo, 2026-11-18)

- Seen in a battle by TB-17 (button under the damage multiplier, hotkey, pause, last hits, recent foes) and outside
  by TG-61. The autotest runner works with the game time: TB-17 lets the game run again after checking the pause
  (the window stays open), a runner step cannot wait while the game is paused.
- The example hit uses ATK as the base damage of a skill (the game's own skill formula is not reproduced) and the
  strongest basis of the attacker as the damage type. Sample monsters of TR-02 use the base numbers of their config
  x the player's grade, not a real battle.

## Autotest: games side by side

* Game slots have their own game data folder (GuiGuBaHuang-ModLib/tools/SlotDataPath, 2026-11-18). Left: the save index read and written
  back once at the start of a slot game, before the plugin moves the paths (a native hook of the game's path code
  would remove it); the extra save folders left in a slot by interrupted character creations are not cleaned.


## Balance pass 6.3 (2026-11-26): open points

- High realms last long (accepted by the user on 2026-11-26: realms 9-10 stay as they are): TB-19 (two NPCs of a realm, real hits, guard cap 80 %) gives about 12 hits to kill at realms
  1-3, 30-50 at realms 5-8 and about 165 at realms 9-10 (a hit 0.6 % of the max HP; at realm 10 half the hits are the
  minimum damage). The guard cap is not the cause there: the basis defense and the HP of realms 9-10 are. To decide:
  lower the basis defense (`BASIS_ON_DEF`) or the HP growth of the high realms, then measure again with TB-19.
  6.6.0 (2026-12-06): the basis defense and the block take a share of the hit (`DamageRules`, chosen by the user from
  the TV-xx balance reports); a cap of the stats of elites / bosses / tortoises against the realm's cultivator is
  decided after the next TV-01..TV-30 measure.
- TB-19: fixed 2026-12-05, a pair fights until 20 hits between them (at most 60 s): 20-67 hits a realm. It averages
  both directions: a pair far apart (realm 9: DEF 27,259 against ATK 4,314) gives odd averages.
- TG-91: "skill MP" reads 0 because the NPCs sampled hold techniques 4xxxx, the only ones the game gives no MP cost
  (`BattleSkillValue` `&4xxxx_mpCost` all 0); ModLib `SkillHelper.GetSkillMpCost` reads a technique by its base id
  since 2.4.0. To measure the column: sample NPCs with other techniques.
