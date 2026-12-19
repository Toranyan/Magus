# To do

Everything left for the vertical slice, most important first. Delete an item when it's done. Checks that need a run in Unity are in `Testing.md`. Milestones, goals and the reasoning behind the order are in `Docs/VerticalSlice/Plan.md`.

Estimates are hours of working sessions. **You** marks work only you can do.

## 0. Open names

- **You:** the open names (`Plan.md`, Open). Not blocking.

## 1. Check what is built

Nothing new: confirm `FeatureStatus.md` against Unity. 1 h, mostly **you**.

- Modifiers and the status effect controller: apply `status_haste` and `status_dmg_up` in a scene and watch them expire (`Testing.md`).
- The Windows development build from `Magus > Build`.
- Delete the stray `Prefabs/New Animation.anim` (`CodingConventions.md`, Known Deviations).

## 2. M1 — Combat greybox

The milestone everything else waits on. Ends when you've played it and approved the feel.

Claude's part was built Dec 19, 2026 (rules core and tests, data, intents, enemies, player controls, wards, statuses, Steam, Resonance, Poise, feedback, greybox HUD and spawn keys), compiled with `dotnet` but not yet run in Unity.

- **You:** run `Magus > Chara > Use Mage Model And Toon Look`, then set up `Sandbox.unity` (now with the built HUD and the toon arena) and run the checks in `Testing.md`, M1; report what breaks or feels off. 3 h.
- **Claude, after your run:** fix what the run finds; tune numbers from your notes. 1–2 h.
- Then approve the feel (`Process.md`, step 4), or say what to change in the spec.

## 3. M2 — All 12 spells

About 7 h, 2 h of yours.

- Kindle, Backdraft, Ice Shard; Boulder, Snare, Stone Wall; Wind Blade, Gust, Updraft. Executors: aimed burst (from the AoE executor), cone, piercing projectile, wall. 5 h.
- Rooted, Swept, Shatter, Empowered. 1.5 h.
- Modifier types `Duration` and tags for kinds (`Offense`, `Defense`, `Support`), for runes and Empowered. 0.5 h.

## 4. M3 — Enemies and boss

About 7 h, 3 h of yours.

- Gale Wisp (flying, Cutting Dash, Veil). 1.5 h.
- Elites and Poise (outline, pips). 1 h.
- Cinder Matriarch: both phases, Brood, Meteor Rain from the Meteor executor, backfire. 4 h.
- **You:** animation hookup for the enemies you have models for; capsules are fine for the rest.

## 5. M4 — HUD

About 7 h, 2 h of yours.

Pulled into M1 on Dec 19, 2026, because the greybox was unreadable: the mockup (`Docs/Mockups/hud.html`) and the combat HUD built from it are done.

- **You:** approve the mockup (or say what to change), and check the HUD in Unity (`Testing.md`, M1).
- Left: the boss bar (with M3), icons for the other nine spells (M2), localizing the HUD's few words.

## 6. M5 — The run

About 11 h, 4 h of yours.

- Mockups: attunement, reward cards, Shrine, run summary, pause. 2 h.
- Run state and `RunController`: start, rooms in order, the fork, death, victory, back to the Sanctum. Replaces `BattleController.OnPlayerKilled`'s respawn. 2.5 h.
- Rooms: seal, waves with glowing spawn points, open. 1.5 h.
- Doors with previews, attunement stones and the attunement screen. 1.5 h.
- Rewards and the reward draw (in the rules core, tested), runes as modifier owners. 2 h.
- Aether (the XP orb becomes Aether; XP and levels removed), the Shrine. 1 h.
- Run summary, pause. 0.5 h.
- **You:** seven room arenas for Ashfen from the map kit.

## 7. M6 — Meta and story

About 7 h, 6 h of yours.

- Mockup: Codex. 1 h.
- Codex and unlocks as a save participant; known spells; the starting loadout at the altar. 3 h.
- The room 1 lesson: set encounters and prompts through story nodes. 1.5 h.
- Story hookup for the Sanctum, returns and the boss's end. 1.5 h.
- **You:** the Sanctum scene, the mentor's lines, the boss cutscene.

## 8. M7 — Feel and tuning

About 5 h, 8 h of yours.

- Sounds per intent and per kind (placeholders), effects per element, readability pass (windup glow over effects). 3 h.
- Tuning from playtests against the spec's Numbers to hit. 2 h.
- **You:** playtests with at least two people who haven't seen the game; the Windows release build.

## Cleanup (when the files are next touched)

- Remove mana from `Unit`, `SpellMasterData.BaseManaCost` and `UnitSpellInstance`'s TODO.
- `UIBattleView`, `SpellCastIndicator`, `UIHealthIndicator`, `UIExperienceIndicator`: replaced by `UICombatHudView`; delete once the new HUD is checked in Unity.
- `GameCharaController`'s attack component, `MeleeAttackComponent` and `ProjectileAttackComponent`: enemies now attack through `IntentRunner`. Remove them from the enemy prefabs once M1 is approved.
- Remove XP and levels: `Unit.Level`, `AddExperience`, `LevelProgressionTable`, `LevelProgressionMasterData`, `UIExperienceIndicator`.
- Delete the legacy Ability classes and `SpellInstance`, `FireballSpellInstance`, `SpellFactory` (`Design/SpellArchitecture.md`, What to Delete).
- The namespace fixes in `CodingConventions.md`, Known Deviations.
- Once the Mage is checked: delete `CharaLookBuilder` and the old player model's prefab instance (switched off inside `Player.prefab`).
