# GHQ: Core Game Design

> **Status:** third draft, 2026-11-29 (updated with order review). Revised after Alex's second round of answers.
> Anything tagged **[GUESS]** is still an assumption and needs a decision from Alex.
> Confirmed decisions are listed in section 10, and open questions in section 11.

## 1. Vision

GHQ (General Headquarters) is an open source, online wargame in the tradition of the Prussian *Kriegsspiel* and of post-war British Army wargaming, taking particular inspiration from **British Army wargaming practice of 1956**. Battles can be fought **anywhere in the world** on real geographic data. Each player commands a force, issues orders as a commander would, and sees only their own units and what those units can see or report. The umpire holds the unified picture, the engine resolves what happens, and each side is told only what it would know.

The experience we are aiming for is the uncertainty of command: reports that arrive late or are wrong, enemy positions that are guesses, and terrain that matters because it is the real terrain of a real place.

### What "open" means

- **Open world:** any location on Earth can become a battlefield.
- **Open source:** the code is published under the **GNU AGPL-3.0** licence. Anyone who runs a modified version as a public server must share their changes.
- Games themselves are **private and invite-only** (section 2).

### Design pillars

1. **Hidden information is the game.** Players see their own units only, plus what those units report. The umpires see everything. The server is authoritative and never sends a client anything its player should not know.
2. **Command, not control.** Players command a division through its units. Orders are given per unit for now, with written orders interpreted by the umpire as the long-term goal.
3. **Real ground, anywhere.** Terrain (height, woods, rivers, roads, built-up areas) comes from global open data and drives movement, sight and combat.
4. **Themes and modules are data.** The first theme is the Cold War. Napoleonic, WW2 and others follow later. Unit types, weapons, combat tables and doctrine live in theme packs, and features such as air power or NBC come later as separate modules.
5. **Engine calculates, umpire adjusts.** The engine works out the details. The umpire steps in when needed to change them, and every adjudication can be traced back to rules and dice.

## 2. Accounts, roles and game setup

### 2.1 Accounts

- Users register with **email and password**, or sign in with **Google** (OpenID Connect).
- Email addresses are verified before a user can join games.
- **[GUESS]** Other SSO providers (Microsoft, GitHub, Apple) can be added later with the same mechanism.

### 2.2 Roles within a game

| Role | Who | Sees | Can do |
|---|---|---|---|
| **Umpire** | The user who creates the game, plus **[GUESS]** any co-umpires they invite | The **unified view**: every unit of every faction, true positions and states | Set up the game, build Commands, name factions, invite players, advance turns, override any outcome |
| **Player** | Invited users | **Their own units only**, plus enemy units their units have spotted or had reported | Command one assigned Command |
| **Observer** | **[GUESS]** Optional invitees | The unified view after the game ends | Watch the replay |

### 2.3 Factions and players per side

- The umpire **names the factions** before the game. For the MVP these are **Blue** and **Red**.
- **MVP: one player per faction.**
- **Later: several players per faction.** Each player has their own Command and their **own separate picture**. Players on the same side do **not** share a view of the battlefield or of each other's units. A player only learns about a friendly Command's units the same way they learn about the enemy: by seeing them or receiving reports. **[GUESS]** Players on the same side can exchange messages through the game, and those messages are subject to the same communications delays as any other report.

### 2.4 Game lifecycle

1. **Create.** The umpire creates a game, picks a theme (Cold War for now), chooses the mode (turn based or live, section 4), and draws the map area anywhere in the world.
2. **Prepare terrain.** The server builds the terrain package for that area (section 6.2).
3. **Name factions.** The umpire names the factions (Blue and Red in the MVP).
4. **Build Commands.** The umpire builds each **Command**, a divisional-sized group, from the theme's unit catalogue: picks units, sets their strength, quality and starting positions, and assigns the Command to a faction. **[GUESS]** The umpire can save Commands as templates to reuse.
5. **Brief.** The umpire writes a briefing per player: mission, known enemy information, boundaries, time limits.
6. **Invite.** The umpire invites players by email or by username, and allocates each player to a Command. An invite link works for people who do not have an account yet: they register first.
7. **Play.** Turns run (section 4) until the umpire ends the game.
8. **Review.** Everyone can replay the game in the unified view.

## 3. Umpire and hidden information

### 3.1 Division of work

The engine calculates the details. The umpire steps in as required to change them.

| Task | Who |
|---|---|
| Set up the scenario, factions and Commands | Umpire |
| Interpret orders | **Now:** fixed per-unit orders (section 5), so the engine handles them directly. **Later:** free-text orders interpreted by the engine, shown back to the player for confirmation. |
| Move units, detect contacts, resolve combat | Engine, using the theme pack's tables and seeded dice |
| Decide what each player learns | Engine, through the visibility model (3.2) and reporting model (3.3) |
| Advance the turn (turn-based mode) | Umpire |
| Correct or change outcomes | Umpire: edit unit positions, strengths and states, cancel or alter a combat result, inject events (weather, reinforcements, a false report) |

### 3.2 Visibility

- The server keeps **ground truth**: every unit's exact position, strength, readiness, ammunition, posture and orders. The umpire sees this unified view.
- Each player gets their own **player view** derived from it:
  - **Own units** are always shown. **[GUESS]** They are shown where the player's HQ believes them to be, which can lag slightly behind reality (3.3).
  - **Spotted units** (enemy, or friendly units from another player's Command): within line of sight (LOS) and detection range of one of the player's units or sensors. LOS uses the elevation model plus blocking terrain such as woods and buildings (section 6). Detection depends on the observer's sensors, the target's size, movement, posture and cover, and light and weather.
  - **Identification is fuzzy.** A spotted unit is reported as "company-sized armour column", not "2nd Tank Battalion, 31 tanks". Precision improves with distance, time observed, and dedicated reconnaissance units.
  - **Last known.** When contact is lost, the unit stays on the map as a marker with the time it was last seen, and fades over time.
- Only the player view is sent to a player's client. Hidden data never leaves the server, so a modified client cannot cheat by reading it. This matters more because the code is open source.

### 3.3 Reports and communications (Cold War)

In the Cold War theme, units talk by **radio**, so messages are fast, but not instant or reliable:

- **Reporting delay.** A spotting report goes up the chain (company, battalion, division HQ) and takes **[GUESS]** a few minutes per level. With hourly turns this mostly means a report from late in a turn may not arrive until the next one.
- **Order delay.** **[GUESS]** A battalion needs some preparation time before it acts on a new order, more for a complex change such as switching from march to attack.
- **Errors.** **[GUESS]** Reports can carry errors in strength and position, larger for hasty reports.
- **HQ units are real units.** Division and brigade HQs are on the map, can be attacked, and losing one disrupts communications.
- Electronic warfare (jamming, direction finding) is a later module.

The Napoleonic theme would swap this model for messengers on horseback. Communications rules are part of the theme pack.

### 3.4 Determinism and replay

- All randomness comes from a per-game seed, and every order and umpire intervention is logged with game time and real time.
- A finished game can be replayed in the unified view for after-action review.

## 4. Game modes

The umpire chooses the mode when the game is created.

### 4.1 Turn-based mode (focus for now)

Each turn is **one hour of game time**, and runs as a fixed cycle:

| Step | Who | What happens |
|---|---|---|
| 1. **Situation update** | Player receives | The current game time and weather, intelligence gained, and reports from their units. This is the player's whole picture for the hour. |
| 2. **Plan** | Player | Plans the next hour and writes orders for their units. |
| 3. **Submit** | Player | Submits the orders. **[GUESS]** Orders are given simultaneously: no player sees another's orders. |
| 4. **Umpire review** | Umpire | Reviews every player's orders and asks clarifying questions. If needed, the player amends and resubmits, and the umpire reviews again. Repeat until the umpire accepts them. |
| 5. **Process** | Engine, then umpire | The engine simulates the hour. The umpire checks the results and adjusts them if needed. |
| 6. **Next turn** | | The checked results become each player's situation update, and the cycle starts again at step 1. |

Notes on the cycle:

- **Clarifying questions** are a thread between the umpire and one player, attached to that turn's orders. Questions and answers are kept in the game log. **[GUESS]** The umpire can also query a single order rather than the whole set.
- **Weather** is part of the game state. **[GUESS]** It follows a forecast the umpire sets up before the game, and the umpire can change it at any time. It affects visibility, movement and air or artillery effectiveness.
- **Intelligence gained** covers spotted and last-known enemy units (section 3.2). **Reports from units** cover their own state: position, strength, ammunition, fuel and what they did during the hour.
- Inside the hour the engine simulates in small ticks (**[GUESS]** one minute of game time), so movement, spotting and contact happen continuously rather than all at once.
- Units with no new orders carry on with their current ones. **[GUESS]** A unit that makes unexpected contact mid-turn reacts according to its posture (for example, a marching unit halts and deploys, a defending unit holds).

### 4.2 Live mode (later)

- The game clock runs in real time, or **[GUESS]** at a speed-up chosen by the umpire. Players can issue orders at any time.
- The same engine is used, ticking continuously instead of an hour at a time.

### 4.3 Inspiration: British Army wargaming, 1956

The hourly turn and umpire-driven structure follow post-war British Army wargaming practice, which Alex has named as the main inspiration. **[GUESS]** The details of that method (how its umpires adjudicated movement, fire and casualties, and what tables it used) are not yet captured here. Alex has a paper copy only, so the relevant rates and tables will need to be photographed or transcribed into the theme pack. See Q1.

## 5. Scale, units and orders

### 5.1 Cold War scale

| Setting | Value | Notes |
|---|---|---|
| Theme | Cold War, roughly 1956 to 1990 | **[GUESS]** on the exact date range |
| Factions | Named by the umpire. Blue and Red in the MVP. | Confirmed |
| Player's Command | A division, built by the umpire | Confirmed |
| Main units | Battalions (armour, mechanised infantry, artillery) | Confirmed |
| Smallest units | Platoons, for specialist units only | Confirmed. Examples: recon, anti-tank teams, air defence, engineers, forward observers |
| Game time per turn | One hour (turn-based mode) | Confirmed |
| Play area | **[GUESS]** 30 × 30 km to 60 × 60 km | A division frontage is roughly 10 to 30 km, and depth matters for artillery and reserves |
| Typical game length | **[GUESS]** 12 to 48 hours of game time (12 to 48 turns) | |

Units are tracked as **points with a facing, frontage and posture**, not as hexes. Movement follows roads and terrain costs on the real map.

### 5.2 Unit state

- Identity, parent formation (Command, brigade, battalion), type from the theme pack
- Strength: vehicles, guns and personnel, with casualties
- Morale, fatigue, and readiness
- Ammunition and fuel
- Posture (for example: moving, hasty defence, prepared defence, assaulting)
- Current order, and orders still in transit

### 5.3 Orders (first version)

Orders are fixed and given **per unit**. Each order targets a location on the map:

| Order | Parameters | Behaviour |
|---|---|---|
| **March** | Destination, **[GUESS]** route preference (fastest road, covered route) | Move to the location, road column by default. Halts and reports if it makes contact. |
| **Attack** | Objective location | Move to and assault the objective, engaging enemies on the way |
| **Defend** | Position, **[GUESS]** facing | Move to the position if needed and dig in. Defence improves with time in position. |

**[GUESS]** Likely additions soon after: *Withdraw* (to a location), *Recon* (scout an area), and *Fire mission* for artillery.

Free-text orders addressed to brigades or the whole division are the long-term goal. The engine will turn them into these same per-unit orders, so the fixed orders are the foundation either way.

## 6. Maps: anywhere in the world

### 6.1 Data sources

All data has global coverage, which is what makes "anywhere in the world" possible:

| Layer | Source | Use |
|---|---|---|
| Roads, tracks, railways, rivers, woods, buildings, land use, bridges | **OpenStreetMap** (ODbL licence) | Movement costs, cover, LOS blocking, crossings |
| Elevation | **Copernicus DEM GLO-30** (30 m, global), with SRTM as a fallback | LOS, slope effects, observation points |
| Base map display | OSM-derived vector tiles, rendered in the browser with **MapLibre GL** | What players see |

OSM requires attribution and share-alike on derived data. Copernicus DEM requires attribution. Both are compatible with an AGPL game.

**Coverage varies.** OSM is very detailed in Europe and North America but thin in some regions. **[GUESS]** The terrain builder fills gaps from global land cover data (for example ESA WorldCover, 10 m) and warns the umpire when an area has poor OSM coverage.

### 6.2 Terrain package pipeline

When an umpire picks an area, the server builds a **terrain package** for it:

1. Take the bounding box drawn by the umpire.
2. Fetch OSM features (from a regional extract or Overpass) and the DEM tiles covering it.
3. Rasterise into a terrain grid (**[GUESS]** 50 m cells for Cold War scale) with, per cell: height, terrain class, movement cost by mobility type (tracked, wheeled, foot), cover value, and LOS obstruction height.
4. Keep the vector features (roads, rivers, bridges) for road movement and for display.
5. Store the package in PostGIS with the game, so it stays reproducible even when OSM changes.

**[GUESS]** Building a package for a 60 × 60 km area should take minutes, not hours. Popular areas can be cached and shared between games.

### 6.3 Present-day maps for past themes

OSM shows the world as it is today. For the Cold War theme this is mostly acceptable, though recent features (new motorways, wind farms, modern suburbs) are anachronistic. **[GUESS]** The umpire can apply a theme filter that removes or downgrades features tagged as recent, and can make manual edits (add a bridge, remove a road). Historical themes such as Napoleonic will need much stronger filtering later.

### 6.4 Display

- A map styled like a military map, with contours generated from the DEM.
- Units shown with **NATO APP-6 style symbols**, coloured by faction (Blue and Red). **[GUESS]** Rendered with an open source symbol library such as milsymbol.
- Players see their own units and their spotted or last-known contacts. The umpire sees everything, with a filter to view the game as any one player sees it.
- Players can draw their own plans on their map (phase lines, arrows, notes). These are private to that player.

## 7. Architecture

### 7.1 Stack

| Part | Choice |
|---|---|
| Backend | **.NET** (ASP.NET Core): game state, engine, visibility, accounts, API |
| Database | **PostgreSQL with PostGIS** for users, games, terrain packages and order logs |
| Auth | ASP.NET Core Identity for email and password, plus Google sign-in through OpenID Connect |
| Realtime | SignalR, for turn notifications now and live mode later. **[GUESS]** Email for invites and "new turn" notices. |
| Client | Browser app with MapLibre GL. **[GUESS]** Front-end framework to be decided (Q5). |
| Terrain builder | Background worker using GDAL (through .NET bindings or a separate container) |
| Theme packs | Data files (**[GUESS]** JSON) for unit types, weapons, combat tables and communications rules |

Note: an earlier fog of war prototype was built in TypeScript on Node because .NET could not be installed in that cloud sandbox. With .NET now confirmed, that prototype is a throwaway reference only.

### 7.2 Environments

- **Local development:** **Docker Compose** with the API, the terrain worker, and PostgreSQL with PostGIS.
- **Production:** **Azure.** **[GUESS]** Azure Container Apps (or App Service for containers) for the API and worker, Azure Database for PostgreSQL Flexible Server with the PostGIS extension, Azure Blob Storage for terrain packages and tiles, and Azure SignalR Service once live mode needs scale.

## 8. MVP scope

- Accounts: email and password, and Google sign-in.
- Umpire creates a turn-based game anywhere in the world, names factions Blue and Red, builds one Command for each from a small Cold War catalogue, and invites two players.
- Terrain package built automatically for the chosen area.
- Per-unit orders: March, Attack, Defend.
- One-hour turns, advanced by the umpire.
- Players see their own units only, plus LOS spotting, fuzzy identification, last-known markers and reporting delay.
- Simple dice-based combat and morale.
- Umpire unified view, with the ability to edit units and outcomes.
- Full replay at the end.
- Runs locally with Docker Compose.

Out of the MVP: live mode, several players per side, free-text orders, other themes, and separate modules such as air power, NBC and electronic warfare.

## 9. Later modules

These are deliberately out of the core and will be added as separate modules:

- Air power and air defence
- Nuclear, biological and chemical (NBC) warfare
- Electronic warfare
- Logistics in depth (supply lines, fuel and ammunition resupply)
- Free-text order interpretation
- Live mode
- Several players per side
- Other themes (Napoleonic, WW2)

## 10. Decisions so far

| Topic | Decision (2026-11-29) |
|---|---|
| Meaning of "open" | Battles anywhere in the world; open source code |
| Licence | GNU AGPL-3.0 |
| Access | Registration with email and password, or Google SSO. Players join a game by invitation. |
| Visibility | Players see their own units only (plus what they spot). Umpires have a unified view of all units. |
| Players per side | One for now. Later, several, each with their own separate picture. |
| Factions | Named by the umpire before the game. Blue and Red for the MVP. |
| Modes | Chosen at game start: turn based (umpire advances each turn) or live (real time). Turn based first. |
| Order review | In turn-based mode the umpire reviews and checks all orders before the engine calculates the turn |
| Results review | The umpire checks the calculated results before players are sent their reports |
| Turn cycle | Situation update (time, weather, intelligence, unit reports), plan, submit, umpire review with clarifying questions and resubmission, process, repeat |
| Turn length | One hour of game time per turn |
| Inspiration | British Army wargaming, 1956 (Alex holds a paper copy only) |
| Umpiring | Engine calculates the details; umpire steps in as required to change them |
| Orders | Fixed per-unit orders for now (March, Attack, Defend, each with a location). Free-text orders later. |
| Theme | Cold War first, other themes later |
| Command | Each player gets a divisional-sized Command, built pre-game by the umpire |
| Unit size | Battalions for main line units, down to platoons for specialist units |
| Air, NBC and similar | Separate modules later; focus on core mechanics now |
| Stack | .NET backend, PostgreSQL with PostGIS, Azure in production, Docker Compose locally |

## 11. Open questions for Alex

1. **Q1. The 1956 source.** Alex has a paper copy only. Photos of the movement rates, fire and casualty tables, and umpiring procedure pages would let us build the Cold War theme pack from the source rather than from guesses.
2. **Q2. Simultaneous orders.** In turn-based mode, do both players write orders for the same hour at the same time, without seeing each other's? (Assumed yes.)
3. **Q3. Live mode clock.** In live mode, should game time run at real speed, or can the umpire speed it up?
4. **Q4. Front end.** Any preference for the browser client: Blazor (stays in .NET), or a JavaScript framework such as React?
