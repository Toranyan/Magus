# Testing

Checks that still need a run in the Unity Editor or a Windows build. Claude can compile scripts and run edit-mode tests outside Unity (`CLAUDE.md`, Environment); everything else is listed here. Delete a check once it has passed; if it fails, the fix goes in `TODO.md`.

## Built before the slice

- **Modifiers and buffs:** apply `status_haste`, `status_dmg_up` and `status_cd_down` to the player; check move speed, damage and cooldowns change, the status list shows them, and they're removed on expiry.
- **Checkpoint:** a `CheckpointAction` saves and Continue resumes there.
- **NPC dialogue** with `npc_test_01` on `map_test_02`.
- **Windows build:** `Magus > Build > Windows > Development` builds and the intro plays.

## Edit-mode tests

- Run the edit-mode tests in Unity's Test Runner (`Window > General > Test Runner`, EditMode, `Magus.Combat.Tests`). Claude's `dotnet` run passed all 62 outside Unity on Dec 19, 2026, which is not the same as Unity's own run.

## M1 — Combat greybox

Built Dec 19, 2026. Claude compiled every runtime script against Unity 6000.1.10f1's assemblies with `dotnet`; nothing has run in Unity yet.

**Set up the sandbox (once):**

1. Save the project and let Unity recompile; the Console should show no errors.
2. `Magus > Addressables > Apply Auto Addressing`. This registers the new assets: `spell_mote`, `spell_bubble`, `status_burning`, `status_wet` and the four `enemy_*` assets in `Addressables/MasterData/Enemy/` (label `MasterData/Enemy`).
3. `Magus > UI > Build Combat HUD`: imports the HUD sprites, makes the two fonts and `UICombatHudView.prefab`. Check the Console says it built.
4. `Magus > Map > Build Sandbox Arena` (done: the arena is in `Sandbox.unity`).
5. **New:** `Magus > Chara > Use Mage Model And Toon Look`. The player becomes the KayKit Mage (idle, walk, run, death), and the player and enemies move onto `Magus/Toon Lit`. Check: the Mage stands on the ground at about the old height, faces the way it moves, holds only its wand, and plays its death clip when killed. Then reload `Sandbox.unity` (Claude changed its lighting on disk). Keep its `DebugBattleBootstrapper`: it gives the player the M1 loadout, opens the combat HUD and adds the spawn keys and combat feedback.
6. Optional: add a `CombatFeedback` component to any object and assign `Data/Combat/combat_tuning` to tune numbers in Play mode. Without it the spec's defaults are used.

**Loadout:** the Mote fires on its own, Q Fireball, E Water Jet, R Bubble, Space dodge, Tab switch target. F1 three Ember Slimes, F2 a Tide Caller, F3 a Stone Sentinel, F4 an elite Stone Sentinel, F5 clears. Interact moved from E to F.

**Checks** (spec section in brackets):

- The Mote fires every 0.6 s at a target within 15 m and never shows COUNTER. (Spells)
- **Ember Slime:** its name shows SWORD Lunge and the body glows orange during the 0.9 s windup. Bubble (R) up when the lunge lands: no damage, **PERFECT** (Water opposes Fire), the slime shows STAGGERED for 3 s, Bubble's cooldown resets, Resonance +2. Bubble too early or too late: you take 10. (Counter)
- **Tide Caller:** keeps 8–12 m away; two Water Bolts, then SPIRAL Mend (Surge when alone, then three bolts). Fireball during the spiral's windup or channel: **PERFECT**, nothing healed. A Water Bolt into Bubble: COUNTER, and the bolt flies back at it. (Intents, Spells)
- **Stone Sentinel:** SHIELD Bulwark for 3 s: Fireball does a fifth of its damage; Water Jet (spiral) during it: **COUNTER**. Then SWORD Slam (1.4 s windup, 3 m around it, 25 damage): Bubble counters it, or dodge out. (Intents)
- **Steam:** Water Jet a slime (it shows Wet, moves slower, its windups take longer), then Fireball it: **STEAM**, 20 damage plus 10 to enemies within 3 m, Stagger, Resonance +1, Wet gone. Fireball on a Tide Caller burns it (3 per second for 4 s); Water Jet on it can't make it Wet (its own element). (Statuses, Rupture)
- **Resonance:** the HUD shows three pips, then EMPOWERED NEXT; the next Q/E/R does double damage (a Bubble lasts twice as long) and the pips empty. (Resonance)
- **Elite (F4):** shows two Poise pips; a normal counter takes one, a Perfect one or a Steam takes it to zero: Staggered 4 s, then the pips refill. (Stagger and Poise)
- **Dodge:** Space moves 4 m in the input direction (backwards with none); the Slam doesn't hit you mid-dodge; 1.2 s before the next. (Dodge)
- **Tab** cycles enemies by threat (Sentinel, then Caller, then slimes), and the pick holds until it dies; `[ TARGET ]` shows over it. (Controls)
- **Feel:** counters freeze the game for 0.08 s with a small camera shake; Ruptures 0.05 s. COUNTER, PERFECT and STEAM rise over the enemy. (Feel)

**HUD and map** (against `Docs/Mockups/hud.html`):

- Text sizes look the same relative to the screen at 1280×720, 1920×1080 and 2560×1440 (Game view resolutions): nothing tiny, nothing crowding.
- Over each enemy: the intent shape in its element color inside a ring that fills through the windup, its name under it, statuses and Poise pips, the HP bar. Readable from across the arena.
- Area attacks (Slam, Lunge) paint a telegraph on the ground; the enemy glows in its element color during the windup.
- The target ring turns under the current target; brighter when picked with Tab. Bubble shows as a blue bubble that fades at the end.
- The arena: toon shading with ink outlines, shadows, no z-fighting where the plaza meets the grass, the invisible wall keeps you inside the rocks, the pillars block movement.
- Shader check: no pink materials and no shader errors in the Console (the shaders were written outside Unity).
- Brightness: lit grass reads mid-green, not pale; the plaza isn't white; shaded sides are clearly bluer and darker. The watercolor screen pass is off (`URPAssets/New Universal Render Pipeline Asset_Renderer`, FullScreenPassRendererFeature).

**Placeholders, expected:** the Mote, Water Jet and the Tide Caller's Water Bolt use the Fireball prefab; every enemy is the slime model, scaled.
