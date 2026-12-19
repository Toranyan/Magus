# Process

How a feature goes from idea to done, and where each part of it is written down. Adapted Dec 19, 2026 from MagusDuel's `docs/Process.md`; the differences are a greybox step for feel, no device or server checks, and the old design docs reorganized (below).

## Where things are written

Each document answers one question. If something fits two of them, it goes in the one whose question it answers, and the other links to it.

| Document | Answers | Holds no |
|---|---|---|
| `Docs/SPEC.md` and the feature sheets | What the game is: loops, rules, numbers, screens, and why | Status: built, approved, left to do |
| `Docs/Mockups/*.html` | What a screen looks like | Rules that aren't in the spec |
| `Docs/FeatureStatus.md` | Where each feature stands | Design: a row links to the spec, it doesn't describe |
| `Docs/TODO.md` | What's left, in order, with estimates | Finished work (delete an item when it's done) |
| `Docs/Testing.md` | Which checks still need a run in Unity | Fixes (a failed check's fix goes in `TODO.md`) |
| `Docs/<Version>/Plan.md` (now `Docs/VerticalSlice/Plan.md`) | A milestone's goals, milestones, estimate, decisions and cut list | The rules (those are in the spec) |
| How-it's-built docs (`Docs/Design/*.md`) | How a system is built, for changing it by hand | Design decisions (those are in the spec) |
| `Docs/CodingConventions.md` | How code and assets are organized, named and tested | |
| `Docs/magus-lore/` | The world, its history and story | Rules (lore can inspire them; the spec decides) |
| `CLAUDE.md` | What Claude needs to know to work here | Status beyond a pointer to `FeatureStatus.md` |

`Docs/Design/` holds how-it's-built docs only (Unit, Spell Architecture, Modifier System, Story System, and the rest). The design docs that used to sit there (Vision, Combat, Elements, Spells, Strategic Triangle) were folded into `SPEC.md` on Dec 19, 2026, and the Systems Checklist became `FeatureStatus.md`. The folder keeps its name because 22 scripts link to it.

## Feature sheets

Whether a feature gets a sheet of its own is decided case by case, by you or by Claude. A big feature should get one: several screens, rules of its own, or a milestone of its own. A small feature stays a section of `SPEC.md`.

- A **feature sheet** (`Docs/<Feature>.md`) is the feature's home for good. `SPEC.md` keeps a short section with a link to it.
- A **version spec** (`Docs/<Version>/Spec.md`, if a later milestone needs one) lists the parts of `SPEC.md` it changes; those changes move into `SPEC.md` when they're built.
- A sheet that grows a build side may get a how-it's-built doc in `Docs/Design/`, if someone will need to change it by hand.

## The steps

Every feature has a row in `FeatureStatus.md` from the moment it's written down. It moves through these steps in order:

1. **Spec, draft.** Written in `SPEC.md` or its sheet. Rules not yet approved are marked **(draft)**, or the section says it is a draft.
2. **Spec approved.** By you. The draft marks come off, and the date goes in `FeatureStatus.md`.
3. **Mockup or greybox.**
   - For anything with screens (HUD, menus): an HTML mockup in `Docs/Mockups/`.
   - For anything whose point is feel (a counter, a spell, an enemy's pattern): a **greybox** in `Scenes/Sandbox.unity` with capsules and placeholder effects, built straight from the spec. A greybox is code, but throwaway-quality is fine; it exists to be played and judged.
   - Skip it for features with nothing to see or feel (saves, unlock rules); the row says "not needed".
4. **Mockup or greybox approved.** By you, after you've looked at it or played it, with the date in `FeatureStatus.md`. Whatever the greybox taught goes back into the spec first.
5. **Built.** See "What built means" below.
6. **Checked in Unity.** You've played it in the Editor or a Windows build and it works as specified.

No code before step 2, except the greybox of step 3, and none past the greybox before step 4, unless you say to build it.

Combat features usually go 1 → 2 → 3 (greybox) → 4 → 5 together: the counter rules, a ward, a slime and a Tide Caller are greyboxed as one, because none of them can be judged alone.

## What built means

A feature is built when all of these are true:

- The code is in, following `CodingConventions.md`, and it compiles. Claude checks this with `dotnet` outside Unity when it can (see `CLAUDE.md`, Environment), and says that's not the same as a run in Unity.
- Every rule in `Scripts/Combat/Core/` has an edit-mode test. The counter table in the spec (kind against intent, Perfect, Rupture) maps 1:1 to test cases.
- Its data is in master data assets, not in code: spell, enemy and rune numbers live in `Addressables/MasterData/`.
- Every check that needs Unity is in `Testing.md`.
- The spec says what was actually built. Anything that changed while building goes back into the spec, with your yes if it changes the design.
- `FeatureStatus.md` is updated, and the feature's items are gone from `TODO.md`.

## Changes, tuning and bugs

- **Changing a built feature's design** starts at step 1 again: the spec first, then the mockup or greybox if the look or feel changes, then your yes.
- **Tuning** a number the spec marks *(tunable)*, and **hand tweaks** in Unity, need no spec change. Write the new value in the spec if the spec names one.
- **Bugs** go in `TODO.md` (or are fixed on the spot). They need a spec change only if the spec was wrong.

## Git

- Daily work goes to `develop`. "Commit and push" means commit to `develop` and push.
- `main` is always buildable and playable. Merge `develop` into `main` once it compiles in Unity and the tests pass, at least at the end of each milestone.
- `Art/` (Blender sources) and `Docs/magus-lore/` (its own repository) are committed separately, when you say so.

## Wrapping up a session

Update `SPEC.md`, `TODO.md`, `Testing.md` and `FeatureStatus.md` if they changed, and `CLAUDE.md`'s Current status. Then commit and push, list what's left, and offer a prompt for the next session.
