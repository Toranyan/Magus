# Magus vertical slice — goals, plan and estimate

Dec 19, 2026 · the plan for building the game in `Docs/SPEC.md` up to a playable vertical slice. What the slice *is* lives in the spec; this file says how we get there, how long it takes, and what was decided.

Estimates are **hours of working sessions** with Claude writing code and you running it in Unity, at MagusDuel's measured pace (a rules core, an AI duel, a duel screen and menus in about six hours). **You** marks work only you can do: playing in Unity, wiring scenes and prefabs, maps, animation, art and story writing.

## Goals

What the slice has to show, and how each is checked.

| # | Goal | Done when |
|---|---|---|
| G1 | **The counter loop is the fun** | Playtest: a new player, after room 1's lesson, counters each of the three intents unprompted by room 4, and says the counter is the best moment |
| G2 | **Knowledge beats execution** | A player who knows the enemies clears a room with less than half the damage taken of one who only dodges (spec, Numbers to hit). No windup is under 0.6 s |
| G3 | **A full run, start to end** | Title → intro → Sanctum → 7 rooms → boss → run summary → Sanctum, with no debug tools, in 20–25 minutes |
| G4 | **Runs differ** | 12 spells, 13 runes, a fork, and unlocks that change what's offered; two runs with different starting loadouts play differently |
| G5 | **Losing teaches** | After a death, the run summary and the Codex show what was learned and what it unlocked; a second run reaches further for most testers |
| G6 | **It can be shown** | A Windows build from `Magus > Build > Windows > Release` plays the whole slice |

## Where the slice starts

Checked in the code and docs on Dec 19, 2026, not in Unity. Rows per feature are in `Docs/FeatureStatus.md`.

- **Reused as is:** movement, follow camera, `Unit` HP, the damage pipeline (`DamageDealer`, `DamageReceiver`, `DamageInfo`, `AoEDamageDealer`), projectiles and pooling, the AoE telegraph executor (Meteor), modifiers, the status effect controller, loot and pickups, `UnitSpellInstance` cooldowns and cast times, `SpellCastIndicator`, damage numbers, story, dialogue, cutscenes, checkpoints, save, build system, title, the intro.
- **Changed:** `SpellMasterData` (kind, status, ward fields), `PlayerController` (3 slots, dodge, Tab), `EnemyController` (intent patterns), `DamageInfo` (kind, element, prepared), `Unit.ReceiveDamage` (wards), `PlayerProgression` (Aether), `UIBattleView` (HUD), `BattleController` (run flow instead of respawn on death).
- **New:** the combat rules core and its tests, intents, wards and the wall, the four statuses with Rupture, Resonance, Poise, dodge, 12 spells (about 8 executors, several reused), 4 enemies and a boss, the HUD, the run (rooms, waves, doors, rewards, runes, attunement, Shrine), Codex and unlocks, the Sanctum, the room 1 lesson, the slice's story beats.
- **Removed:** mana, XP and levels, the legacy Ability classes, the 5-slot spell array.

## Decisions

Made by Claude on Dec 19, 2026, as you asked, and approved with the spec the same day. Change any of them by saying so.

1. **The counter is kind against intent** (shield blocks sword, spiral unwinds shield, sword cuts spiral), the old Strategic Triangle applied to enemy actions. Elements add Perfect counters and Ruptures on top. *Why:* one rule the player can say aloud, readable in real time from a shape, and it uses all three spell kinds the old docs already required. Element-only counters (Water beats Fire) would have made two-thirds of a loadout irrelevant to any given threat.
2. **A counter refunds the spell's cooldown.** *Why:* it rewards reading and punishes panic-casting with no extra resource.
3. **No mana.** Cooldowns are the only resource. *Why:* two resources on three buttons is too much to read during windups; mana was never wired up.
4. **Resonance (3 pips) → one Empowered spell.** *Why:* gives counters and Ruptures a visible payoff that builds; cheap to build on the modifier system. Cut it first if the slice runs long.
5. **One status per element, one Rupture rule for opposed pairs.** *Why:* the old docs listed six statuses with undecided interactions; a single learnable rule ("set up with one, cash in with its opposite") keeps the player clever without a reaction table to memorize.
6. **Four elements in the slice** (Fire, Water, Earth, Wind). Light and Dark later. *Why:* two opposed pairs are the smallest set where both Ruptures and loadout choices exist; 12 spells instead of 18.
7. **XP and levels replaced by Aether and runes.** *Why:* room rewards already give a choice every two minutes; a second level-up stream is noise. The pickup and magnet code is reused for Aether.
8. **Meta-progression is the Codex.** Discoveries unlock spells and runes into the pool; nothing raises numbers between runs. *Why:* the knowledge pillar, made literal.
9. **Prepared spells change only at attunement stones**, before each door, with a preview of the room. *Why:* preparation is the strategy layer the old Combat doc wanted, and it needs information to be a decision.
10. **Hand-built rooms, a fixed 7-room line with one fork.** *Why:* the slice proves the loop, not generation.
11. **The Mote auto-fires; prepared spells are pressed.** *Why:* the basic attack carries no decision, so it costs no input; every button press is a choice.
12. **No mid-run save** in the slice. *Why:* a run is 25 minutes on PC.
13. **English text in master data** for spells, enemies and runes in the slice; dialogue stays in the Localization tables as built.
14. **A combat rules core with no Unity references** (`Scripts/Combat/Core/`, own asmdef), with edit-mode tests. *Why:* Claude can't run Unity; pure rules can be compiled and tested outside it, as in MagusDuel.

Made during M1 (Dec 19, 2026), not yet approved:

15. **Every combat unit gets a `CombatUnit`** (added at runtime if the prefab lacks it), and `Unit` asks it about each hit before applying damage. Hits carry the cast or the intent that made them (`SpellHitPayload`, `IntentHitPayload` on `DamageInfo`). *Why:* one place where the rules core meets Unity; `Unit` and the damage pipeline stay generic, and old prefabs work without edits.
16. **An intent is one serializable class with a `Kind`**, not a class per intent; an enemy is an `EnemyMasterData` asset with a list of them, played in order. *Why:* the default inspector edits it, and the spec's patterns are fixed lists.
17. **The greybox HUD is IMGUI and world-space words**, thrown away in M4. *Why:* `Process.md` puts screens behind a mockup; M1 judges feel, not looks.
18. **Poise and Empowered were built in M1** (not M3 and M2) because the rules core already had them; Empowered area ×1.5 waits for M2's area spells.
19. **A hit that both counters and ruptures pays both** (added to the spec as a draft). *Why:* the spec didn't say, and it's the outcome the player would expect from doing two clever things at once.
20. **Placeholders:** the Mote, Water Jet and Water Bolt reuse the Fireball prefab; every enemy is the slime model scaled. *Why:* M1 needs readable rules, not art.
21. **The HUD was pulled forward from M4 into M1** (you asked, Dec 19, 2026): the greybox was unreadable, and the counter can't be judged if the intent can't be read. Built from `Docs/Mockups/hud.html` by an editor command, as in MagusDuel.
22. **Enemy markers are screen-space**, not world-space canvases. *Why:* the spec wants the intent readable at 20 m; a constant on-screen size guarantees it, and text sizes stay in the type scale.
23. **The canvas scales with the screen** (1920×1080 reference, match 0.5), set by `UIManager` for every scene. *Why:* the scenes used Constant Pixel Size, so text shrank at higher resolutions; at 1080p nothing built earlier changes.
24. **A hand-written URP toon shader** (`Magus/Toon Lit`: two cel bands, rim, inverted-hull outline) rather than the existing `MagusToon` Shader Graph. *Why:* it needs the outline pass and a per-renderer glow for windups, which Shader Graph can't do in one material.
25. **The sandbox arena is generated** (low-poly meshes in code, painted textures from a script). *Why:* Claude can't model in Blender here, and a seeded generator can be rerun or tuned. Real rooms (M5) are yours.
26. **The player is the KayKit Mage** (Kay Lousberg, CC0, `Models/mage/`) for now: chibi, rigged, with idle, run, cast and death clips. *Why:* you asked for a chibi wizard; Red stays the target model once it's rigged.
27. **Toon lighting is capped at the albedo**, the sun is 1.0 and the ambient darker. *Why:* it looked washed out: the sun (1.25) plus sky light plus a white rim pushed lit faces past their color, with no tonemapping to bring them back, and the watercolor pass lightened it further.
28. **The watercolor full-screen pass is off** (you asked). Turn it back on in the URP renderer asset to compare.

### Open (yours)

- **Names:** the hero (Red is the model's name), the hub, the mentor, the Fragment (Ashfen) and the boss are placeholders.
- **The intro's place:** the spec has the intro, then the Sanctum. If the intro already happens somewhere else in your story graph, say where the Sanctum fits.
- **Art direction for intents:** the spec fixes shapes for kinds and colors for elements; the look of the icons is yours.

## Milestones and estimate

| # | Milestone | Claude | You | Ends when |
|---|---|---|---|---|
| M0 | **Docs and design**: process, spec, plan, status | done | done | the spec was approved Dec 19, 2026 |
| M1 | **Combat greybox** (built Dec 19, 2026; your run is next): rules core + tests, intents (Attack, Guard, Channel), wards, counter + Stagger + refund, dodge, 3 slots + Tab, Fireball, Water Jet, Bubble, Ember Slime, Tide Caller, Stone Sentinel, Wet + Burning + Steam, Resonance, in `Sandbox.unity` with placeholder icons | 10 h | 3 h: wire the sandbox, play, judge | you've played it and approved the feel (step 4) |
| M2 | **All 12 spells and statuses:** the other 9 spells, Rooted, Swept, Shatter, Empowered, the Stone Wall | 7 h | 2 h | every spell plays as specified |
| M3 | **Enemies and boss:** Gale Wisp, elites and Poise, the Cinder Matriarch with Meteor Rain and backfire | 7 h | 3 h: animation hookup, playtest | the boss is beatable and fair |
| M4 | **HUD:** mockup, then the HUD and world-space enemy UI (intent icons, statuses, Poise, boss bar, Resonance, words) | 2 h mockup + 5 h | 2 h | mockup approved, HUD built |
| M5 | **The run:** run state, rooms and waves, doors with previews, attunement, rewards, runes, Aether, Shrine, death and run summary | 2 h mockups + 9 h | 4 h: 7 room arenas from the map kit | a full run plays start to end |
| M6 | **Meta and story:** Codex and unlocks (saved), the Sanctum, starting loadout, the room 1 lesson, story beats | 1 h mockup + 6 h | 6 h: Sanctum scene, dialogue writing, boss cutscene | G3 |
| M7 | **Feel and tuning:** hit stop, shake, sounds, effects per element, readability pass, tuning from playtests, Windows build | 5 h | 8 h: effects, sounds, playtests | G1, G2, G5, G6 |

**About 54 hours of sessions and 31 of yours**, so roughly three weeks at a steady pace. M1 is the risk: if the counter isn't fun in the greybox, the spec changes before anything else is built, so nothing after M1 should start until it's approved.

## Cut list

In order, if the slice runs long:

1. Resonance and Empowered spells (decision 4).
2. Shrine shop (keep its free heal and attunement).
3. The fork in rooms 2–3 (play them in a fixed order).
4. Gale Wisp, the elite room and Poise on elites (keep Poise on the boss).
5. Earth and Wind (6 spells, one Rupture; the slice becomes Fire and Water only, with Sentinel kept as an Earth enemy).
