# Magus — game spec

What the game is: its loops, rules, numbers, screens, and why. This is the source of truth; code follows it, and anything that changes while building comes back here (`Docs/Process.md`). Where each feature stands is in `Docs/FeatureStatus.md`, not here.

**Status: approved Dec 19, 2026.** Written that day by Claude from the old design docs (`Vision.md`, `Combat.md`, `Elements.md`, `Spells.md`, `StrategicTriangle.md`, now folded in here) and the systems already built, and approved as a whole. Rules added later are marked **(draft)** until approved. Numbers marked *(tunable)* can change without a spec change. Names marked *(placeholder)* are not final.

Read only the sections a task needs, found by their `## ` headings.

---

## Vision

**Magus is a third-person action roguelite where you win by reading what an enemy is about to do and answering with the right kind of spell.**

You are a young mage (Red, *placeholder*) on expeditions through rifts into unstable Fragments. Every enemy shows what it is about to do. Every spell you carry is one of three kinds. Each kind beats one of the things an enemy can do. Answering correctly (a **counter**) does far more than avoiding the threat: it stops the enemy, opens it to damage, and gives your spell back at once.

### Pillars

1. **Countering feels powerful.** A counter is the biggest thing you can do in a fight: freeze-frame, the enemy reels, your spell is ready again. It is never the only way to survive (you can dodge, or kill first), but it is always the best.
2. **Knowledge over execution.** Every threat is telegraphed for at least 0.6 s with a symbol that says exactly which kind of spell beats it. Timing windows are generous. The hard part is choosing, and preparing the right spells before the fight, not pressing fast.
3. **The player feels clever.** Two elements that oppose each other make a **Rupture** when combined. Players find these, plan loadouts around them and chain them with counters. Progression between runs is mostly knowledge: what you discover unlocks new spells.

### What it isn't

- Not a bullet hell, and not a soulslike: no frame-perfect parries, no punishing stamina.
- Not "find the enemy's weakness": elements create opportunities (Ruptures, Perfect counters), never immunities.
- Not a stat grind: nothing carried between runs makes you stronger in numbers, only wider in options.

### Scope

A solo-developer game. The current target is the **vertical slice** (`Docs/VerticalSlice/Plan.md`): one hub, one Fragment, four enemies and a boss, four of the six elements, 12 spells. Everything else is listed under [Later](#later).

---

## Core loops

Three loops, each feeding the next.

```
  ┌─ Moment (seconds) ───────────────────────────────┐
  │ read the intent → pick the spell kind that beats  │
  │ it → counter → enemy Staggered, spell refunded,   │
  │ Resonance → damage / Rupture / Empowered spell     │
  └───────────────────────────────────────────────────┘
  ┌─ Room (1–3 minutes) ─────────────────────────────┐
  │ door preview → prepare 3 spells → fight waves →    │
  │ pick a reward (spell, rune, restore) → next door   │
  └───────────────────────────────────────────────────┘
  ┌─ Expedition (20–25 minutes) and between runs ────┐
  │ Sanctum: pick a starting loadout → rift → 7 rooms │
  │ → boss → back (win or lose) → discoveries unlock   │
  │ spells and runes, story moves on                   │
  └───────────────────────────────────────────────────┘
```

- **Moment:** every few seconds an enemy telegraphs an intent. You either counter it, dodge it, or ignore it and keep up pressure. Counters and Ruptures fill **Resonance**; three pips make your next spell Empowered.
- **Room:** before each room you see what's coming (the enemies' elements and the reward) and choose which 3 of your spells to prepare. That choice is locked for the room. Clearing the room gives a reward.
- **Expedition:** a run is seven rooms ending in a boss. Dying ends the run. Whatever you discovered on the way stays discovered: new spells join the pool and can be chosen for the next starting loadout.

---

## Controls

Windows, keyboard and mouse. Gamepad is [Later](#later).

| Input | Action |
|---|---|
| WASD | Move |
| Mouse | Point (aim ground spells, menus) |
| Q / E / R | Cast prepared spell 1 / 2 / 3 |
| Left click | Confirm an aimed spell |
| Space | Dodge |
| Tab | Switch target (cycles enemies by threat, then distance); the choice holds until that target dies |
| F | Interact (NPCs, doors, shrines, attunement stones) |
| Esc | Pause |

- The **Mote** (the basic attack) fires on its own at the current target while you're in combat. You never press anything for it.
- **Targeting:** spells that need a target go to the current target: the one picked with Tab, or else the automatic pick (highest threat in range, ties broken by distance; as built). Self spells (wards) need none.
- **Aimed spells** (Kindle, Snare): pressing the key casts at the current target's feet. With no target, it enters aim mode and left click places it.
- The camera is the follow camera at a fixed high angle, as built. No mouse-look.

---

## Spell kinds and enemy intents

The heart of the game. Every prepared spell is one of three **kinds**, and every enemy action is one of three **intents**. Each kind beats one intent.

| Your spell kind | Symbol | Beats the intent | Symbol | Because |
|---|---|---|---|---|
| **Defense** | shield | **Attack** | sword | a shield blocks a sword |
| **Support** | spiral | **Guard** | shield | a spiral unwinds a shield |
| **Offense** | sword | **Channel** | spiral | a sword cuts a spiral |

The player learns one sentence: **shield blocks sword, spiral unwinds shield, sword cuts spiral.** The same three symbols appear on enemies (their intent) and on your spell slots (the spell's kind), so the answer is always "the symbol that beats it."

- **Symbols are shapes, colors are elements.** An intent icon is the intent's shape in the enemy's element color; a spell slot's frame is the kind's shape in the spell's element color. Kinds never get colors of their own, so the two never clash.
- This is the old Strategic Triangle (Offense > Support > Defense > Offense), applied to what enemies *do* rather than to spells against spells.

### Intents

Every enemy action is an intent with three phases:

1. **Windup** (at least 0.6 s, *tunable* per action): the intent icon shows above the enemy with a ring that fills; the enemy glows in its element's color. This is when you decide.
2. **Active:** the hit lands, the guard is up, or the channel runs.
3. **Recovery:** no icon; the enemy can't act. Free damage.

| Intent | What it does | Countered by | When |
|---|---|---|---|
| **Attack** | A melee strike, projectile, dash or area hit that damages you | A **Defense** spell that is active when the hit reaches you | At impact |
| **Guard** | The enemy takes 80% less damage *(tunable)* for its duration | A **Support** spell that hits the guarding enemy | Any time during the Guard |
| **Channel** | The enemy heals, summons, buffs or charges a big spell; it finishes unless stopped | An **Offense** spell that hits the channeling enemy | Any time during the Channel |

- The Mote never counters anything. Only prepared spells do.
- Answering with the wrong kind is never punished beyond losing the chance: an Offense spell into a Guard does 20% damage; a Support spell into a Channel applies its status but doesn't interrupt; a ward with nothing to block is simply wasted (full cooldown).
- A ward (Defense spell) **negates every hit** that reaches you while it is up, from any source. It **counters** only hits that come from an enemy's Attack intent.

### Counter

A counter happens when the right kind meets the intent (table above). Then, at once:

1. **The intent fails:** the hit is negated, the guard breaks, or the channel is cancelled.
2. **The enemy is Staggered** for 1.5 s *(tunable)*: it can't act, its current intent is cancelled, and it takes +50% damage *(tunable)*.
3. **The countering spell's cooldown is refunded** in full. A ward that counters is ready again; a ward wasted on nothing costs its full cooldown. This is what makes reading pay and panicking cost.
4. **+1 Resonance.**
5. **Feedback:** hit stop 0.08 s, a small camera shake, the word COUNTER over the enemy, a sound per kind.

One cast refunds once and gives Resonance once, even when an area spell counters several enemies; each enemy it counters is Staggered.

**Perfect counter:** when the countering spell's element opposes the enemy's element (a Water ward against a Fire slime's lunge), the Stagger lasts 3 s instead of 1.5 and it gives +2 Resonance instead of 1. The word is PERFECT. A counter by an Empowered spell is always Perfect.

### Dodge

- Space dashes 4 m in the move direction (or backwards with no input) over 0.2 s, with 0.25 s of invulnerability. Cooldown 1.2 s. *(tunable)*
- A dodge is always available and never counts as a counter. It is the safe answer when you have the wrong spell or it's on cooldown.

### Stagger and Poise

- Ordinary enemies are Staggered directly by counters and Ruptures.
- **Elites and bosses have Poise**: pips under their health bar (elites 2, the boss 3). Each counter or Rupture removes one pip (a Perfect counter removes two). At zero they are Staggered for 4 s *(tunable)* and the pips refill. A counter on a Poise enemy still makes its intent fail and still refunds and gives Resonance; only the Stagger waits for the pips.

---

## Elements

Six elements in three opposing pairs. The slice has the first four.

| Element | Opposes | Tendency | Status it applies | In the slice |
|---|---|---|---|---|
| Fire | Water | Offense: pressure, damage | **Burning** | yes |
| Water | Fire | Support: flow, redirection | **Wet** | yes |
| Earth | Wind | Defense: stability, walls | **Rooted** | yes |
| Wind | Earth | Support: movement, momentum | **Swept** | yes |
| Light | Dark | Defense: protection, revelation | — | [Later](#later) |
| Dark | Light | Offense: sacrifice, exploitation | — | [Later](#later) |

- Every element has one spell of each kind, so any element can carry a whole loadout. Its tendency shows in how good each of its three spells is, not in which ones exist.
- An enemy has one element. Its attacks are that element, it ignores its own element's status, and countering it with the opposing element is a Perfect counter.
- Opposition creates opportunities, never immunities: nothing in the game takes zero damage from an element.

### Statuses

Statuses come from spells (mostly Support spells). A target holds at most one status per element; applying it again refreshes it.

| Status | Element | Effect | Duration *(tunable)* |
|---|---|---|---|
| **Burning** | Fire | 3 damage per second | 4 s |
| **Wet** | Water | moves 30% slower; its windups take 25% longer (easier to read and counter) | 5 s |
| **Rooted** | Earth | can't move (it can still act) | 3 s |
| **Swept** | Wind | takes double knockback; can't start a Guard | 4 s |

Statuses on the player are [Later](#later): in the slice, enemy hits only deal damage.

### Rupture

**When a prepared spell hits a target that carries the status of the opposing element, the status bursts.**

- The target takes 20 damage *(tunable)*, enemies within 3 m take 10, and the target is Staggered (or loses a Poise pip). +1 Resonance.
- The status is consumed, and the hit that ruptures does **not** apply its own status. So opposed statuses never sit on the same target.
- The Mote doesn't rupture.
- Names: Fire ↔ Water is **Steam**, Earth ↔ Wind is **Shatter**. The rules are the same.
- **(draft)** A hit that both counters and ruptures pays both: the Rupture's damage, the counter's and the Rupture's Resonance, and the longer of the two Staggers (a Poise target loses the counter's pips plus one). It can't be a Perfect counter by element: that would need the enemy to carry its own element's status, which it ignores. An Empowered counter can be both.

So a loadout with an opposed pair can set up and cash in on its own (Water Jet makes a foe Wet, Fireball bursts it), and a counter can lead straight into a Rupture.

### Resonance and Empowered spells

- Resonance is 0–3 pips, shown above your spell slots. Counters give 1 (Perfect 2), Ruptures give 1.
- At 3 pips your slots glow: **the next prepared spell you cast is Empowered** and uses all three pips. Empowered: damage ×2, area ×1.5, ward and status durations ×2 *(tunable)*; any counter it makes is Perfect.
- Resonance carries from room to room within a run and starts at 0 each run.

---

## Spells

12 spells in the slice: one of each kind for each of the four elements. All are instant (no cast time) unless noted. Damage is against enemies; the player has 100 HP. All numbers *(tunable)*.

| Spell | Element | Kind | Form | Damage | Cooldown | Also |
|---|---|---|---|---|---|---|
| **Fireball** | Fire | Offense | projectile, 18 m/s, 20 m | 14 | 2 s | applies Burning |
| **Kindle** | Fire | Support | aimed burst, r 2.5 m, 15 m | 4 | 5 s | Burning to all hit |
| **Backdraft** | Fire | Defense | ward around you, 0.6 s | — | 6 s | a countered attacker takes 15 and Burning |
| **Ice Shard** | Water | Offense | piercing projectile, 22 m/s, 20 m | 10 | 2.5 s | pierces every enemy in line |
| **Water Jet** | Water | Support | projectile, 14 m/s, 15 m | 3 | 3 s | applies Wet, pushes 2 m |
| **Bubble** | Water | Defense | ward around you, 1.2 s | — | 7 s | a countered projectile is sent back at its owner for its own damage |
| **Boulder** | Earth | Offense | slow projectile, 10 m/s, 15 m, large | 22 | 4 s | knockback 3 m |
| **Snare** | Earth | Support | aimed patch, r 3 m, 15 m | 0 | 6 s | Rooted to all in it |
| **Stone Wall** | Earth | Defense | wall 4 m wide, 2 m in front of you, 3 s | — | 9 s | blocks every projectile that touches it; an Attack it blocks is countered (melee too) |
| **Wind Blade** | Wind | Offense | fast projectile, 30 m/s, 20 m | 7 | 1 s | the fastest channel-breaker |
| **Gust** | Wind | Support | cone in front, 6 m, 60° | 2 | 4 s | Swept and pushes 4 m |
| **Updraft** | Wind | Defense | ward around you, 0.5 s | — | 5 s | a countered attacker is pushed 4 m and Swept; you move 30% faster for 2 s |

**The Mote** (basic attack, no element, no kind): fires on its own every 0.6 s at the current target within 15 m, 4 damage. Never counters, never ruptures, applies nothing. It keeps you doing something between decisions.

### Why these twelve

- Each element's best spell is its tendency: Fire's Fireball and Backdraft hit hard but Backdraft's window is the shortest; Water's Bubble is the most forgiving ward and reflects; Earth's Stone Wall lasts longest but only covers the front; Wind's Wind Blade is the most reliable channel-breaker and Updraft the shortest, most mobile ward.
- Every spell does at least two things (damage and a status, a ward and a punish, a wall and a counter).
- **Defense spells** decide the game's feel: they differ in window (0.5–3 s), coverage (around you or in front) and punish (burn, reflect, push).

### Prepared spells and the Grimoire

- You carry a **Grimoire**: every spell you have this run. You **prepare 3** of them into Q/E/R.
- You can change what's prepared only at an **attunement stone**, found before every door. Never during a fight.
- A run starts with the 3 spells of your starting loadout in the Grimoire, prepared. Rewards add more.

### Runes

Runes are passive upgrades found during a run. Each is a set of Modifiers (`Docs/Design/Modifier System.md`) owned by the rune for the rest of the run. Slice pool *(tunable)*:

| Rune | Effect |
|---|---|
| Fire / Water / Earth / Wind Focus (4) | +25% damage for spells of that element |
| Fire / Water / Earth / Wind Flow (4) | −20% cooldown for spells of that element |
| Steadfast | Defense spells last 30% longer |
| Volley | Offense projectiles fire 1 extra projectile (spread 10°) |
| Widening | Support spell areas +30% |
| Echo | Counters give +1 more Resonance |
| Vitality | +25 max HP and heal 25 |

A rune can be taken more than once; stacks add.

---

## Enemies

Each enemy teaches one answer, then the rooms mix them. Patterns are fixed and learnable: the Codex shows them once seen. All numbers *(tunable)*.

### Ember Slime (Fire) — teaches Defense vs Attack

- HP 30, move speed 3.5. Comes in groups of 3–6.
- Approaches, then **Lunge** (Attack): windup 0.9 s, jumps 2 m, 10 damage. Recovery 1.2 s.
- On death it bursts after 0.6 s: 5 damage in 2 m to everything, enemies too. (The existing slime explosion.)

### Tide Caller (Water) — teaches Offense vs Channel

- HP 40, move speed 3. Keeps 8–12 m away.
- **Water Bolt** (Attack): windup 1.0 s, projectile 12 m/s, 12 damage. Twice, then:
- **Mend** (Channel, 2 s): heals every other enemy within 10 m by 30% of its max HP. If it is alone, it channels **Surge** (2 s) instead, and its next Water Bolt fires three bolts in a 30° spread.

### Stone Sentinel (Earth) — teaches Support vs Guard

- HP 90, move speed 2.5.
- **Bulwark** (Guard, 3 s): 80% less damage. Then always:
- **Slam** (Attack): windup 1.4 s, 3 m around itself, 25 damage. Recovery 1.5 s.
- So the answer is a spiral during the Bulwark, then a shield (or a dodge) at the Slam.

### Gale Wisp (Wind) — pressure and target choice

- HP 22, move speed 6, flies (ignores Snare's root but not its status). Comes in pairs or threes.
- **Cutting Dash** (Attack): windup 0.7 s, dashes 6 m in a line, 8 damage. Twice, then:
- **Veil** (Guard, 2 s): 80% less damage, keeps circling.
- Too fast to chase: the player learns to ward or Gust them.

### Elites

An elite is a stronger copy of an enemy: +60% HP, 2 Poise pips, a gold outline. The slice has an elite Stone Sentinel.

### Boss: the Cinder Matriarch (Fire) *(placeholder name)*

The exam: every intent, in a pattern that speeds up. HP 450, 3 Poise pips, a boss bar at the top of the screen.

**Phase 1 (100–60% HP)**, in a loop with short gaps:
- **Flame Wave** (Attack): windup 1.2 s, cone 8 m in front, 20 damage.
- **Ember Volley** (Attack): windup 1.0 s, three projectiles at you, 8 each.
- **Magma Shell** (Guard, 4 s): 80% less damage; touching her burns for 5 per second.
- **Brood** (Channel, 2 s): two Ember Slimes appear.

**Phase 2 (below 60%):** windups 15% shorter, and she adds:
- **Meteor Rain** (Channel, 3 s): then five meteors fall on circles shown on the ground (r 2.5 m, 18 each). Interrupted, it **backfires**: the meteors fall on her for 60 damage and she loses a Poise pip on top of the counter's. (Uses the existing Meteor telegraph and AoE.)

---

## Expedition (the run)

A run is one expedition through a rift into an unstable Fragment, toward the anomaly at its heart. The slice's Fragment is **Ashfen** *(placeholder)*: a steaming marsh where fire and water meet, with stone ruins and wind-cut ridges.

### Rooms

Seven rooms in a line, each an arena that seals when you enter and opens when its last wave is dead.

| # | Room | Enemies | Reward |
|---|---|---|---|
| 1 | Landing | Ember Slimes (2 waves) | choice |
| 2 | Fork A or B | A: Tide Callers + Slimes · B: Stone Sentinel + Slimes | choice |
| 3 | the other of 2 | the other mix | choice |
| 4 | Elite | elite Stone Sentinel + 2 Gale Wisps | choice, rune guaranteed |
| 5 | Shrine | none | shop, heal, re-prepare |
| 6 | Deep marsh | all four kinds (3 waves) | choice |
| 7 | Heart | the Cinder Matriarch | the run is won |

- Rooms 2 and 3: at the fork you pick which door first; you get both.
- Waves come 2 s after the last enemy of the previous wave dies; the next wave's spawn points glow for that time.
- Rooms are hand-built arenas (the existing map kit), not generated. Generation is [Later](#later).

### Between rooms

At each door:

1. **Door preview:** the door shows the room's enemy elements (element icons) and its reward type.
2. **Attunement stone:** change which 3 Grimoire spells are prepared.
3. Walk through.

### Rewards

Clearing a room (rooms 1–4 and 6) offers **one of three cards**:

- **Spell:** a spell from the pool that isn't in your Grimoire.
- **Rune:** a random rune from the pool.
- **Restore:** heal 30 HP.

The three cards are drawn so that at least one is a Spell while unowned pool spells remain, and at least one a Rune. Room 4 always offers two Runes and one Spell.

### Aether and the Shrine

- Enemies drop **Aether** (the existing pickup and magnet): Slime 5, Wisp 5, Tide Caller 8, Sentinel 12, elite 30. About 250 by the Shrine. It is lost when the run ends.
- The **Shrine** (room 5) sells: Heal 30 HP for 50 Aether (any number of times), two random Runes for 100 each, one Spell for 120. It also heals 30% of max HP for free once, and has an attunement stone.

### Health and death

- You have 100 HP (more with Vitality). Nothing heals between rooms except Restore cards, the Shrine and Vitality.
- A hit of 20 damage or more interrupts a spell with a cast time. (None of the slice's player spells have one; this is for later.)
- At 0 HP the run ends: the death plays (as built), then the **run summary**, then the Sanctum.

### Run summary

Shown on death or victory: rooms cleared, counters (and how many Perfect), Ruptures, the Codex entries discovered this run and anything they unlocked.

---

## Between runs

### The Sanctum (the hub)

A small safe place on a stable fragment beside the rift *(placeholder: the Waymark Sanctum)*. Walk around; everything is interacted with F:

- **The mentor** *(placeholder)*: story dialogue (Story and Dialogue systems, as built).
- **The Codex lectern:** the Codex screen.
- **The attunement altar:** choose the starting loadout: any 3 known spells.
- **The rift:** start an expedition.

### Codex

The Codex records what you have learned. It is the game's meta-progression, which keeps it about knowledge.

- **Enemies:** an entry appears when first seen (name, element, silhouette), and fills in as you counter each of its intents (the intent, its windup, what beats it).
- **Interactions:** each Rupture, recorded the first time it happens.
- **Spells:** each spell, recorded when first carried.

### Unlocks

Discoveries unlock new options, never raw power.

| Discovery | Unlocks |
|---|---|
| (start) | Known: Fireball, Water Jet, Bubble. Pool: those plus Kindle, Ice Shard, Backdraft |
| First Stone Sentinel defeated | Boulder, Snare and Stone Wall join the pool |
| First Gale Wisp defeated | Wind Blade, Gust and Updraft join the pool |
| First Steam | the Fire and Water runes join the pool |
| First Shatter | the Earth and Wind runes join the pool |
| First Perfect counter | Echo joins the pool |
| Cinder Matriarch defeated | the ending story beat |

- Steadfast, Volley, Widening and Vitality are in the pool from the start.
- A discovery made mid-run takes effect at once: the unlocked spells can be offered in the same run's later rewards.
- **Known spells** (what a starting loadout can use) are the starting three plus every spell you have ever carried out of a room.

### Saving

- Saved between runs: Codex, unlocks, known spells, story progress (Story System, as built), settings.
- **Not saved mid-run** in the slice: quitting during an expedition abandons it. Mid-run saves are [Later](#later).

---

## Story in the slice

Built on the existing Story, Dialogue and Cutscene systems; content is yours to write. The beats:

1. **Intro** (built): the sleeping mage wakes, the name prompt.
2. **Sanctum, first visit:** the mentor explains the rift to Ashfen and that something at its heart is pushing monsters out.
3. **First expedition, room 1 is the lesson:** the mentor's voice walks through the triangle with set encounters, one at a time: slimes (raise Bubble when the sword glows), a lone Tide Caller (cut the spiral with Fireball), a weakened Stone Sentinel (unwind the shield with Water Jet), then Steam (a Wet foe bursts when Fire touches it). Only on the first run; later runs' room 1 is the normal Landing.
4. **Every return:** a short mentor line that reacts to the furthest room reached and to new discoveries (a few variants).
5. **Cinder Matriarch defeated:** a cutscene at the heart, a Fragment memory (a piece of `magus-lore` about who the mage is), back to the Sanctum. The slice ends here.

---

## Screens

Mockups go in `Docs/Mockups/` (step 3 of `Docs/Process.md`). Made: `hud.html` (the HUD below, not yet approved).

### HUD (in a room)

- **Bottom center:** the three prepared slots (Q, E, R) with the spell icon, its kind's shape as the frame in the element's color, and the cooldown sweep (the existing `SpellCastIndicator`). The Mote and Dodge sit beside them, smaller, with their cooldowns. **Resonance** pips above the slots; at 3 the slots glow.
- **Bottom left:** HP bar with the number.
- **Top left:** room number (3 / 7) and the Fragment name.
- **Top right:** Aether.
- **Top center:** the boss bar with Poise pips, in the boss room only.
- **Over each enemy:** a small HP bar, status icons, Poise pips (elites), and above them the **intent icon** with its windup ring. The intent icon is the biggest thing on screen near an enemy and must read at 20 m. **(draft)** These are drawn in screen space over the enemy's head, so they keep their size at any distance; attacks that hit an area also paint a **telegraph** on the ground in the enemy's element during the windup, and the enemy glows in that color.
- **Over the current target:** a ring on the ground.
- **(draft) Text sizes** (canvas units at 1920×1080, the canvas scaling with the screen): words 52–60, headings 28, values 20–22, labels 16–17, nothing under 14. Display font Komika Axis with an ink outline; labels in Liberation Sans Bold.
- **Words:** COUNTER, PERFECT and the Rupture's name pop over the enemy; damage numbers as built.

### Other screens

- **Title** (built): New Game, Continue, Options, Quit.
- **Door preview** (world space, over the door): element icons and the reward icon.
- **Attunement:** the Grimoire as a grid, the three slots; drag or click to prepare. Shows each spell's kind, element, numbers and what it beats.
- **Reward:** three cards; each shows what it is and, for spells, its kind and element.
- **Shrine shop:** its items with prices, your Aether.
- **Run summary:** as above.
- **Codex:** tabs Enemies, Interactions, Spells.
- **Pause:** Resume, Codex, Options, Abandon run.
- **Dialogue** (built).

---

## Feel

- **Hit stop:** 0.08 s on a counter, 0.05 s on a Rupture, none on ordinary hits.
- **Camera shake:** small on counters and Ruptures, medium on the boss's Stagger.
- **Every intent's windup** has a sound by intent (a rising tone for Attack, a stone thud for Guard, a hum for Channel), so you can read off-screen threats.
- **Readability over spectacle:** spell effects never hide an intent icon; enemy windup glow always draws over spell effects.

---

## Numbers to hit

What the slice's tuning aims for. Checked by playtests (`Docs/VerticalSlice/Plan.md`, Goals).

- A room takes 1–3 minutes; a full run 20–25 minutes.
- A first-time player wins their first expedition rarely; most win by their third or fourth.
- A player who counters well takes about half the damage of one who only dodges, and clears rooms about a third faster.
- Every enemy has at least one intent in windup about every 3–4 s, so there is always something to read, but no more than two enemies start a windup within the same 0.5 s outside the boss's Phase 2.

---

## Architecture

How the design maps onto the code. The how-it's-built details are in `Docs/Design/`; this section names the pieces and where they go. Coding rules: `Docs/CodingConventions.md`.

### Reused as built

Movement and `GameCharaController`, the follow camera, `Unit` (HP), `DamageDealer` / `DamageReceiver` / `DamageInfo`, projectiles and pooling, the AoE telegraph executor (Meteor), `ModifierCollection` (runes, Wet's slow, Empowered), `StatusEffectController` (the four statuses), the loot and pickup systems (Aether), `UnitSpellInstance` (cooldowns), `SpellCastIndicator`, damage numbers, the Story, Dialogue, Cutscene, Checkpoint and Save systems, the build system, the title screen.

### Changed

- `SpellMasterData`: `Category` is the spell's kind; it gains the counter and status fields the spells above need. The old `SpellType` per spell stays, one executor per form.
- `PlayerController`: three prepared slots on Q/E/R plus the Mote; dodge; Tab targeting; the old 5-slot array goes.
- `EnemyController`: runs a pattern of intents from data instead of Idle/Chase/Attack with one `IUnitAttack`.
- `DamageInfo`: carries the spell's kind and element and whether it came from a prepared spell, so counters and Ruptures can be judged.
- `Unit.ReceiveDamage`: asks the active ward first.
- `PlayerProgression`: holds Aether; XP and levels go.

### New

- **`Scripts/Combat/Core/`** (`magus.combat`, its own asmdef with `noEngineReferences: true`): the rules as plain C#, easy to test: which kind beats which intent, Perfect, Rupture, Resonance, Poise, the reward draw. Edit-mode tests cover each rule here.
- **Intents** (`Scripts/Battle/Intents/`): an intent action component with windup, active and recovery; Attack, Guard and Channel variants; the intent icon's data.
- **Wards** (`Scripts/Battle/Spells/`): ward and wall executors; the active-ward check.
- **Run** (`Scripts/Run/`, `magus.run`): run state, rooms and waves, doors and previews, rewards, the Grimoire and attunement, the Shrine.
- **Meta** (`Scripts/Meta/`, `magus.meta`): Codex and unlocks, saved through `SaveSystem`.
- **HUD and screens** (`Scripts/UI/`): the views above.

### Removed or cut

- **Mana** (`Unit` mana, `BaseManaCost`, the mana bar): cooldowns are the only resource. The fields go when the files are next touched.
- **XP and levels** (`Unit.Level`, `LevelProgressionTable`, the XP indicator): replaced by Aether and runes.
- The legacy Ability classes, as `Docs/Design/SpellArchitecture.md` already says.
- `pc_megumin` and other placeholder prefabs stay until the Red model replaces them (`Art/Red/`).

---

## Later

Not in the slice; kept so the design has room for them.

- Light and Dark: their spells, statuses (Light: Revealed, Dark: Corrupted) and Rupture (**Eclipse**).
- Composite magic (Fire + Earth and the other non-opposed pairs, `magus-lore/Magic.md`) and Tier 2 spells.
- Statuses on the player, and cleansing them.
- More Fragments, generated rooms, branching maps.
- Mid-run saves.
- Gamepad, and Android and iOS builds (the build system already has profiles for them).
- Localization of the new text: in the slice, spell and enemy names live in master data, in English; dialogue already uses the Localization tables.
- Lock-on camera.
