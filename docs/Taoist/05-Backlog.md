# Taoist - Backlog

Open work collected from the TODO notes of the code (the notes were removed, this file replaces them) and from the
features not finished yet. Remove an item once it is done.

## From TODO notes

### Market: anonymous listings (`RealMarketEvent3`, note "Todo: IsHidden, xử lý drama")

A listing registered with "Hidden" (`MarketItem.IsHidden`, 10 % fee, also `HiddenRate` for NPC listings) is shown only
in the VIP market. Done (6.5.0, with the hidden NPC info on: `RealMarketEvent3.Veiled`): the VIP market and the offers of
an anonymous listing show nobody (anonymous view), the deal dramas open without the portraits (`MarketDrama`), the Taoist
log and the offer messages write "Unknown cultivator" (`NameIn`), no contact and no stalker through the merchant guild.
Left:

- intimacy / hatred of the deal (`AddIntim` / `AddHate` between seller and buyer) still targets the seller: for a
  hidden listing the buyer should not gain hatred or friendship toward a seller they do not know (the seller still
  knows the buyer);
- the commented hint "Anonymous fee = 10% of selling price" in `OpenRegister` (key `other500020097`) can be shown
  under the Hidden toggle (`UIItemWork.UpdateAct` with the toggle state);
- with the hidden NPC info off (S&M `NoNpcConceal`, the default) an anonymous listing still shows the seller in the
  dramas and the log (as before 6.5.0).

Test: TG-46 (anonymous listing, deal) and TG-97 (`Veiled`, `NameIn`) check what is done; add the relation change.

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

- NPC storylines: coded in `ModMain/Story/` (lines A-L, tests TS-01..TS-12). Simplified against the design (`06-Storylines-Draft.md`), to extend later:
  - A: the sect-master perk is a yearly pill; the duel with the elder is a single real battle.
  - B: the siege of the town is a single battle (no town damage / budget loss modelled).
  - D: the "Ox Fist" reward is +10 fist basis (no new technique item).
  - E: "visit A Li within a year" is not enforced (moments come by time only); A Li becomes an NPC at the adult age of `FamilyEvent.ADULT_YEARS` (`GrowUpALi`).
  - No "Stories" page in Taoist Settings (only the `NoStory` toggle); the story log uses the Taoist log.
- Seclusion "stop early" button, "coma instead of exp loss" and a manual seclusion (Taoist Settings) were proposed; not decided.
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
- **LocalText ids of `estate_localText.json`**: the file ran past its block into the one of `mind_localText.json` (estate uses -1000011000..-1000015319, mind -1000015000..-1000015070): no id is used twice today, but the next id of mind (-1000015071) is one of estate's. Move the newer estate rows to a free block (or give mind a new one) before adding texts to mind.
- **Demonic possession (đoạt xá)**: a demonic art to take over the body of another cultivator; usable by the player and by NPCs; can be discovered, then the whole world hunts the possessor (bounties in every town, sects and families hostile). Conditions to use it (art, realm, target weaker / dying, cost...) to be discussed. Technically close to "continue as a descendant" (`FamilyEvent.Inherit` copies the base properties of a unit onto the player).
- **Hidden NPC info and concealment (surveyed 2026-11-29)**: NPCInfo and the NPC search list show an NPC by realm gap (portrait, worn equipment), perception (realm shown, numbers in 3 levels, path levels), intimacy (name, traits, relations, log, heart) and the skills seen in battle; bag and money only with the God Eye; a peek far above the player backfires (B1-B5); the action buttons move to the left panel; concealment talismans and the concealment of the player against stalkers, hunters and battle joiners. Design: `09-NpcInfo-Concealment-Draft.md`. **Done (6.4.0, [NpcConcealEvent](Features/NpcConcealEvent.md))**: values, NPC window (portrait, name by greeting, realm, numbers, traits, destinies, tabs, log "with me"), action bar / info lines / Paths block, skills seen in battle, worn items, constitutions by their own rule, backfire + reactions, NPC search list, talismans, find factor of the hostile features, greedy eyes. Also done: the aura of the outward constitutions (portrait tint, battle effect), the period of the life log (5 / 20 years), the spouse-only family tab at I2, NPC talismans (talisman artisans), the shops by town size. Left: the tooltips of the worn items masked line by line (now: no tooltip below I3 / D +6: the tooltip of the game opens on hover, not patched); the "public events" of the log at I2 (the game does not mark them: "with me" only below I3).
- **Hidden NPC info: the names outside the NPC window and the lists (2026-12-02)**: the NPC window, the NPC lists (search, the player's cell, hire lists, bounty board, clan elders, spirit sense scan) and the market follow the hidden NPC info, but the real name of a stranger is still shown by the game and by other features of the mod: the name over a unit on the map and in battle, the dialogues of the game (`DramaTool` with the unit as speaker: its name in the title), the monthly log of the game and the Taoist log (`TaoistLogEvent`: every `log_*` text with a unit name, e.g. battles, bounties, clan, family), the dramas of the mod with a unit (`DramaHelper.OpenDrama1` with wunitLeft / wunitRight). To do: one helper (`NpcConcealEvent.NameOf`) for the texts the mod builds (log, dramas, messages); a Harmony postfix on the name of a map / battle unit (to find: the text of the unit's name above its model); the game's own dialogues and monthly log are written by the game (out of reach, or patched text by text). Test: an NPC not greeted, its name in a log line, a drama, on the map.
- **Hidden item info (ItemConceal, surveyed 2026-12-02, feasible; off by default: an S&M toggle like `NoNpcConceal`)**: every item is shown masked (name "???", no description / effects / value) until the player knows it. Hooks of the game: `UIPropInfo.UpdateUI` / `InitData` (the tooltip: `textName`, `textType`, `textGrade`, `ptextInfo`, `goEffectRoot`, `textSell` of `UIPropInfoBase`), `UIMartialPropInfo.UpdateUI` (technique books), `UIPropInfoHorse` / `UIPropInfoLotusSword` / `UIPropInfoSoulDevourSword` (special items), `UIIconPropItem.UpdateUI` (the icon of the bag / shops / rewards: dark picture, grade frame), the same postfix pattern as `NpcConcealPatches`; the tiers of the worn items of `NpcConceal.Worn` (kind / grade / full) reused. Known items: a set of item ids in the cache of the save (by id, not by `PropsData`: one copy known = all). Ways to know an item: use it once; appraise it (a bag option, spirit sense or spirit stones, chance by the item grade vs the realm); the crafts (alchemy knows the pills of its grade, refining the equipment, talisman art the talismans, geomancy the formation flags); items far below the realm known at once; buying it in a town market shows its kind and grade; grade 1 common items, quest / breakthrough / storyline items and the mod's own items always known. To decide: what the NPCs see (only the player's view is masked), the item names in the texts of dramas / logs / reward tips (the game writes the name into the text: masked only where the mod builds the text), the mod's own lists (RealMarket, auction, contribution exchange, estate) masked through one helper.

## Cultivation paths (decided 2026-11-20: body refining first, the rest later)

- **Body refining** (`BodyCulEvent`, done: realms, exp from hits / training / bath (treasures and herbs, doses),
  breakthrough by chance or by the body tribulation battle, tempering places (waterfall / lava / thunder pool encounters of the world map, then a seclusion),
  sects that teach it, S&M `NoBodyCultivation`, the training ground room, NPCs). NPCs use the tempering places and the
  tribulation; the body refining sects are chosen by their style every year.
- **Merit** (`MeritEvent`, done 2026-11-20: 6 levels + 3 of karma, essence, flat bonuses, encounters, NPC intimacy,
  lightning, karma bounty, gifts / revenge, town wars, town growth, the massacre of a town).
- **Artisan Dao** (`ArtisanEvent`, done 2026-11-20: the 6 crafts (herbs and ores gathered on the map); craft exp, 5 ranks by exam,
  masterpieces, furnace accidents, NPC crafters, a Saint's essence and the return to simplicity, NPC commissions,
  apprentices, market price of the title, a return-to-simplicity destiny a craft). A masterpiece used at a breakthrough of
  the game: dropped (2026-11-20).
- **Dao heart** (`DaoHeartEvent`) and **spirit sense** (`SpiritSenseEvent`), done 2026-11-20: mainly max SP / MP. Left: the
  game's own breakthrough chance from the Dao heart and a wider map view from the spirit sense (both need a Harmony patch).
- Feasibility of the paths below: `07-Paths-Feasibility.md` (merit first, then Artisan Dao, Dao heart, spirit sense).
- **Artisan Dao (luyện kỹ nghệ)**: the 6 crafts of the game as a path: crafting a masterpiece gives cultivation exp (a
  breakthrough by a masterpiece: dropped); craft titles (Apprentice -> Master -> Grandmaster) by a yearly exam in a
  city, with price bonuses at the market; named masterpieces (maker, fame) and NPC commissions (`MissionDeclareEvent` the
  other way round); furnace accidents above one's level; apprentices who craft for the player; a craft passed down to the
  heirs (`FamilyEvent.Inherit`).
- **Other paths**: spirit sense (map view, ambushes of hunters seen, heart demon resistance), Dao heart (up with kept
  promises and beaten heart demons, down with betrayal; breakthrough chance), merit (helping mortals, killing beasts that
  harm them; lowers the tribulation), beast taming, formations (protect the estate).
- A shared "Paths" frame (levels, exp sources, bottleneck, bonuses) and at most 1-2 side paths a character.

## Town estates, mortals and the clan (decided 2026-11-20, step by step with autotests)

- **B1 town mortals and plots**: done (`EstateEvent`, TG-63): town map with districts and roads, the town master's palace
  (5 levels, TG-64). To extend: NPCs buying houses too, selling / renting the house, the town master setting plot
  prices, a house upgrade taking months (building time) instead of at once.
- **District effects** (proposed 2026-11-20, to decide): market - a house there earns rent / shop income, more NPC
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
- Fixed 2026-11-19: the S&M sliders showed "(0P)" and did not count in the total: `ActionHelper.TracedFunc(null, def)`
  returned default(T) (false) instead of def (ModLib).
- `family-fund` is skipped when the character has no family; `taoist-log` when it has fewer than 5 entries.
- Battle pictures (NPCs joining, monster waves, trial of lightning) are not in TR-02: a staged battle (camera centred
  on the fight, `PlayerMask` off, a hand-picked moment) to add as TM-03.
- `promo_story_cold_sword`: the drama reads "Disciples of ? follow" (the `{S}` sect of line A not found when TS-01
  forces the opening, `StoryLine` place token `S`).

## Damage calculation window (DamageInfo, 2026-11-18)

- Seen in a battle by TB-17 (button under the damage multiplier, hotkey, pause, last hits, recent foes) and outside
  by TG-61. The autotest runner works with the game time: TB-17 lets the game run again after checking the pause
  (the window stays open), a runner step cannot wait while the game is paused.
- Fixed 2026-11-19: "Skill bonus (-)" (the name of a technique is in its martial info); monster pictures cut at the
  top (`MonsterOffsetY`, world units, found by an experiment).
- The example hit uses ATK as the base damage of a skill (the game's own skill formula is not reproduced) and the
  strongest basis of the attacker as the damage type. Sample monsters of TR-02 use the base numbers of their config
  x the player's grade, not a real battle.

## Storylines G-L

- Coded 2026-11-19 (lines, links, 12 languages, TS-07..TS-12). Simplified from the design, to extend later: the
  lightning trials of G5 / K are beast battles (not the `RealTrialEvent` dungeon), the heart demon's copy is a foe of
  the player's grade (not a copy of the player's looks and arts), the son of Mei Niang is a young NPC cast (not a
  child record born of her), Eternal Rival's "duel every 10 years" is a letter with exp, Guided is a one-time exp gift
  (no tribulation damage -30 %).

## Autotest: games side by side

* Game slots have their own game data folder (GuiGuBaHuang-ModLib/tools/SlotDataPath, 2026-11-18). Left: the save index read and written
  back once at the start of a slot game, before the plugin moves the paths (a native hook of the game's path code
  would remove it); the extra save folders left in a slot by interrupted character creations are not cleaned.


## Release CI, Nexus Mods and error reports (2026-11-19)

- **Manual install path**: the release notes say to copy `Mod_xxx` into `<game>\ModExportData\`.
  Not checked in the game yet: unsubscribe (or rename the Workshop folders), copy both zips' folders there, run
  `GuiGuBaHuang-ModLib/scripts/game/run-game.ps1 -UntilModLoaded -StopGame` and look for `加载模组：...ModExportData...` in the log.
- **Nexus Mods**: create the ModLib and Taoist pages and a first file on Nexus by hand, then run the VS Code task
  "Setup: Nexus Mods (CI)" (the CI only adds versions to an existing file). The game domain of Tale of Immortal on
  Nexus was not checked.

## Balance pass 6.3 (2026-11-26): open points

- High realms last long (accepted by the user on 2026-11-26: realms 9-10 stay as they are): TB-19 (two NPCs of a realm, real hits, guard cap 80 %) gives about 12 hits to kill at realms
  1-3, 30-50 at realms 5-8 and about 165 at realms 9-10 (a hit 0.6 % of the max HP; at realm 10 half the hits are the
  minimum damage). The guard cap is not the cause there: the basis defense and the HP of realms 9-10 are. To decide:
  lower the basis defense (`BASIS_ON_DEF`) or the HP growth of the high realms, then measure again with TB-19.
- TB-19 sees few hits between the two NPCs in 20 s (1-11): their AI also targets the player and the first opponent.
  More reliable numbers: a longer fight, or the player and the opponent out of the room.
- TG-91: the MP cost of the skills of the NPCs reads 0 (their `skillLeft` is empty out of a battle): the column
  "skill MP" of balance-*.csv is not measured.
