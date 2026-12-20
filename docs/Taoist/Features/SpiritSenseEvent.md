# SpiritSenseEvent

`3161035078/ModProject/ModCode/ModMain/Mod/SpiritSenseEvent.cs` - cache key `ModConst.SPIRIT_SENSE_EVENT` - group: World and NPCs

Spirit sense (thần thức): the reach of the mind, for the player and the NPCs. Mainly **max SP** (and max MP). Off with the
S&M switch `NoSpiritSense` (+500 points).

## Saved data

| Property | Type | Meaning |
|---|---|---|
| `Senses` | `Dictionary<unitId, SenseData>` | `Exp` (0-50,000), `Essence` (above the top), `LastScanMonth`, `Avoided` (ambushes avoided) |

## Levels and effects

| Level | Name | Exp | Max SP | Max MP | Ambush sensed | Heart demons |
|---|---|---|---|---|---|---|
| 0 | Dormant (Chưa khai mở) | 0 | - | - | - | x1 |
| 1 | Spirit Perception (Linh giác) | 200 | +4 % | +2 % | 20 % | x0.85 |
| 2 | Divine Thought (Thần niệm) | 1,000 | +8 % | +4 % | 40 % | x0.70 |
| 3 | Sense Beyond the Body (Thần thức ly thể) | 4,000 | +12 % | +6 % | 60 % | x0.55 |
| 4 | Sense Domain (Thần vực) | 15,000 | +16 % | +8 % | 80 % | x0.40 |
| 5 | Sense of Heaven (Thông thiên thần thức) | 50,000 | +20 % | +10 % | 90 % | x0.25 |

- Max MP / SP are shares of the base value (`UnitModifyEvent`); with the Dao heart they add up.
- **Essence** above the top: each 10,000 is a step of max SP +1 %.
- **Ambush sensed** (`SenseAmbush`, from `WantedEvent.Ambush`): a bounty hunter comes for the player; with the chance of
  the level the hunter is sensed and the player slips away (drama, Taoist log `log_sense_ambush`), no ambush.
- **Heart demons**: the monthly chance of the forced heart demon seclusion x the rate of the level (`SeclusionEvent.HeartDemonRate`).
- **Scan** (window button, once a month, +20 exp): range 6 + 3 a level; the cultivators around - only those below the
  player, spirit sense level and realm (`CanSense`; all when the hidden NPC info is off): the stronger ones slip past -, their
  names as the player knows them ([NpcConcealEvent](NpcConcealEvent.md): "Unknown cultivator" before a greeting), the hostile ones (intimacy
  -100 or less), the strongest one and its grade, the herbs and ores of the cells, and the nearest mine vein / herb valley
  ([ArtisanEvent](ArtisanEvent.md)) with its distance and direction.
- **Scan window** (`SpiritSenseEvent.Scan.cs`, `OpenScanWindow`, a big `UICustom1`): the summary line; up to 10
  cultivators around as cards (portrait by `PortraitHelper.Draw`, hostile first then by grade; the name is a button that
  opens the game's NPC info `UINPCInfo`; grade and attitude under it; "... and n more"); up to 4 places in reach (mine
  veins, herb valleys, towns; the nearest spot when none is in reach) with a picture (`ModImg/scan_mine.png`,
  `scan_herb.png`, `scan_town.png`, from the drama backgrounds of the game), area, distance and direction.
  `ScanResult.UnitList` / `Places` keep what the window shows (TG-85 checks them and opens an NPC from the window).
- The map view of the game cannot be widened: `playerViewRange` belongs to the effect of one skill, not to the map (a
  Harmony patch would be needed).

## Exp

Every month 2 + Talent / 20 (the player every month, NPCs on their [growth turn](SMGlobalConfigsEvent.md#growth-turns-growupspeed)); a seclusion 5 a month; a heart demon beaten +200; a scan +20.

## UI

"Spirit Sense" button on the cultivation screen (under "Dao Heart") -> window (`RankSheet`, 6.6.6: two columns): the rank
now (a bar of the exp to the next one, essence), the effects a line each, the battle stats, the scan button; the ranks
on the right (the rank now highlighted). Under the ranks: how it grows (the help, a line a sentence) and the last entries of its Taoist log; on the left the next rank (its line under the line of the rank now) and a bar to the next step of the essence. NPC info: "Spirit sense: Divine Thought" (Paths block of the Stats tab, seen at D >= +6: [NpcConcealEvent](NpcConcealEvent.md)).

## Suspicious ones (6.6.2)

The scan (`ScanMarks`) looks at the units in range with a suspicion for the player (`WantedEvent.SuspicionOf`, `HunterRules.Suspicion` 0..40: a taker of a bounty on the player +20, intimacy <= -100 +10, a demonic one as strong +10, a tail of 3+ months +10, a friend -20). A unit the sense reads is marked with `MarkChance` = 20 + 15 x level - 10 x grades above + suspicion (5..95). A unit it cannot read hides with `HideChance` = 50 + 20 x sense gap + 15 x grades above (30..95), else it is an "Unknown presence" card (dark, no name, distance and direction), marked with half the chance. The marks (`Marked`) last until the next scan: a red "Suspicious" stamp on the card and in the NPC info (the reason from level 3); a marked hunter cannot surprise the player ([WantedEvent](WantedEvent.md#bounty-hunters-wantedeventhunterscs-662)). The ambush warning gets +5 % a rank of a famous hunter.

## Hidden NPC info

[NpcConcealEvent](NpcConcealEvent.md): the level gives the perception (+0.5 a level) and the concealment of a unit; a backfire B3+ wounds the spirit sense (no scan, the window tells the months left; B4 / B5 cost 5 / 10 % of the exp); the ambush warning gets +10 % a point of the player's perception gap on the hunter (at most +50).

## Tests

TG-85 (autotest), TG-115 (the marks), `FormulaTests.Mind_Formulas`, `HunterRulesTests.Scan_Marks`.
