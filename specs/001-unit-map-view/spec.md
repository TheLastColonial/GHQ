# Feature Specification: Unit Map View

**Feature Branch**: `001-unit-map-view`

**Created**: 2026-12-14

**Status**: Draft

**Input**: User description: "Create the initial webpage that shows the game state on a free OpenStreetMap map. It has the units with NATO symbols as pins matching their type (infantry, armour, engineers, hq) and side (blufor, redfor) and is in the correct colour (blue vs red). A user should be able to select the pin and receive more information on the right side including name, strength, parent unit, unit type, most recent order. Also buttons to interact with the unit, ie give attack, march or defensive orders to the unit."

## Clarifications

### Session 2026-12-14

- Q: Should signing in, with roles enforced by the server, be part of this feature or a later one? → A: A later feature. This feature delivers only the umpire's view. Player views, observers, sign-in and access control (Keycloak and/or a free Azure identity service) come in later features.
- Q: Should the umpire's switch between the BLUFOR and REDFOR views stay in this feature, or should it show only the unified view? → A: Keep it. The umpire can switch between the unified, BLUFOR and REDFOR views. Each side's beliefs about the enemy (its contacts) come from the scenario.
- Q (during planning): Should views be per side or per player? → A: Per player. Each player holds their own contacts, so the umpire switches between the unified view and each player's view. The demo scenario has one player per side.
- Q (requirements review): If a unit is selected and the umpire switches to a view that also shows it (or a contact for it), does the selection stay? → A: No. Switching views always clears the selection, because the context has changed.
- Q (requirements review): One game or many? → A: The design supports many games; the first implementation focuses on one.
- Q (requirements review): May server logs contain hidden game details? → A: Yes. Only umpires and administrators can read server logs.
- Q (requirements review): What happens when a release fails partway? → A: The workflow fails and the maintainer fixes it. No automatic rollback.
- Q: With the umpire as the only user, who uses the order buttons? → A: Nobody in this feature. Umpires do not give orders. Later, players will issue orders and umpires will be able to change them in transmission to simulate miscommunication. In this feature, orders come from the scenario and the details panel only shows each unit's most recent order. There are no order buttons.

### Session 2026-12-30 (requirements review)

These answers replace earlier ones where they differ.

- Q: What do players know about enemy units? → A: Nothing in this feature. A player's view shows only their own side's units, and no contacts come from the scenario. A later Fog of War feature lets a player see an enemy unit when a friendly unit sees it. The player will then know its type, but never its size, strength or other details.
- Q: May everyone see the participant list? → A: The only user is assumed to be the umpire, who can see all sides. Filtering by side comes later, with players.
- Q: Who defines the area of operations, and where is it? → A: The umpire will define it for the players in a later feature. For now it comes from the scenario and is London.
- Q: Does the map move when the view is switched? → A: No. Only the units displayed change; pan and zoom stay the same.
- Q: Could overlapping units of one side merge into a combined symbol of the right size, with a combat indicator where enemies overlap? → A: Not in this feature, because units have no size (echelon) yet. Overlapping pins spread out when selected. Combined symbols and combat indicators are left for a later feature.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Umpire sees the whole game on the map (Priority: P1)

The umpire opens the game page and sees a map of the area of operations in the unified view: every unit of both sides, each shown as a pin at its true position. Each pin carries the NATO military symbol for that unit. Its frame and colour show its side: BLUFOR units are blue with a rectangular frame, and REDFOR units are red with a diamond frame. Its icon shows the unit type: infantry, armour, engineers or headquarters.

**Why this priority**: The map is the umpire's whole picture of the game. Nothing else in this feature works without it.

**Independent Test**: Load a scenario with a known set of units and check that every unit appears at its true position with the right symbol and colour.

**Acceptance Scenarios**:

1. **Given** a scenario with a BLUFOR infantry unit at a known position, **When** the umpire opens the game page, **Then** a blue infantry symbol with a rectangular frame is shown at that position.
2. **Given** a scenario with a REDFOR armour unit at a known position, **When** the umpire opens the game page, **Then** a red armour symbol with a diamond frame is shown at that position.
3. **Given** a scenario with units of each type (infantry, armour, engineers, headquarters) on both sides, **When** the umpire opens the game page, **Then** every unit is shown with the symbol for its own type and side, and all eight combinations can be told apart.
4. **Given** the game page is open, **When** the umpire pans and zooms the map, **Then** the pins stay at their positions relative to the map.
5. **Given** the game page is open, **Then** the page shows that the unified view is being displayed.

---

### User Story 2 - Umpire inspects a unit (Priority: P2)

The umpire selects a pin. A details panel on the right side of the page shows the unit's name, strength, parent unit, unit type and most recent order. The selected pin is highlighted.

**Why this priority**: The umpire needs unit details to adjudicate, but the map alone already shows the situation.

**Independent Test**: Select a unit with known details and check that each field in the panel matches. Select a different unit and check that the panel updates.

**Acceptance Scenarios**:

1. **Given** the unified view shows a BLUFOR unit "1st Battalion" with strength 620 of 800, parent unit "3rd Brigade", type infantry and most recent order "March to Shooters Hill", **When** the umpire selects its pin, **Then** the details panel shows each of those values.
2. **Given** the unified view, **When** the umpire selects a REDFOR unit, **Then** the panel shows its full details in the same way as for a BLUFOR unit.
3. **Given** a unit is selected, **When** the umpire selects a different pin, **Then** the panel shows the newly selected unit and only that pin is highlighted.
4. **Given** a unit is selected, **When** the umpire clears the selection (selects empty map or closes the panel), **Then** the panel is hidden or shows a prompt to select a unit, and no pin is highlighted.
5. **Given** a unit that has never received an order, **When** the umpire selects it, **Then** the most recent order field shows "No orders".
6. **Given** a unit with no parent unit (a top-level headquarters), **When** the umpire selects it, **Then** the parent unit field shows "None".
7. **Given** any unit is selected, **Then** the panel offers no controls for issuing or changing orders.

---

### User Story 3 - Umpire switches between the unified view and each player's view (Priority: P3)

The umpire can switch between the unified view and the view of each player in the game. The unified view is the true state of the game. In this feature a player's view shows all of their own side's units and no enemy units, because nothing can be seen until the Fog of War feature exists. The demo scenario has one player per side, a BLUFOR commander and a REDFOR commander. A game can have more players per side.

**Why this priority**: Seeing the game from each player's side is central to umpiring a kriegspiel, but it builds on the map (P1) and details panel (P2).

**Independent Test**: Load a scenario with units on both sides. Switch to each player's view and check that it shows exactly that player's side's units and nothing about the enemy.

**Acceptance Scenarios**:

1. **Given** the umpire is in the unified view, **When** they switch to the BLUFOR commander's view, **Then** the map shows all BLUFOR units and no REDFOR units, and the page shows whose view is being displayed.
2. **Given** the umpire is in the unified view, **When** they switch to the REDFOR commander's view, **Then** the map shows all REDFOR units and no BLUFOR units.
3. **Given** the umpire is in any player's view, **Then** nothing about any enemy unit is part of that view, including in the data sent to the page.
4. **Given** two players on the same side, **When** the umpire opens the view switcher, **Then** each player is offered as a separate view, and each view shows all of that side's units.
5. **Given** the umpire is in a player's view, **When** they select one of that player's own side's units, **Then** the panel shows its full details.
6. **Given** the umpire is in a player's view, **When** they switch back to the unified view, **Then** every unit of both sides is shown at its true position again.
7. **Given** the umpire has panned and zoomed the map, **When** they switch to any other view, **Then** the map keeps its position and zoom, and only the units displayed change.
8. **Given** the umpire has a unit selected, **When** they switch to any other view, **Then** the selection is cleared and the panel prompts them to select a unit, even if the same unit also appears in the new view.

---

### Edge Cases

- Two or more units at the same or nearly the same position, meaning their symbols overlap on screen at the current zoom: selecting the overlap spreads the pins so that each can be selected. Pins are never replaced by a count or a merged symbol.
- A player whose side has no units: their view shows the map with a message that there are no units in this view, without error.
- A scenario with no units: the map is shown with a message that the game has no units.
- A unit with a missing or unknown type: it is shown with the plain frame for its side and no type icon, and its type is shown as "Unknown".
- Strength at zero: the unit is still shown and its strength reads 0.
- The map background cannot be loaded (for example no network to the map service): the page says the map is unavailable, and units can still be listed and selected.
- The game state cannot be loaded: the page shows an error and offers to retry, rather than showing an empty map that looks like "no units".
- A long unit name or order description: it wraps or is shortened in the panel without breaking the layout.

## Requirements *(mandatory)*

### Functional Requirements

**Map and units**

- **FR-001**: The game page MUST show a map using free OpenStreetMap map data, which the umpire can pan and zoom. When the page opens, the map MUST be fitted to the game's area of operations.
- **FR-002**: The page MUST show each unit in the current view as a pin at its true position.
- **FR-003**: Each pin MUST use the NATO joint military symbol from APP-6D, with the type icon for infantry, armour, engineers or headquarters.
- **FR-004**: BLUFOR units MUST be shown in blue with a rectangular frame, and REDFOR units in red with a diamond frame, in every view.

**Views**

- **FR-005**: The page MUST open in the unified view, which shows every unit of both sides at its true position.
- **FR-006**: The umpire MUST be able to switch, in one action, between the unified view and the view of each player in the game. The list of views offered MUST come from the game's participants, not be fixed to two sides. It MUST list "Unified view" first, then players by participant name, grouped by side with BLUFOR before REDFOR. Switching views MUST NOT change the map's pan or zoom.
- **FR-007**: A player's view MUST contain all of that player's own side's units, and MUST NOT contain any enemy unit or any fact about one.
- **FR-008**: A player's view MUST be produced by the server, so that the same view can later be sent to that player unchanged. The server MUST NOT build it by sending the full game state and hiding parts of it on the page.
- **FR-009**: The page MUST always show which view is being displayed.

**Unit details**

- **FR-010**: Selecting a pin MUST open a details panel on the right side of the page for that unit and highlight the pin. The highlight MUST be a visible outline around the symbol that no other pin has, and MUST NOT change the symbol's side colour, frame or icon.
- **FR-011**: The panel MUST show the unit's name, strength (current against full strength, for example "620 / 800"), parent unit, unit type and most recent order. The most recent order MUST show:
  - its kind and location, as "Attack X", "March to X" or "Defend X". X is the location's name or, if it has none, its latitude and longitude to four decimal places (for example "March to 51.4690, 0.0690").
  - when it was issued, in UTC (for example "14 Dec 2026, 09:30 UTC").
- **FR-012**: Deferred to the Fog of War feature: showing what a player knows about an enemy unit.
- **FR-013**: Only one unit MUST be selected at a time. Selecting another pin MUST replace the selection, and the umpire MUST be able to clear the selection. Switching to any other view MUST clear the selection, because the context has changed.
- **FR-014**: The page MUST NOT offer any control for issuing, changing or cancelling orders. Each unit's orders come from the scenario and are shown read-only.

**Failure handling**

- **FR-015**: While a view is loading, including after a switch, the page MUST show a loading state that differs from the error and "no units" states, and MUST NOT show one view's units under another view's label. If the game state cannot be loaded, the page MUST show an error with a way to retry.
- **FR-016**: If the map background cannot be loaded, the page MUST say so and still let the umpire select units.

**Observability**

- **FR-017**: Every game API request MUST produce a trace, a log entry and a duration measurement. Every failed request MUST be logged with its cause.

### Key Entities

- **Game**: One running game, loaded from a scenario. Has an area of operations (the map region the game takes place in, defined by the scenario for now and by the umpire later), two sides, their units, and its participants.
- **Side**: BLUFOR or REDFOR.
- **Participant**: Someone taking part in a game, as umpire or player (observers come later). Each participant has their own view of the game.
- **Umpire**: The participant who uses this feature. Sees the whole game, switches between views, and does not give orders.
- **Player**: A participant who belongs to one side. Players cannot use the page in this feature; the umpire looks at their views.
- **Unit**: A military formation on the map. Has a name, side, unit type, true position, current strength, full strength, an optional parent unit and its orders.
- **Unit Type**: Infantry, armour, engineers or headquarters. Decides the unit's NATO symbol icon.
- **Order**: An instruction to a unit. Has a kind (Attack, March or Defend), a location (the target, destination or position held) and when it was given. The newest order of a unit is its most recent order. In this feature, orders come only from the scenario.
- **Contact** (later, with Fog of War): What a player knows about an enemy unit that a friendly unit has seen. Not part of this feature.
- **Player View**: What one player sees of the game. In this feature, all of their own side's units in full and nothing else.
- **Unified View**: The true state of the whole game: every unit of both sides, at its true position, with full details.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In a game with 50 units, the map with all pins is shown within 3 seconds of opening the page on a typical home broadband connection (25 Mbps download, 50 ms latency).
- **SC-002**: In a test with 10 people, each shown all eight pins (four types on two sides) without help or the details panel, at least 9 correctly name the side and type of every pin. This is a follow-up check: it does not block merging or completing the feature. Automated tests check that each side and type gets the right symbol.
- **SC-003**: Selecting a pin shows its details panel within 0.5 seconds.
- **SC-004**: Switching between the unified view and any player's view takes one action, and the new view appears within 1 second.
- **SC-005**: Automated tests show that, for every scenario tested, each player's view contains no enemy unit and no fact about one.
- **SC-006**: The feature adds no running cost: the map uses only free map data within its usage policy.

## Assumptions

- Accounts, sign-in, access control, lobbies and game creation are out of scope. A game is set up in advance from a fixed scenario.
- The design supports many games, with unique ids that don't depend on the game. This first implementation loads and shows exactly one game. Choosing between games comes in a later feature. If no game is loaded, the page says so instead of showing an empty map.
- If the scenario is invalid, the server does not start, so the page cannot load the game. Retrying (FR-015) works only once the scenario is fixed and the server is running.
- Server logs and telemetry are available only to umpires and administrators, never to players. They may therefore include game details such as unit names and positions. Anything that can reach a page, including error responses, still follows the visibility rules.
- The only user is assumed to be the umpire, who may see every participant's name, role and side. Filtering by side comes with players. The page has no access control, so this feature has no deployment target: the app runs only on the maintainer's machine until sign-in exists.
- Players using the page themselves, observers, and linking users to participants come in later features. They will use a separate identity service (Keycloak for local sign-in and/or a free Azure identity service), chosen when that feature is planned. The player views built here for the umpire are the same views those players will later see.
- In this feature a player's own units are all units of their side. Limiting a player to the units they command comes in a later feature.
- Issuing orders (by players) and changing orders in transmission (by the umpire, to simulate miscommunication) come in later features, as does the game engine that carries out orders.
- Enemy units cannot be seen in any player's view until the Fog of War feature. Then a player will know an enemy unit's type (or "Unknown") and where it was seen, but never its name, size, strength, parent unit or orders.
- Units have no size (echelon) in this feature. Combined symbols for grouped units and combat indicators need it, and come later.
- Turns, time and the game clock are out of scope.
- The demo scenario's area of operations is London.
- The parent unit is shown by name only. Showing the whole chain of command is out of scope.
- Current desktop versions of Chrome, Edge and Firefox are the target. The page should remain usable on a tablet, but phone layout is out of scope.
- Map tiles are used in line with the OpenStreetMap tile usage policy. If traffic grows beyond that policy, another free source will be needed.
- The maintainer has asked that every pull request is built and tested, and that every merge to `main` publishes a GitHub release and a container image. Research R10 holds the details.
- The domain terms introduced here (Side, Participant, Umpire, Player, Unit, Unit Type, Order, Area of Operations, Player View, Unified View) will be recorded in `docs/domain/`, as the constitution requires.
