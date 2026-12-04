# Taoist - Backlog

Open work collected from the TODO notes of the code (the notes were removed, this file replaces them) and from the
features not finished yet. Remove an item once it is done.

## From TODO notes

### Market: anonymous listings (`RealMarketEvent3`)

Done (6.5.0, 6.6.0): `Veiled` = `IsHidden` (whatever the hidden NPC info), anonymous view, dramas without portraits,
"Unknown cultivator" in the log, the 10 % fee shown in the register info, and the buyer gains no hatred / friendship
toward a seller it does not know. Left: a step of TG-46 checking that relation (an anonymous deal, the buyer's
intimacy toward the seller unchanged).

## Game loader errors: 14 NullReferenceException of GGBH_MOD at every start (Dao of Creation)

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
  - A: the sect-master perk is a yearly pill; Blue Silk / the sword are flags only.
  - B: the debt does not double in "Vanished Debtor"; the stolen ledger has no use; Merchant Prince has no market
    discount; Fallen Town has no hostile guards; the siege is a single battle.
  - C: C2 not aligned to the next spring; Master Alchemist gives a yearly pill (design: pills -30 %); the exam answer
    "burn it through" when the pill turns black is debatable.
  - D: "Ox Fist" is +10 fist basis; Rivals: Ge does not join the enemy of town wars. (Three Sworn: both join the team
    and avenge the player with a bounty: done 6.6.0.)
  - E: "visit A Li within a year" not enforced; Granny does not die sooner when A Li stays with her.
  - F: Kneel: no towns ruled.
  - G: the G5 lightning trial changes nothing; the lightning trials of G5 / K are beast battles (not `RealTrialEvent`);
    Eternal Rival's duel every 10 years is a letter with exp.
  - H: the son is an NPC cast (not a child born of her), the grandchild `{K3}` is not cast; Lineage is a flag (no
    disciple relation).
  - I: after the betrayal no "spare / end him" choice; the poisoned treasure has no weakness.
  - J: the lessons cannot be missed (no "he runs away").
  - L: L3 lost costs no exp; the copy is a foe of the player's grade (not the player's looks and arts); Scarred: a mood
    loss every 20 years (design: L3 again).
  - No "Stories" page in Taoist Settings (only the `NoStory` toggle); the story log uses the Taoist log.
- Seclusion: the "Stop" button of the time skip and the coma instead of the exp loss are done (6.6.0); a manual
  seclusion from Taoist Settings was dropped (2026-12-04).
- Time skip (measured, TX-09): the mods run every N months for N years (12 runs + 4 month runs of the game whatever the length): 1 year ~1.5 min, 10 years ~2.3 min; 100 years not measured (a run of the mods gets heavier with the months it stands for: 3.6 s for 1 month, 6.5 s for 10). The run end call of the game (`AddRunEndCall`) never came in tests: `WatchRun` goes on when `g.world.run.isRunning` turns false, 20 s after the save of the run, or after 2 min (a run stuck by an error of the game's AI).

- A month run of the game during a time skip logged once `NullReferenceException at WorldUnitMgr.AddAreaUnit` (UpdateAreaUnits) after a "continue as a descendant" (heir removed with `DelUnitSecret`) and grown-up children (`npc.AddUnit`) in TX-08; the run went on. To check whether the removed heir stays in an area list.

- Continue as a descendant **by switching the player unit** (instead of copying the heir onto the player, the current way). Possible with the game data, not done because of the risks:
  - the player unit is `g.data.world.playerUnitID` (`DataWorld.World`) and `g.world.playerUnit` (`WorldMgr`, settable), `WorldUnitMgr.InitPlayer()` builds the player; set both to the heir, save, then reload the save (many systems cache the player);
  - ModLib keys the mod data of a save by the player unit id (`saves/<id>`, `<id>_configs.json`, save index): copy them to the new id before the reload;
  - an NPC lacks the data only the player has (tasks, player log, map fog, sect contributions, school tasks...): to be checked one by one; the old player unit stays as a dead unit;
  - then apply the legacy on the heir (items, spirit stones, debts, techniques option, intimacies of the old player halved / enmities in full) instead of copying the heir's base properties.

## Ideas for later (to discuss before coding)

- **Custom skills**: let the player create / edit skills.
- **Clans: betrayal and trust (asked 2026-12-01, after the 6.5.0 hunts)**: today only elders betray (in the battle of a clan war) or desert (flee a war; the player: stay out of a war of the clan it guards); the player cannot betray its clan actively, a head never betrays or flees, and the only trust value is the elders' loyalty (0..100; members and the clan's view of the player: intimacy and the relation of the clans only). To discuss: the player betraying in a war battle (switch sides) or selling out its clan; a head who flees a lost war (the heir takes over, the clan hunts the head?); a trust score of the clan for its members and the player (what moves it, what it opens: votes, posts, the inheritance).
- **LocalText ids of `estate_localText.json`**: the file ran past its block into the one of `mind_localText.json` (estate uses -1000011000..-1000015319, of them -1000015201..-1000015319 in the block of mind; mind -1000015000..-1000015070): no id is used twice today, but mind reaches estate's ids after 130 more texts. Move those estate rows to a free block (or give mind a new one) before mind grows that far.
- **Demonic possession (đoạt xá)**: a demonic art to take over the body of another cultivator; usable by the player and by NPCs; can be discovered, then the whole world hunts the possessor (bounties in every town, sects and families hostile). Conditions to use it (art, realm, target weaker / dying, cost...) to be discussed. Technically close to "continue as a descendant" (`FamilyEvent.Inherit` copies the base properties of a unit onto the player).
- **Hidden NPC info ([NpcConcealEvent](Features/NpcConcealEvent.md), design `09-NpcInfo-Concealment-Draft.md`): left**: the tooltips of the worn items masked line by line (now: no tooltip below I3 / D +6: the tooltip of the game opens on hover, not patched); the "public events" of the log at I2 (the game does not mark them: "with me" only below I3).
- **Hidden NPC info: the names outside the NPC window and the lists (2026-12-02)**: the NPC window, the NPC lists (search, the player's cell, hire lists, bounty board, clan elders, spirit sense scan) and the market follow the hidden NPC info, but the real name of a stranger is still shown by the game and by other features of the mod: the name over a unit on the map and in battle, the dialogues of the game (`DramaTool` with the unit as speaker: its name in the title), the monthly log of the game and the Taoist log (`TaoistLogEvent`: every `log_*` text with a unit name, e.g. battles, bounties, clan, family), the dramas of the mod with a unit (`DramaHelper.OpenDrama1` with wunitLeft / wunitRight). To do: one helper (`NpcConcealEvent.NameOf`) for the texts the mod builds (log, dramas, messages); a Harmony postfix on the name of a map / battle unit (to find: the text of the unit's name above its model); the game's own dialogues and monthly log are written by the game (out of reach, or patched text by text). Test: an NPC not greeted, its name in a log line, a drama, on the map.
- **Hidden item info (ItemConceal, surveyed 2026-12-02, feasible; off by default: an S&M toggle like `NoNpcConceal`; on hold: it touches many features, decide the scope before coding)**: every item is shown masked (name "???", no description / effects / value) until the player knows it. Hooks of the game: `UIPropInfo.UpdateUI` / `InitData` (the tooltip: `textName`, `textType`, `textGrade`, `ptextInfo`, `goEffectRoot`, `textSell` of `UIPropInfoBase`), `UIMartialPropInfo.UpdateUI` (technique books), `UIPropInfoHorse` / `UIPropInfoLotusSword` / `UIPropInfoSoulDevourSword` (special items), `UIIconPropItem.UpdateUI` (the icon of the bag / shops / rewards: dark picture, grade frame), the same postfix pattern as `NpcConcealPatches`; the tiers of the worn items of `NpcConceal.Worn` (kind / grade / full) reused. Known items: a set of item ids in the cache of the save (by id, not by `PropsData`: one copy known = all). Ways to know an item: use it once; appraise it (a bag option, spirit sense or spirit stones, chance by the item grade vs the realm); the crafts (alchemy knows the pills of its grade, refining the equipment, talisman art the talismans, geomancy the formation flags); items far below the realm known at once; buying it in a town market shows its kind and grade; grade 1 common items, quest / breakthrough / storyline items and the mod's own items always known. To decide: what the NPCs see (only the player's view is masked), the item names in the texts of dramas / logs / reward tips (the game writes the name into the text: masked only where the mod builds the text), the mod's own lists (RealMarket, auction, contribution exchange, estate) masked through one helper.

## NewGame+ (asked 2026-12-03, to do later)

Points earned by a finished life (realm reached, S&M score, years, merit / karma, Taoist paths) are spent at the next
character creation on things that carry over. Rule: everything matters but none makes the character strong at once:
it saves time or opens choices, never adds raw power, and each pick costs more the more of it is taken.

- **Memory of the world**: towns / sects of the map revealed, the places of the mine veins and herb valleys of the
  first year, the names of a few NPCs (greeted: hidden NPC info).
- **Insight of a past life**: one known technique starts as a remnant (grade 1, a level of comprehension), a Taoist
  path (body, artisan, spirit sense, Dao heart) starts with a share of its exp (e.g. 10 %, capped at level 1).
- **Heirloom**: one item put in a "past-life chest" before the end comes back sealed; it opens at the realm it was made
  for (no early power).
- **Karma / merit residue**: a fraction of the last merit level (a good start with the righteous, or a mark the
  righteous towns remember: bounties early).
- **Bonds**: an old friend's descendant or disciple recognises the reborn soul (intimacy start); an old enemy's clan
  too (a hunt early).
- **Destiny slot**: one more destiny to pick at creation, of a pool restricted by the points.
- Costs grow with each pick of the same kind; the total is capped by the S&M score of the new game (harder settings
  allow more carry-over). A NewGame+ flag in the score records.

## Karma and bounties: ideas not done (2026-12-03, after the 6.5.3 karma rework)

- Karma: righteous sects refuse entry and their services (school shops, tasks); merchants of righteous towns charge
  more; a higher heart-demon chance at breakthroughs; righteous stalkers joining the player's battles; no town council
  seat while in karma; the evil sects welcome the player (cheaper services, tasks).
- Bounties: a hunter party (several takers for a big reward); a hunter's reputation (kills, failures) and the player
  hiring a famous one; anonymous bounties (higher fee, the poster unknown to the target); the target learning who took
  the bounty (spirit sense / informants) and striking first; the information commission selling the bounties posted
  on the player; information that ages (a location bought is stale after a few months).

## Cultivation paths (decided 2026-11-20: body refining first, the rest later)

Body refining, merit, Artisan Dao, Dao heart and spirit sense are done (`BodyCulEvent`, `MeritEvent`, `ArtisanEvent`,
`DaoHeartEvent`, `SpiritSenseEvent`). Left:

- **Dao heart / spirit sense**: the game's own breakthrough chance from the Dao heart and a wider map view from the
  spirit sense (both need a Harmony patch).
- **Other paths**: beast taming, formations (protect the estate).
- A shared "Paths" frame (levels, exp sources, bottleneck, bonuses) and at most 1-2 side paths a character.

## Town estates, mortals and the clan (decided 2026-11-20, step by step with autotests)

- **B1 town mortals and plots**: done (`EstateEvent`, TG-63): town map with districts and roads, the town master's palace
  (5 levels, TG-64). NPCs buy houses too (`EstateEvent.NpcHouse`). To extend: selling / renting the house, the town master setting plot
  prices, a house upgrade taking months (building time) instead of at once.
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

## Autotest: effect galleries (TE-xx)

- **TE-01 recordings: camera jumps and choppy frames** (seen 2026-11-18). Many skill effects still shake / jump the
  camera in the webp although the camera is held every frame (`BattleSceneHelper.HoldCamera`, `StopCameraShake`,
  `BattleEffectHelper.RemoveCameraControls`): to find which component still moves it (other camera scripts of the
  effect prefab, the battle's camera follow of the player, shakes started by the effect's sub-objects) and hold it.
  The recording step is ~110 ms instead of 100 ms (`Invoke-Recording` of `run-autotest.ps1`: the window capture +
  JPEG save take longer than the 100 ms period, so the loop never waits): bring it down to a steady 100 ms
  (capture and save in separate threads, a smaller capture of the game area only, or a lower JPEG quality) so the
  effects look smoother and clearer; then `effect_strips.py` ("the fixed step, ~110 ms") and the frame count of the
  webp follow.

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


## Release CI (2026-11-19)

- **Manual install path**: the release notes say to copy `Mod_xxx` into `<game>\ModExportData\`.
  Not checked in the game yet: unsubscribe (or rename the Workshop folders), copy both zips' folders there, run
  `GuiGuBaHuang-ModLib/scripts/game/run-game.ps1 -UntilModLoaded -StopGame` and look for `加载模组：...ModExportData...` in the log.

## Balance pass 6.3 (2026-11-26): open points

- High realms last long (accepted by the user on 2026-11-26: realms 9-10 stay as they are): TB-19 (two NPCs of a realm, real hits, guard cap 80 %) gives about 12 hits to kill at realms
  1-3, 30-50 at realms 5-8 and about 165 at realms 9-10 (a hit 0.6 % of the max HP; at realm 10 half the hits are the
  minimum damage). The guard cap is not the cause there: the basis defense and the HP of realms 9-10 are. To decide:
  lower the basis defense (`BASIS_ON_DEF`) or the HP growth of the high realms, then measure again with TB-19.
- TB-19 sees few hits between the two NPCs in 20 s (1-11): their AI also targets the player and the first opponent.
  More reliable numbers: a longer fight, or the player and the opponent out of the room.
- TG-91: the MP cost of the skills of the NPCs reads 0 (their `skillLeft` is empty out of a battle): the column
  "skill MP" of balance-*.csv is not measured.
