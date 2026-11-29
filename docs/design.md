# GHQ: Core Game Design

> **Status:** first draft, 2026-11-29. Nothing here is final.
> Anything tagged **[GUESS]** is an assumption made to get the draft moving and needs a decision from Alex.
> Open questions are collected at the end.

## 1. Vision

GHQ (General Headquarters) is an online wargame in the tradition of the Prussian *Kriegsspiel*: each player commands a force on a real-world map, issues orders as a commander would, and sees only what their own troops could plausibly see or report. An umpire, which in GHQ is mostly software, holds the true picture, resolves what happens, and tells each side only what it would know.

The experience we are aiming for is the uncertainty of command: reports that arrive late, enemy positions that are guesses, orders that take time to reach the troops, and terrain that matters because it is the real terrain of a real place.

**[GUESS]** "Open" in the README is read here as *free kriegspiel*: orders are written in natural language and judged by the umpire, as opposed to a rigid menu of moves. It could also mean open to the public, or open source. See question Q1.

### Design pillars

1. **Hidden information is the game.** The server is authoritative and never sends a client anything its side should not know.
2. **Command, not control.** Players give intent and orders to subordinate units. They do not micro-manage every unit every turn.
3. **Real ground.** Maps come from real geographic data, and terrain (height, woods, rivers, roads, built-up areas) drives movement, sight and combat.
4. **Fair, explainable umpiring.** Every adjudication can be traced back to rules and dice, and a human umpire can always override.

## 2. Automated umpire and hidden information

### 2.1 The umpire's job

In classic Kriegsspiel the umpire does four things. GHQ automates each of them in layers:

| Umpire task | GHQ approach |
|---|---|
| Interpret orders | Structured orders in the MVP. **[GUESS]** Later, free-text orders parsed into structured intents (possibly with an LLM), always shown back to the player for confirmation before they are submitted. |
| Move units and resolve contacts | Deterministic rules engine running on the server. |
| Resolve combat | Table-and-dice resolution in the Reisswitz style, with seeded randomness so a game can be replayed and audited. |
| Decide what each side learns | Per-side visibility model (2.2) plus a reporting/messenger model (2.3). |

A **human umpire mode** stays in scope: a human can see the full picture, edit outcomes, and inject events. This is how the system copes with orders the engine cannot handle, and it is useful for running clubs and teaching. **[GUESS]** The automated umpire is the default and the human umpire is optional.

### 2.2 Visibility

- The server keeps **ground truth**: every unit's exact position, strength, morale, formation and orders.
- Each side gets a **side view** derived from it every tick:
  - **Spotted**: an enemy unit is within line of sight (LOS) and detection range of one of your units. LOS uses the elevation model plus blocking terrain such as woods and buildings (section 5). Detection range depends on unit size, movement, formation, cover, light and weather.
  - **Identification is fuzzy.** A spotted unit is reported as "a large body of infantry", not "3rd Battalion, 412 men". The precision improves with distance, time observed, and scouting units such as cavalry.
  - **Last known.** When contact is lost, the unit stays on the map as a ghost, with the time it was last seen, and fades over time.
- Only the side view is serialised to the client. Hidden data never leaves the server, so a modified client cannot cheat by reading it.

### 2.3 Reports and messengers

This is what makes Kriegsspiel feel different from a normal strategy game:

- A player's own map shows **where their headquarters believes things are**, not where they really are. Reports from detached units travel by messenger at messenger speed along a real route, and can be delayed or lost.
- **Orders travel the same way.** An order written at HQ reaches a distant battalion minutes later, and that battalion keeps doing what it was last told until the order arrives.
- **[GUESS]** The player has one HQ position on the map, which can move. Units near the HQ get orders and report almost instantly. This creates a real trade-off between leading from the front and staying central.
- An "omniscient commander" option (instant orders, no delays) can be offered for beginners and for testing.

### 2.4 Determinism and replay

- All randomness comes from a per-game seed, and every order is logged with its game time and submission time.
- A finished game can be replayed in full god view for after-action review, which is a big part of the fun in historical Kriegsspiel.

## 3. Turn structure: turn-based vs simultaneous orders

### 3.1 Options considered

| Model | How it plays | For | Against |
|---|---|---|---|
| **IGOUGO** (alternating turns) | Side A moves, then side B | Simple, easy to adjudicate | Breaks hidden information and simultaneity, which is unlike Kriegsspiel |
| **WEGO** (simultaneous orders, fixed turns) | Both sides submit orders, then the umpire resolves a fixed slice of game time | Matches the original Kriegsspiel (Reisswitz used 2-minute turns), fair, works asynchronously | Waiting on the slowest player |
| **Real time** | Game clock runs continuously, orders at any time | Most immersive | Needs everyone online at once, rewards fast clicking over thinking |

### 3.2 Proposal

**WEGO with continuous resolution inside each turn.**

- Each turn covers a fixed span of game time (see section 4). Both sides submit orders, and the turn resolves when everyone has submitted or a deadline passes.
- Inside the turn, the engine simulates in small ticks (**[GUESS]** about 10 seconds of game time), so movement, spotting and contact happen continuously rather than all at once.
- Units carry **standing orders and conditions** ("hold the bridge; if attacked by superior force, fall back to the village") so that they react sensibly during the turn without player input.
- **Two pacing modes**, chosen when a game is set up:
  - *Live*: players online together, short deadlines (minutes), a session of a few hours.
  - *Async*: play-by-email style, deadlines of hours or days, with notifications when a turn resolves. **[GUESS]** Async is the main mode, since it suits an online open game and players in different time zones.
- Messenger delays (2.3) carry across turn boundaries, so an order can be written in one turn and arrive during the next.

## 4. Unit scale and time per turn

### 4.1 Historical reference

Reisswitz's 1824 Kriegsspiel used a map at about 1:8000, units of roughly battalion size, and turns of 2 minutes of game time. Later variants (Verdy du Vernois, 1876) went operational, with larger formations and longer time steps.

### 4.2 Proposal

**[GUESS]** Start with one scale that fits the classic feel, and design the engine so the scale is data, not code.

| Setting | Proposed default | Notes |
|---|---|---|
| Era | Horse-and-musket, roughly 1800 to 1870 | No radio, so messengers matter; LOS matters; well-studied combat data. Later eras could follow. |
| Manoeuvre unit | Battalion (infantry, about 500 to 1000 men), squadron (cavalry), battery (artillery) | Same as Reisswitz |
| Player's command | A brigade to a division (roughly 4 to 15 manoeuvre units) | Small enough to manage, big enough to need delegation |
| Game time per turn | 10 minutes | Longer than Reisswitz's 2 minutes so a game finishes in a sensible number of turns. Could be 2 to 5 minutes in live mode. |
| Engine tick | 10 seconds | Internal only |
| Play area | About 10 × 10 km | Fits a division engagement; small enough to pre-process terrain quickly |
| Typical game length | 4 to 12 hours of game time (24 to 72 turns) | |

Units are tracked as **points with a facing, frontage and formation** (line, column, square, skirmish), not as hexes or grid squares. Movement follows roads and terrain costs on the real map.

### 4.3 Unit state (first cut)

- Identity, parent formation, type
- Strength (men or guns), casualties
- Morale and fatigue
- Formation, facing, position
- Ammunition (artillery at least)
- Current order, standing conditions, and the order queue still in transit

## 5. Maps: source data

### 5.1 Data sources

| Layer | Source | Use |
|---|---|---|
| Roads, tracks, rivers, streams, woods, buildings, land use, bridges | **OpenStreetMap** (ODbL licence) | Movement costs, cover, LOS blocking, crossings |
| Elevation | **Copernicus DEM GLO-30** (30 m, global), with SRTM as a fallback | LOS, slope effects on movement, high ground for artillery and observation |
| Base map display | OSM-derived vector tiles (for example OpenMapTiles schema), rendered in the browser with **MapLibre GL** | What players see |

**[GUESS]** Copernicus GLO-30 over SRTM because it is newer and has fewer voids. Higher-resolution national datasets (for example LIDAR for parts of Europe) could be optional upgrades for specific maps.

Licensing to respect: OSM requires attribution and share-alike on the derived database. Copernicus DEM requires attribution. Both are fine for a free game.

### 5.2 Map preparation pipeline

Real maps are pre-processed into a **scenario terrain package**, not queried live:

1. Pick a bounding box (about 10 × 10 km).
2. Extract OSM features for that box and the DEM tiles covering it.
3. Rasterise into a terrain grid (**[GUESS]** 25 m cells) with, per cell: height, terrain class, movement cost by unit type, cover value, and LOS obstruction height.
4. Keep the vector features (roads, rivers, bridges) for road movement and for display.
5. Store the package with the scenario so games are reproducible even when OSM changes.

### 5.3 Modern maps, historical battles

OSM shows the world as it is today: motorways, suburbs, reservoirs. For horse-and-musket play we need a period-appropriate view:

- **Filters** that drop or downgrade modern features (motorways become fields, railways removed, modern housing estates become farmland, and so on).
- **Scenario overrides**: hand-drawn edits for a specific battle (a historical village, a vanished wood, a bridge that existed in 1813).
- **[GUESS]** The MVP uses filtered modern maps for fictional battles on real ground. Recreating specific historical battles with period maps is a later feature.

### 5.4 Display

- Players see a map styled to look like a period military map: muted colours, hachures or contours, hand-drawn style unit symbols.
- Own units shown where HQ believes they are. Enemy units shown as spotted or last-known markers.
- Contour lines generated from the DEM.

## 6. Architecture sketch

**[GUESS]** The repo's Visual Studio `.gitignore` suggests a C#/.NET stack, so:

- **Server**: ASP.NET Core. Game state, rules engine, umpire, visibility. Authoritative.
- **Realtime**: SignalR for live mode and turn notifications.
- **Client**: browser app with MapLibre GL for the map (front-end framework to be decided).
- **Storage**: PostgreSQL with PostGIS for scenarios, games and order logs.
- **Terrain pipeline**: offline tool (C# or Python with GDAL) that builds terrain packages.

## 7. MVP scope

A first playable version could be:

- One map area, two players, one human-versus-human scenario, about one brigade each.
- Structured orders (move to, attack, hold, retreat to), with standing conditions.
- WEGO turns in async mode, with a deadline.
- LOS spotting, fuzzy identification, last-known ghosts.
- Messenger delay for orders and reports.
- Simple dice-based combat and morale.
- Full god-view replay at the end.

Out of the MVP: free-text orders, AI opponents, more than two sides, historical period maps, map editor, multiple eras.

## 8. Open questions for Alex

1. **Q1. What does "open" mean for GHQ?** Free-form orders (free kriegspiel), open to anyone online, open source, or several of these?
2. **Q2. Era.** Is horse-and-musket (about 1800 to 1870) the right starting point, or do you have another period in mind, such as WW1, WW2 or modern?
3. **Q3. Scale.** Is a brigade to division command with battalion-sized units right, or do you want something more tactical (companies) or more operational (corps and armies)?
4. **Q4. Pacing.** Is async play with turn deadlines the main mode, with live sessions as an option?
5. **Q5. Umpire.** Should the game be fully automated, or should a human umpire role be a first-class feature from the start?
6. **Q6. Free-text orders.** Do you want natural-language orders interpreted by an AI eventually, or should orders stay structured?
7. **Q7. Players.** One versus one only, or teams with a chain of command (one player as commanding general, others as subordinate commanders)? Team play is very much in the Kriegsspiel spirit, since subordinates receive written orders.
8. **Q8. Historical battles.** Is recreating real historical battles a goal, or is the game about fictional battles on real terrain?
9. **Q9. Stack.** Is .NET the intended backend, as the `.gitignore` suggests?
