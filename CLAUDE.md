# Magus — notes for Claude Code

A third-person action roguelite in Unity where you win by reading what an enemy is about to do and answering with the right kind of spell. Built toward a playable vertical slice.

## Read first

- `Docs/SPEC.md` — the game spec: vision, core loops, controls, spell kinds against enemy intents, elements, statuses and Ruptures, the 12 spells, enemies and boss, the expedition, the Sanctum, Codex and unlocks, screens, feel, architecture. It is the source of truth; ask before deviating from it. It is long: read only the sections the task needs, found by their `## ` headings. Approved Dec 19, 2026; rules added since are marked **(draft)**.
- `Docs/Process.md` — how a feature goes from idea to done: which document answers what, feature sheets, the steps from spec through mockup or greybox to a check in Unity, what "built" means, Git.
- `Docs/FeatureStatus.md` — where each feature stands. Check it before adding to a feature.
- `Docs/VerticalSlice/Plan.md` — the slice's goals, milestones (M0–M7) with estimates, the decisions made and why, what's open, the cut list.
- `Docs/TODO.md` — everything left, in priority order, with estimates. Check it before starting something new.
- `Docs/Testing.md` — checks still to run in Unity.
- `Docs/CodingConventions.md` — how code and assets are organized, named and written. Read it before writing code.
- `Docs/Design/*.md` — how each system is built (Unit, Spell Architecture, Damage and Combat, Modifier System, Buff and Debuff, Loot, Pickup, Story, Dialogue, EventBus, Graph Framework, Save, UI Architecture, Build System). For changing them by hand; design decisions are in the spec.
- `Docs/Mockups/` — screen mockups: `hud.html` (the combat HUD, with its type scale and palette).
- `tools/art/` — `hud_art.py` draws the HUD sprites into `Assets/Magus/Art/UI/` and writes the HUD mockup from the same shapes (needs Chrome or Edge); `map_textures.py` paints the arena's ground textures. Rerunning overwrites their output.
- `Docs/magus-lore/` — the world (its own repository, a submodule entry): Fragments, rifts, magic, history, secrets. `Secrets.md` is writer-only: never put its answers in player-facing text.

## Environment

- The Unity project is in `magus-unity/`, not the repo root. Paths starting with `Assets/` are relative to it; the game's own code is in `Assets/Magus/`, the shared library in `Assets/ToraLib/` (a git submodule).
- Windows, Unity 6000.1 (6.1), URP. The user compiles and runs in the Unity Editor; Claude edits scripts and assets on disk.
- You cannot run the Unity Editor. Keep the combat rules in `Scripts/Combat/Core/` free of `UnityEngine` so they can be built and tested outside it.
- You can still check code before handing it over: build the scripts with `dotnet` (9 is installed) in a scratch folder, against the Editor's `Data/Managed/UnityEngine/*.dll` and `magus-unity/Library/ScriptAssemblies/*.dll`, and run edit-mode tests there with NUnit. Say that this isn't the same as a run in Unity.
- Binary assets go through Git LFS (`.gitattributes`).
- `Art/` holds Blender sources for the player model (Red); it is not in git yet. Don't commit it unless asked.

## Code layout

Inside `magus-unity/Assets/Magus/`:

```
Scripts/
  Battle/        Unit, damage, projectiles, pooling, loot, pickups, modifiers, status effects, spells and executors, BattleController
  Chara/         PlayerController, EnemyController, GameCharaController, attack components, PlayerProgression
  Story/ Dialogue/ Cutscene/ Checkpoint/ Interaction/   the narrative systems (built and checked in Unity)
  Game/          GameManager and its FSM (Title, Battle)
  Master/        master data definitions (SpellMasterData, UnitMasterData, StatusEffectMasterData, ...)
  UI/            UIManager, battle HUD parts, cast menu, dialogue view, title
  Input/ Debug/ Editor/ (MagusBuild)
Addressables/    MasterData/, Prefabs/ (Maps, Units, Projectiles, Effects, Pickups), UI/, Cutscenes/, Dialogue/
Data/            Story graph, signals, loot tables
Scenes/          Main, Title, BattleScene, Test, TerrainTest
```

Coming with the slice (spec, Architecture): `Scripts/Combat/Core/` (rules, own asmdef, edit-mode tests), `Scripts/Battle/Intents/`, `Scripts/Run/`, `Scripts/Meta/`, `Scenes/Sandbox.unity`.

The combat HUD prefab and the sandbox arena come from commands: `Magus > UI > Build Combat HUD` (`Scripts/Editor/UI/CombatHudBuilder.cs`) and `Magus > Map > Build Sandbox Arena` (`Scripts/Editor/Map/`). Rerunning replaces the prefab, so change the builder, not the prefab, while they're in use. `Magus > Chara > Use Mage Model And Toon Look` puts the player's model (the KayKit Mage, CC0, in `Models/mage/`) into `Player.prefab` and every unit prefab onto the toon shader; delete it once its result is checked. The arena, the player and the enemies use `Shaders/MagusToonLit.shader` (`Magus/Toon Lit`). Lit faces never go past their albedo (there's no tonemapping), so make textures and colors the brightness they should show. The watercolor full-screen pass on the URP renderer is switched off for now.

To build: `Magus > Build > Windows > Development` or `Release` (`Scripts/Editor/MagusBuild.cs`); `BuildScripts/build.bat` does the same with the Editor closed. See `Docs/Design/Build System.md`.

## Rules that are easy to get wrong

- **Kinds beat intents:** Defense (shield) counters Attack (sword), Support (spiral) counters Guard (shield), Offense (sword) counters Channel (spiral). Not elements: elements only make a counter Perfect.
- A ward counters an Attack only if it is active **when the hit reaches the player**. A ward negates every hit while it's up, but counters only Attack intents.
- Only **prepared spells** counter and rupture. The Mote never does.
- A counter refunds **the countering spell's** cooldown, once per cast, and gives Resonance once per cast, even if an area spell counters several enemies.
- Perfect = the spell's element **opposes the enemy's** element. Stagger 3 s instead of 1.5, Resonance +2. Empowered counters are always Perfect.
- Rupture = a prepared spell hits a target carrying the **opposing element's status**. The status is consumed and the rupturing hit applies no status of its own, so opposed statuses never coexist.
- Elites and the boss use Poise: counters and Ruptures remove pips; only at zero are they Staggered. Their intents still fail when countered.
- Prepared spells change only at attunement stones, never mid-fight.
- Shapes are kinds and intents; colors are elements. Never color-code a kind.
- No mana and no XP in the design. The old fields still exist in code until cleanup (`TODO.md`, Cleanup); don't build on them.

## Conventions

- `Docs/CodingConventions.md`: namespaces follow folders (`magus.battle`, `magus.story`, ...), one public type per file, `_camelCase` private fields, PascalCase serialized data fields, Allman braces, UniTask for async, managers are `SingletonComponent<T>`, content loaded by Addressables address, ids are strings.
- Gameplay never spawns effects directly; it raises events and the presentation side reacts (`Design/Damage and Combat System.md`).
- Spell, enemy and rune numbers live in master data assets, not in code.
- Every rule in `Scripts/Combat/Core/` gets an edit-mode test; the spec's counter and Rupture tables map 1:1 to test cases.
- Dialogue text goes through the Localization tables (`Dialogue_en`, `Dialogue_ja`), as built. Spell, enemy and rune names are English in master data for the slice (spec, Later).

## How we work

- Features follow `Docs/Process.md`: spec, then mockup (screens) or greybox (feel), then the user's approval, then code. Don't build past a greybox until the user says to.
- Before adding to a feature, check its row in `Docs/FeatureStatus.md` and whether it is actually built, and say what's missing before starting.
- Both the user (in Unity) and Claude (in the YAML on disk) edit prefabs, scenes and assets. Before changing one, ask the user to save the project if the Editor is open, then say which assets you touched. Keep existing objects, fileIDs and GUIDs. To diagnose a runtime bug, read the serialized `.asset`/`.prefab`/`.unity` YAML rather than guessing from code.
- "Commit and push" means commit to `develop` and push. "Wrap up" means: update `SPEC.md`, `TODO.md`, `Testing.md`, `FeatureStatus.md` and this file's Current status if they changed, commit, push, then list what's left and offer a prompt for the next session.
- The user asked Claude to make design decisions on its own where it can; record each in `Docs/VerticalSlice/Plan.md`, Decisions, with why, so it can be overturned.

## Current status

Where each feature stands is in `Docs/FeatureStatus.md`. **Now:** M1, the combat greybox (`Docs/TODO.md` 2). Claude's part was built Dec 19, 2026, with the HUD (from `Docs/Mockups/hud.html`), the toon arena and the toon look pulled in early; the HUD and arena commands have run in Unity. Next: run `Use Mage Model And Toon Look`, check the brightness fix, then the user's sandbox run (`Docs/Testing.md`, M1). Nothing after M1 starts until its feel is approved.
