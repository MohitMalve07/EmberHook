# Ember-Hook: development roadmap

**Date:** 2026-12-30
**Project:** EmberHook, Unity 6000.6.5f1, URP 2D
**Sources of truth:** *Hook & Ember: game design document* and *Hook & Ember: art bible* (both Dec 28, 2026). The game was called Hook & Ember until 30 December 2026, and both documents still say so
**Status:** Phases 0 to 3 built and tested in the Editor. Phase 4: three floors, shop, upgrades, save and avatars are built, and from Phase 5 the 40 windows and the daily tasks. Ads are built but off, starting wicks wait for income data, and of 4D only the part that needs no phone is done. M0 and M1b need a real phone. Gates 1, 2 and 3 need people to play and were passed over without that, by the user's choice

Items marked **(proposed)** are not in the GDD or Art Bible and need approval.

## The plan in one table

The phases follow the GDD's build order. Each one answers a question, and the next phase does not start until the answer is yes. A person decides that from playtests.

| Phase | Result | Gate question |
|---|---|---|
| 0. Foundation | Empty project that runs correctly on an Android phone | Does it build and display cleanly? |
| 1. Toy | Gray boxes, rings, the hook, a rising line | Do people keep climbing with no goal at all? |
| 2. Prototype | Heat, Coin Pot, Hurl, Fallen Lantern, 4 enemies, 8 rooms | Do testers skip a safe ledge to keep a chain alive? |
| 3. Vertical slice | The Kitchens at final quality, the Stockpot, 8 wicks | Do most new players see a wick on their first run? |
| 4. Soft launch | 3 floors, 15 wicks, the shop, all rewarded ads | Are the day 1 (32%) and day 7 (8%) goals met? |
| 5. Launch | 4 floors, Second Night, Daily Tower, 40 windows | Does day 30 (2.5%) hold? |

## Where each requested area happens

| Area | 0 | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|---|
| Core gameplay prototype | Setup | **Main work** | Tune | | | |
| Gameplay mechanics and systems | | Hook | **Signature four** | Topple, Singed, 8 wicks | 7 wicks, 4 fusions | Second Night |
| Procedural level generation | Seeded random | Endless rings | **Generator, 8 rooms** | 12 rooms (proposed) | 28 rooms (proposed) | 32 rooms, Daily Tower |
| Enemies and bosses | | | 4 enemies | **Stockpot** | 2 enemies, 2 bosses | 1 enemy, 1 boss |
| Progression and economy | | | Coins, basic save | Banked totals | **Shop, upgrades, ads** | Windows, looks, daily tasks |
| UI/UX | Pixel scaling | Two hook controls | Basic readouts | **HUD, menu, results** | Shop, ad buttons | Daily Tower, windows |
| Art and animation | | Gray boxes | Placeholder bricks | **Kitchens art** | Library, Clockwork | Storm Spire, beacon |
| Audio and VFX polish | | | Placeholder sounds | **Kitchens sound and effects** | 2 floors | Storm Spire |
| Optimization and mobile | **Android build** | Phone build | Phone build | Performance pass | **Device range, iOS** | Final pass |
| Testing, balancing, release | Test setup | Targeting tests | Room checker | First-run test | **Store testing** | **Release** |

---

## Phase 0: Foundation

**Goal:** a clean base, so later phases never have to undo setup choices.

**Build**
- Folders for art, audio, data, prefabs, scenes, scripts and tests; separate runtime, editor and test assemblies.
- Rendering from the Art Bible: 180 px wide canvas, 320 to 400 px high, 16 px per unit, whole-number scaling, nearest-neighbor, no compression, no real 2D lights.
- Portrait lock, safe area, new Input System only, seeded random numbers, object pooling.
- Add `.env` to `.gitignore`. Git currently lists it as an untracked file, so a broad commit would include the key.

**Reuse**
- From Dungeoneers: seeded random and the safe area rule. Pixel scaling uses Unity's own `PixelPerfectCamera`, and pooling uses Unity's own `ObjectPool`.
- Added when first needed: stepped light and event queue in Phase 2, haptics with the first vibration.
- Take individual scripts only. Do not copy Hell Fall's `GameManager`, `UIManager` or project builder, which are large and tied to falling.

**Deliverables:** boot scene, Android test build, passing smoke test.

**Milestone M0:** runs on a real Android phone with sharp pixels on a short and a tall screen, and no console errors.

---

## Phase 1: Toy (core gameplay prototype)

**Goal:** prove the hook is fun, and solve the GDD's biggest risk: the hook picking the wrong target.
**Depends on:** M0

**Build**
- Drag steering at 6.4 units/s in an 8.7 unit shaft.
- Hook: 6 unit reach, 0.06 s flight, 18 units/s zip, 10 units/s launch, 22 units/s² gravity.
- Missed tap: 0.5 s recharge with a 0.15 s hover.
- Hold on a ring to swing, release to launch 25% faster.
- Targeting: closest to the steering direction, or nearest above with no steering. The cyan frame always shows the pick before the tap.
- Two controls to compare: the button, and a quick tap anywhere.
- Endless rings and ledges, a rising line at 10 m/s, height counter, instant restart.
- Local log of the GDD's measurements that exist so far: run height, time and cause of end, longest chain, taps with no target, time to next run.

**Scale:** 1 unit = 4 m. The GDD does not state this. It is Hell Fall's value, and it matches the GDD's "12 units is about 2.8 s of warning" at 17 m/s.

**Deliverables:** Android build, targeting tests, playtest log, all tuning values in one data file.

**Milestones**
- **M1a:** the hook works against rings, and targeting tests pass.
- **M1b (settled by 3F: tilt and one hook button):** both controls are playable on a phone, and one is chosen. Check that tap-anywhere does not clash with hold-to-swing or drag.
- **Gate 1:** testers keep climbing with no goal.

**Not in this phase:** art, sound, enemies, coins.

**Built (2026-12-29).** All numbers are in `Assets/Data/ClimbTuning.asset`. Choices the GDD leaves open:
- Steering tilts the aim up to 60 degrees from straight up. A new target must be 15% better than the framed one, so the frame does not flicker.
- Tap anywhere has no swing: the thumb returns to steer right after a tap, which would swing by accident. It keeps the last aim for 0.25 s, because lifting the thumb to tap ends the steering.
- The swing circle is 1.25 units, and a swing starts after 0.2 s of holding.
- The line's 14 unit maximum gap moved here from Phase 2. Without it, a fall by a good player takes too long to end.

**Bot results (200 towers, 90 s limit).** Bots measure whether the tower can be climbed, not whether it is fun.

| Bot | Speed | Still climbing at 90 s |
|---|---|---|
| Quick: taps 0.3 s after each launch | 33.2 m/s | 200 of 200 |
| Steady: 0.6 s | 22.2 m/s | 195 of 200 |
| Regular: 0.7 s (GDD: about 17 m/s) | 17.7 m/s | 159 of 200 |
| New: 0.8 s (GDD: 300 m in 25 s, so 12 m/s) | 12.6 m/s | 46 of 200 |
| Masher: 5 taps a second, no steering | 45.4 m/s | 200 of 200 |

- **Open question: mashing beats skill.** Two rules probably cause it together: a hit has no recharge (GDD), and a tap at any point in a zip is kept for the next ring (our choice, so an early tap is never a miss). Unchanged until people have played it. Phase 2's enemies may also punish it. **3E stops fast mashing. A steady beat of 2.5 to 4 taps a second still climbs well.**
- **Watch on the phone: the frame changes target in mid-air.** An earlier bot that waited for the frame to settle after each launch survived 8 of 100 runs at 0.3 s and none at 0.45 s. Part of that was how the bot steered, but testers who read the frame late may feel the same.

---

## Phase 2: Prototype (signature mechanics, generator, enemies)

**Goal:** prove that players will take risks to keep a chain alive.
**Depends on:** Gate 1

**Build: mechanics**
- **Strike and Strip:** hooking an enemy deals 4 damage and bounces off; hooking a shield tears it off as coins. With Climb (Phase 1), Hurl (here) and Topple (Phase 3), that covers the hook's five jobs.
- **Lantern Heat:** four levels, faster sparks at Warm and Bright, piercing sparks at White. Includes brick-by-brick light on placeholder bricks, because the light is part of what this gate tests.
- **Coin Pot:** ring and enemy values, pays on a ledge, doubles at a brazier with a chain of 3 or more, lost when hurt.
- **Hurl:** thrown enemies hit others for 5 coins each and push the Blaze back 1.5 units. Five meals make it burp a treasure.
- **Fallen Lantern:** 25% bonus at the last run's height, kept for two more runs. The GDD says the first four systems are tested first, but its Prototype line leaves this one out, so it comes last here with a minimal save.
- **Blaze:** full behaviour, including the 14 unit limit and the 10 unit throw.
- **Health and sparks:** 3 flames, 1.6 s of safety after a hit, the Tallow lantern.

**Build: generator**
- Hell Fall's room generator, turned to stack upward: random order, mirroring, 70% from the current tier.
- 8 rooms, usable on any floor.
- Automatic check: from any ledge or ring, another target is within 6 units. It also covers joins between rooms and mirrored versions.
- A brazier about every 200 m.

**Build: enemies**
- Soot Sprite, Shield Guard, Thornball and Page Moth.
- The Kitchens have only three enemies, so the fourth is borrowed. Page Moth **(proposed)** tests hooking a moving target and reacts to Heat. It stays a gray box until Phase 4.
- At least 0.35 s of warning, seen and heard, before every attack.

**Deliverables:** Android build (put off, see the rules at the end), 8 checked rooms, room checker, tests for pot and Heat rules, second playtest log including the share of pots banked at a brazier.

**Milestones**
- **M2a:** Heat, Pot and Blaze work in one run.
- **M2b:** generator and checker pass on 1,000 seeded runs **(proposed)**.
- **M2c:** four enemies, Hurl and Fallen Lantern complete.
- **Gate 2:** testers skip a safe ledge to keep a chain alive.

**Built (2026-12-29).** Rooms are in `Assets/Data/Rooms.asset`, all other numbers in `Assets/Data/ClimbTuning.asset`. It is still gray boxes. Play it in the Editor with `Assets/Scenes/Game.unity`: arrow keys steer, Space hooks, holding Space swings.

**Not built yet:** the sound half of the attack warning, because the project has no sound before Phase 3. The seen half is 0.35 s. Only the Page Moth has an attack to warn about; the other three hurt by touch and move in fixed patterns.

**Choices the GDD leaves open (please confirm or change):**
- Getting hurt loses the pot but not the chain. Only landing or a Thornball bounce ends a chain, and a bounce keeps the pot. **Confirmed on 2026-12-29.** A player who never lands reaches White heat by about 180 m and stays there, so only the pot is at risk.
- Sprites, Guards and Moths cannot hurt the hero while the rope is out: flying, pulling or swinging. A Thornball always can.
- The 5 coins for a hurled enemy, loose coins and hidden coins go straight to the bank, not into the pot.
- Hooking an enemy fills the pot on every hook, even if it survives. A spark kill within 1 s of the hook also counts as a throw.
- An enemy hit by a thrown body takes strike damage or loses its shield. It does not become a second thrown body.
- Every run leaves its own fallen lantern, so up to three can wait at once.
- A brazier pays double once and then works like a ledge. Unlit ones show glowing coals, because a plain gray bowl disappeared against its ledge.
- After a shove, the 14 unit limit loosens and tightens again at 0.5 units/s. Otherwise the shove would be undone at once whenever the player is far ahead.
- Sparks fly at 26 units/s. Hell Fall's 16 is slower than the zip.
- Our own numbers: a shield drops 3 coins, a treasure pays 25, a hidden coin 1. Tiers start at 0, 800 and 2,000 m, as in Hell Fall.

**Room checker:** `RoomTests` tries every pair of rooms in every mirroring, then 1,000 whole towers. It found one real problem, a Thornball that blocked the only way up for most of its swing, and the room was changed. It counts only rings as the way up, which is stricter than the GDD.

**Bot results (200 towers, 90 s limit).** Bots do not dodge, so they show whether the systems work, not whether they are fun or fair.

| Bot | Speed | Median height | Median coins | Alive at 90 s |
|---|---|---|---|---|
| New: 0.8 s, only climbs | 11.3 m/s | 1,008 m | 248 | 146 of 200 |
| Regular: 0.7 s, drops onto braziers | 14.3 m/s | 1,190 m | 445 | 72 of 200 |
| Steady: 0.6 s, only climbs | 21.1 m/s | 1,271 m | 23 | 14 of 200 |
| Steady, hunts enemies and drops onto braziers | 20.1 m/s | 872 m | 243 | 1 of 200 |
| Masher: 5 taps a second, no steering | 40.4 m/s | 2,177 m | 33 | 0 of 200 |

For comparison, the GDD expects 550 m and 88 coins for a new player, 1,050 m and 243 for a regular one, and 2,280 m and 884 for a skilled one.

- **Banking pays.** A bot that never lands loses every pot. A test confirms that adding only the brazier habit at least doubles the coins. (The new bot's 248 coins come from landing on ledges when it misses.)
- **Mashing is weaker but not solved.** It now always dies, after about 53 s, and earns few coins, but it still climbs higher than any other bot. All 200 runs ended on a Thornball, probably because the rope protects the hero from every other enemy. Decide after people have played.
- **The Blaze hardly matters to a steady player.** Enemies caused nearly every hit on bots that tap within 0.7 s, because they climb faster than the Blaze even at its hardest tier. Watch for this at Gate 2 before changing its speed.
- **Coins may be too generous.** The new and regular bots earn about two to three times the GDD's numbers, partly because they live longer.

**Playtest log:** `playtest_log_2.csv` in the game's data folder. `pots_at_ledges`, `pots_at_braziers` and `ledges_skipped_with_pot` answer Gate 2.

---

## Phase 3: Vertical slice (the Kitchens, finished)

**Goal:** one floor at the quality of the final game.
**Depends on:** Gate 2, name and trademark check, slice decisions D2 to D5

### 3A. Finish the gameplay in gray box
- Topple, including chandelier, pan rack, cracked ledge and lever; chains pay more for each enemy.
- Singed: 0.08 s slowdown, 3 coins, at most once every 2 s.
- 8 wicks in three lanes, first offer at 300 m.
- The Stockpot at 1,100 m: lid, then soup. Below 45% health it is 25% faster with one more attack. It also steals coins at 500 m.
- Hidden coins at Bright, secret doors at White.
- Fixed opening for the first two runs, following the GDD's 60 second table.
- 4 Kitchens rooms, making 12.

**3A built (2026-12-29).** Everything on the list above works in gray boxes: `Assets/Scenes/Game.unity`, arrow keys steer, Space hooks.

**Choices the GDD leaves open (please confirm or change):**
- **D3:** above the first boss, the finished rooms repeat at the harder tier. The wicks and the Stockpot come back every 1,600 m.
- The Stockpot's theft takes up to 10 coins from the pot, never from the bank, because banked coins are always safe.
- Page Moth left the Kitchens rooms, since it belongs to the Library. Its code and test stay for Phase 4. The room "Moth Flight" became "Spark Alley".
- Topple pays 3 coins for the first enemy, 6 for the second, 9 for the third. The coins go into the pot, like Singed coins.
- A secret door pays 25 coins straight to the bank. It shows only at White heat and inside the inner light ring, and only then can it be hooked.
- Arena rings add nothing to the pot, or waiting in the arena would earn coins forever.
- Soup hurts only while it falls. It leaves the pot right where the hero strikes, so hurting on the way up could not be dodged. Since phase 4B it does not hurt on the rope to the lid or the soup either.
- Warnings: 0.6 s for Soup Lob, 0.7 s for Arm Slam, 0.9 s for Boil Over, divided by 1.25 below 45% health.
- A fallen lantern left inside the arena waits just below it.
- Bowling Ball: the thrown enemy defeats everything it touches, shields too, and never bounces aside.
- Each row offers three wicks from three different groups. A wick already burning is not offered again.

**Checks:** 101 EditMode and 5 PlayMode tests. The room checker covers all 12 rooms in every order and mirroring, the fixed opening, and the way into and out of the arena. It found a dead-end ring in Grand Kitchen, which was moved.

**Bot results (200 towers, 150 s limit).** Bots dodge the boss but not ordinary enemies.

| Bot | Speed | Median height | Median coins | Sees a wick | Reaches the boss | Beats it |
|---|---|---|---|---|---|---|
| New: 0.8 s, fixed opening | 11.5 m/s | 1,084 m | 115 | 100% | 39% | 2% |
| Regular: 0.7 s, drops onto braziers | 13.7 m/s | 1,042 m | 427 | 100% | 38% | 8% |
| Steady: 0.6 s, only climbs | 17.0 m/s | 1,190 m | 84 | 100% | 81% | 28% |
| Quick: 0.3 s, only climbs | 24.0 m/s | 1,190 m | 95 | 100% | 90% | 8% |
| Masher: 5 taps a second, no steering | 28.7 m/s | 1,190 m | 26 | 100% | 100% | 10% |

The GDD expects a new player to climb 550 m and reach the boss in 5% of runs, and a regular one 1,050 m and 46%.

- (Milder since phase 4B, see "Soup drops at the Stockpot".) **The boss fight takes 24 to 30 s**, a little over the GDD's 20 to 25 s, and costs a bot 2 to 4 flames. Most hits are Soup Lob. People should do better, but only a playtest can show it.
- **Careful play does not beat the boss much more often than mashing.** The masher wins 10%, the regular and quick bots 8%, the steady one 28%. Watch this in playtests.
- **Coins are still generous:** 427 for the regular bot against the GDD's 243.
- **Very slow players die early.** A bot that taps once a second, instead of every 0.8 s, loses all flames to the Blaze after 10 to 14 s and never sees a wick. Between hooks the hero stays above the last ring for only 0.9 s. Watch this at Gate 3 before changing the Blaze.
- **The opening's chandelier** hits three or more enemies in about two of three runs.
- **Topples** hit about 2.4 enemies each. The GDD calls three or more a good one. Bots aim for bolts and secret doors first, so people will use fewer of both.
- **The first brazier** always comes with a chain of three or more, but nothing forces a landing. A bot that only climbs flies past it.
- The theft can say "STOLEN: 0" when the pot is empty.
- **Live check:** two real-time keyboard runs with a wick, a topple, the theft and two whole boss fights, no errors, 17 ms a frame. They used 12 flames and an early boss. The fight at 1,100 m with 3 flames was played only by the bots above.

**Playtest log:** `playtest_log_3.csv`, since the lanterns `playtest_log_4.csv`, which also names the lantern picked and those borrowed, and since the upgrades `playtest_log_5.csv` with the levels bought. `run_number`, `wick_rows_seen` and `opening` answer Gate 3.

### 3B. Art and animation
- New Pixel-Core generator at `D:\Unity Projects\Pixel-core\emberhook-generator`, based on the Dungeoneers one. That already enforces a locked 32-color palette and no soft transparency.
- Checks from the Art Bible: Cinderglow 32 only; gold, pink-crimson and cyan rules; F4 or L0 edge on every danger; wall lightness at most 31; black silhouette, grayscale and green-blind sheets.
- The full Kitchens art list: hero with 8 actions plus scarf and lantern layers, 3 enemies, Stockpot, Blaze with 4 moods, walls in 3 light versions, props, ring, brazier, chandelier, pan rack, coin, treasure, secret door, 8 effects, 8 wick icons, font, panel, 3 button types, health flames, tower menu with 40 windows dark and lit, app icon.
- File names: `type_name_action_frame.png`.

**3B built (2026-12-29).** 115 art items in 287 files, made by code. The Kitchens art is in the game. `node build-all.mjs` in the generator folder redraws everything, checks it, and writes `Assets/Art/art_manifest.json`, from which Unity takes pivots, borders and speeds.

| Art | State |
|---|---|
| Hero, 3 enemies, Stockpot, Blaze, walls, ledges, props, pickups, topples, wicks | In the game |
| Font, panel, gold and stone buttons, hook button, flames, target frame, boss bar | In the game |
| Tower menu | In the game. Its 40 windows light up with the goals since 30 December 2026 |
| Cyan and purple buttons | Drawn. Purple waits for the ads (Phase 4). Nothing uses cyan yet |
| 8 effects, steam | Drawn, in the game since 3D |
| Furious Blaze | Drawn, waits for the Second Night (Phase 5) |
| App icon, title lettering | Made on 30 December 2026. The lettering says EMBER-HOOK since the new title of the same day. The icon has no letters |
| Page Moth | In the game since 4A |

**Choices (please confirm or change):**
- Depth, split as in Hell Fall: the brick wall passes at 25% of the camera's speed, the props at 55%, and dark shapes in the outer 10 px of the screen at 90%. Side walls, ledges, rings and everything else you can touch stay fixed to the tower. The lantern's light stays around him while the bricks pass under it.
- During the boss fight the lantern lights the wall one step less, and the pot has its own stepped glow behind it.
- The result panel appears 0.4 s after the last flame, so his lantern can be seen going out. Taps count after 0.8 s, where it was 0.4 s.
- The game rules did not change. The pot's body is a little narrower than the area where sparks hit it, so a spark can end up to 0.8 units beside it. A tighter area made the fight 28.6 s, past the test's limit.

**Checks:** 115 EditMode and 5 PlayMode tests. One of them opens every picture and checks the 32 colors, hard edges and import settings. Pictures of 24 game moments were looked at, three of them also in gray and in a red-green color-blind view. Walls and sprites match the palette exactly and everything sits on one pixel grid. Colored letters are up to 8 of 255 steps off and interface pictures 1 step, from rounding in Unity's interface shader. The layer speeds were measured in pictures of the running game. Two real-time runs, each with a whole boss fight: no errors, 17 ms a frame in the Editor. Not checked on a phone.

### 3C. UI/UX
- HUD: flames and coins top left, height top right, hook control as chosen at Gate 1, chain counter, boss bar.
- Tower menu, results screen with one next goal and the Fallen Lantern height, pause.
- Settings with separate off switches for shake, flashes and vibration.
- The windows were art only here. Their goals came on 30 December 2026.

**3C built (2026-12-29).** Menu, climb, pause, settings and results, laid out after the Art Bible's four target screens.

**Choices (please confirm or change):**
- **Next goal:** the first thing above the height this run reached, wicks or the Stockpot, with a bar. If he fell in the fight it is "Beat the Stockpot", and the bar shows the damage done. The shop gives better goals in Phase 4.
- The title said "SO CLOSE!" from 75% of the next goal on. Since 30 December 2026 only for a real near miss, see "The menu, goals and rewards update".
- **Leaving the app pauses the run.** Before, it ended it. The run is saved at that moment, so if the phone closes the app, its lantern stays and it reaches the playtest log as "closed".
- "End run" on the pause screen counts as a finished run and leaves a lantern.
- The pause button sits under the height. Escape pauses, resumes, closes the settings and leaves the results. Android's back button should do the same, but that was not tried on a phone.
- Heat shows under the chain. The pot always shows under the coins (since the UI and art audit; before, only in a boss fight). During the boss fight chain and Heat are hidden, because on a short screen the text covered the ring to hook. For the same reason the boss bar sits at the very top, higher than in the Art Bible's picture.
- The results stand before bare bricks. Everything else in the shaft is hidden.
- No ad button before Phase 4.
- The switches for shake, flashes and vibration work since 3D.

**Checks:** 121 EditMode and 10 PlayMode tests. New ones: the pause freezes the run, its tap neither hooks nor steers, a finger lifted during a pause does not keep holding the hook, leaving the app saves the run once, and a closed run is logged at the next start. Every screen was looked at in 1080 x 1920 and 1080 x 2400. Three real-time runs with a whole boss fight had no errors. They averaged 18 to 20 ms a frame, against 17 in 3B. The usual frame is still 16.7 ms, and spikes of 65 ms also come with the interface and the game script switched off, so they belong to the Editor. Not checked on a phone or with a notch.

### 3D. Audio and VFX
- Music: menu, Kitchens, and a boss track using the Kitchens lead sound. The Kitchens track has four synced layers driven by Heat.
- Information sounds with the Art Bible's priorities: warnings above hook hits, rising hook notes up to 40%.
- The 8 effects with their shapes, particles, camera and vibration values. Burst limit 24, pool of 128.
- Sources: Openverse for real-world sounds, code synthesis for music and retro effects as in Hell Fall. See D6 for Fish Audio. License and credit recorded for every file.

**3D built (2026-12-29).** Three songs, 13 sounds, all effects, shake, flashes and vibration code.

**How it works**
- `Tools/audio_pipeline/build_audio.py` makes every audio file again in about 35 seconds. It stops if a note leaves the key, a file is too loud, a loop clicks or the four layers of a floor differ in length.
- `RunWatcher` tells what happened in each step. Sounds (`RunSounds`) and effects (`EffectView`) only listen to it, so the climb itself knows nothing about either.
- The numbers for each sound are in `Assets/Data/SoundSet.asset`. Those for each effect are on the `EffectView` in the scene.

**Choices (please confirm or change):**
- **Nothing was downloaded, and Fish Audio was not used** (D6). Songs and retro sounds come from code. The real-world parts are six CC0 recordings that were already on this computer. Credits: `Assets/Audio/AUDIO_CREDITS.md`.
- Hooking anything gives the diamond and the clink. The camera bounce and the light vibration come only with a strike, as the GDD says.
- The three Stockpot attacks each have their own warning. Nothing else warns in the Kitchens, because Page Moths do not live there.
- Only being hurt (red) and beating the boss (white) flash the screen. One pixel in ten lights up, below the 12% limit.
- The boss's 70 bits come as 24, 23 and 23, because one burst may not pass 24.
- The menu has its own song. The results keep the Kitchens playing quietly.
- No sound for falling props, a blocked rope, wicks or buttons, and no volume or mute setting. The GDD and the Art Bible have none.

**Fixed on the way:** the hero's hurt pose did not show when the Spare Candle saved him.

**Checks:** 140 EditMode and 14 PlayMode tests. Every effect was looked at in 1080 x 1920, and six of them also in 1080 x 2400. That showed two faults, now fixed: the splash hung in the air when the Blaze dropped back, and the hook diamond hid the hero. Two real-time runs with a whole boss fight had no errors: 16.7 ms for the usual frame, 20 ms for the slowest one in a hundred, a highest peak of -2.3 dB in the mix, and the four layers never more than one audio buffer apart. **Not checked:** how it sounds to a person (only measured), vibration, and sound delay on a phone. The 3D APK has Android's VIBRATE permission, but nobody has felt the vibration on a phone yet.

### 3E. Hook and movement rework

Asked for after 3D, and it goes past the GDD on purpose. Changed on 29 December 2026. **3F replaces the aiming rules, Tap Anywhere and some of the numbers below.**

**What was wrong**

| Problem | Cause in the code |
|---|---|
| Spam wins | A tap at any point in a zip was kept for the next ring, so tapping fast made a perfect chain. Every ring has a higher one in reach, so it never ran out |
| Little control | Every launch was the same: straight up at 10, whatever came before. The rope's own speed was thrown away |
| Little precision | The hook took any target in reach, even one behind the aim. A miss almost never happened |
| No risk or timing | Nothing rewarded a well-timed tap, and nothing punished a bad one |

**What a tap means now**

- **Early on the rope: he lets go.** He flies on along the rope, slower the shorter the pull. No chain step and no coins, but the chain survives. The hand comes back empty, so the GDD's 0.5 s for a miss applies. It is also a way to stop short, dodge, or drop onto a brazier.
- **On arrival (0.08 s before to 0.04 s after): a clean catch.** It counts as two chain steps, and each one in a row makes the rope and the launch 8% faster, up to 24%. A plain hook, a miss, letting go, landing or the Blaze resets that.
- **No tap on arrival: a normal launch**, as before. New players lose nothing.
- **No frame, no tap.** The frame is hidden while the hand is empty after a miss or an early tap. Tapping again in the air starts the 0.5 s over. On a ledge it does not. (Now with a limit, see "A hook button that always answers" in 3F.)
- **The hook goes where he points.** Targets more than 32 degrees from the aim are ignored. The frame shows this before the tap. Every ring above can still be reached with left, right or no steering, and a test checks it.
- **The launch goes where he aims**, at up to 8 units/s sideways instead of 6.4. Tap Anywhere remembers the aim for a moment after the thumb lifts, so its launches can be steered too. With no aim he keeps 35% of the rope's sideways pull.

**Departures from the GDD:** "with no steering, the nearest one above" now has an angle limit; a tap during a zip is no longer always safe (that was our own rule, not the GDD's); clean catches, momentum and the wait starting over are new.

**On screen:** a clean catch throws white and cyan bits, gives the light buzz and plays the hook clink one chain step higher. Letting go shows "TOO EARLY!", a few white bits and a low clink. No new art or sound files.

**Bot results (200 towers, 150 s limit).** The spam bots now also tap when nothing is framed, which the old masher never did, so the old rules were measured again. The other bots also learned to point at their target before tapping and, where marked, to watch for enemies. Their numbers cannot be compared directly with the 3A table.

| Bot | Speed | Median height | Reaches the boss | Beats it |
|---|---|---|---|---|
| **Old rules:** spam 5 a second, no steering | 31.0 m/s | 1,187 m | 100% | 21% |
| **Old rules:** spam 3.3 a second, perfect aim | 34.5 m/s | 2,199 m | 100% | 72% |
| **Old rules:** spam 9 a second, perfect aim | 37.6 m/s | 2,367 m | 100% | 81% |
| Spam 5 a second, no steering | 9.7 m/s | 61 m | 0% | 0% |
| Spam 3.3 a second, perfect aim | 33.5 m/s | 534 m | 30% | 0% |
| Spam 5 to 9 a second, perfect aim | 8.0 to 8.5 m/s | 56 m | 0% | 0% |
| Spam 2.5 to 4 a second, aim about 20 degrees off | 15.5 to 27.9 m/s | 113 to 350 m | 0 to 8% | 0% |
| Spam 2.5 a second, perfect aim | 36.5 m/s | 1,185 m | 91% | 0% |
| New: 0.8 s, fixed opening | 13.6 m/s | 1,182 m | 58% | 7% |
| Regular: 0.7 s, drops onto braziers | 17.1 m/s | 1,009 m | 30% | 3% |
| Quick: 0.3 s, watches enemies, no clean catches | 25.9 m/s | 1,190 m | 100% | 5% |
| Skilled: 0.45 s, watches enemies, clean catches within 0.06 s | 25.7 m/s | 1,197 m | 97% | 31% |

The old rules were measured with the bots' earlier, slightly worse steering.

- **A slow beat with near-perfect aim still reaches the boss**, but no spam bot beats it. At 2.5 taps a second that is about one tap for each hook, so aim does the work.
- **The empty hand rule has a price.** A bot that misses its clean catches by up to 0.1 s and then keeps tapping in panic reaches the boss in 37% of runs instead of 98%. If players find it harsh, remove that one line in `Climber.TryHook` first. Without it, spam at 2.5 to 4 taps a second with sloppy aim reaches the boss in 55 to 87% of runs.
- **Hunting enemies without looking is more dangerous:** a bot that does it falls from about 720 m to 400 m. One that watches enemies still reaches the boss in 87% of runs.
- **The new-player bot does better than the GDD's new player** (550 m, 5%). It aims better than a real beginner would.

**Checks:** 155 EditMode and 14 PlayMode tests. Both new effects were looked at in 1080 x 1920 and 1080 x 2400. One real-time keyboard run of the final rules with a whole boss fight had 30 clean catches and no errors, at 16.7 ms for the usual frame. It used 12 flames and an early boss. **Not checked:** how it feels. No person has played it, and the 0.12 s window has not been tried on a phone, where touch adds delay. Tap Anywhere hooks when the finger lifts, so its clean catches need an earlier tap.

### 3F. Tilt steering and automatic aim

Asked for on 29 December 2026, after the first try of 3E on a phone. It replaces parts of 3E and of the GDD.

**What was there:** steering was a thumb drag, the hook aimed where the thumb pointed and ignored targets more than 32 degrees off, and Tap Anywhere was a second way to hook. So one thumb had to steer, aim and time at once.

**What changed**

- **Tilt steers.** `TiltSteering` takes the left or right lean from the accelerometer, so it works the same upright, leaned back, flat or overhead. 2.5 degrees do nothing, then the speed grows evenly up to full tilt. The reading settles in 0.06 s, which hides the knock of a tap.
- **The player sets** one of 5 sensitivities (full speed at 32, 25, 18, 13 or 9 degrees), SET CENTER (the way he holds it now is straight, up to 45 degrees) and RESET (a level phone is straight). A marker moves with the phone, so each change shows at once. All of it also opens from the pause.
- **The hook is one button and aims itself:** the nearest target within 30 degrees of straight up. He chooses a target by moving under it. In a fall any side counts (see "Saving a fall" below). The lid and the soup of the Stockpot count from any side.
- **Tilt turns the swing at any time**, not only as it starts.
- **Softer timing:** a clean catch now has 0.18 s (it was 0.12), and an early tap leaves the hand empty for 0.3 s (it was 0.5).
- **Spam still fails:** a miss leaves the hand empty for 0.55 s (it was 0.5), and tapping during any such wait in the air starts 0.55 s. (Now with a limit, see "A hook button that always answers" below.)
- "TILT TO MOVE" shows before the first hook of the opening runs, because nothing on the screen shows that the phone steers.
- **Gone:** the thumb drag, Tap Anywhere and the separate aim. The arrow keys and Space still work in the Editor.

**Why not simply the nearest target:** with no angle limit, a bot that never steers and taps 2 to 3.3 times a second reached the boss in 97 to 100% of runs. At 45 degrees, 2 taps a second still did.

**Bot results.** 200 towers for the players, 100 for spam, same bots under both rules. They have late, unsteady hands and sometimes tap again on the rope.

| Bot | 3E: median, reaches the boss | 3F: median, reaches the boss |
|---|---|---|
| Very clumsy | 201 m, 0% | 347 m, 0% |
| Clumsy, tilts too little | 521 m, 5% | 619 m, 5% |
| New | 519 m, 2% | 636 m, 4% |
| Regular | 1,186 m, 79% | 1,178 m, 68% |
| Skilled, clean catches | 1,193 m, 97% | 1,194 m, 94% |
| Spam 1.5 a second, no steering | 521 m, 6% | 469 m, 5% |
| Spam 2 a second, no steering | 407 m, 17% | 114 m, 0% |
| Spam 2.5 to 9 a second, no steering | 57 to 102 m, 0% | 57 to 125 m, 0% |
| Spam 2 a second, steers fairly well | 1,188 m, 96% | 318 m, 5% |
| Spam 2.5 to 3.3 a second, steers fairly well | 472 to 871 m, 14 to 38% | 220 to 260 m, 1 to 5% |
| Spam 3 a second, steers almost perfectly (test bot) | not measured | 14% |

- One tap for each hook (1.5 a second) with fair steering reaches the boss in 74% of runs. That is ordinary play, not spam.
- The GDD expects 5% of new, 46% of regular and 90% of skilled players at the boss, so no extra flames or slower Blaze were added.
- Regular players reach the boss less often, because they are hit by enemies slightly more. If that shows on a phone, enemies are the place to soften.
- **Hunting enemies got harder:** a bot that prefers them kills 6.7 per km with the hook instead of 13.4, because a nearer ring now wins. Secret doors (1.5 per km) and topples (4.4) stay as they were.
- **Two test limits changed:** the spam test covers 2 and 3 taps a second without steering and 4 or more with near-perfect steering, but not 3 with it (the row above). Clean catches must climb 5% faster than quick plain play, not 10%, because plain play got faster too. They measure about 9%.
- `hookAngle` in ClimbTuning is the one number for the aim. Wider asks for less tilting and lets spam climb.

**Checks:** 156 EditMode and 14 PlayMode tests. They steer with a made-up sensor in four ways of holding the phone, and set, use and reset the center from the pause. Settings and the first screen were looked at in 1080 x 1920, 720 x 1280, 1080 x 2640, 1536 x 2048 and 1812 x 2176. One real-time run, steered by a shaky made-up sensor, beat an early boss (with 12 flames) in 29 s without errors. The game is locked to portrait. **Not checked:** a real sensor. How the tilt feels, its speed and its center need a phone. Lying on the side does not work, because the center stops at 45 degrees. A phone without an accelerometer cannot steer, and players who cannot tilt have no other way.

**Saving a fall**, changed after the first try of 3F on a phone.

- **The cause:** the aim never looked at the direction he moves. The 30 degree limit was the problem: as he falls and drifts, the rings slip out to his sides. With hard tilt nothing was framed in 43% of the falling time, though a ring was in reach nearly all the time. The tap then missed.
- **The fix:** when he falls faster than 2 units/s (`rescueFallSpeed`) with nothing in the 30 degrees, the hook takes the nearest target at any side that is still above him. Reach, the order of targets and the wait after a miss are as before. On the way up nothing changed.
- **Result** (400 falls each): the first tap saves him in 96 to 100% of falls. It was 80 to 91% without tilt and 45 to 72% with hard tilt.
- **Players:** all bots climb as far or further than in the table above. New 790 m (was 636), clumsy with little tilt 744 m (619), regular ones reach the boss in 71% (68%).
- **The price:** one tap every 0.67 s with no steering at all now reaches the boss in 62% of runs (it was 5%) and beats it in 1%. From 2 taps a second it is still 0%.
- **Tried and left out:** the true nearest in a fall, even with a ring overhead (new players fell back to 568 m, because he grabs low rings at his side), and no limit at any time (spam reaches the boss again).
- **After a missed tap** he must wait 0.55 s, and tapping sooner started the wait over (changed below). Tapping 2 to 5 times a second after a miss saves him in only 3 to 16% of falls. Dropping that rule in a fall saves 92 to 100%, but then spam at 3.3 taps a second with fair steering reaches the boss in 57 to 87% of runs (now 1%).
- 158 EditMode and 14 PlayMode tests pass.

**A hook button that always answers**, asked for on 29 December 2026 because presses got lost, most of all in boss fights.

- **The main cause was our own rule, not the aim.** A tap with nothing framed emptied the hand for 0.55 s, and every new tap started that wait over without end. A player who tried again every 0.3 s never got out. In a fight everything is below him in 43 to 51% of his free time, so it began there far more often. Nothing on the screen showed it.
- **Smaller causes:** a boss part that shut just before the thumb came down (up to 7.7% of taps), a second thumb while the first was still down, and taps just beside the button. There are no colliders, and reach and target order work the same in fights, so those stay.
- **The wait has an end:** 1.75 s after the miss while climbing (`longestWait`), 1.1 s in a fight (`fightLongestWait`). Mashing (taps under 0.27 s apart, `mashGap`) still keeps the hand empty while climbing.
- **Taps a moment too late count:** a target still hooks 0.12 s after its frame went away in a fight (`fightFrameMemory`), 0.06 s while climbing (`frameMemory`; longer lets spam climb). A boss part that just shut opens again for that rope.
- **Tried and left out:** remembering a tap that came 0.15 s too early in a fight. It hooked things a skilled player did not mean, and cost wins at all three bosses.
- **Touch:** the newest finger on the button always counts. The button also takes taps 14 pixels around it and all the way into its corner.
- **The button shows what a tap does:** bright when it hooks or he is on the rope, gray when it hooks nothing, filling up while the hand is empty, a red rim after a failed tap. The target frame is small and dark while its target is found but cannot be hooked yet.

| Measured with bots | Before | Now |
|---|---|---|
| Fight: taps every 0.3 s, no hook within 3 s | 22 to 23% | 0% |
| Climb: the same | 3.3% | 0.4% |
| Fight: sees the frame, taps 0.2 s later, hooks (Stockpot, Overdue, Regulator) | 96, 99.7, 91% | 98, 100, 97% |
| New, regular and skilled players reach the boss | 4, 64, 92% | 4, 64, 93% |
| Skilled bot beats the boss with 3 flames (same order) | 38, 68, 33% | 40, 70, 33% |
| Spam 2 to 3.3 a second, steers fairly well, reaches the boss | 5 to 10% | 18 to 24%, beats it in 0 to 1% |
| Spam 5 to 9 a second reaches the boss | 0% | 0% |

- **Still so on purpose:** while he flies over a boss, or its weak part is shut, there may be nothing above him to hook. A press then hooks nothing, and the button is gray. A bot that taps without looking hooks with 52 to 57% of its first presses in a fight. Under 1% of them missed with an open target in reach. It then hooks 0.5 to 0.6 s after the first press on average, 1.4 s in the slowest tenth.
- **Boss health, attacks and openings are unchanged.** Bots that play normally need 19 to 29 s for a boss, as before.
- **The price:** a masher who does get to a boss can now win. A test bot that dodges perfectly and taps 3 times a second wins 55, 26 and 5% of fights with 3 flames, at 5 a second 0, 33 and 0% (all were 0%). At 9 a second it never does.
- 226 EditMode and 16 PlayMode tests pass. The mashing limits in the tests were not touched. **Not checked:** real thumbs on a phone.

**Deliverables:** Android build of the full Kitchens floor, approved Kitchens art set, three music tracks, credits file, performance report.

**Milestones**
- **M3a:** Kitchens gameplay complete in gray box. Art starts only after this.
- **M3b:** every art item passes the Art Bible's "before any sprite is accepted" list.
- **M3c:** UI, sound and effects in; matches the Art Bible's target screens.
- **Gate 3:** most new players see a wick on their first run. The GDD model expects 85%.

---

## Phase 4: Soft launch

**Goal:** a complete game in a small market, measured with real players.
**Depends on:** Gate 3, decisions D1 and D7 to D11

### 4A. Content
- **Library:** ledges burn away 1.2 s after landing; Page Moth, Bellows Imp; The Overdue. **Playable, with its art, see below.**
- **Clockwork:** rings ride on gears; False Ring; The Regulator. **Playable, with its art, see below.**
- Floor rules built as separate modifiers that can stack, because the Second Night needs two at once.
- 7 more wicks, making 15, and the 4 fusions: Chain Lightning, Wrecking Ball, Gold Fishing, Lighthouse. **Playable, with their art, see below.**
- 16 more rooms, making 28: 6 for any floor, 4 Library, 4 Clockwork, 2 special. **All 28 playable, see below.**
- Art and readability check for both floors. **Done, see "Art for both floors".**
- Music, boss tracks and warning sounds for both floors. **Done, see "Sound for both floors".**

**The Library, in gray box** (29 December 2026)

- **Floors are data now.** `Rooms.asset` holds a list of floors, each with its name, rules, own rooms, boss, boss coins and arena. Rules can stack. The Library runs from 1,600 to 3,200 m, then the Kitchens come again (D3). The Kitchens did not change: 200 towers and 60 whole bot runs below 1,600 m are the same as before.
- **Burning ledges:** a ledge is gone 1.2 s after he first lands on it, also if he leaves. It glows red until then.
- **Bellows Imp:** 3 or 4 health. It sees him within 7 units, rests 0.5 s, swells for 0.6 s with a mark and a sound, then fires one straight fireball at 6 units/s. On the rope, out of sight, under the Blaze or in a boss fight it does not fire. Moths leave him alone there too. With a rest of 1.2 s it never got a shot at a quick player.
- **Page Moth:** the one from Phase 2, now placed in rooms, with a warning sound.
- **4 rooms:** Moth Gallery, Bellows Nook, Falling Shelf (with a bookcase to pull down) and Night Stacks. 16 of the 28 rooms exist now, not counting 5 that only the opening uses.
- **The Overdue** at 2,700 m, 48 health, 60 coins. Pull a bookcase onto each wing, then strike the body for 5 s until it breaks free. Then the bookcases go back up. Its attacks: a dive across at his height (0.8 s warning), five loose pages with gaps (0.6 s), and below 45% health a page storm in two of the three lanes (0.9 s). It dives until both wings are pinned.

| Bot | Library floor first, at its real difficulty | Kitchens at that same difficulty |
|---|---|---|
| Plain | 429 m median, 1% reach the boss | 487 m, 1% |
| Skilled | 901 m median, 32% reach the boss, 5% win | 767 m, 23%, 2% |

- **Boss time:** 21 to 28 s (the GDD wants 20 to 25), against 23 to 31 s for the Stockpot. Won in 200 of 200 fights with 50 flames. It hits the bots 1 to 2 times a fight, the Stockpot 2.4 times.
- **Few get there.** In normal play from the ground, 2% of plain and 31% of skilled bots pass 1,600 m, 7% of the skilled reach The Overdue and 2% beat it. The Stockpot stops most. The GDD's typical skilled run is 2,280 m, the bots' median is 1,203 m. Nothing was retuned, because bots dodge worse than people. Playtests should settle it.
- **To confirm:** braziers are stone and never burn; The Overdue still dives with one wing pinned (else he pins it so fast that the dive is hardly ever seen); the boss and imp numbers above.
- Its own sounds and music came later, see "Sound for both floors".
- **Checks:** 168 EditMode and 14 PlayMode tests. Two real-time runs with a made-up tilt sensor had no errors: one beat an early Overdue (12 flames) in 22 s, one climbed through a shortened Kitchens and Library with imp shots, both warning sounds and falling bookcases. Bots never stay on a ledge long enough to burn, so only a test covers that. **Not checked:** a phone, and people.

**The Clockwork, in gray box** (29 December 2026)

- **Where:** 3,200 to 4,800 m. Then the Kitchens come again (D3). Kitchens and Library did not change: 200 towers up to 3,180 m and 60 whole bot runs are the same as before.
- **Gears:** every ring in a Clockwork room, shared rooms too, circles 0.7 units around its spot in 2.2 s. All rise together, so there is one beat to learn, and a gear is brighter while it rises. A clean catch or a swing let go adds the ring's speed, up to 2 units/s. A plain arrival adds nothing.
- **False Ring:** 1 health, always shows teeth, rides a gear like the others, shuts its eye for 0.35 s every 1.5 s with a soft click nearby. Hooking it costs a flame and the pot, pays nothing, and it is gone. A well-timed bite gives no speed and no chain. Touching it does nothing. Sparks pass through it as through real rings (decided by the user), but falling and thrown things still break it.
- **4 rooms:** Gear Stair, Liar's Row, Counterweight (with a clock weight to pull down) and Pendulum Works. 20 of the 28 rooms exist now. The room tests check every join, and the way into and out of the arena, on turning gears.
- **The Regulator** at 4,300 m, 44 health, 80 coins. Its hands meet every 4 s. The gear in its chest can be hooked for 1.4 s around that, and stays open while he is on the rope. Its attacks: three weights, lane by lane, with 1, 2 and 3 marks for the order (0.8 s warning); a pendulum at his height (0.8 s); and below 45% health three feathers aimed at him (0.7 s).

| Bot | Clockwork first, at its real difficulty | False Ring bites per 1,000 m |
|---|---|---|
| Plain, does not look | 374 m median, 1% reach the boss | 3.6 |
| Skilled, sees the blink | 807 m median, 22% reach the boss, 2% win | 0.4 |
| Skilled, does not look | 397 m median, 1% reach the boss | 3.5 |

- **Boss time:** medians of 19 to 25 s. Won in 240 of 240 fights with 50 flames. It hits the bots 1 to 3 times a fight.
- **Almost nobody gets there yet.** In normal play from the ground, the best bot run reached 4,234 m. The earlier floors were not retuned.
- **To confirm:** a sinking ring never slows him; arena rings hang still; the gear and boss numbers above.
- **What sparks changed:** before, they burned about half of the False Rings early, and bots that do not look were bitten about 1 time per 1,000 m. Now it is 3.5, and the False Ring ends the most plain runs (70 of 200). Watch this in playtests. Fewer False Rings per room is the first thing to try.
- Its own sounds and music came later, see "Sound for both floors".
- **Checks:** 185 EditMode and 14 PlayMode tests. Real-time runs with a made-up tilt sensor climbed through real Clockwork rooms and beat an early Regulator twice (21 s at 48 health, 29 s at 44) with no errors, both before sparks passed through False Rings. **Not checked:** a phone, and people.

**Wicks and fusions, in gray box** (29 December 2026)

- **15 wicks in five groups:** Hook 4, Lantern 4, Hurl 3, Survival 2, Risk 2. One row per floor, at 300, 1,900 and 3,500 m.
- **Fusions:** with half of a pair burning, the next row always offers the other half, in any lane, with a gold ring around it and its name in gold. Lighting it shows the fusion's name. Both wicks keep their own power.

| New wick | What it does |
|---|---|
| Spring Coil | Launch speed 11 instead of 10 |
| Magnet Tip | On every arrival, coins within 3 units fly to him and cannot be missed. Hidden coins too, but only at Bright heat |
| Hot Oil | A falling object throws up flames on both sides, 2 damage, enemies only |
| Slow Burn | A landing drops one heat level (White to chain 6, Bright to 3). A Thornball still ends the whole chain |
| Loose Change | A thrown enemy scatters 3 coins |
| Short Fuse | A brazier pays 4 times. A plain ledge pays nothing, but the pot stays |
| Glass Lamp | One flame less for the whole run, never the last one. Sparks deal 1.5 instead of 1, on bosses too |

| Fusion | What it does |
|---|---|
| Chain Lightning | Each strike hits every enemy on screen |
| Wrecking Ball | A thrown enemy grows with each hit, up to 3 times its size |
| Gold Fishing | Coins from 9 units away, and the Blaze's treasure |
| Lighthouse | At White heat a beam swings from wall to wall every 0.8 s. Each swing does 2 sparks of damage. It passes over shields, Thornballs and bosses |

- **No power finds a False Ring for him:** Double Knot, Chain Lightning, the beam and the oil all skip it. Before, Double Knot could break one.
- **Fusions are rare.** Bots choose a lane without thinking: 22% of skilled runs see a second row and 3 to 4% make a fusion. A fusion at the second row needs half of a pair from the first row, some first rows have no half at all, and few runs reach the second row. Playtests should watch this first.
- **Strongest:** Lighthouse. A bot with 6 flames climbs about 50% higher with it (3,067 m instead of 2,053), but Twin Flame alone already gives 29%.
- **Weakest:** Spring Coil. The slow bot holds White heat half as long (15% instead of 29%) and earns 16% fewer coins, because each flight lasts longer. The bots do not use the extra height on purpose, so a person must judge it. In boss fights his highest point goes up by 0.7 units.
- **Barely seen:** Hot Oil burns 0.6 to 1.7 enemies per 1,000 m, and Wrecking Ball adds about 0.3 hits per 1,000 m over its two halves for a bot that likes to fight.
- **Short Fuse** nearly doubles the coins of a player who drops on braziers (523 instead of 270 per 1,000 m).
- **Boss time** (medians without a wick, 23 to 29 s): 15 to 22 s with Twin Flame, 21 to 24 s with Glass Lamp. The beam spares bosses (decided by the user), because it brought those fights down to 13 to 18 s.
- **Normal play is a little harder with a random wick:** 32% of skilled bot runs beat the first boss instead of 38 to 39%. Median height is the same.
- **To confirm:** how Short Fuse reads "only at braziers", that Glass Lamp also lowers the maximum, that oil flames rise, and the numbers above.
- Their sounds came later, see "Sound for both floors".
- **Checks:** 203 EditMode and 14 PlayMode tests. The 200 towers and 60 whole bot runs without wicks are the same as before. In two real-time runs a real later row made Chain Lightning and Gold Fishing, and both runs beat an early boss with no errors. A later run showed the lightning live. The beam, big body and oil were checked only in still pictures and tests. **Not checked:** a phone, and people.

**The last 8 rooms, in gray box** (29 December 2026)

- **6 rooms for any floor:** Zigzag and Sprite Column (easy), Long Gap and Loose Stone (medium), Thorn Lane and Shield Stairs (hard). They use only enemies from the Kitchens. Loose Stone has a cracked ledge to pull down, which is stone, so it does not burn in the Library.
- **2 special rooms, a treasure room and a danger room** (chosen by the user, the GDD does not name them). One on every floor (chosen by the user), the first room that starts above a random height between 800 and 1,000 m of the floor, so after the thief and before the boss. They take turns, and either can come first.
- **Treasure Room:** no enemies, an open chest with 25 coins, and 10 hidden coins that need Bright heat.
- **Danger Room:** a Shield Guard and two Soot Sprites between two Thornballs. The chest over them is dark and shut until all three are beaten. It pays 40, as much as the first boss. Not in the GDD.
- **Gold Fishing** grabs open chests too, as the GDD says.
- **A layout rule learned:** the hook takes the nearest thing above him, so a chest must hang over his line and about 4.5 units up. Closer, he flies past it. And only one Shield Guard, low down, works in a "beat them all" room, because he rises past a guard before he can hit it twice.

| Bot, one visit to the Danger Room | Flames lost | Takes the chest |
|---|---|---|
| Fights | 0.15 | 41 to 49% |
| Skilled, only climbs | 0.4 to 0.5 | 4 to 8% |
| Plain | 1.2 to 1.35 | never |

- **The medium and hard shared rooms are as hard as the old ones of their tier.** Of the easy ones, Sprite Column is the hardest room below 800 m: it costs a plain bot 0.24 flames a visit, and the worst old easy room cost 0.13.
- **Slow players:** a bot that taps every 0.8 s does as well as before (median 1,176 m, 1% end before 800 m). At 0.9 s, 95% instead of 98% see a wick.
- **Each floor favours its own rooms** (approved by the user, like Hell Fall). With 14 shared rooms and 4 per floor, a floor's own rooms, and so Page Moths, Bellows Imps and False Rings, had become rare. Now 45% of the picks come only from the floor's own rooms (`ownRoomChance`), and the rest are mixed as before. This is skipped when the floor has fewer than two own rooms of the wanted tier, or the same room would keep coming back, so the Kitchens below 800 m did not change.

| Own rooms, share of a floor's rooms | Before the 8 new rooms | With them | Favoured |
|---|---|---|---|
| Kitchens | 30% | 20% | 29% |
| Library | 37% | 24% | 47% |
| Clockwork | 46% | 31% | 48% |

- **What favouring costs** (800 runs for each bot): plain bots beat the first boss in 18% of runs instead of 23%, skilled ones in 29% instead of 28%. Median heights from the ground stay within 4 m. Started straight on the upper floors, plain bots get about 8% less far (Library 511 to 470 m, Clockwork 396 to 365 m), skilled ones do not (1,066 to 1,077 m, 870 to 899 m). No room is more than 15% of its floor. At a chance of 0.25 the shares are 25, 37 and 39%, and plain bots win 20%.
- **Normal play** (400 runs for each bot): median height is the same. 78% of plain and 96 to 99% of skilled runs reach a special room, and 41 to 46% take a chest. Coins went up for skilled bots, from a median of 35 to 54 and from 22 to 45, which the prices in 4B must count in. First boss wins fell a little: 22% instead of 25% for plain bots, 28 to 30% instead of 32% for skilled ones.
- **To confirm:** the 40 coins, the 800 to 1,000 m window, and that the Danger Room is this harsh for a player who does not fight.
- **Not there yet:** on short screens the chain counter covers it when it first comes into view.
- **Checks:** 208 EditMode and 14 PlayMode tests. The room checker covers all 28 rooms in every order and mirroring, still and on turning gears. With the old rooms the code, before floors favoured their own, built the same 200 towers and 60 bot runs as before. One real-time run opened the chest of the Danger Room but flew past it, took the Treasure Room's chest and beat an early boss with no errors. **Not checked:** a phone, and people.

**Art for both floors** (29 December 2026)

- **70 new art items**, made by code like the rest (195 items in 443 files now). All stand-ins are gone. The game rules did not change.
- **Each floor has its own look:** bricks, wall props, chips, front shapes, ledges and something that drifts by (steam, loose pages, dust). `Assets/Data/FloorLooks.asset` holds them, found by the floor's name. A test fails when a floor has no complete look.
- **The wall changes brick by brick** from the top of the screen down in 1.8 s when a new floor begins, while its name shows. It never runs backward, also when he climbs faster than it comes down.
- **Enemies:** Page Moth, Bellows Imp with bellows that swell before it fires, False Ring in the exact shape of a real one, with teeth and a blink.
- **Bosses:** The Overdue and The Regulator, each with a calm, warning, angry and hurt look, and with their own colors when they break apart.
- **Also:** bookcase and clock weight to pull down, gears, burning ledges, the shut chest, 7 wick icons, lightning, beam and oil.

**To confirm:**
- Clockwork bricks: the Art Bible's dark copper is lighter than its dark teal, so a dark brick would have been the brighter one. Since the UI and art audit a dark brick is copper above and dark stone below, which keeps it just darker than a lit one. Before, it was a black plate with a thin copper frame, and the floor looked like the Kitchens.
- The Library's bright edge color is only on the edges of bricks. Whole bricks in it would hide wooden ledges and the bookcase.
- The owl is wood with steel feathers. In the Clockwork's own metal it would vanish before the wall.
- The owl's head sits low, on its clock. On short 16:9 screens the eyes start right under the health bar. Notes like "POT LOST" no longer cover them: they take the place of the boss's name. The clock is always free. On tall phones the whole owl shows.
- The False Ring has one calm and one warning picture of 16 x 16. The Art Bible asks for 24 x 24 with four and two, but then it would not look like a real ring.
- During her dive The Overdue shows no wings and no ring. Only what hurts is drawn.
- Ledges that do not burn stay gray stone in the Library, so wood always means it burns.

**Checks:** 210 EditMode and 14 PlayMode tests. 26 game moments and both wall changes were looked at on a short screen and 8 on a tall one, 7 of them also in gray and in a red-green color-blind view. In three real-time runs there were no errors: one crossed both floor borders and started again on Kitchens bricks, and two each beat an early boss of the new floors. **Not checked:** a phone, and people.

**Sound for both floors** (29 December 2026)

- **4 new songs in 10 files, and 9 new sounds**, all made by `build_audio.py` like the rest (7 songs in 16 files; 22 sounds then, 26 with the fusions). Nothing was downloaded, and Fish Audio was not used (D6). The old songs and sounds did not change.
- **Library:** G minor, 118 beats per minute, a harpsichord, with books and pages as drums. **Clockwork:** C Dorian, 132, bells, with a clock that ticks on every beat. Each has the four layers that Heat turns on.
- **Each boss has its own song** in E Phrygian at 150, on its floor's lead sound: The Overdue on the harpsichord, The Regulator on the bells. The Stockpot keeps its own.
- **The song changes with the floor.** The old one fades out while the new one starts from its first bar. `SoundSet.asset` holds the songs of each floor, found by the floor's name. A test fails when a floor has none.
- **Nine own warnings:** three for each new boss, and one each for Page Moth, Bellows Imp and False Ring. All have rank 160, above hook hits. No warning borrows a sound any more.
- **The four fusions** each have a sound (added after the user's playtest), only when they do something: Chain Lightning when it jumps to another enemy, Wrecking Ball when a thrown body hits, Gold Fishing when it takes something, Lighthouse when its beam comes on. Tests cover all four. In a real-time run three were heard, but no thrown body hit anything, so the Wrecking Ball was not.

**To confirm:**
- How the songs and warnings sound. They were measured, but no person has heard them yet.
- **A chest** now plays the run of coins that a brazier plays. This was noted as missing, but was not part of this step. It has the brazier coins' rank of 180, so it also stands above warnings, while the Art Bible gives single coins 110.
- **The fusion sounds** have rank 130, between coins and hook hits, because the Art Bible names none.
- The False Ring's blink was a very quiet footstep click. It is now a short, soft chirp, at about half the loudness of the other warnings.

**Checks:** 232 EditMode and 17 PlayMode tests. All songs keep to their key, have no click at the loop, and each floor gets louder layer by layer about as much as the Kitchens do (from about -22 to -16 LUFS). Real-time runs crossed all three floors and beat both new bosses with no errors. They played the right songs and all three warnings of each boss, with the layers never more than one audio buffer apart and a highest peak of -1.8 dB. A fourth one opened a chest and heard its coins. **Not checked:** a phone, and people.

### 4B. Progression and economy
- 5 lanterns: Tallow, Fan, Firework, Prism, Bullseye, and borrowed lanterns in rooms. **Done, see "The lanterns".**
- 8 upgrades, each unlocked by using what it improves: Coin Magnet, Spark Power, Extra Flame, Long Arm, Hard Hitter, Heavy Throw, Deep Pot, Warm Start. **Done, see "The upgrades".**
- Lantern mastery. **Done, see "Help, harder progress and a ready place for ads".** Starting wicks: still open.
- Full save with versioning, backup and damage recovery. **Done, see "The save file".**
- Economy simulation: the shop costs about 45,000 coins, or about 185 regular runs.

**The save file** (29 December 2026)

- **What it keeps:** coins, best height (it unlocks lanterns), finished runs and the lanterns that hang in the tower. Coins were not kept between runs before. Settings stay in the phone's preferences.
- **Two copies that take turns** (`save_a.txt`, `save_b.txt`), each with a checksum and a number that goes up. A write never touches the newest good copy. A damaged or half written one is skipped, and the one before it loads.
- **When it saves:** at the end of a run and when the player leaves the app. A run counts once, however often it is saved.
- **A full disk** loses nothing while the game stays open: the next write has everything.
- **Versions:** the file has a version number, and a field that an older save lacks starts at its default. The run count and lanterns of older test builds are taken over.
- **Not there yet:** if the app is killed in the middle of a run without being left first, that run is lost.
- **Checks:** 246 EditMode and 18 PlayMode tests, with cut, empty and altered files, both copies damaged, a disk that refuses, and an app closed in the middle of a run. A real-time run was left and continued: 39 coins saved when leaving, 104 at the end, one run counted. **Not checked:** a phone.

**The lanterns** (29 December 2026). The prices below are the first ones. The newer ones are in "Help, harder progress and a ready place for ads".

| Lantern | Sparks | Damage of each | Every | Unlocks at | Price |
|---|---|---|---|---|---|
| Tallow | 1 straight up | 1 | 0.24 s | start | free |
| Fan | 3, 14 degrees apart | 1 | 0.52 s | 200 m | 250 |
| Firework | 3 in a row | 1.7 | 0.64 s | 600 m | 600 |
| Prism | 2 at 40 degrees that bounce off the walls | 1 | 0.36 s | 1,600 m | 1,200 |
| Bullseye | a steady beam straight up, through enemies | 0.35 | 0.08 s | 3,200 m | 2,400 |

- **Names:** the user picked Bullseye for the GDD's Lighthouse lantern, because the fusion keeps that name (D11).
- **The numbers** started from Hell Fall's weapons and were changed until each lantern was best at what the GDD names for it. A test keeps that so: the Fan clears three side by side fastest, the Firework a guard without its shield, the Prism enemies at both walls, the Bullseye three in a stack. The Tallow plays exactly as before: 250 bot runs came out the same.
- **The shop:** a Lanterns button in the menu opens it. It shows the coins, and one tap buys and picks. Prices and heights are the GDD's. What he owns is in the save file.
- **Borrowed lanterns:** one that the player does not own hangs between 100 and 160 m of each floor, to one side, near a ring to hook it from. He carries it until the next floor begins, then his own comes back. None hangs on the first floor of the two opening runs, or once he owns all five. The towers are the same with and without it.
- **Wicks:** Twin Flame adds one spark to every pattern (one plain spark beside the beam). Glass Lamp and Heat work on all of them.

**To confirm:**
- **Shields still stop every spark**, as the GDD says. The Firework is best against guards only once the hook has stripped the shield: one row then finishes a guard.
- **The Bullseye's beam hurts an open boss.** Only the Lighthouse fusion spares bosses. Its beam already goes through enemies, so White heat adds nothing to it but the faster rate.
- **He may take a lent lantern by accident** and lose the one he paid for until the floor ends. It hangs to one side to make that rare. Only people can tell if it is rare enough.
- **His lantern looks the same whichever kind he carries**, because the GDD keeps lantern shapes for looks that never change power.
- **The Prism has a blind spot:** from the middle of the shaft it hits nothing straight above him until about 10 units up. Near a wall both sparks fly side by side. That is where it wants him, but it costs 1,200 coins.
- **One tap spends the coins.** There is no second question and no way back.
- The results screen does not say when a run unlocked a lantern.

**Checks:** 259 EditMode and 19 PlayMode tests. One of them buys a lantern before the first climb, climbs, closes the game and finds it still owned and paid. A bench of 400 towers for each floor found a place to hang one in 398, 400 and 393 of them. In a real-time run a bought Fan was swapped for a lent Prism and came back on the next floor, two bosses were beaten, and there were no errors. The shop was looked at on a short and a tall screen. **Not checked:** a phone, people, and whether the prices fit real income.

**The upgrades** (29 December 2026). The prices and counts below are the first ones. The newer ones are in "Help, harder progress and a ready place for ads".

| Upgrade | One level | Levels | Prices | For sale after |
|---|---|---|---|---|
| Coin Magnet | coins fly to him from 0.45 units farther | 4 | 60, 110, 210, 400 | start |
| Spark Power | +8% spark damage | 5 | 90, 180, 360, 720, 1,450 | start |
| Extra Flame | +1 flame | 3 | 150, 420, 1,200 | start |
| Long Arm | +0.3 hook reach | 4 | 100, 200, 400, 800 | a chain of 5 |
| Hard Hitter | +1 strike damage | 4 | 100, 200, 400, 800 | 10 strikes in one run |
| Heavy Throw | the Blaze drops 0.5 units more | 4 | 120, 240, 480, 950 | 3 hurled in one run |
| Deep Pot | +8% on every pot | 5 | 130, 270, 550, 1,120, 2,300 | 3 braziers lit in one run |
| Warm Start | a run begins with a chain of 3, Warm Heat | 1 | 3,000 | White heat |

- **Prices:** the first and last are the GDD's, the steps between grow evenly. With the lanterns they cost 21,960 coins. The GDD says about 22,000.
- **The shop:** an Upgrades button next to Lanterns in the menu. One tap buys a level. A locked one says what to do for it.
- **How it works:** each run gets its own copy of the numbers with his levels in it. The upgrades alone change nothing for a player without them: 250 bot runs came out the same. The change to the soup drops below does.
- **What counts:** a strike is a hook that does damage, to an enemy or a boss. Taking off a shield is none, and neither is a False Ring. The part of a coin that a small Deep Pot cannot pay goes on top of the next pot.
- **Six flames** stand in two rows of three.

**Measured with bots** (440 runs each, at full level):

| Upgrade | Height, plain / skilled | Coins on average, plain / skilled |
|---|---|---|
| None | 1,062 / 1,091 m | 206 / 187 |
| Coin Magnet | same | 223 / 206 |
| Spark Power | 1,068 / 1,105 m | 214 / 195 |
| Extra Flame | 1,513 / 1,667 m | 325 / 311 |
| Long Arm | 1,093 / 1,180 m | 162 / 182 |
| Hard Hitter | 1,068 / 1,105 m | 214 / 202 |
| Heavy Throw | 1,062 / 1,092 m | 206 / 193 |
| Deep Pot | same | 267 / 245 |
| Warm Start | 1,080 / 1,093 m | 224 / 197 |
| All | 1,557 / 1,844 m | 377 / 477 |

Boss fights, skilled bot, median of 60 runs for each boss (Stockpot, Overdue, Regulator): 30, 23, 25 s without, 25, 22, 22 s with full Spark Power, 18, 15, 17 s with full Hard Hitter.

**Soup drops at the Stockpot** (changed after the upgrades)

- **The problem:** with a longer reach he stays up at the pot's mouth, right where the drops fall back. They hit him there twice as often, and on the rope to the soup, where he cannot dodge, nine times as often. Bots that tap slowly (every 0.5 to 0.8 s) won 32% of the fights with the full Long Arm and 40% without, and 29% instead of 52% when they tapped at an even beat. The Long Rope wick did the same.
- **The change:** falling soup cannot hurt him while his rope is on the lid or the soup, nor for 0.1 s after. The arm and the hot lanes still can.
- **Now** (uneven taps): slow tappers win 74% with the full Long Arm and 73% without. Bots that time their catches win 64% either way. The other two bosses are not harder with a longer reach either.
- **The Stockpot is easier for everyone:** plain bots win 71% instead of 40%, and lose 1.5 flames instead of 2.2. The fight takes as long as before.

**To confirm:**
- **The Stockpot is easier now**, see above. **Decided: it stays this way.** If it is too easy for testers, the shelter can end with the rope: `bossSoupShelter` 0.01 instead of 0.1 (not 0, which turns it off). Then plain bots win 56% without and 58% with the full Long Arm, slow tappers 57% and 52%.
- **Drops pass through him on the rope** with no sign of it on the screen. One that was very close as he hooks may even count as Singed.
- **Long Arm still brings fewer coins** to bots, because longer ropes mean fewer hooks and so smaller pots.
- **Spark Power's first levels do almost nothing outside boss fights.** With the Tallow a Soot Sprite takes 2 or 3 sparks at every level, and a bare guard needs one spark less only from level 3 or 4 on.
- **Hard Hitter** matters for guards and bosses only. Everything else falls to one hook already. The last level is for bosses.
- **Extra Flame is by far the strongest**, and all three levels cost only 1,770 coins.
- **Heavy Throw** works (each meal drops the Blaze 3.5 units instead of 1.5), but changes no result for bots. The Blaze hurts them only once in 10 to 20 km.
- **A quick double tap buys two levels** when he has the coins. There is no second question and no way back.
- Nothing tells the player after a run that a new upgrade is for sale.

**Checks:** 280 EditMode and 20 PlayMode tests. In a real-time run with everything bought, before the change to the soup drops, two bosses were beaten, the coins added up and there were no errors. The shop, the menu and four and six flames were looked at on a short and a tall screen. **Not checked:** a phone, people, and whether the prices fit real income.

### 4C. Ads, purchase and measurement
- 5 opt-in rewarded ads with GDD caps: Second Wind, Double Coins, Head Start, Lantern Loan, Night Crate.
- Lamplighter Pass: every ad reward instantly, within the same caps. No forced ads and no paid random boxes.
- Player measurement for day 1 and day 7, consent screens, privacy policy.

**State** (30 December 2026): the five rewards and the pass are in the code, tested, and **switched off**. No ad button shows and no reward can be reached. There is no ad SDK in the project.
- **To switch on:** `Play Test Ads` on the `RewardOffers` component in the Game scene. It plays a stand-in ad, only in the Editor and in builds whose app ID ends in `.dev`. A real service needs one class with the `IAdService` interface, after D9.
- **How it is built, and the rules:** see "Help, harder progress and a ready place for ads".
- **To confirm then:** the shop offers one lantern to borrow at a time, by turns. The Head Start is not offered in the first two runs. The pass has no price in the GDD.

**The tester build** (29 December 2026): `EmberHook-testers.apk` with `Docs/TESTER_GUIDE.md`, for the questions of Gates 1 to 3.
- **Checks:** 280 EditMode and 20 PlayMode tests. 250 bot runs are bit for bit the same as before the ad work. Four runs in real time without errors: a new player to 921 m, one with all upgrades through three floors and two bosses, and two against the Stockpot (one lost, one won, with all three attacks).
- **Not checked:** this build on a phone, and people.
- **To confirm:** Unity's engine diagnostics are on in the project settings, so builds may send technical data to Unity. Decide before the store's data safety form.

**The UI and art audit** (29 December 2026): 13 findings, all fixed. The list, what stays as it is, and the checks are in `Docs/UI_ART_AUDIT.md`. The rules of the climb did not change.
- **To confirm:** the pot under the coins instead of under the chain, DONE in stone instead of gold, and the copper bricks of the Clockwork.

**The eight avatars** (29 December 2026; four goals are higher now, see "Help, harder progress and a ready place for ads"). The user asked for them, so they come before Phase 5 and unlock by milestones, not by rows of windows as the GDD says. A look never changes power. Each has all frames of the first hero in the same places: 46 for the body, 16 for the arm, 16 for the scarf, 15 for the lantern, and one asleep for the locked alcove.

| Avatar | Unlocks when he | New bot, at run | Regular bot | Skilled bot |
|---|---|---|---|---|
| Lamplighter | starts | 0 | 0 | 0 |
| Sweep | climbed 5,000 m in all | 8 to 11 | 4 to 5 | 4 to 5 |
| Cook | beat a boss | 18 to 44 | 3 to 7 | 3 to 10 |
| Librarian | banked 4,000 coins in all | 31 to 35 | 14 to 18 | 13 to 17 |
| Clockmaker | passed 1,600 m in 10 runs | not in 300 | 32 to 34 | 27 to 32 |
| Knight | beat 25 bosses in all | 188 to 215 | 39 to 46 | 33 to 38 |
| Moonkeeper | banked 30,000 coins in all | 141 to 157 | 76 to 78 | 59 to 67 |
| Ember King | climbed 4,000 m in one run | not in 300 | not in 400 | once or more in 400 |

- The bots are stronger than the GDD's players (new: 911 m and 138 coins a run against 550 m and 88; regular: 1,620 m and 375 coins against 1,050 m and 243), so real players will unlock later than the table says. They also never learn: the new bot gets the Moonkeeper before the Knight and never the Clockmaker. The numbers are `avatarNeeds` in `ClimbTuning`.
- The save (version 2) counts meters, coins, bosses and good runs over all runs. An older save gets credit for what it can prove: its best height, its coins, and what it spent.
- A new avatar is shown after the run, also when he gives up, or at the next start if the phone closed the game.
- All looks keep the pointed hood, a cyan scarf and a lantern (Art Bible). The pictures come from `lib/outfits.mjs` in the generator.
- **To confirm:** the milestones above. Rows of windows (Phase 5) will need another prize, or more looks.
- The tester build is older than this work.

**The menu, goals and rewards update** (30 December 2026). The user asked for it, after a comparison with Hell Fall and its systems report. It brings two parts of Phase 5 forward: the 40 windows and the three daily tasks. The rules of the climb did not change.

What was weak, and what was done:

| Gap | Before | Now |
|---|---|---|
| Nothing to come back for | Shop and avatars only | **Three tasks a day**, one easy, one medium, one hard, 60 + 90 + 150 coins, paid by themselves. The day alone picks them, by how high he has climbed. A clock turned back by one day gives no new ones. Turned back farther, or forward, it does: the game asks no server |
| The tower on the menu stayed dark | 40 painted windows, the lowest floor behind the buttons | **40 goals light the 40 windows for good.** New ones light up one by one on the menu. The tower was drawn again, so all floors can be seen |
| No list of goals | - | **GOALS**, a new screen: today's tasks, and one floor of windows at a time. A tap on a window tells what lights it and how far he is |
| Dead results | Five numbers and the next height | The numbers run up, NEW BEST! pops, and lit windows, finished tasks and new things in the shop get up to three lines, with "AND 4 MORE" for the rest |
| The next goal was always the next height | - | In this order: what he just missed, what this run can pay (with a button to the shop), then the nearest of all goals. "SO CLOSE!" only for a real near miss: 100 m, or half a boss fight |
| A plain menu | Name in the game font, no numbers | Drawn title, best height, coins, windows relit, and the climber he wears swinging on his rope. Icons on the four buttons. A gold dot when something new waits behind one |
| Silent buttons | No sound, no answer to a price he cannot pay | A tap sounds. A price too high clinks low and shakes. Buying rings, and the new level blinks |
| Upgrades were only words | "2/4" | An icon each, and a pip for each level |
| No mark of the best climb | - | Two flags and a dashed line hang where his best climb ended, and NEW BEST! shows when he passes it |

**The windows, a draft to confirm (D12)**

| Floor (coins each) | Goals |
|---|---|
| Kitchens (20) | climb 150 m; chain X8; hurl 10 in all; light a brazier; light a wick; climb 500 m; crush 20 in all; get singed; fetch a fallen lantern; bank 100 coins in a run |
| Library (40) | climb 1,000 m; chain X15; burn 100 with sparks; take 2 with one hook; find a secret door; beat the Stockpot; land with a pot of 80; climb 600 m unhurt; 3 daily tasks; climb 10,000 m in all |
| Clockwork (60) | take 3 with one hook; chain X30; 5 braziers in a run; beat a boss unhurt; 500 coins in a run; climb 2,000 m; fuse two wicks; hurl 100 in all; 10 clean catches in a run; beat 10 bosses in all |
| Spire (100) | beat the Overdue; chain X60; 1,000 coins in a run; 1,000 m unhurt; 10 secret doors; climb 3,200 m; crush 500 in all; 30 daily tasks; climb 100,000 m in all; beat the Regulator |

**How fast it goes** (bots that buy upgrades as they can, eight runs a day, three careers each; the bots are stronger than real new players)

| | New bot | Regular bot | Skilled bot |
|---|---|---|---|
| Windows lit in the first run | 5 to 13 | 7 to 13 | 10 to 13 |
| Runs with a new window, upgrade, avatar or finished task, of the first 10 | 5 to 9 | 7 to 10 | 9 |
| The same, of the first 20 | 11 to 15 | 14 to 18 | 15 to 16 |
| Windows lit in all | 26 to 27 after 64 runs | 37 to 38 after 96 | 39 after 120 |

- No bot beat the Regulator, so nothing has shown yet that the last window can be reached. New and regular bots never try a clean catch.
- Sweep, Cook and Librarian unlock at about the same runs as before. The four later avatars were not measured again.

- All 40 together pay 2,200 coins, a tenth of what the shop costs. Coins from windows and tasks do not count for the avatars, which ask for banked coins.
- "Take 2 with one hook" counts the thrown enemy and those it hits.
- A full row gives no hood or scarf, as the GDD wants: the eight avatars have milestones already.
- The title is one sprite. If the name check (D2) finds another name, only its letters change.
- **Taken from Hell Fall:** numbers that run up, the new best moment, one next goal chosen by rules, dots on the menu, the shake of a refused tap, a line at the best height, tasks picked by the day. **Not taken:** its dailies can be rolled again by turning the clock back one day, its game over screen hides unlocks, and one class runs all screens.
- **Left out:** the Daily Tower (needs D13 and D14), starting wicks (their price waits for real income), a picture to share.
- The scene is built by `Tools/scene_builder/ArtBuilder.cs`. It lies in the repository now, outside `Assets`, so no build contains it.
- **To confirm:** the 40 goals, the coins (20, 40, 60, 100 and 60, 90, 150), the tasks, and the drawn title.
- **Checked:** all 335 tests pass (308 of the rules, 27 in the real scene). The climb gives the same result bit for bit as before. The scripts compile for Android. Two real runs in real time, one given up and one lost to the Blaze, from the climb over the results to the menu: 0 errors, 16.7 ms a frame in the Editor. Screenshots of the menu, goals, results and upgrades at 1080x1920, 720x1280, 1080x2400 and 1812x2176.
- **Not checked:** on a phone, and nobody has listened to the new button sounds. The last window (the Regulator) has not been reached by any bot.

**Candles, moving bosses and short words** (30 December 2026). The user asked for all three. The candles are not in the GDD.

*Candles that heal*
- A small candle hangs in the tower about every 600 m, the first one between 220 and 280 m, and in the first two runs only above the rooms that teach (496 m). A touch gives one flame back, never more than he can carry. With all flames it pays 5 coins.
- Never in an arena, where beating the boss heals already. The Blaze takes those he leaves behind. They have their own random numbers, so every tower is the same as before.
- He sees "+1 FLAME", the flame in the row hops, gold sparks fly, the phone buzzes lightly, and the brazier's sound plays higher. The hop also shows for the Warm Heart and for a beaten boss, which used to heal without a sign.
- Every 400 m was too much: a plain bot that always goes for them beat the first boss in 43% of runs instead of 19%.

| First boss beaten, 400 runs for each bot | Before this update | Bosses move, no candles | Now, always goes for candles | Candles in a run |
|---|---|---|---|---|
| Plain | 23% | 12% | 22% | 0.8 |
| Banks at ledges | 6% | 1% | 5% | 0.7 |
| Skilled | 46% | 51% | 60% | 0.9 |
| Best | 37% | 52% | 62% | 1.0 |

- Strong players gain the most. These bots play to a fixed beat and always go for a candle, so "now" is an upper estimate.
- In whole careers such bots earn more coins in a run: new 107 to 127, regular 361 to 377, skilled 428 to 474. Regular ones light 38 windows instead of 37, and late avatars come a few runs sooner.

*Bosses that move*
- Each drifts from side to side, bobs, rears up while it warns, leans into the attack and jerks when struck. The moth flies up before it dives and comes back from above. The owl hardly rises, because his eyes are right under the health bar.
- Only the body moves. Lanes, arms, dive and pendulum hurt the same places at the same times. Only soup and feathers start from where the body is.
- It holds still while his rope is on it, and the moth also while a bookcase pins it.
- How hard it is, with 300 bots of mixed speed for each (`bossDrift` 0 turns it off):

| Wins with 3 flames, still / moving | Regular | Skilled | Taps blindly |
|---|---|---|---|
| Stockpot | 78 / 83% | 73 / 80% | 80 / 70% |
| Overdue | 97 / 96% | 73 / 68% | 35 / 41% |
| Regulator | 64 / 76% | 58 / 66% | 5 / 15% |

- A fight takes as long as before, within 1 second. The Regulator got about 10 points easier, and less room to move did not change that. The Stockpot got about 10 points harder for blind tapping.

*Short words*
- **The row of wicks now tells what each one does, before he chooses.** Until now it showed only names. The numbers come from the tuning, so they cannot go stale.
- A new wick, fusion or borrowed lantern shows its picture, a big name and one short line.
- Goals, tasks, upgrades, lanterns, avatars, offers and results say the same with fewer words, number first where it helps. "IN 1 RUN" and "IN ALL" stay, because they are different goals.

- The playtest log is `playtest_log_7.csv` now, with `candles` at the end. `EmberHook-candles.apk` is the first build with it, and `TESTER_GUIDE.md` describes that one.
- **Checked:** all tests pass (320 of the rules, 27 in the real scene). With candles and boss movement at 0 the climb is bit for bit the same as before. One fight with each boss in real time: 0 errors, 16.7 ms a frame in the Editor. Screenshots at 1080x1920, 720x1280 and 1080x2400. The scripts compile for Android.
- **Not checked:** on a phone, and nobody has listened to the candle's sound.

**Help, harder progress and a ready place for ads** (30 December 2026). The user asked for all three.

*How to play*
- A "?" at the top left of the menu opens it. Five pages: Tilt, Hook, Fight, Flames, Goal. Each has a small moving picture made of the game's own sprites, and three or four short lines with icons.
- It never opens by itself, because the first runs teach by playing. The "?" has a dot until the first run is over or he has looked.
- The words are in `HowToWords`, the pages in the Game scene. The only new pictures are the phone that tilts.

*Harder progress*

| Upgrade | Prices before | Prices now |
|---|---|---|
| Coin Magnet | 60, 110, 210, 400 | 60, 110, 300, 700 |
| Spark Power | 90, 180, 360, 720, 1,450 | same |
| Extra Flame | 150, 420, 1,200 | 150, 600, 3,000 |
| Long Arm | 100, 200, 400, 800 | 100, 200, 600, 1,400 |
| Hard Hitter | 100, 200, 400, 800 | 100, 200, 600, 1,400 |
| Heavy Throw | 120, 240, 480, 950 | same |
| Deep Pot | 130, 270, 550, 1,120, 2,300 | 130, 270, 800, 1,900, 3,500 |
| Warm Start | 3,000 | 4,000 |

| Lantern | Price before / now | | Avatar | Goal before / now |
|---|---|---|---|---|
| Fan | 250 | | Librarian | 4,000 / 6,000 coins banked in all |
| Firework | 600 / 700 | | Clockmaker | 10 / 20 runs past 1,600 m |
| Prism | 1,200 / 1,800 | | Knight | 25 / 50 bosses in all |
| Bullseye | 2,400 / 4,000 | | Moonkeeper | 30,000 / 45,000 coins banked in all |

- Heights that unlock lanterns, what opens an upgrade, and the Sweep, Cook and Ember King stay. Higher counts to open upgrades were tried and taken back: they only held weak players up.
- **Lantern mastery is new.** Each lantern has three steps. A step needs foes that this lantern's sparks beat (30, 120, 300 in all runs together) and then coins (250, 600, 1,400). Each step makes that lantern fire 5% faster, 15% at most. A lantern from a room or from an ad teaches nothing.
- **The whole shop costs 42,710 coins** (it was 21,960). The GDD allows 45,000. At the GDD's 243 coins for a regular run that is about 176 runs, without goals and daily tasks.
- **Nobody loses anything:** levels, lanterns, avatars and open upgrades stay in the save. Coins that he spent count at the old prices.

Three careers of each kind of bot, old numbers / new numbers. The bot is the same for both:

| | New | Regular | Skilled |
|---|---|---|---|
| Runs with something new, first 10 | 7.0 / 6.7 | 9.7 / 9.7 | 8.7 / 9.0 |
| Runs with something new, first 20 | 13.3 / 12.3 | 17.0 / 17.0 | 16.3 / 17.0 |
| Runs with something new, first 40 | 24 / 24 | 28 / 29 | 23 / 27 |
| Whole shop finished at run | not in 64 | 53 in one of three / 88 in two of three | 33 to 39 / 81 to 85 |
| Librarian at run | 23 to 30 / 34 to 43 | 12 to 18 / 18 to 22 | 10 to 13 / 16 to 19 |
| Clockmaker at run | not in 64 | 19 to 30 / 39 to 40 | 16 to 20 / 30 to 31 |
| Knight at run | not in 64 | 29 to 38 / 58 to 64 | 22 to 30 / 48 to 54 |
| Moonkeeper at run | not in 64 | 65 to 77 / not in 96 | 47 to 53 / 67 to 79 |

- A new player sees about one new thing less in the first 20 runs. A regular one can only finish the shop after 3,200 m, where the Bullseye goes on sale.
- The bots earn more than the GDD's players, so people will need more runs than the table says.
- At full mastery of the Tallow a skilled bot with 3 flames wins 67% of boss fights instead of 61%. The other four were not measured against bosses. Each lantern stays best at its own job, a test keeps that so.

*Ready for ads, without ads*

| Place | What it is for | Pays | Most in a day |
|---|---|---|---|
| Second Wind | revive | goes on with 1 flame, once in a run | no daily limit |
| Double Coins | bonus after a run | the run's banked coins once more | 5 |
| Night Crate | extra daily reward | 150 coins | 1 |
| Head Start | bonus before a run | one of three wicks, not in the first two runs | 3 |
| Lantern Loan | try before he buys | one lantern for one run | 2 |

- **To plug in a service later:** write one class with `IAdService` (`Ready`, and `Show`, which answers true only when the ad was seen to its end), and give it to `RewardOffers.Ads`. Nothing else in the game knows about ads.
- **Validation:** `Reward.Offer` is the only place that makes a reward, and it decides the amount and checks the rules. `PlayerSave.With` checks the daily count again when it pays. A service that answers twice pays once. An ad that ends after midnight still pays. A clock turned back by one day gives no new ads.
- **Ads never unlock:** a test takes every ad of 400 days and finds avatars, goals, mastery, records and banked coins unchanged. All of it can be reached by playing, and the careers above were played without ads.
- **Limit:** all of this is checked on the phone only, like the save file. A game server would be needed against cheaters.

- The playtest log is `playtest_log_8.csv` now, with `mastery` at the end. `TESTER_GUIDE.md` still describes `EmberHook-candles.apk`, which does not have any of this. (Since the next build, `EmberHook-branding.apk`, it does.)
- **Decided** (30 December 2026): lantern mastery stays as built: +5% fire rate per step, after 30, 120 and 300 foes, for 250, 600 and 1,400 coins. The GDD names lantern mastery but not what it does.
- **To confirm:** the new upgrade and lantern prices and the higher avatar goals. Many of them differ from the GDD.
- **Checked:** all tests pass (341 of the rules, 35 in the real scene). The 16 ad tests that waited run with the others now. Without mastery the climb is bit for bit the same as before. One run in real time to 1,053 m: 0 errors, 16.7 ms a frame in the Editor. Screenshots at 720x1280, 1080x1920 and 1080x2400. The scripts compile for Android.
- **Not checked:** on a phone, and with people. Bots do not say whether the later prices feel fair. No real ad service has been tried.

**App icon and studio intro** (30 December 2026). The user asked for both.

*Icon*
- The Art Bible's picture: the hooded hero on a cyan rope, his lantern glowing, the Blaze below. 32 colors, hard edges, no letters.
- Drawn by `generators/14-icon.mjs` in the emberhook-generator on 54 x 54 pixels, so it grows by whole numbers to 432, 324, 216, 162 and 108. Only 81, for very old screens, is averaged.
- Two layers, as Android wants: hero, rope and lantern in front, night and Blaze behind. Android 8 is the oldest we support, so no older icon kind is needed.
- `Assets/Branding/Icon/icon_store_512.png` is for the store page.

*Startup*
- `Intro.unity` is the first scene now. It plays the portrait video from `Pixel-core/48Bit-Studios-Intro` as it was delivered: 4.4 s with its sound, from black to black. It fills every screen shape, and only plain red is cut off.
- The game loads from 2.35 s on, while the logo stands still. Then a dark cover flies up off the menu, the same as between other screens.
- A phone that cannot open the video goes to the game after 2 s at most. A test breaks the video on purpose. If the video opens but then hangs, the game comes about 6.4 s after the video should have started. That case has no test.
- Unity's own splash is off, which this Unity version allows with the free license. The game names Unity nowhere on screen.
- `Tools/scene_builder/BrandingBuilder.cs` sets the icons, turns the splash off and builds the scene.
- It plays at every start and cannot be skipped.

- **Checked:** all tests pass (343 of the rules, 37 in the real scenes). The whole start was watched in real time in the Editor at 720x1280, 1080x2400 and 1536x2048: 4.6 s to the menu, 0 errors. `EmberHook-branding.apk` was built (37.5 MB, 0 errors) and opened: all 12 icon layers are in it pixel for pixel, the video is in it unchanged, the intro is the first scene, the start window is black, and Unity's video shaders for Android are in it. The splash and its logo are off in the settings this build used. The APK itself does not show that: a search for splash names finds nothing in older builds with the splash either.
- **Not checked:** on a phone. Look at the icon on a real home screen, at how smoothly the video runs, and at the moment before it: Android itself shows the app icon first, and the engine loads behind black.

### 4D. Mobile, testing and store
- Performance on a low, middle and high Android phone. Proposed targets: steady 60 fps on the middle phone, 30 fps minimum on the low one, no memory growth over 30 minutes.
- Interruptions: calls, app switching, lost connection during an ad, low battery mode.
- iOS build and device test.
- Balance against the GDD's three player types. If real tests agree that only 5% of new players' runs reach the first boss, slow the Blaze for the first ten runs.
- Store page, age rating, data safety form, internal test, then closed test.

**Part 1: what needs no phone** (30 December 2026)

| Checked in the Editor | Result |
|---|---|
| The sound device changes, as when a headset comes or goes (played with an audio reset, not a real headset) | **Was broken:** all music stopped and never came back. Fixed, with a test. The song starts again, its layers together |
| Notifications pulled down over the game | On Android the game may run on under them. It now pauses and saves as when he leaves the app. **This part only works on a phone, so it is not tested yet** |
| 60, 30 and 20 fps | The run keeps its speed, the bot climbs 24, 23 and 21 m/s (one 13 s sample each), the music layers stay together. Three taps in a row, each shorter than a frame, all count at 20 fps (with a test) |
| Garbage | About 0.5 KB a frame from the game's own code. Nothing to fix |
| Memory | 32 minutes of play at 4x speed, 21 runs with the shops and avatars between them: no growth after the first 16 minutes (2,165 MB with the Editor, 547 MB graphics, 16,427 objects). Those runs ended below 2,500 m, so one more run of 10 minutes went through all three floors to 10,800 m: flat after the first time through. How much the game takes on a phone is not known |
| The APK (`EmberHook-avatars.apk`, built before the two fixes above) against Google Play's technical rules | Targets API 36, 64-bit, and every library fits 16 KB pages |

**Still open before the store**
- **Needs a phone:** frame rate, heat, battery, touch and tilt feel, tilt after coming back to the app, a real call, a real headset, low battery mode.
- **Needs you:** the final app ID (D10; a new ID is a new app, without the old saves), store account and upload key, the name check (D2), the company name (still `DefaultCompany`; it also moves the Editor's own save), and whether Unity's engine diagnostics stay on, which the data safety form must say.
- **Needs a build change:** Play takes an app bundle (AAB), not an APK, and a higher version code for every upload.
- **Extra weight in the APK:** AI Assistant, Tutorials, Visual Scripting and the Welcome page are in the build, and the game uses none of them. Decide with the next build.
- **Play's own limits:** icon 512 x 512, feature graphic 1024 x 500, 2 to 8 phone screenshots whose long side is at most 2.3 times the short one, name 30, short text 80, full text 4,000 characters.

**Deliverables:** store-ready build, 3 floors, working shop and ads, measurement dashboard, balance report.

**Milestones**
- **M4a:** 3 floors playable from start to 4,800 m.
- **M4b:** shop, ads and purchase work with test accounts.
- **M4c:** closed store test complete.
- **M4d:** live in the chosen soft launch market.
- **Gate 4:** day 1 reaches 32% and day 7 reaches 8%. If not, fix what the GDD names for each before adding content.

---

## Phase 5: Launch

**Goal:** the complete first release.
**Depends on:** Gate 4, decisions D12 to D14

**Build**
- **Storm Spire:** wind with flags 1 s ahead; Cinder Hound; The Blaze King; green Soot Sprite.
- **Beacon** at 6,400 m: the tower glows for 3 seconds, then the **Second Night** begins with two rules at once, boss twists and a faster Blaze. Later nights stack more.
- **Daily Tower:** one shared layout, twist and set of wick offers a day, three attempts.
- **Three daily tasks** and **40 windows** with goals: built on 30 December 2026, see 4C. Full rows still have no prize of their own, because the eight looks have milestones.
- Last 4 rooms, making 32. Storm Spire art, music and boss track.

**Release preparation**
- Full regression, device and accessibility pass, final balance and performance pass.
- Rights check on every sound, font and image; in-game credits.
- Final store pages, icon, screenshots, staged rollout, crash monitoring, a tested rollback plan.

**Deliverables:** release build, full test report, credits and license list, store pages.

**Milestones**
- **M5a:** all content in, no new features after this point.
- **M5b:** release candidate with no known crash or save-loss bug.
- **M5c:** public release.
- **Gate 5:** day 30 holds at 2.5%.

**Not in the first release:** player battles, chat, guilds, seasonal passes or a story mode.

---

## Decisions needed

None of these block Phase 0 or Phase 1.

| # | Decision | Needed by | Recommendation |
|---|---|---|---|
| D1 | Android first, or both platforms together? | Phase 4 | Android first. This PC has no iOS module for this Unity version, and iOS builds need a Mac or a cloud build service |
| D2 | Is the name (now Ember-Hook) free to use? | Phase 3 | Do the trademark check before the title art and icon |
| D3 | What happens above the last finished floor? | Phase 3 | Repeat finished floors at the harder tier until the next one exists. **Built this way, not yet confirmed** |
| D4 | Which 8 wicks go in the slice, and what is behind secret doors? | Phase 3 | **Decided:** Long Rope, Double Knot, Wildfire, Twin Flame, Bowling Ball, Bad Taste, Spare Candle, Warm Heart. A secret door pays 25 coins |
| D5 | Boss attack patterns | Phase 3 for the Stockpot, Phase 4 for the rest | **Decided for The Regulator:** falling weights and a pendulum, then three feathers below 45% health. **Decided for the Stockpot:** Soup Lob and Arm Slam, then Boil Over below 45% health. **Decided for The Overdue:** loose pages and a dive, then a page storm below 45% |
| D6 | Fish Audio's role and plan | Phase 3 | Its public API lists no music or sound effect endpoint, and Hell Fall's notes say the free plan is non-commercial. Use it only for creature voices on a paid plan, or not at all. 3D did not need it |
| D7 | How often do wick choices appear? | Phase 4 | **Decided:** one row per floor (300, 1,900 and 3,500 m). With half of a pair burning, the next row always offers the other half |
| D8 | Middle upgrade levels, mastery and starting wick prices | Phase 4 | Upgrade levels: raised on 30 December 2026, to confirm. Mastery: **decided**, +5% fire rate per step. Starting wicks: set them from income data |
| D9 | Ad, purchase and measurement services | Phase 4 | Choose together, since they share consent rules |
| D10 | Store accounts and permanent app ID | Phase 4 | The ID cannot change after the first upload |
| D11 | "Lighthouse" is both a lantern and a fusion | Phase 4 | **Decided:** the fusion keeps the name. The lantern is the Bullseye |
| D12 | The window goals | Now | Drafted and in the game, see "The menu, goals and rewards update". Please approve or change |
| D13 | Does the Daily Tower need online scores? | Phase 5 | The GDD wants fair comparison but names no leaderboard. An online one adds a server and privacy work |
| D14 | Daily twists and Second Night boss twists | Phase 5 | I draft, you approve |

## Main risks

| Risk | Where it is handled |
|---|---|
| The hook picks the wrong target | Phase 1, before anything is built on top of it |
| Two inputs are too many | Phase 1, one-thumb comparison |
| Final art is made for mechanics that change | Art starts only after M3a |
| A room leaves the player stuck | Automatic room check from Phase 2 |
| The rising Blaze feels stressful | Playtests at Gates 1 to 3; slow it before removing it |
| Sounds that cannot be sold | License recorded when each file is added, not at the end |

## Waiting times outside our control

There are no dates in this plan, because each gate depends on playtest results. These waits are known:
- Google Play: personal accounts created after 13 November 2023 need 12 testers for 14 days in a row before production access.
- Day 7 and day 30 results need at least 7 and 30 days after players install.
- Store review, trademark search, and ad and purchase account approval.

## Rules for every phase

1. Test in the Editor for now, and make no Android build until asked (decided 2026-12-29). Anything only a phone can show stays open: M0, M1b, frame rate and touch feel.
2. Keep tuning values in data files, not in code.
3. Finish a phase with passing tests, no console errors and a short report.
4. Add nothing outside the GDD without approval.
