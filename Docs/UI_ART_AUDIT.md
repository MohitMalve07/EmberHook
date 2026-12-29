# UI and art audit

29 December 2026. Judged against the Art Bible's rules and its eight target pictures.

**Looked at:** every screen, three floors, all three bosses and their attacks, both special rooms, wick rows and fusions, and nine effects, in 1080 x 1920. Menu, upgrades, boss fight and results also in 720 x 1280, 720 x 1600, 1080 x 2400, 1080 x 2640, 1536 x 2048 (tablet) and 1812 x 2176 (fold), but not every one of them in every size. All pictures come from the Editor, none from a phone.

**In short:** the sprites are strong and keep to the 32 colors. The weak part is what sits on top of them: text covers rings and boss faces, the Blaze's face is hardly ever seen, and the shop's buttons do not say what they are.

## Result

All 13 findings below are fixed. No new kinds of art and no change to the rules of the climb: 250 bot runs are the same as before. The only sprite that changed is the wall picture, for the Clockwork's dark bricks.

- **Checks:** 282 EditMode and 20 PlayMode tests, the PlayMode ones at 1080 x 1920 and at the fold size. A real-time run through three floors with two bosses had no errors, 16.7 ms for the usual frame and 18.7 ms for the slowest one in a hundred, in the Editor. New pictures of the menu screens, the results and a boss fight in five sizes.
- **Copper bricks, a trade:** the Clockwork is now green where it is dark. The price is contrast. Everything on a dark brick there stands out about 17% less than before (a ring 5.4 instead of 6.5, the Soot, which is the weakest, 2.7 instead of 3.2), and dark against lit bricks falls from 1.45 to 1.21. It is still better than on a lit brick, where all of them must read anyway, and black outlines help. If testers lose sight of things on this floor, go back to the black plates: in `10-floors.mjs` of the art generator the clockwork line for `v === 0` was `return up === 9 || (x === 1 && up > 3) ? 'n' : up < 3 || x > 17 ? ',' : '#';`.
- **Not checked:** a phone, and people.

## What is good and stays

- One pixel size everywhere, no blends, black outlines on everything playable.
- Gold, crimson and cyan mean what the Art Bible says. Dangers have a pale rim.
- Text contrast is 7.6 or more on buttons and panels (4.5 is the aim). "POT LOST" is the lowest at 3.9 on lit bricks, and has a black outline.
- Every button is at least 24 px high: 55 dp on a common 1080-wide phone, where 48 is the usual minimum. The pause button's touch area is bigger than its picture.
- The HUD keeps clear of notches and stays in the middle column on tablets.
- Walls stay dark and the middle of the shaft stays empty.

## What is weak, by impact

| # | Finding | Why it matters | Fix (all done, see below) |
|---|---|---|---|
| 1 | Chain, Heat, pot and notes stand in four lines in the middle of the shaft and cover rings, coins and enemies. | He has to see the next ring. The target picture has two lines there. | The pot moves under the coins, where it already is in a boss fight. Notes move up. |
| 2 | In a fight, notes such as "POT LOST" cover the boss's eyes. | Eyes show moods and warnings. | The note takes the place of the boss's name while it shows. |
| 3 | The Blaze has a face, but it lies below the edge of the screen in every fight and on the results. | It is the game's main enemy, and all target pictures show its eyes. | The face comes up as far as the fire on screen allows. |
| 4 | In the shops, IN USE, FULL and LOCKED look like the buttons he cannot pay. Prices have no coin. | Four meanings, one look. | States are plain words. Gold only when he can pay. A price he cannot pay yet gets a coin; on gold the coin looked like a zero, so it is left out there. |
| 5 | DONE is the biggest gold button in shops and settings. | Gold means play or claim. DONE shouts over what he came to buy. | DONE becomes stone. |
| 6 | A new floor is a small gold line for 1.1 s. | It is a big moment. The Art Bible wants 1.5 s, and its pictures show a title. | Title size, linen, 1.5 s. |
| 7 | The Clockwork looks like the Kitchens. | Its copper is only a thin line on black bricks. | Copper bricks. Kept, at a cost in contrast, see Result. |
| 8 | Screens change with a hard cut. | Feels unfinished. | A quick wipe between tower and shaft, a short slide for panels. No fades: soft transparency is not allowed. |
| 9 | A pressed button moves down, but its words stay. | The Art Bible says the button moves. | The words move with it. |
| 10 | A lost flame just turns dark. | Easy to miss in a fast fight. | It blinks for a moment. |
| 11 | ON and OFF look the same in the settings. | He has to read each line. | A lit or a dark flame beside the words. |
| 12 | On an open fold phone the corner of the screen lies just outside the hook button's touch area. Found by a test during this work. | A thumb often rests in that corner. | The touch area reaches the corner on every phone. |
| 13 | An empty strip in the lantern shop, where an ad button is switched off. | Looks like a mistake. | The panel ends below DONE. The ad button's place is under the panel. |

## Left alone on purpose

- **Empty sky above the menu and panels on tall phones.** Buttons stay in reach of the thumb. The Art Bible says taller phones see more tower above.
- **The Regulator's eyes touch the health bar on short screens.** Moving the camera would hide the Blaze or the lowest ring.
- **Brown bookcases in the Library's background.** The target picture has colored ones, but the text says wall colors only, and the colored bookcase is the one he can pull down.

## Not made yet, and not part of this

- App icon: waits for the name check (D2). Title art was drawn on 30 December 2026 as one sprite, so another name only needs other letters.
- The furious Blaze: Phase 5. The windows light up since 30 December 2026, see `DEVELOPMENT_ROADMAP.md`.
- Purple ad buttons: in the code, switched off.
- The Storm Spire: Phase 5.
