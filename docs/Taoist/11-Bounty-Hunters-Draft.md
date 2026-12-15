# Bounty hunters — design (approved 2026-12-11, coded in 6.6.2)

**Coded (6.6.2)**: every step of section 7. The reference is now [WantedEvent](Features/WantedEvent.md) (sections "Bounty
hunters" and "Parties, striking first, the hire, anonymous, intelligence"), [SpiritSenseEvent](Features/SpiritSenseEvent.md)
(the scan marks), `Helper/HunterRules.cs` and the lines HA-HH in `Storylines/`; where this design and those pages differ (e.g.
the hire fee: a quarter of the reward x (rank + 1)), the pages are right. Kept as the record of the design.

Asked on 2026-12-10/11: extend the bounties of [WantedEvent](Features/WantedEvent.md) (hunting parties, a fame of the
hunters, anonymous bounties, the target striking first, the intelligence on the bounties against the player, stale
information) with: (a) hunters closing in on the world map, seen by the spirit sense; (b) a hunter fame for the player
and the NPCs; (c) storylines around the hunter's life; (d) the spirit sense scan marking the suspicious ones, the stronger ones concealing themselves; (e) the troubles of a
hunter fame grown too high.

## 1. Before (6.6.1)

- One taker a bounty (`TryAccept` among the cultivators of its town); only the taker tracks (`Helper/Pursuit.cs`): each
  month 40 % to move 8 cells toward where the target was the month before; a spotted target is tailed where it is.
- The hunt: an NPC target - a battle by power; the player - an ambush (fight or pay 1.5 x the reward).
- The spirit sense senses an ambush with the chance of its level (slips away); its scan lists the cultivators around
  (names as known, the hostile ones), not the hunters.

## 2. Hunters on the map (a)

- **Closing in**: the step of a tracker grows with its fame - `TRACK_STEP` 8 cells + 2 a fame rank (16 for a Legend);
  a spotted target is tailed where it is - and so does its chance a month (40 % + 5 % a fame rank). Every hunter of a
  party tracks (below), each on its own roll, so a party closes in from several sides.
- **The trail goes cold**: a target that moves more than the step every month (travels) is never reached by a slow
  hunter; a seclusion / a sect's grounds keep the hunters waiting outside (today's rule).
- **Shown**: a hunter is an NPC of the world: it is really on the cell the trail put it (the map shows it when the
  player is near, as any NPC).

## 3. Hunter fame (b)

`HunterFame[unitId]` for the player and the NPCs (0..): + 10 x the target's grade for a bounty claimed (the player
claiming by its kill too; diminishing: section 5b), - 5 x grade for a hunt failed, a hunter killed loses it all. Ranks by fame: Novice (0),
Tracker (100), Hunter (300), Famed Hunter (800), Legend (2000): ranks 0-4.

- Higher ranks take the bigger bounties first (`TryAccept` sorted by fame), track faster (above), and ask more to be
  hired.
- **Hire a famous hunter** (bounty board, "Hire a hunter"): the top 10 hunters of the area (name, realm, rank, price:
  the reward x (1 + rank / 4)); hired, the bounty is taken by them at once.
- The player's rank: a line on the bounty board and in the player info; Famed Hunter and up: the towns post their
  bounties to the player first (a drama a year: "The board has a job for you").

## 4. Parties, anonymous bounties, striking first, intelligence (the approved table)

| Idea | Rules |
|---|---|
| Hunting party | a bounty of 5 x the least reward or more takes 2-4 takers; the reward is split by fame; an ambush of the player brings all the takers near it (`BattleEvent.NPCJoin`) |
| Anonymous bounty | a toggle of the post window, the fee x2; the poster's name hidden on the board, in the logs, the dramas; the family of a victim cannot pin it on anybody |
| The target strikes first | a target with spirit sense level 3+ or the intelligence "Who hunts me" knows its takers: a drama when one takes the bounty - strike first (a real battle with the hunter, on its cell), pay the hunter to drop it (the reward x 1.2), or ignore |
| Intelligence on the bounties against the player | a page of the information commission: every bounty on the player (town, reward, months left, the poster unless anonymous, the takers) |
| Stale information | a bought location is exact for 3 months; then "(seen N months ago)" and greyed; the step of a tracker that bought it falls back to 8 |

## 5. The spirit sense scan marks the suspicious ones (d)

The scan of [SpiritSenseEvent](Features/SpiritSenseEvent.md) (range 6 + 3 a level) also looks at **who comes for the
player**. Today a cultivator whose spirit sense or realm is not below the player's slips past the scan entirely
(`CanSense`); the scan now separates the ones it reads and the ones that **hide**:

- **Suspicion** of a unit (0..40): +20 a taker of a bounty on the player, +10 intimacy -100 or less, +10 a demonic
  cultivator of grade at least the player's, +10 it has been near the player (12 cells) 3 months in a row (a tail),
  -20 a friend (intimacy 200+). Only a unit with a suspicion above 0 can be marked.
- **Below the player** (sense and realm, `CanSense`): listed as today, and marked with
  `MarkChance = clamp(20 + 15 x sense level - 10 x grades above the player + suspicion, 5, 95)` %.
- **Stronger** (sense or realm not below): it **conceals itself** with
  `HideChance = clamp(50 + 20 x (its sense level - the player's) + 15 x grades above the player, 30, 95)` %.
  Hidden: nothing at all. Not hidden: a card "Unknown presence" (a black silhouette, the distance and direction, no name),
  marked with half the MarkChance. A strong hunter mostly slips past a weak sense; a sense at least as high as the hunter's
  always reads it (it is below, the first case).
- **Marked**: a red "Suspicious" stamp on the card; from sense level 3 the reason ("took the bounty of {town}", "follows
  you for 3 months"); the NPC info of a marked unit has the line too. A marked hunter cannot surprise the player: its
  ambush gets a third answer, slip away (the hunt lost for this month).
- The scan is still once a month; Sense Domain (level 4+): a hunter that enters the range during the month is sensed
  with the same chances (a drama "Someone is following you").
- The same rule for an NPC target (the target strikes first, section 4): its sense against the hunter's.

## 5b. When the hunter fame grows too high (e)

A famous hunter is known everywhere; the fame brings its own trouble (rules for the player and the NPCs alike):

| Trouble | Rule |
|---|---|
| **Conspicuous** | the targets know the famous faces: +5 % a rank of the hunter to sense its ambush (the player's spirit sense, `SenseAmbush`); an NPC target flees from a hunter of rank 3+ with 10 % x (rank - 2) a month (moves away 8 cells, the trail lost: the tracker starts again from where it last saw it) |
| **Blood debts** | a claimed kill leaves its kin (parents, children, spouse) hating the hunter (intimacy -200) and a blood debt; each year a kin posts a personal bounty on the hunter with 5 % x (rank + 1) when it can pay the minimum (the player too can become a target this way); a debt fades after 10 years |
| **Challengers** | from Famed Hunter (rank 3), 20 % a year a rival hunter (the most famous NPC below) challenges: NPC against NPC by power, the winner takes 10 % of the loser's fame; the player gets a drama: accept (a real duel, not to the death; win: +10 % of the rival's fame, lose: -10 % of your own) or decline (-5 % fame) |
| **Choosy** | a hunter of rank 2+ only takes a bounty worth MinReward x (1 + 0.5 x (rank - 1)) or more: the famous leave the small jobs to the novices |
| **Fading** | from rank 2, no bounty claimed for 2 years: -10 % fame a year |
| **Diminishing** | the fame of a kill: 10 x the target's grade / (1 + fame / 2000): a Legend climbs slowly, so a few hunters do not run away with the ranks |

## 6. Storylines around the hunter's life (c) - ideas to choose from

Each would be a line of 4-5 acts like T-X (`ModMain/Story/Lines/`), with its quest; the conditions read the fame,
the bounties and the scan.

| # | Line | Opens | Story | Endings |
|---|---|---|---|---|
| 1 | **The Old Hunter's Last Contract** | rank Hunter | a legendary hunter, half blind, needs a partner for one last bounty on a demon lord; the player learns the trade - tracking, bait, patience - and finds the bounty was posted by the old hunter's own son | Partner (a technique of tracking: the step +4), Betrayal, Retirement |
| 2 | **The Wrong Face** | a bounty claimed by the player | the "criminal" the player killed was innocent: the poster lied; the widow wants the truth; clear the dead's name (a real investigation: buy the poster's past from the informants), or bury it | Justice (the poster's bounty turns on them), Silence, Guilt (karma) |
| 3 | **Hunted Hunter** | rank Famed Hunter | a rival hunter guild puts a bounty on the player to remove the competition; their best three come one by one (each a duel with a gimmick: a poisoner, an archer from far, a disguise) | Guild Master, Truce, Lone Wolf |
| 4 | **The Child Who Pays in Copper** | a town with a bounty board | a child offers a handful of copper coins for the head of the bandit who burned the village; the reward is nothing, the bandit is a sect elder's son | Hero of the Village (merit, reputation), Paid in Copper (the coins kept as a story item), The Elder's Wrath (a sect hostile) |
| 5 | **The Bounty on My Companion** | the player's companion becomes a target | someone posts a bounty on the player's dao companion; protect them, hunt the poster, or find out why (the companion's past: they were a hunter once) | Together (the companion a hunter partner in battles), Past Buried, Lost |
| 6 | **The Price of a Name** | 3 anonymous bounties posted by the player | the informants sell the player's own secret: someone buys the names of the anonymous posters; blackmail, a chase of the informant | Silenced Informant, Bought Silence, Exposed (reputation lost) |
| 7 | **The Hunter's Apprentice** | rank Tracker, an NPC of grade 1-2 near | a young cultivator begs to learn; take them on hunts (the apprentice grows, fame shared); they go too far one day | Proud Master (a hunter NPC friend), Fallen Apprentice (a rival), Apprentice Buried |
| 8 | **Ghost on the Board** | the scan marks the same unknown hunter 3 times | a hunter nobody has seen takes every bounty on the player and never strikes - until the reason comes out (an old debt, a promise to someone dead, a test from a sect) | Guardian Shadow (an ally in ambushes), Debt Paid, The Last Hunt |

## 7. Order of the work (all done 2026-12-11, released in 6.6.2)

1. Fame (b) and the faster trail (a), the takers ranked - small, the base of the rest. **Done 2026-12-11** (with the troubles of 5b).
2. The scan marks (d) and "the target strikes first" - the two use the same "who hunts me" query. **Done 2026-12-11**.
3. Parties, the hire of a hunter, anonymous bounties, the intelligence page, stale information. **Done 2026-12-11** (the hire fee: a quarter of the reward x (rank + 1), paid to the hunter; the stale information is shown to the player, the NPC trackers do not buy locations; the Sense Domain drama of section 5 and "The board has a job for you" of section 3 - monthly, in a town where a bounty found no taker for a month, toggle ON/OFF, refusals and jobs not done cost fame: done the same day, with the direct commission from the NPC info, the team cases and the anonymous bounty paid in full).
4. The lines (c), as the lines T-X (scripts, then code, then TS-xx). **Done 2026-12-11**: the eight lines HA-HH
   (`scripts/content/storylines-hunters.py`, `Story/Lines/LineHA_*.cs`..`LineHH_*.cs`, tests TS-25..TS-32). The perks of
   the endings: HA Partner (a bought location fresh twice as long), HH Guardian Shadow (the ghost hunter joins the
   player's ambushes), HF Exposed (the player's anonymous bounties show its name); the opening counters
   `WantedEvent.AnonPosted` (HF) and `LastClaim` (HB).

Tests: TG-59 / TG-104 extended; new: the fame and the ranks, the scan marks (a hunter on the trail of the player
inside the range: marked with its chance), the party ambush.
