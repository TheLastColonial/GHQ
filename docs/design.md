# GHQ: Core Game Design

> **Status:** second draft, 2026-11-29. Revised after Alex's first answers.
> Anything tagged **[GUESS]** is still an assumption and needs a decision from Alex.
> Open questions are collected at the end.

## 1. Vision

GHQ (General Headquarters) is an open source, online wargame in the tradition of the Prussian *Kriegsspiel*. Battles can be fought **anywhere in the world** on real geographic data. Each player commands a force, issues orders as a commander would, and sees only what their own troops could plausibly see or report. The umpire holds the true picture, resolves what happens, and tells each side only what it would know.

The experience we are aiming for is the uncertainty of command: reports that arrive late or are wrong, enemy positions that are guesses, and terrain that matters because it is the real terrain of a real place.

### What "open" means

- **Open world:** any location on Earth can become a battlefield.
- **Open source:** the code is published publicly. **[GUESS]** Licence to be chosen (see Q1).
- Games themselves are **private and invite-only** (section 2).

### Design pillars

1. **Hidden information is the game.** The server is authoritative and never sends a client anything its side should not know.
2. **Command, not control.** Players command a division through its units. Orders are given per unit for now, with written orders interpreted by the umpire as the long-term goal.
3. **Real ground, anywhere.** Terrain (height, woods, rivers, roads, built-up areas) comes from global open data and drives movement, sight and combat.
4. **Themes are data.** The first theme is the Cold War. Napoleonic, WW2 and others follow later. Unit types, weapons, combat tables and doctrine live in theme packs, not in engine code.
5. **Fair, explainable umpiring.** Every adjudication can be traced back to rules and dice, and the human umpire can always override.

## 2. Accounts, roles and game setup

### 2.1 Accounts

- Users register with **email and password**, or sign in with **Google** (OpenID Connect).
- Email addresses are verified before a user can join games.
- **[GUESS]** Other SSO providers (Microsoft, GitHub, Apple) can be added later with the same mechanism.

### 2.2 Roles within a game

| Role | Who | Can do |
|---|---|---|
| **Umpire** | The user who creates the game. **[GUESS]** Co-umpires can be invited. | Choose the map area and theme, build Commands, set rules and turn deadlines, invite players, see everything, override any outcome |
| **Player** | Invited users | Command one assigned Command, see only their side's view |
| **Observer** | **[GUESS]** Optional invitees | Watch the god view after the game ends, or live with a delay if the umpire allows |

### 2.3 Game lifecycle

1. **Create.** The umpire creates a game, picks a theme (Cold War for now), and draws the map area anywhere in the world.
2. **Prepare terrain.** The server builds the terrain package for that area (section 6.2).
3. **Build Commands.** The umpire builds each **Command**, a divisional-sized group, from the theme's unit catalogue: picks units, sets their strength, quality and starting positions, and assigns them to a side. **[GUESS]** The umpire can also save Commands as templates to reuse, and theme packs ship with sample orders of battle (for example a Soviet motor rifle division, a US armored division).
4. **Brief.** The umpire writes a briefing per side: mission, known enemy information, boundaries, time limits.
5. **Invite.** The umpire invites players by email or by username, and allocates each player to a Command. An invite link works for people who do not have an account yet: they register first.
6. **Play.** Turns run (section 4) until the end time or the umpire ends the game.
7. **Review.** Everyone can replay the game in full god view.

## 3. Umpire and hidden information

### 3.1 The umpire's job

In classic Kriegsspiel the umpire does four things. In GHQ, the setup and judgement work stays with the human umpire, and the mechanical work is automated:

| Umpire task | GHQ approach |
|---|---|
| Set up the scenario | Human umpire (section 2.3) |
| Interpret orders | **Now:** fixed, structured orders per unit (section 5). **Later:** free-text orders interpreted by the engine, shown back to the player for confirmation before submission. |
| Move units and resolve contacts | Deterministic rules engine on the server |
| Resolve combat | Table-and-dice resolution from the theme pack, with seeded randomness so a game can be replayed and audited |
| Decide what each side learns | Per-side visibility model (3.2) and reporting model (3.3) |
| Handle the unexpected | Human umpire can edit outcomes, move units, inject events (weather change, air strike, reinforcements, a false report) |

**[GUESS]** The umpire is not required to approve each turn. Turns resolve automatically, and the umpire steps in only when they choose to. A setting could make every turn wait for umpire approval.

### 3.2 Visibility

- The server keeps **ground truth**: every unit's exact position, strength, readiness, ammunition, posture and orders.
- Each side gets a **side view** derived from it every tick:
  - **Spotted:** an enemy unit is within line of sight (LOS) and detection range of one of your units or sensors. LOS uses the elevation model plus blocking terrain such as woods and buildings (section 6). Detection depends on the observer's sensors (eyes, binoculars, thermal sights, ground radar), the target's size, movement, posture and cover, and light and weather.
  - **Identification is fuzzy.** A spotted unit is reported as "company-sized armour column", not "2nd Tank Battalion, 31 T-72s". Precision improves with distance, time observed, and dedicated reconnaissance units.
  - **Last known.** When contact is lost, the unit stays on the map as a marker with the time it was last seen, and fades over time.
- Only the side view is sent to the client. Hidden data never leaves the server, so a modified client cannot cheat by reading it. This matters more because the client code is open source.

### 3.3 Reports and communications (Cold War)

In the Cold War theme, units talk by **radio**, so messages are fast, but not instant or reliable:

- **Reporting delay.** A spotting report goes up the chain (company, battalion, division HQ) and takes **[GUESS]** a few minutes per level to be processed. The player's map shows what division HQ believes, not ground truth.
- **Order delay.** Orders take time to be planned and passed down. **[GUESS]** A battalion needs some minutes of preparation before it acts on a new order, more for a complex change such as switching from march to attack.
- **Electronic warfare.** **[GUESS]** Later feature: jamming can delay or block messages, and units that transmit a lot can be located by enemy direction finding.
- **Errors.** **[GUESS]** Reports can carry errors in strength and position, larger for hasty reports.
- **HQ units are real units.** Division and brigade/regiment HQs are on the map, can be attacked, and losing one disrupts communications.

The Napoleonic theme would later swap this model for messengers on horseback carrying written orders along real routes. The engine supports both because communications is part of the theme pack.

### 3.4 Determinism and replay

- All randomness comes from a per-game seed, and every order and umpire intervention is logged with its game time and real time.
- A finished game can be replayed in full god view for after-action review.

## 4. Turn structure

### 4.1 Options considered

| Model | How it plays | For | Against |
|---|---|---|---|
| **IGOUGO** (alternating turns) | Side A moves, then side B | Simple | Breaks hidden information and simultaneity |
| **WEGO** (simultaneous orders, fixed turns) | Both sides submit orders, then the engine resolves a fixed slice of game time | Matches original Kriegsspiel, fair, works asynchronously | Waiting on the slowest player |
| **Real time** | Game clock runs continuously | Most immersive | Needs everyone online at once, rewards fast clicking |

### 4.2 Proposal

**WEGO with continuous resolution inside each turn.**

- Each turn covers a fixed span of game time. All players submit orders, and the turn resolves when everyone has submitted or the deadline passes. Units with no new orders carry on with their current ones.
- Inside the turn the engine simulates in small ticks (**[GUESS]** 30 seconds of game time), so movement, spotting and contact happen continuously.
- **Two pacing modes**, chosen by the umpire:
  - *Live:* everyone online together, short deadlines (minutes).
  - *Async:* deadlines of hours or days, with email notifications when a turn resolves. **[GUESS]** Async is the main mode.
- Order and reporting delays (3.3) carry across turn boundaries.

## 5. Scale, units and orders

### 5.1 Cold War scale

| Setting | Proposed default | Notes |
|---|---|---|
| Theme | Cold War, roughly 1965 to 1990 | **[GUESS]** NATO versus Warsaw Pact, with fictional or real units at the umpire's choice |
| Player's Command | A division, built by the umpire | Confirmed |
| Main units | Battalions (tank, mechanised infantry, artillery) | Confirmed |
| Smallest units | Platoons, for specialist units only | Confirmed. Examples: recon, anti-tank guided missile teams, air defence, engineers, forward observers |
| Game time per turn | **[GUESS]** 30 minutes | Cold War units move fast (a mechanised battalion can road-march 20 km or more in an hour). 30 minutes keeps contact meaningful without hundreds of turns. Could be 15 minutes in live mode. |
| Play area | **[GUESS]** 30 × 30 km to 60 × 60 km | A division frontage is roughly 10 to 30 km, and depth matters for artillery and reserves |
| Typical game length | **[GUESS]** 12 to 48 hours of game time (24 to 96 turns) | |

Units are tracked as **points with a facing, frontage and posture**, not as hexes. Movement follows roads and terrain costs on the real map.

### 5.2 Unit state

- Identity, parent formation (Command, brigade or regiment, battalion), type from the theme pack
- Strength: vehicles, guns and personnel, with casualties
- Morale, fatigue, and readiness
- Ammunition and fuel
- Posture (for example: moving, hasty defence, prepared defence, assaulting)
- Current order, and orders still in transit

### 5.3 Orders (first version)

Orders are fixed and given **per unit**. Each order targets a location on the map:

| Order | Parameters | Behaviour |
|---|---|---|
| **March** | Destination, **[GUESS]** route preference (fastest road, covered route) | Move to the location, road column by default. Stops and reports if it makes contact. |
| **Attack** | Objective location | Move to and assault the objective, engaging enemies on the way |
| **Defend** | Position, **[GUESS]** facing | Move to the position if needed and dig in. Defence improves with time in position. |

**[GUESS]** Likely additions soon after: *Withdraw* (to a location), *Recon* (scout an area), and *Fire mission* for artillery (target a location). Without a fire mission order, artillery could only support automatically.

Free-text orders addressed to brigades or the whole division are the long-term goal. The engine will turn them into these same per-unit orders, so the fixed orders are the foundation either way.

## 6. Maps: anywhere in the world

### 6.1 Data sources

All data has global coverage, which is what makes "anywhere in the world" possible:

| Layer | Source | Use |
|---|---|---|
| Roads, tracks, railways, rivers, woods, buildings, land use, bridges | **OpenStreetMap** (ODbL licence) | Movement costs, cover, LOS blocking, crossings |
| Elevation | **Copernicus DEM GLO-30** (30 m, global), with SRTM as a fallback | LOS, slope effects, observation points |
| Base map display | OSM-derived vector tiles, rendered in the browser with **MapLibre GL** | What players see |

OSM requires attribution and share-alike on derived data. Copernicus DEM requires attribution. Both are compatible with an open source, free game.

**Coverage varies.** OSM is very detailed in Europe and North America but thin in some regions. **[GUESS]** The terrain builder fills gaps from global land cover data (for example ESA WorldCover, 10 m) and warns the umpire when an area has poor OSM coverage.

### 6.2 Terrain package pipeline

When an umpire picks an area, the server builds a **terrain package** for it:

1. Take the bounding box drawn by the umpire.
2. Fetch OSM features (for example from a regional extract or Overpass) and the DEM tiles covering it.
3. Rasterise into a terrain grid (**[GUESS]** 50 m cells for Cold War scale) with, per cell: height, terrain class, movement cost by mobility type (tracked, wheeled, foot), cover value, and LOS obstruction height.
4. Keep the vector features (roads, rivers, bridges) for road movement and for display.
5. Store the package with the game, so it stays reproducible even when OSM changes.

**[GUESS]** Building a package for a 60 × 60 km area should take minutes, not hours. Popular areas can be cached and shared between games.

### 6.3 Present-day maps for past themes

OSM shows the world as it is today. For the Cold War theme this is mostly acceptable, though recent features (new motorways, wind farms, modern suburbs) are anachronistic. **[GUESS]** The umpire can apply a theme filter that removes or downgrades features tagged as recent, and can make manual edits (add a bridge, remove a road). Historical themes such as Napoleonic will need much stronger filtering later.

### 6.4 Display

- A map styled like a military map, with contours generated from the DEM.
- Units shown with **NATO APP-6 style symbols** in the Cold War theme. **[GUESS]** Rendered with an open source symbol library such as milsymbol.
- Own units shown where HQ believes they are. Enemy units shown as spotted or last-known markers.
- Players can draw their own plans on their map (phase lines, arrows, notes). These are private to their side.

## 7. Architecture sketch

**[GUESS]** The repo's Visual Studio `.gitignore` suggests a C#/.NET stack, which is sketched below. Note that a separate fog of war prototype was built in TypeScript on Node, because .NET could not be installed in the cloud sandbox. The stack choice is still open (Q8), and the components below translate directly to Node (for example `ws` instead of SignalR, Passport or Auth.js instead of ASP.NET Core Identity).

- **Server:** ASP.NET Core. Game state, rules engine, visibility, accounts.
- **Auth:** ASP.NET Core Identity for email and password, plus Google sign-in through OpenID Connect.
- **Realtime:** SignalR for live mode and turn notifications. Email for async notifications and invites.
- **Client:** browser app with MapLibre GL for the map (front-end framework to be decided).
- **Storage:** PostgreSQL with PostGIS for users, games, terrain packages and order logs.
- **Terrain builder:** background worker using GDAL to build terrain packages.
- **Theme packs:** data files (for example JSON or YAML) for unit types, weapons, combat tables and communications rules.

## 8. MVP scope

- Accounts: email and password, and Google sign-in.
- Umpire creates a game anywhere in the world, builds two Commands from a small Cold War catalogue, and invites two players.
- Terrain package built automatically for the chosen area.
- Per-unit orders: March, Attack, Defend.
- WEGO turns in async mode, with deadlines and email notifications.
- LOS spotting, fuzzy identification, last-known markers, reporting delay.
- Simple dice-based combat and morale.
- Umpire god view with the ability to move units and change outcomes.
- Full replay at the end.

Out of the MVP: free-text orders, other themes, electronic warfare, air power beyond simple umpire-injected events, more than two sides, AI opponents.

## 9. Decisions so far

| Topic | Decision (2026-11-29) |
|---|---|
| Meaning of "open" | Battles anywhere in the world; open source code |
| Access | Registration with email and password, or Google SSO. Players join a game by invitation. |
| Orders | Fixed per-unit orders for now (March, Attack, Defend, each with a location). Free-text orders later. |
| Theme | Cold War first, other themes (Napoleonic, WW2) later as separate theme packs |
| Command | Each player gets a divisional-sized Command, built pre-game by the umpire |
| Unit size | Battalions for main line units, down to platoons for specialist units |

## 10. Open questions for Alex

1. **Q1. Licence.** Which open source licence? MIT is the most permissive. AGPL-3.0 makes anyone who runs a modified public server share their changes, which suits a hosted game.
2. **Q2. Players per side.** One player per side, or several players per side, each with their own division under a shared corps commander? The design supports both, but it changes the chain of command and what each player sees.
3. **Q3. Pacing.** Is async play with turn deadlines the main mode, with live sessions as an option?
4. **Q4. Turn length.** Is 30 minutes of game time per turn about right for Cold War divisional play?
5. **Q5. Umpire involvement.** Should turns resolve automatically, with the umpire stepping in when they want, or should the umpire approve each turn?
6. **Q6. Factions.** Real NATO and Warsaw Pact orders of battle, fictional ones, or both?
7. **Q7. Air and nuclear/chemical.** Should air support and NBC be in scope for the Cold War theme, and if so, as umpire-injected events or as orders players can give?
8. **Q8. Stack.** Is .NET the intended backend, as the `.gitignore` suggests, or TypeScript on Node, as used in the fog of war prototype?
