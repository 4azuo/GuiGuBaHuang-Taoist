# NPC info concealment (draft, surveyed 2026-11-29)

Design of the hidden NPC info and of the concealment of the player (backlog: `05-Backlog.md`, "Ideas for later").
**Coded (6.4.0)**: [NpcConcealEvent](Features/NpcConcealEvent.md), every section but the line-by-line tooltips of the
worn items (no tooltip below I3 / D +6 instead) and the public events of the log at I2; the tuning
values are the constants of `Helper/NpcConceal.cs` and `NpcConcealEvent.Player.cs`, not `ConfBalance`; intimacy tiers
I1..I5 at -99 / 50 / 120 / 180 / 250 (the game has hearts, no levels); talismans bought in the talisman shop of a town (a stock a month) or drawn by a
talisman artisan (in a town or a sect, its rank a month), used from the Concealment window of the fate window; the talisman concealment is added after the cap
of the bonuses. The NPC window (`UINPCInfo`) and the NPC search list (`UINPCSearch`) show an NPC by four rules:

| Rule | Decides | Section |
|---|---|---|
| **dR** realm gap only | portrait, worn equipment | 3 |
| **D** perception gap (realm + spirit sense + insight + focus + energy + luck) | realm shown, numbers, Taoist path levels, backfire | 2, 5 |
| **I** intimacy (and public fame) | name, traits, hobbies, fates, relations, life log, heart | 4 |
| **Seen in battle** | skills | 6 |

Decided 2026-11-29: the numbers of the tables below are the starting values (tuned in `ConfBalance`); the
intimacy thresholds are matched to the game's levels when coding.

The bag and the money are never shown, except with a working God Eye. The heart of a person is never read by
perception, only told by intimacy.

## 1. Values

| Value | Formula (in phases; 1 big realm = 3 phases) |
|---|---|
| R (realm) | `(GetGradeLvl - 1) * 3 + GetPhaseLvl` (Qi Refining early = 1 ... realm 10 late = 30) |
| dR | R player - R NPC |
| Perception bonus | spirit sense +0.5 a level (`SpiritSenseEvent.Level`); insight (Talent) gap / 40 (at most +-1); Luck gap / 50 (at most +-1); SP (focus) under 30 % of max -1; Energy under 30 % of max -1 |
| Concealment bonus | NPC spirit sense +0.5 a level; Dao heart +0.5 a level (`DaoHeartEvent.Level`); inner trait Wicked / Selfish / Evil +1; concealment talisman (section 8) |
| D | dR + perception bonus - concealment bonus (the bonuses together at most +-4) |
| I | intimacy of the NPC toward the player (`relationData.GetIntim(player)`); thresholds are placeholders, to match the levels the game shows (I5 = the top level of the game) |
| Range | NPC within `SpiritSenseEvent.ScanRange` of the player: **close look** (a backfire is possible). Farther (rankings, sect lists, search far away): **hearsay**: D capped at +2, never a backfire |
| God Eye | the player owns the Haotian Eye (`GameAnimaWeapon.HootinEye`) and it is not broken / under repair: portrait, bag and money shown |

**Always the full view** (no concealment, no backfire): family (`FamilyEvent`), spouse, master / disciples, sworn
siblings, hired people (`HirePeopleEvent`), guardians of the player's towns (`MapBuildPropertyEvent`), dead units.

## 2. Perception (D): realm, numbers, Taoist paths

Numbers: 3 levels only: **hidden** "???", **first digit** (453 -> 4xx, 12,345 -> 1x,xxx), **exact**.

| D | Realm shown | Numbers (HP, MP, SP, attack, defense, speed, crit, ability points...) | Taoist paths (moved from the Heart tab, section 7) | Backfire (section 5) |
|---|---|---|---|---|
| >= +6 | realm + phase | exact | body refining, Qi, spirit sense, Dao heart: all | - |
| +3..+5 | realm + phase | first digit | body refining | - |
| -2..+2 | realm + phase | first digit | - | - |
| -5..-3 | big realm only | hidden | - | - |
| -8..-6 | "Unfathomable" | hidden | - | B1 |
| -11..-9 | "Unfathomable" | hidden | - | B2 |
| -14..-12 | "Unfathomable" | hidden | - | B3 |
| -17..-15 | "Unfathomable" | hidden | - | B4 |
| <= -18 | "Unfathomable" | hidden | - | B5 |

Public whatever D: artisan rank (a title), merit (reputation).

## 3. Portrait and worn equipment

| dR | Portrait (NPCInfo and NPCSearch) | Constitution aura (section 6b) | Worn equipment: what is worn |
|---|---|---|---|
| >= -5 | shown | shown | the kind of each item (generic icon of the kind: ring, mount, clothes, artifact of a weapon type) |
| -8..-6 | darkened (grey, 50 %) | hidden | hidden |
| <= -9 | black silhouette | hidden | hidden |
| God Eye | always shown | shown | (as the rows above) |

Worn equipment, item by item (when its kind is shown), the most realistic: one sees what someone carries, feels how
strong it is, but nobody tells the name of a treasure to strangers:

| Info of a worn item | Rule |
|---|---|
| Kind (generic icon, no picture of the item itself) | dR >= -5 |
| Grade (the colour of its spirit light) | D >= -2 |
| Stats (tooltip, 3 levels as the numbers) | D >= +6 exact, +3..+5 first digit, else hidden |
| Real icon and **name** | intimacy I3 or more, or the full-view units of section 1 |
| Refine level, special effects | intimacy I4, or D >= +6 |

The tooltips opened from NPCInfo (`PropInfo` / `ArtifactInfo`, already followed by `UIEvent`) are masked the same way
(name "Unknown ring / artifact...", hidden lines "???").

Bag and money: always masked (game mask `goPropMask` / `OpenPropsMask`), except with the God Eye (the game's
`UINPCInfoProp.GodEye` left as it is: it shows the items with their names, as the game does). The game actions of the
Items tab (steal, ask for, give, attack...) stay.

## 4. Intimacy (I)

| Tier | I (placeholder) | Name | Age / sex | Standing | Outer traits | Hobbies | Inner trait | Fates (born / acquired) | Family tree | Friends / enemies | Life log | Heart tab |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| I0 Enemy | <= -100 | greeted (*) | yes | yes | yes | - | - | - | - | - | with me | - |
| I1 Stranger | -99..49 | greeted (*) | sex, apparent age | - | - | - | - | - | - | - | with me | - |
| I2 Acquaintance | 50..149 | greeted (*) | yes | yes | first | - | - | - | spouse | - | with me + public events | - |
| I3 Familiar | 150..249 | greeted (*) | yes | yes | both | yes | - | acquired | + parents, children | - | last 5 years | - |
| I4 Friend | 250..399 | greeted (*) | yes | yes | both | yes | - | both | all | friends | last 20 years | - |
| I5 Confidant (top level) | >= 400 | greeted (*) | yes | yes | both | yes | yes | both | all | friends + enemies | all | yes |

(*) **Name**: never by looking, whatever I or D. Shown only once the player has **greeted** the NPC (talked to it
through the game's interaction menu, `UnitActionRoleChat`, or a dialogue / drama with it; saved `Known[npcId]`; at the
first load of an old save: the NPCs the player already has an intimacy with, `relationData.intimToUnit`), else
"Unknown cultivator" + sex. Public exceptions (the name is written somewhere): wanted poster (`WantedEvent`), rankings /
Heroes of the game, members of the player's sect, the full-view units of section 1. Limit: the game still writes the
names elsewhere (map, battle bars, dialogues): only NPCInfo and the NPC search list are masked.

## 5. Backfire (close look only)

| Level | D | Chance | HP | SP / MP | Lasting effect | NPC reaction (section 5b) |
|---|---|---|---|---|---|---|
| B0 - | >= -5 | - | - | - | - | - |
| B1 Noticed | -8..-6 | 20 % + 10 % a NPC sense level | - | - | - | x0.5 |
| B2 Sense jolt | -11..-9 | 40 % | -10 % of max | SP -20 % | - | x1 |
| B3 Sense wound | -14..-12 | 70 % | -20 % | SP -40 %, MP -20 % | "Wounded sense" 3 months: no spirit sense scan, perception bonus -1 | x1 |
| B4 Backlash | -17..-15 | 100 % | -35 % | SP -60 %, MP -40 % | "Wounded sense" 6 months + spirit sense exp -5 % | x1.5 |
| B5 Soul shock | <= -18 | 100 % | -60 % | SP -100 %, MP -60 % | "Wounded sense" 12 months + spirit sense exp -10 % | x2 |

- Luck lowers the chance (Luck / 5 points, at most -20); the spirit sense lowers HP / SP / MP losses (-10 % a level,
  at most -50 %). HP never under 1 (S&M option to allow death). **No limit**: every close look rolls again (decided
  2026-11-29: a player who keeps peeking bears it), no ban.
- The window closes, a drama tells it (`npcinfo_backfire_bN`), a Taoist log line.
- The NPC knows only from B1 on and only when the roll hits; a missed roll is a free look.

### 5b. Reaction of a NPC that noticed (base x the multiplier of the level)

| Inner trait | Intimacy / hatred | Then |
|---|---|---|
| Selfless, Upstanding, Kind | intimacy -5 | a remark in the drama |
| Middle Way | hatred +50 | - |
| Wicked, Selfish | hatred +120 | 20 % to come and duel when nearby |
| Evil | hatred +200 | 40 % to attack at once when nearby, else may post a bounty / become a stalker (section 9) |

Outer traits: Vengeful x1.5, Carefree x0.5, Glory Hound / Power-hungry duel chance x2, Protective / Family Oriented:
its family hates the player +20.

## 6. Skills: seen in battle

- A skill is known when the player saw it **cast** (`OnBattleUnitUseSkill`) by that NPC in a battle the player is in
  (as enemy or ally), and the NPC was at most 1 big realm above the player (R NPC - R player <= 3: faster than that
  cannot be followed). Saved: `Seen[npcId] = { soleIDs }`.
- The tab shows only the known skills the NPC still has; a skill learned later is unknown: **no icon, no name, no
  tooltip**, the slot looks empty. A passive (heart method / ability) is never cast: unknown.
- Always every skill: master, disciples, family, intimacy at the top level (I5), the full-view units of section 1.
- No skill known: the Skills tab is off.

## 6b. Constitutions (ConstitutionEvent)

Today a constitution shows on NPCInfo as a destiny of the fates list (luck `420301001..420307010`, one a tier, name =
tier name). They are bodies, not secrets: taken out of the intimacy rule of the fates (section 4) and shown by their own
rule. Two kinds:

| Kind | Constitutions | Why |
|---|---|---|
| Outward (seen on the body) | Vajra Body, Dragon Blood Body, Thunder Body | golden skin, scales / blood aura, sparks |
| Inward (in the bones, blood, meridians) | Sword Bone, Pill Body, Venom Body, Innate Spirit Body | nothing on the surface |

Tier shown in 4 levels like the numbers: hidden, **band** (low 1-3 / middle 4-6 / high 7-9 / peak 10, the bands of the
realm cap `PillBodyEvent.TierCap`), exact tier name.

| Source | Outward | Inward |
|---|---|---|
| dR <= -6 (realm too far above: its true form is not seen) | hidden, whatever D | hidden, whatever D |
| D >= +6 | type + exact tier | type + exact tier |
| D +3..+5 | type + band | type, no tier |
| D -2..+2 | type, no tier | hidden |
| D -5..-3 | one line "a special body (???)" if it has any, no type | same line |
| D <= -6 | hidden | hidden |
| Seen in battle (rule of section 6: NPC at most 1 big realm above) | type known for ever (tier by D) | type known when it showed: Sword Bone (sword arts cast), Venom Body (poison arts), Pill Body (potions used in the battle, `OnBattleUnitUseProp`); Innate Spirit Body never shows |
| Intimacy I4 | types of all | types of all |
| Intimacy I5 / full view | type + exact tier of all | type + exact tier of all |

The best source wins. A hidden constitution is removed from the list (no icon, no line), so the number of fates does
not tell it. The innate ones (born with it) follow the same rule.

The dR line is first: perception and battle cannot see the true form of someone 2 big realms above; intimacy and the
full view still tell it.

### Aura of the outward constitutions (feasible)

The outward ones are also **drawn**, only when their type is shown and the portrait is clear (dR >= -5):

| Constitution | Aura | Where |
|---|---|---|
| Vajra Body | golden glow, golden skin tint | NPCInfo portrait, NPC search item, battle |
| Dragon Blood Body | red / gold dragon-blood haze, scale glint | same |
| Thunder Body | purple sparks crackling | same |

Strength by the tier band shown (low: faint, peak: strong); no band shown: faint. Technique:

- **Portrait (NPCInfo, search list)**: UI overlay on `rimgUnit` (a tinted glow image + a looping sprite / particle
  under the same canvas), no game patch. The portrait is a render texture: a tint of the `RawImage` gives the golden
  skin, the haze and sparks are drawn around it.
- **Battle**: a looping game effect on the unit (`cunit.AddEffect`, as `BattleManashieldEvent` does), picked in the
  effect galleries of ModLib (`docs/Effects/Unit`: e.g. `jinwei_guang` / `bati` golden, `longzong_longwei_buff`
  dragon, `xunlei_dian` / `leiyong` thunder: to choose in the effect viewer). Seen by the player when the rule above
  shows the type (for the player's own body: always).
- **World map**: not in the first step (the map units are sprites of the game; to check later).

### Greedy eyes on constitutions (decided: done)

An Evil / Wicked NPC **at least 2 big realms above the player** (R NPC - R player >= 6) **and** seeing through him
(H >= +6, section 9) that sees a tier 7+ of the player's Dragon Blood / Pill Body / Innate Spirit Body / Vajra Body may
become a stalker for it (reason `Constitution`: blood, pill marrow, spirit root, golden bones), at most once a year a
NPC, base 10 % a year when close. A concealment talisman or a strong spirit sense of the player (H < +6) stops it.

## 7. Tabs of NPCInfo

| Tab | Content | Rule |
|---|---|---|
| Left panel (`uiUnitInfo`) | portrait, name, appellation, standing, intimacy hearts, game buttons | portrait dR / God Eye; name by greeting, standing I; intimacy hearts always (the player's own feeling); **new action bar** (section 7b) |
| 1 Stats (`uiProperty`) | numbers `goItem1..8`, traits, hobbies, fates; **new "Paths" block** (Taoist path levels moved from the Heart tab) | numbers and paths D (section 2), constitutions in the fates section 6b, the rest I |
| 2 Skills (`uiSkill`) | abilities, martial arts, step, ultimate | seen in battle (section 6) |
| 3 Items (`uiProp`) | worn equipment, bag, money | worn items section 3 (kind dR, grade / stats D, name I3), bag / money God Eye only |
| 4 Log (`uiLog`) | life log | I (period); I0-I1: "with me" forced on |
| 5 Family (`uiRelation1`) | family tree | I |
| 6 Relations (`uiRelation2`) | friends / enemies | I |
| 7 Taoist Mind (`uiHeart`) | the game's Dao heart (empty / seed / complete, effects, fate feature) | I5 or full view only, never by perception |

A tab with nothing to show is off (`tglTitleN`, as `RealMarketEvent3` does for the market); a hidden text shows "???"
in grey.

### 7a. What hiding the Taoist Mind tab touches (survey)

| Owner | On the tab now | Change |
|---|---|---|
| Game | the NPC's Dao heart, view only (`btnAddSeed`: to check it is not shown for NPCs) | nothing lost |
| `QiCulEvent` | Qi + bonuses, **"Transfer Qi" for every NPC with Qi**, "Receive from master" once a year | buttons to the action bar (same conditions), Qi text to the Paths block |
| `BodyCulEvent`, `SpiritSenseEvent`, `DaoHeartEvent` | level texts | Paths block (D) |
| `ArtisanEvent`, `MeritEvent` | rank / merit texts | Paths block (public) |
| Autotests | TG43 reads the Qi texts in `uiHeart` and clicks "Transfer Qi"; TG85 opens NPCInfo | TG43 to the new places |

### 7b. Action bar (left panel, always shown)

Today in the Stats tab (`uiProperty.textAddLuckTitle`) or the Taoist Mind tab, which can be masked. Moved under the
game's buttons (`uiUnitInfo.goButton1..3`), buttons 100 x 40, the cost line under each:

| Button | Event |
|---|---|
| Hire / Team up, Dismiss (+ cost, reputation) | `HirePeopleEvent` |
| Hire guardian, Dismiss (+ cost, town) | `MapBuildPropertyEvent` |
| Post a bounty (+ bounty info, cancel) | `WantedEvent` |
| Transfer Qi / Receive from master | `QiCulEvent` |

## 8. Concealment talismans (new items)

Survey of the game: no talisman or item hides the player on the world map. What exists: invisibility in battle
(movement skills, artifact spirits), the system feature **"Hidden"** (`RoleCreateFeature` 115 / 8805552, effect
`hide`: "can't be targeted by others", NPCs cannot pick the unit for an interaction; used by the game for special
units and states), and the Haotian Eye (sees, not hides). So the talismans are Taoist items (ItemProps config,
`Symbol` artisans can craft them, sold by talisman shops), each giving a Taoist luck for its duration:

| Talisman | Grade | Duration | Concealment bonus | Stalkers | Hunters (bounty, clan) | NPC peeks on the player | Broken by |
|---|---|---|---|---|---|---|---|
| Breath-Hiding Talisman | 2-4 | 1 / 3 / 6 months | +3 | lose track 30 % a month | find chance x0.5 | +3 for the NPC to beat | a battle the player starts |
| Track-Erasing Talisman | 4-6 | 3 / 6 / 12 months | +6 | lose track 70 % a month, cannot come near | x0.2 | +6 | any battle |
| Heaven-Veiling Talisman | 7-9 | 6 / 12 months | +9 | lose track at once | x0 (none come) | sees nothing | any battle, a backfire |
| Realm-Masking Talisman | 3-6 | 6 months | - | - | - | shows the player 1 big realm lower (bait) or higher (deterrent), player's choice | a battle |

Decided (2026-11-29): the Heaven-Veiling Talisman also gives the game's "Hidden" feature (`RoleCreateFeature` 115: no
NPC interaction at all with the player, friends included) for its duration; side effects on towns, sects and
storylines to check in the autotest of the talismans.

## 9. Concealment against the hostile features

The player has a concealment C (realm + spirit sense + Dao heart + talisman); a hostile NPC its perception P. Gap
**H = P NPC - C player** (same scale as D):

| H | Find factor |
|---|---|
| >= +6 | x1.5 (sees through the player) |
| +3..+5 | x1.2 |
| -2..+2 | x1 |
| -5..-3 | x0.5 |
| -8..-6 | x0.2 |
| <= -9 | x0 (cannot find the player) |

| Feature | Today | With concealment |
|---|---|---|
| Stalkers (`BattleAfterEvent`) | 30 % of the strong ill-intentioned NPCs around follow after a valuable drop; every month moved within 4 cells | start chance x find factor (they must have seen the drop); every month a "keep track" roll: lose track `(1 - find factor) x 50 %` + talisman, then removed from the list (log "lost the stalker") |
| Bounty hunters (`WantedEvent`) | 15 % a month x reward factor; the hunter is moved to the player | hunt chance x find factor; the spirit sense ambush warning (`SenseAmbush`) gets +10 % a point of the player's perception over the hunter's concealment |
| Deserter hunt (`ClanElderEvent`) | `HuntChance` a month | x find factor |
| NPCs joining the player's battles (`BattleEvent`) | enemies around may join | hostile ones: join chance x find factor |
| Market traces (`RealMarketEvent3`) | stalked rate after a deal | x find factor |
| New: greedy eyes (decided: done) | - | an Evil / Wicked NPC at least 2 big realms above the player (R NPC - R player >= 6) with H >= +6, close to the player, may see the bag or a high constitution (section 6b) and become a stalker without a battle drop (rare, once a year a NPC) |
| Backfire (section 5) | - | an Evil NPC that noticed: chance to post a bounty (if town master) or to stalk |

The higher the realm, the harder to be found by weaker NPCs; a strong hunter with a strong spirit sense still finds a
weak hidden player.

## 10. NPC search list (`UINPCSearch`)

Items `UINPCUnitInfoItem`: portrait `rimgUnit` by dR (darkened / silhouette: `RawImage.color`, God Eye shows it), name
`textName` by greeting (section 4), grade icon `imgGrade` hidden from D <= -6, fate icon `imgFateIcon` by I3. The items are filled late
(`corUpdateUnit`, `UpdateRimgUnit`): mask them after the game, each frame while the list is open or with a Harmony
postfix on `UINPCUnitInfoItem.UpdateUI` / `UpdateRimgUnit` (Harmony is used in Dao of Creation:
`SkillForgePatches.cs`). The wanted list of `WantedEvent` uses this window: names public (posters), portraits by dR.
Other lists with the same item (`UIPlayerReviveNpc`, `UISeekPropsUnitSelect`, `UITaoistHeartSelect`) unchanged.

## 11. Technique and risks

- New event `NpcConcealEvent` (saved: seen skills, last peek month by NPC, wounded sense, talisman state), helper
  `NpcConceal` (dR, D, I, H, range, full view) used by the events that add texts to NPCInfo and by the hostile
  features of section 9. `OnOpenUIEnd` of NPCInfo after the other events.
- The game rewrites the texts in `UpdateUI`: re-mask with `UICover.IsAutoUpdate` (or postfixes on
  `UINPCInfoProperty.UpdateUI` / `UINPCInfoSkill.UpdateUI`). Skill slots: find the item of each skill under
  `goSkillRoot` / `goStepRoot` / `goUltimateRoot` / `goAbilityRoot` (to check: the item carries the skill data).
- Off with S&M `NoNpcConceal`; thresholds, damages, factors in `ConfBalance`.
- Not masked: the market (`RealMarketEvent3`) and the hire list (`isShowHirePeopleUI`), which open NPCInfo for their
  own use.
- Autotests opening NPCInfo (TG39, TG43, TG44, TG46, TG59, TG85, TR04, `TR_PromoShots`) need the full view (test
  flag); new autotests: tiers, backfire, seen skills, search list, talismans, find factor.
