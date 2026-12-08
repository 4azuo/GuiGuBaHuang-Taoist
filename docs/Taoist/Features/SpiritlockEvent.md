# SpiritlockEvent

`3161035078/ModProject/ModCode/ModMain/Mod/SpiritlockEvent.cs` - cache key `ModConst.SPIRITLOCK_EVENT` - group: Battle

Balance change for the spiritlock circle fight.

## Saved data

None.

## Flow

| Hook | What happens |
|---|---|
| `OnBattleUnitInto` | Monsters only (`UnitDataMonst`). Venerable tortoises (`unitAttrItem.id` 12005-12011): move speed 0, direction locked (`move.isLockDire`). Their stats: only in [MonstStrongerEvent](MonstStrongerEvent.md) (`Tortoise`: the mean of the monsters of the battle x the shares; the defense / 2 and max HP x 2 of 6.5, `TORTOISE_HP_RATIO`, removed). Spiritlock circle (12012): move speed 0. |

## Notes

Move speed 0 alone does not stop a tortoise from turning.

## Tests

TB-05, TM-24.
