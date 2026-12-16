# ClanArtsEvent

`Mod/ClanArtsEvent.cs` (pure part `Helper/ClanArtsRules.cs`), 6.6.0: the arts of a clan (ClanEvent).

## Rules

- Six places in a pyramid 1 / 2 / 3 (the window: a band a row, who may learn it, the player's rows in gold; a place is the
  ring of the game of its grade, `Common/juezhaokuang_1..6`, with the battle icon of its art, `CommonSkillIcon`, else
  the icon of its book; an empty place the empty slot of the game, `Common/xinfakuang`; under it the name, kind and
  grade, the player's state and how many of the clan know it; on the left the clan: head, town, elders, members, the
  player's place, the arts set, how they spread):
  - row 1 (one place): learnt by the head only;
  - row 2 (two places): by the elders of the clan (ClanElderEvent) and the head;
  - row 3 (three places): by every member (ClanEvent.Members: the head's family, the kin of former heads) and the elders.
- An art is a technique of the head (martial type, base id, grade): learning it makes a book of it and studies it.
- The player head sets the places in the window (a click: its own techniques, or "Clear"); an NPC head sets its
  strongest techniques every year (with the arts already there: the best first, one per technique).
- Every year an NPC of the clan learns, at `LEARN_CHANCE` (10 %), an art of its rows stronger (grade, then level) than
  the technique of that type it uses, and uses it.
- A child of the clan grown up (16, `FamilyEvent.GrowUp`) learns the arts of its rows stronger than its own and uses
  them: its default techniques.
- The player (member or elder of a clan) learns an art of its rows in the window (a click, confirmed); the others are
  refused with a message.
- A succession (`ClanEvent.Transfer`) moves the arts to the new head.

## Where

"Clan Arts" button of the Clans window of a town (the player's clan: as head, member or elder). Texts `clanarts_*`,
`log_clanarts_*` (estate_localText).

## Saved data

`ClanArtsEvent.Arts`: head id -> 6 places (null: empty), cache of the save.

## Tests

Unit tests `ClanArtsTests` (rows, who may learn, stronger, arrange); autotest TG-113.
