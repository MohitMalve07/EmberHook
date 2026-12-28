# Hook & Ember: development roadmap

**Date:** 2026-12-28
**Project:** EmberHook, Unity 6000.6.5f1, URP 2D
**Sources of truth:** *Hook & Ember: game design document* and *Hook & Ember: art bible* (both Dec 28, 2026)
**Status:** Phases 0, 1 and 2 built and tested in the Editor. M1a, M2a, M2b and M2c are done. M0 and M1b need a real phone, and Gates 1 and 2 need people to play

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
- **M1b:** both controls are playable on a phone, and one is chosen. Check that tap-anywhere does not clash with hold-to-swing or drag.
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

- **Open question: mashing beats skill.** Two rules probably cause it together: a hit has no recharge (GDD), and a tap at any point in a zip is kept for the next ring (our choice, so an early tap is never a miss). Unchanged until people have played it. Phase 2's enemies may also punish it.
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
- Getting hurt loses the pot but not the chain. Only landing or a Thornball bounce ends a chain, and a bounce keeps the pot. **This is the most important one to decide before Gate 2:** a player who never lands reaches White heat by about 180 m and stays there, so only the pot is ever at risk. Bots that never land hold chains of 70 and more.
- Sprites, Guards and Moths cannot hurt the hero while the rope is out: flying, pulling or swinging. A Thornball always can.
- The 5 coins for a hurled enemy, loose coins and hidden coins go straight to the bank, not into the pot.
- Hooking an enemy fills the pot on every hook, even if it survives. A spark kill within 1 s of the hook also counts as a throw.
- An enemy hit by a thrown body takes strike damage or loses its shield. It does not become a second thrown body, because that is the Bowling Ball wick.
- Every run leaves its own fallen lantern, so up to three can wait at once.
- A brazier pays double once and then works like a ledge. Unlit ones show glowing coals, because a plain gray bowl disappeared against its ledge.
- After a shove, the 14 unit limit loosens and tightens again at 0.5 units/s. Otherwise the shove would be undone at once whenever the player is far ahead.
- Sparks fly at 26 units/s. Hell Fall's 16 is slower than the zip.
- Our own numbers: a shield drops 3 coins, a treasure pays 25, a hidden coin 1. Tiers start at 0, 800 and 2,000 m, as in Hell Fall.
- Secret doors wait for decision D4.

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

### 3B. Art and animation
- New Pixel-Core generator at `D:\Unity Projects\Pixel-core\emberhook-generator`, based on the Dungeoneers one. That already enforces a locked 32-color palette and no soft transparency.
- Checks from the Art Bible: Cinderglow 32 only; gold, pink-crimson and cyan rules; F4 or L0 edge on every danger; wall lightness at most 31; black silhouette, grayscale and green-blind sheets.
- The full Kitchens art list: hero with 8 actions plus scarf and lantern layers, 3 enemies, Stockpot, Blaze with 4 moods, walls in 3 light versions, props, ring, brazier, chandelier, pan rack, coin, treasure, secret door, 8 effects, 8 wick icons, font, panel, 3 button types, health flames, tower menu with 40 windows dark and lit, app icon.
- File names: `type_name_action_frame.png`.

### 3C. UI/UX
- HUD: flames and coins top left, height top right, hook control as chosen at Gate 1, chain counter, boss bar.
- Tower menu, results screen with one next goal and the Fallen Lantern height, pause.
- Settings with separate off switches for shake, flashes and vibration.
- The windows are art only here. Their goals arrive in Phase 5.

### 3D. Audio and VFX
- Music: menu, Kitchens, and a boss track using the Kitchens lead sound. The Kitchens track has four synced layers driven by Heat.
- Information sounds with the Art Bible's priorities: warnings above hook hits, rising hook notes up to 40%.
- The 8 effects with their shapes, particles, camera and vibration values. Burst limit 24, pool of 128.
- Sources: Openverse for real-world sounds, code synthesis for music and retro effects as in Hell Fall. See D6 for Fish Audio. License and credit recorded for every file.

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
- **Library:** ledges burn away 1.2 s after landing; Page Moth, Bellows Imp; The Overdue.
- **Clockwork:** rings ride on gears; False Ring; The Regulator.
- Floor rules built as separate modifiers that can stack, because the Second Night needs two at once.
- 7 more wicks, making 15, and the 4 fusions: Chain Lightning, Wrecking Ball, Gold Fishing, Lighthouse.
- 16 more rooms, making 28: 6 for any floor, 4 Library, 4 Clockwork, 2 special.
- Art, music, boss tracks and readability check for both floors.

### 4B. Progression and economy
- 5 lanterns: Tallow, Fan, Firework, Prism, Lighthouse. Borrowed lanterns in rooms.
- 8 upgrades, each unlocked by using what it improves: Coin Magnet, Spark Power, Extra Flame, Long Arm, Hard Hitter, Heavy Throw, Deep Pot, Warm Start.
- Lantern mastery and starting wicks, priced after measuring real income from Phase 3.
- Full save with versioning, backup and damage recovery.
- Economy simulation: the shop costs about 45,000 coins, or about 185 regular runs.

### 4C. Ads, purchase and measurement
- 5 opt-in rewarded ads with GDD caps: Second Wind, Double Coins, Head Start, Lantern Loan, Night Crate.
- Lamplighter Pass: every ad reward instantly, within the same caps. No forced ads and no paid random boxes.
- Player measurement for day 1 and day 7, consent screens, privacy policy.

### 4D. Mobile, testing and store
- Performance on a low, middle and high Android phone. Proposed targets: steady 60 fps on the middle phone, 30 fps minimum on the low one, no memory growth over 30 minutes.
- Interruptions: calls, app switching, lost connection during an ad, low battery mode.
- iOS build and device test.
- Balance against the GDD's three player types. If real tests agree that only 5% of new players' runs reach the first boss, slow the Blaze for the first ten runs.
- Store page, age rating, data safety form, internal test, then closed test.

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
- **Three daily tasks,** up to 300 coins in total.
- **40 windows** with goals; full rows unlock hoods, scarves and lantern shapes that never change power.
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
| D2 | Is the name free to use? | Phase 3 | Do the trademark check before the title art and icon |
| D3 | What happens above the last finished floor? | Phase 3 | Repeat finished floors at the harder tier until the next one exists |
| D4 | Which 8 wicks go in the slice, and what is behind secret doors? | Phase 3 | Two each from Hook, Lantern, Hurl and Survival. Secret door contents are yours to choose |
| D5 | Boss attack patterns | Phase 3 for the Stockpot | The GDD gives each weakness but not the attacks. I draft, you approve |
| D6 | Fish Audio's role and plan | Phase 3 | Its public API lists no music or sound effect endpoint, and Hell Fall's notes say the free plan is non-commercial. Use it only for creature voices on a paid plan, or not at all |
| D7 | How often do wick choices appear? | Phase 4 | The pacing chart shows one per floor. A typical skilled run (2,280 m) sees only two, so fusions would be rare. Favour the matching half in the second offer |
| D8 | Middle upgrade levels, mastery and starting wick prices | Phase 4 | Set them from Phase 3 income data |
| D9 | Ad, purchase and measurement services | Phase 4 | Choose together, since they share consent rules |
| D10 | Store accounts and permanent app ID | Phase 4 | The ID cannot change after the first upload |
| D11 | "Lighthouse" is both a lantern and a fusion | Phase 4 | Rename one |
| D12 | The remaining window goals | Phase 5 | The GDD gives one example of 40. I draft, you approve |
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
