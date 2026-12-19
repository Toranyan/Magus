# Feature status

Where each feature stands, one row each. What a feature *is* lives in `SPEC.md`; what's left, with estimates, is in `TODO.md`; checks still to run are in `Testing.md`. The steps and what "built" means are in `Process.md`. Update a row when a feature moves a step.

First filled in on Dec 19, 2026, from the code, the commits and the old Systems Checklist rather than a check in Unity. The **Unity** column is ✓ only where you've confirmed it; `TODO.md` 1 corrects the rest.

**Columns**
- **Spec:** the `SPEC.md` section (or `Design/` doc for infrastructure); ✓ approved, **draft** not yet. The slice spec was approved as a whole on Dec 19, 2026.
- **Look:** the mockup in `Docs/Mockups/` or the greybox in `Sandbox.unity`; ✓ approved, ✗ made but not approved, **none** not made, "not needed".
- **Built:** ✓ built, **part** partly built or built for an older design, — not started.
- **Unity:** checked in the Editor or a build.
- **Left:** the main open items, with where they're listed.

## Infrastructure (built before the slice's spec)

These are how-it's-built systems with docs in `Docs/Design/`; they need no approval step.

| Feature | Doc | Built | Unity | Left |
|---|---|---|---|---|
| Story system | `Design/StorySystem.md` | ✓ | ✓ | Path validation for actions (`StorySystem.md`, Future Extensions) |
| Dialogue system | `Design/DialogueSystem.md` | ✓ | ✓ | |
| Cutscenes (Timeline wrapper, screen fade) | `Design/StorySystem.md` | ✓ | ✓ | |
| Checkpoints | `Design/StorySystem.md` | part | — | Skeleton only; the slice's run uses its own flow (spec, Saving) |
| Save system | `Design/SaveSystem.md` | ✓ | ✓ | |
| EventBus | `Design/EventBus.md` | ✓ | ✓ | |
| Graph framework and story editor | `Design/GraphFramework.md` | ✓ | ✓ | |
| Build system | `Design/Build System.md` | ✓ | — | A Windows release build of the slice (`Testing.md`) |
| Master data (ScriptableObject + Addressables) | `CodingConventions.md` | ✓ | ✓ | |
| Object pooling | `Design/Damage and Combat System.md` | ✓ | ✓ | |
| Damage pipeline (`DamageDealer`, `DamageReceiver`, `DamageInfo`, AoE) | `Design/Damage and Combat System.md` | ✓ | ✓ | Carries spell and intent payloads (M1, not yet run in Unity) |
| Modifier system | `Design/Modifier System.md` | ✓ | — | `WindupTime`, `Duration` and kind tags added (M1); runes use them (M5) |
| Status effect controller (buffs) | `Design/Buff and Debuff System.md` | ✓ | — | Elemental statuses and tick damage added (M1) |
| Loot and pickups (with magnet) | `Design/Loot System.md`, `Design/Pickup System.md` | ✓ | ✓ | XP orb becomes Aether (M5) |
| Unit (HP, team, cast state) | `Design/Unit.md` | ✓ | ✓ | Hit interceptor (`CombatUnit`) added (M1); mana and XP to remove |
| Spell pipeline (`UnitSpellInstance`, executors, cooldown, cast time) | `Design/SpellArchitecture.md` | ✓ | ✓ | Legacy Ability classes to delete |
| UI foundation (`UIManager`, views) | `Design/UI Architecture.md` | part | ✓ | Consolidation per its Build Order |
| Title screen | `Design/UI Architecture.md` | ✓ | ✓ | |
| Intro sequence | `Design/StorySystem.md` | ✓ | ✓ | |
| NPC dialogue and interaction | `Design/DialogueSystem.md` | ✓ | — | |

## The slice (`SPEC.md`)

### Combat

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| Combat rules core (kinds vs intents, Perfect, Rupture, Resonance, Poise) | Spell kinds and enemy intents, Elements ✓ | not needed | ✓ | — | 62 tests pass in `dotnet`; run them in Unity (`Testing.md`) |
| Intents (Attack, Guard, Channel; windup, active, recovery) | Spell kinds and enemy intents ✓ | greybox ✗ | ✓ | — | Play and approve (`Testing.md`, M1) |
| Counter, Stagger, cooldown refund, feedback | Counter ✓ | greybox ✗ | ✓ | — | Play and approve (M1) |
| Wards and the Stone Wall | Spells ✓ | greybox ✗ | part | — | Wards built (M1); Stone Wall (M2) |
| Dodge | Dodge ✓ | greybox ✗ | ✓ | — | Play and approve (M1) |
| Player: movement and follow camera | Controls ✓ | not needed | ✓ | ✓ | |
| Player: 3 prepared slots, Tab targeting, aimed spells | Controls, Prepared spells ✓ | greybox ✗ | ✓ | — | Play and approve (M1) |
| The Mote | Spells ✓ | greybox ✗ | ✓ | — | Uses the Fireball prefab |
| Statuses: Burning, Wet | Statuses ✓ | greybox ✗ | ✓ | — | Play and approve (M1) |
| Statuses: Rooted, Swept | Statuses ✓ | greybox none | — | — | M2 |
| Rupture (Steam, Shatter) | Rupture ✓ | greybox ✗ | part | — | Steam built (M1); Shatter needs Rooted and Swept (M2) |
| Resonance and Empowered spells | Resonance ✓ | greybox ✗ | part | — | Resonance, Empowered damage and durations built (M1); Empowered area ×1.5 with M2's area spells |
| Poise (elites, boss) | Stagger and Poise ✓ | greybox ✗ | ✓ | — | Elite Stone Sentinel in the sandbox (M1); gold outline and boss (M3) |

### Spells

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| Fireball | Spells ✓ | greybox ✗ | ✓ | — | Spec numbers and Burning (M1) |
| Water Jet | Spells ✓ | greybox ✗ | ✓ | — | Uses the Fireball prefab; its own (M7) |
| Bubble | Spells ✓ | greybox ✗ | ✓ | — | Greybox sphere for the ward |
| Kindle, Backdraft, Ice Shard | Spells ✓ | greybox none | — | — | M2 |
| Boulder, Snare, Stone Wall | Spells ✓ | greybox none | — | — | M2 |
| Wind Blade, Gust, Updraft | Spells ✓ | greybox none | — | — | M2 |
| Runes | Runes ✓ | not needed | — | — | M5 |
| Meteor and Black Hole (prototypes) | — | — | ✓ | ✓ | Not player spells in the slice; Meteor becomes the boss's Meteor Rain (M3) |

### Enemies

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| Enemy brain (intent patterns from data) | Enemies ✓ | greybox ✗ | ✓ | — | `EnemyController` + `IntentRunner` + `EnemyMasterData` (M1) |
| Ember Slime | Enemies ✓ | greybox ✗ | ✓ | — | Death burst still the old slime explosion, unchecked |
| Tide Caller | Enemies ✓ | greybox ✗ | ✓ | — | Slime model and Fireball bolts as placeholders |
| Stone Sentinel | Enemies ✓ | greybox ✗ | ✓ | — | Slime model as placeholder |
| Gale Wisp | Enemies ✓ | greybox none | — | — | M3 |
| Elites | Elites ✓ | greybox ✗ | part | — | Poise and the elite Sentinel's data (M1); gold outline (M3) |
| Cinder Matriarch | Boss ✓ | greybox none | — | — | M3 |

### HUD and screens

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| HUD: slots, cooldowns, HP, Resonance, Aether, room | Screens, HUD ✓ | ✗ `hud.html` | ✓ | — | Built from the mockup by `Magus > UI > Build Combat HUD`; approve the mockup, check in Unity |
| Enemy UI: intent icon and ring, HP, statuses, Poise, telegraphs, target ring | Screens, HUD ✓ | ✗ `hud.html` | ✓ | — | As above |
| Boss bar | Screens, HUD ✓ | none | — | — | M3/M4 |
| Damage numbers | Screens, HUD | not needed | ✓ | ✓ | |
| Attunement screen | Other screens ✓ | none | — | — | M5 |
| Reward cards | Other screens ✓ | none | — | — | M5 |
| Shrine shop | Other screens ✓ | none | — | — | M5 |
| Run summary | Other screens ✓ | none | — | — | M5 |
| Codex screen | Other screens ✓ | none | — | — | M6 |
| Pause | Other screens ✓ | none | — | — | M5 |

### Run and meta

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| Run state and flow (start, death, victory) | Expedition ✓ | not needed | part | ✓ | `BattleController` loads a map and respawns on death; run flow (M5) |
| Rooms and waves | Rooms ✓ | not needed | part | ✓ | `UnitSpawner` exists; waves, sealing (M5) |
| Doors, previews, attunement stones | Between rooms ✓ | none | — | — | M5 |
| Rewards | Rewards ✓ | none | — | — | M5 |
| Aether and the Shrine | Aether and the Shrine ✓ | none | part | ✓ | Currency pickups exist (`PlayerProgression`); Shrine (M5) |
| Codex and unlocks | Codex, Unlocks ✓ | none | — | — | M6 |
| The Sanctum | The Sanctum ✓ | not needed | — | — | M6; scene is yours |
| Room 1 lesson | Story in the slice ✓ | not needed | — | — | M6 |
| Slice story beats | Story in the slice ✓ | not needed | part | ✓ | Intro built; the rest (M6) |
| Toon look (`Magus/Toon Lit` shader) | Feel | not needed | ✓ | — | Arena built in Unity; player (KayKit Mage) and enemies switched by `Magus > Chara > Use Mage Model And Toon Look`, not run yet; brightness fixed on disk, check |
| Sandbox arena (`map_arena_01`) | Process (greybox) | not needed | ✓ | — | Built and placed in `Sandbox.unity` |
| Ashfen rooms (7 arenas) | Rooms ✓ | not needed | part | ✓ | `map_test_01/02` exist; yours (M5) |

### Feel

| Feature | Spec | Look | Built | Unity | Left |
|---|---|---|---|---|---|
| Hit stop, camera shake | Feel ✓ | greybox none | — | — | M1 (counter), M7 |
| Intent sounds, spell sounds | Feel ✓ | not needed | — | — | M7 |
| Effects per element | Feel ✓ | not needed | part | ✓ | Fire effects exist (Hovl pack); M7 |
| Player model (Red) | — | — | part | — | Blender model in `Art/Red/`, unrigged |
