# CustomDestinyEvent

`3161035078/ModProject/ModCode/ModMain/Mod/CustomDestinyEvent.cs` - cache key `ModConst.CUSTOM_DESTINY_EVENT` (Global, works everywhere) - group: UI

Character creation: any number of born destinies chosen by the player, on top of the 3 rolled by the game (still required), paid by the S&M score (P) of the new save.

## Saved data

None: `Picked` is in memory only, cleared when the creation screen opens and after the new game's first map. The destinies are saved by the game (`propertyData.bornLuck`), the score in [SMLocalConfigsEvent](SMLocalConfigsEvent.md).

## Penalty

`Penalty(level) = 500 + 500 x quality` (1 white = 1,000 .. 6 red = 3,500; until 2026-12-05 2,000 + 1,000 x quality), each. A destiny also rolled by the game is not given twice and not paid.

## Flow

| Hook | What happens |
|---|---|
| `OnOpenUIEnd(CreatePlayer)` | button (`newgame010`, with the count and cost once chosen); the first click tells about the score (Yes / No) |
| window (`Picker`) | `roleCreateFeature` of `type == 1`, best quality first then by name; filters: name, description, quality; the chosen ones in the right column (click: removed); the score before / after in red. OK keeps the choice, Cancel drops it |
| `OnLoadNewGame` | in the first month only: `Apply` - born luck added, effects created (`CreateLuck` + `NewCreateLuck`), `Configs.Score` lowered, Taoist log. Runs before the start bonus of [SMScoreEvent](SMScoreEvent.md) |

## Tests

TT-10, TG-99, unit tests `CustomDestinyTests`.

## Window (6.6.0)

The button under the rolled destinies of the Stats tab. Two panels: every destiny (warm paper; one scrolled list, ModLib `UIItemScroll`, no pages; name by quality, its description, the chosen ones marked in gold) and the chosen ones (jade; a scrolled list, a click takes one off) with the whole description of the destiny clicked last under it. TT-10 (scroll, focus).
