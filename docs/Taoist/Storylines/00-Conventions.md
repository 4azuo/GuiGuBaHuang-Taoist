# NPC storylines — dialogue (approved 2026-11-16)

The dialogue of every step of the lines designed in `../06-Storylines-Draft.md` (same acts, names, time limits and
endings; the design rules are there). English only; once approved, the texts go to the other languages
(ch / tc / kr and the 8 locale languages, `GuiGuBaHuang-ModLib/Translate/ai_bridge.py`).

Conventions:
- `{p}` is the player's name; `{A}`, `{H}`... are the names of the cast NPCs (see 06, section 2).
- `▸` an option, `→` a result, *italics* narration.
- Every numbered step is one drama (sometimes followed by a battle); steps of an act may be months apart.
- An act opens when the previous one is done (checked monthly); a time limit (06) sends a late act to its fail branch.

Files: `A-Cold-Sword.md`, `B-Old-Huang-Debt.md`, `C-Exploding-Furnace.md`, `D-Sworn-Brothers.md`, `E-Herb-Garden.md`, `F-Red-Lotus.md`;
lines G-L (approved 2026-11-19, coded, tests TS-07..TS-12): `G-Hundred-Year-Wager.md`, `H-Roadside-Inn.md`,
`I-Sealed-Tomb.md`, `J-Cursed-Disciple.md`, `K-Thunder-Remnant.md`, `L-Heart-Demon.md`;
lines M-P of 6.0 (the new cultivation paths and the estates; coded, tests TS-13..TS-16): `M-Old-Tie-Forge.md`,
`N-House-Seven.md`, `O-Ashes-Of-Town.md`, `P-Sense-Voice.md`;
lines Q-R of 6.2 (only with Dao of Creation; coded, tests TS-17, TS-18): `Q-Nameless-Art.md`, `R-Last-Heir.md`;
line S (pills and potions; coded, test TS-19): `S-Medicine-King.md`.

A role whose death closes a line (`VitalRoles`, `OnRoleDead` → `Close`) is written in the Taoist log
(`log_story_lost`: the line and the name).

## Backgrounds

A narrated step (`Tell`) shows the drama background of its text key from `StoryLine.BACKGROUNDS` (a cave, a tomb,
bandits, a storm, a lake, a grave...; `xinjianhualuo1` for the keys not listed). Pick new ones in
`GuiGuBaHuang-ModLib/docs/GameAssets/index.html` (tab "Drama backgrounds").

## Bounties of the storylines (6.6.0)

`StoryLine.Bounty(s, poster, target, times)`: a personal bounty of an NPC in its town, 36 months, from its own purse: at most half of its spirit stones (`BOUNTY_SPEND`), the reward `times` x the least one lowered to what it can pay (`BountyTimes`), none when it cannot pay even the least one. Used by A (the ledger, Fallen), I (Looted), K (the reborn lied to), D (Three Sworn: the player's killer).
