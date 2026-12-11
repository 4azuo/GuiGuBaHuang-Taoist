# Married life — scenes (6.6.2)

The scenes of married life of `FamilyEvent` (`Mod/FamilyEvent.MarriedLife.cs`, nodes `Mod/FamilyEvent.LifeScripts.cs`;
texts `family_life_<node>` / `_o<n>` in `features_localText.json`). One scene every few months with a living NPC dao
companion (6 % a month, 4 months apart at least, never the same twice in a row). Generated with the node table and
the texts by `scripts/content/married-life-scenes.py` (edit the script, not this page); the 8 locale languages from
`ai_bridge.py`.

Conventions: `{0}` the companion, `{1}` the rival, `{2}` the exp; `▸` an option, `→` the next node; an end shows its
effects (intimacy both ways, mood of the player, lifespan of the companion in months, exp + fatigue for both, the
rival -30, a night); `[stones]` an option paying the stones of the scene (no money: the `else` node), `[trust]` the
jealous companion believes with 40 + intimacy / 10 % (20..90; failed: the `else` node), `[pregnant]` the node when one
of the two is pregnant (no night).

## Meal (joy)

**`meal`** {0} sets a steaming pot on the table and wipes their hands on a sleeve. "Spirit-herb stew! Well... the herbs were spirit herbs. What happened after is between me and the stove."

- ▸ Taste it bravely → `meal_taste`
- ▸ "Why is the stove smoking?" → `meal_smoke`
- ▸ "I already ate at the inn." → `meal_end_inn`

**`meal_taste`** It is... crunchy. Stew should not be crunchy. {0} watches you chew with shining, hopeful eyes.

- ▸ "Delicious! Tastes like home." → `meal_end_home`
- ▸ "Honestly? It's... interesting." → `meal_honest`

**`meal_honest`** {0} narrows their eyes. "Interesting. Like a poison you have never met before?"

- ▸ "Like a treasure I've never met before!" → `meal_end_treasure`
- ▸ "...Like a poison, yes." → `meal_end_poison`

**`meal_smoke`** {0} spins around. "The rice!" Together you rescue what can be rescued: half a pot of rice and most of your eyebrows.

- ▸ Laugh and cook together → `meal_end_together`
- ▸ Buy noodles from the inn → `meal_end_noodles`

**`meal_end_inn`** *(end: intimacy -10)* {0} stares at you. Then at the pot. Then at you. "The inn." You eat a second dinner, in complete silence.

**`meal_end_home`** *(end: intimacy +15, mood +10)* {0} beams so brightly you almost forget the crunch. "Then I'll make it every day!" You fear for your teeth, and smile anyway.

**`meal_end_treasure`** *(end: intimacy +10, mood +5)* {0} snorts with laughter. "Smooth talker. Eat, then, treasure hunter." You finish the bowl. Every crunchy bit.

**`meal_end_poison`** *(end: intimacy +5, mood +10)* Silence. Then {0} tastes it, chokes, and bursts out laughing. "Heavens, it IS poison!" Dinner is bread and laughter.

**`meal_end_together`** *(end: intimacy +15, mood +10)* You cook side by side, elbows bumping, flour everywhere. The meal is late, simple, and the best you have had in months.

**`meal_end_noodles`** *(end: intimacy +5)* You eat inn noodles on the doorstep. {0} steals the egg from your bowl without a word. Fair enough.

## Quarrel (anger)

**`quarrel`** {0} is sweeping the yard very loudly. Very, very loudly. When you say hello, the broom answers for them.

- ▸ "Did I... do something?" → `quarrel_what`
- ▸ Slip into the cultivation room → `quarrel_hide`

**`quarrel_what`** "Do something? You did NOTHING. Three months. Not one letter. I talked to the chickens more than to you."

- ▸ Apologize sincerely → `quarrel_sorry`
- ▸ "The chickens are good listeners, though." → `quarrel_chickens`
- ▸ Pull out a gift ({0} spirit stones) → `quarrel_end_gift` [stones; else `quarrel_end_empty`]

**`quarrel_hide`** A moment later the door slides open. {0} sets down a cup of tea, says "Enjoy your SOLITUDE", and slides it shut. The tea is cold. On purpose.

- ▸ Go out and apologize → `quarrel_sorry`
- ▸ Drink the cold tea and keep cultivating → `quarrel_end_cold`

**`quarrel_sorry`** You gently take the broom from {0}'s hands. "I'm sorry. I should have written. I missed you every day." {0} sniffs. "...Every day?"

- ▸ "Every single day." → `quarrel_end_everyday`
- ▸ "Well... most days." → `quarrel_end_most`

**`quarrel_chickens`** {0} stares at you. Then the broom hits you, gently but very precisely, three times.

- ▸ Surrender and hug {0} → `quarrel_end_hug`
- ▸ Run → `quarrel_end_run`

**`quarrel_end_gift`** *(end: intimacy +20)* {0} takes the gift with a loud "hmph". Then turns it over twice, and a smile slips out despite every effort.

**`quarrel_end_empty`** *(end: intimacy -10)* You reach into your pouch with great confidence. It is empty. {0} watches your hand come out with nothing, and sweeps even louder.

**`quarrel_end_cold`** *(end: intimacy -20)* You cultivate. The tea is cold. Dinner is cold. The bed, tonight, is also cold.

**`quarrel_end_everyday`** *(end: intimacy +20)* {0} hits your chest, not very hard, then leans into it. "Next time, write. Even one line. Even 'still alive'."

**`quarrel_end_most`** *(end: intimacy +10, mood +5)* {0} groans and laughs at the same time. "Most days. Wonderful. I'll take it, you idiot."

**`quarrel_end_hug`** *(end: intimacy +10)* You hug a person and a broom at the same time. After a while, only the broom is still angry.

**`quarrel_end_run`** *(end: intimacy -15, mood +5)* You run. {0} chases you twice around the yard. The neighbours applaud. You sleep in the woodshed.

## Jealousy (a lover of the player, or an NPC of the other sex with the player's intimacy 100+)

**`jealous`** {0} is polishing a sword. {0} does not use a sword. "So," comes the question, without a glance up, "who is {1}?"

- ▸ "A friend. Just a friend." → `jealous_friend`
- ▸ "Are you... jealous?" → `jealous_jealous`
- ▸ "None of your business." → `jealous_end_cold`

**`jealous_friend`** "A friend." The polishing gets faster. "A friend you laugh with at the teahouse. I heard. Everyone heard."

- ▸ Explain everything honestly → `jealous_end_trust` [trust; else `jealous_end_doubt`]
- ▸ Swear to keep away from {1} → `jealous_end_swear`

**`jealous_jealous`** "Jealous? Me?" The sword squeaks. "I am a cultivator of a calm heart." The sword squeaks again, louder.

- ▸ "You're cute when you're jealous." → `jealous_end_cute`
- ▸ Explain honestly → `jealous_end_trust` [trust; else `jealous_end_doubt`]

**`jealous_end_trust`** *(end: intimacy +10)* {0} listens to the end, puts the sword down, and sighs. "Fine. I believe you. But next time you go to the teahouse, I'm coming too."

**`jealous_end_doubt`** *(end: intimacy -20)* {0} doesn't believe a word. The sword gets polished all night. You can hear it from the bedroom.

**`jealous_end_swear`** *(end: intimacy +25, rival -30 both ways)* You swear to keep away from {1}. {0} puts the sword down and clings to your arm all evening. {1} will hear of it, and will not be pleased.

**`jealous_end_cute`** *(end: intimacy +15, mood +10)* {0} turns red to the ears and threatens you with the sword. It is the cutest threat you have ever received.

**`jealous_end_cold`** *(end: intimacy -30)* {0}'s eyes redden. "Then I am none of yours either." The door closes softly. That is worse than a slam.

## Illness (worry)

**`ill`** {0} sneezes, and a tiny bolt of lightning shoots out of their nose. A qi backlash: fever, chills and, apparently, sparks.

- ▸ Put {0} to bed and stay → `ill_bed`
- ▸ Buy the best medicine ({0} spirit stones) → `ill_end_medicine` [stones; else `ill_end_nomoney`]
- ▸ "You'll be fine, I have to cultivate." → `ill_end_alone`

**`ill_bed`** "I'm fine," says {0}, from under three blankets. "Go cultivate." Then, quieter: "...Stay a little?"

- ▸ Make congee for {0} → `ill_congee`
- ▸ Tell the story of how you met → `ill_end_story`

**`ill_congee`** Your congee is... thick. Very thick. The spoon stands up on its own. {0} looks at it with deep respect.

- ▸ "It's medicinal thickness." → `ill_end_thick`
- ▸ Feed them spoon by spoon → `ill_end_feed`

**`ill_end_medicine`** *(end: intimacy +10)* The medicine works fast. By evening {0} is sitting up, sparkless, and complaining that you overpaid. You did.

**`ill_end_nomoney`** *(end: intimacy -5)* The apothecary laughs at your purse. You come back with a bag of free herbs and a lecture. {0} recovers slowly, a little hurt.

**`ill_end_alone`** *(end: intimacy -20, lifespan -12 months)* {0} recovers alone. The illness took a year of life, and some warmth from the way {0} looks at you.

**`ill_end_story`** *(end: intimacy +20)* You tell how you met: badly, with sound effects. {0} corrects every detail and falls asleep smiling in the middle of the third correction.

**`ill_end_thick`** *(end: intimacy +20, mood +5)* {0} laughs until they cough, eats every bite, and the fever breaks the next morning. Medicinal thickness, indeed.

**`ill_end_feed`** *(end: intimacy +25)* You blow on every spoonful. {0} pretends to complain and opens their mouth every single time. The fever breaks the next morning.

## Anniversary (tenderness)

**`anniv`** You come home to candles everywhere and {0} in their best robes. "Do you know what day it is?" There is danger in that smile.

- ▸ "Of course! Our anniversary." → `anniv_yes`
- ▸ "...Tuesday?" → `anniv_tuesday`

**`anniv_yes`** {0}'s smile becomes a real one. "Right answer. And? Where is my present?"

- ▸ A feast in town ({0} spirit stones) → `anniv_end_feast` [stones; else `anniv_end_stroll`]
- ▸ A flower picked on the way home → `anniv_end_flower`
- ▸ "I am the present." → `anniv_end_me`

**`anniv_tuesday`** The candles flicker. {0}'s eye twitches. "Tuesday."

- ▸ "...Tuesday, our anniversary! Got you!" → `anniv_end_save`
- ▸ Kneel and beg forgiveness → `anniv_end_kneel`

**`anniv_end_feast`** *(end: intimacy +25, mood +15)* A feast, lanterns, a musician who only knows two songs. {0} sings along to both, badly, and will remember this night for years.

**`anniv_end_stroll`** *(end: intimacy +10, mood +5)* Your purse disagrees with the feast. You stroll the lantern-lit streets instead, sharing one roasted sweet potato. {0} says it is better than a feast. Almost.

**`anniv_end_flower`** *(end: intimacy +10)* It is a slightly squashed flower. {0} tucks it behind their ear anyway and refuses to take it off for the rest of the night.

**`anniv_end_me`** *(end: intimacy +15, mood +10)* {0} looks you up and down, very slowly. "...Acceptable. Barely." Then {0} pulls you in by the collar.

**`anniv_end_save`** *(end: intimacy +0, mood +5)* {0} almost believes you. Almost. "Nice save. You're still sleeping on the cold side of the bed."

**`anniv_end_kneel`** *(end: intimacy -20)* You kneel. {0} blows out the candles one by one, slowly, staring at you. Next year you will remember. You will remember forever.

## Dual cultivation

**`dual`** {0} sits cross-legged on the bed and pats the spot in front of them. "Dual cultivation tonight. Qi only! ...Mostly qi."

- ▸ Sit down → `dual_sit`
- ▸ Decline politely → `dual_end_no`

**`dual_sit`** Palm to palm, your qi meets that of {0}, warm and steady. Then, in the deepest silence of the meditation, {0}'s stomach growls.

- ▸ Stay focused → `dual_end_focus`
- ▸ Burst out laughing → `dual_end_laugh`

**`dual_end_no`** *(end: intimacy -5)* {0} sighs dramatically and falls back onto the pillows. "Fine. I'll cultivate with the cat."

**`dual_end_focus`** *(end: intimacy +10, exp 200 x grade each, fatigue +1 each)* You hold back the laughter and guide the qi until dawn. You gain {2} exp; {0} grows stronger too. Both of you are exhausted, and both of you are smiling.

**`dual_end_laugh`** *(end: intimacy +15, mood +10, exp 200 x grade each, fatigue +1 each)* The qi scatters as you both collapse laughing. You start over three times. By dawn you have gained {2} exp anyway, and a case of hiccups each.

## Stars (romance)

**`stars`** {0} drags you up onto the roof with a blanket and two cups of wine. "Look, the stars are out. Be romantic."

- ▸ Name a star after {0} → `stars_name`
- ▸ Point out that the roof is leaking → `stars_roof`
- ▸ Go back to cultivate → `stars_end_leave`

**`stars_name`** "That one," you say, pointing. "I name it after you." {0} squints. "That's a lantern on the next roof."

- ▸ "A very bright lantern. Like you." → `stars_end_lantern`
- ▸ Kiss {0} instead of answering → `stars_end_night` [pregnant: `stars_end_kiss`]

**`stars_roof`** {0} looks at you for a long time. "I bring you wine under the stars, and you talk about the roof."

- ▸ "...I'll fix it tomorrow. For us." → `stars_end_tomorrow`
- ▸ Fix the roof right now → `stars_end_fix`

**`stars_end_leave`** *(end: intimacy -5)* {0} stays on the roof alone a while longer, drinking both cups of wine. The stars don't mind. {0} does.

**`stars_end_lantern`** *(end: intimacy +15, mood +10)* {0} laughs and pulls the blanket over both of you. You name every lantern in town after {0}, one by one, until dawn.

**`stars_end_night`** *(end: intimacy +5, a night (SpendNight))* The wine is forgotten. So are the stars. The roof, as it turns out, is not the most comfortable place, so you do not stay there long.

**`stars_end_kiss`** *(end: intimacy +15, mood +10)* You kiss {0} under the stars, gently, mindful of the little one. {0} leans on your shoulder until the sky turns pale.

**`stars_end_tomorrow`** *(end: intimacy +10)* {0} groans, then laughs and leans on your shoulder. "You are the least romantic cultivator under heaven. Mine, though."

**`stars_end_fix`** *(end: intimacy +5, mood +10)* You fix the roof by starlight while {0} drinks both cups of wine and cheers every nail. Strangely, it is a lovely night.

## Cravings (the companion carries the player's child)

**`crave`** Midnight. {0} shakes you awake. "The baby wants a Jade Honey Peach." "...The baby said that?" "The baby was very clear."

- ▸ Search the night market ({0} spirit stones) → `crave_end_peach` [stones; else `crave_end_berries`]
- ▸ "Can the baby wait until morning?" → `crave_wait`

**`crave_wait`** {0} sniffs. Then, very softly: "Our child will grow up knowing you didn't want them to have a peach."

- ▸ Get up and go → `crave_end_peach` [stones; else `crave_end_berries`]
- ▸ Offer a pickled radish instead → `crave_end_radish`

**`crave_end_peach`** *(end: intimacy +20, mood +5)* You come back at dawn with the peach, out of breath. {0} eats it in four bites, cries a little, and declares you the best spouse under heaven.

**`crave_end_berries`** *(end: intimacy +10)* No money for a Jade Honey Peach; you come back with wild berries and scratched hands. {0} laughs, eats them all, and kisses the scratches.

**`crave_end_radish`** *(end: intimacy +10, mood +5)* {0} looks at the radish. The radish looks back. A few breaths later it is gone, and {0} asks for another. Pregnancy is a mystery.
