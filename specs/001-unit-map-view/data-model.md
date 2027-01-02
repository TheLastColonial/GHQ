# Data Model: Unit Map View

**Feature**: `001-unit-map-view` | **Date**: 2026-12-14 | **Spec**: [spec.md](./spec.md)

This model has three layers:
- **Domain**: the true game state. It lives on the server in `Ghq.Domain`.
- **Scenario**: the file the domain is loaded from.
- **Projections**: the views sent to the browser.

The names follow the spec's Key Entities and will be recorded in `docs/domain/glossary.md`. All domain types are immutable.

## Value types

| Type | Values or fields | Rules |
|------|------------------|-------|
| `Side` | `Blufor` \| `Redfor` | Closed set. |
| `UnitType` | `Infantry` \| `Armour` \| `Engineers` \| `Headquarters` \| `Unknown` | `Unknown` is used when a scenario gives no type (spec edge case). |
| `OrderKind` | `Attack` \| `March` \| `Defend` | Closed set. |
| `ParticipantRole` | `Umpire` \| `Player` | `Observer` is added in a later feature. |
| `Position` | `latitude`, `longitude` (decimal degrees, WGS 84) | Latitude −90..90, longitude −180..180. |
| `AreaOfOperations` | `southWest: Position`, `northEast: Position` | South-west corner is south and west of north-east corner. |
| `Strength` | `current: int`, `full: int` | `full` > 0; 0 ≤ `current` ≤ `full`. |

## Identifiers

`GameId`, `ParticipantId` and `UnitId` are distinct strongly typed ids, so one kind can't be used where another is expected.
- In a scenario file they are lowercase slugs (`^[a-z0-9-]{1,64}$`).
- `ParticipantId` MUST be unique across all loaded games, because the API addresses views without naming the game (see the contract).

## Domain entities (true state)

### Game

| Field | Type | Rules |
|-------|------|-------|
| `id` | `GameId` | Unique. |
| `name` | string | Non-empty. |
| `areaOfOperations` | `AreaOfOperations` | From the scenario. The umpire will define it in a later feature. |
| `units` | list of `Unit` | Ids unique within the game. |
| `participants` | list of `Participant` | Exactly one umpire. At least one player. |

### Participant

| Field | Type | Rules |
|-------|------|-------|
| `id` | `ParticipantId` | Globally unique. |
| `name` | string | Non-empty, for example "BLUFOR commander". |
| `role` | `ParticipantRole` | |
| `side` | `Side?` | Required for a player; absent for the umpire. |

### Unit

| Field | Type | Rules |
|-------|------|-------|
| `id` | `UnitId` | Unique within the game. |
| `name` | string | Non-empty. |
| `side` | `Side` | |
| `type` | `UnitType` | |
| `position` | `Position` | The true position. Inside the area of operations. |
| `strength` | `Strength` | |
| `parentUnitId` | `UnitId?` | If set, refers to a unit of the **same side**. No cycles in the chain of command. |
| `orders` | list of `Order` | May be empty. Read-only in this feature. |

The **most recent order** is the order with the latest `issuedAt`, or none if the unit has no orders.

### Order

| Field | Type | Rules |
|-------|------|-------|
| `kind` | `OrderKind` | |
| `location` | `Position` | The target (Attack), destination (March) or position held (Defend). Inside the area of operations. |
| `locationName` | string? | An optional place name, for example "Shooters Hill". |
| `issuedAt` | timestamp (UTC) | No two orders of one unit share an `issuedAt`. |

### Deferred: contacts and unit size

A player's knowledge of enemy units (contacts) is not modelled until the Fog of War feature. It will be stored as the player's own belief, never as a copy of the true unit with fields removed, and will hold no size, strength or other details. Units also have no size (echelon) yet.

## Projections (what is sent to the browser)

There is one pure function: `ParticipantView.For(game, participantId)`.
- For the **umpire**, it returns the unified view.
- For a **player**, it returns that player's view.

The request names whose view to return, not which kind. That keeps the API's routes the same when observers, or players who command only some units, are added.

### GameSummary (the list used to pick a view)

| Field | Type | Notes |
|-------|------|-------|
| `id` | `GameId` | |
| `name` | string | |
| `participants` | list of `{ id, name, role, side? }` | Lets the page build the view switcher (FR-006). It contains no units. |

### ParticipantView

| Field | Type | Notes |
|-------|------|-------|
| `gameId` | `GameId` | |
| `gameName` | string | |
| `participant` | `{ id, name, role, side? }` | Whose view this is (FR-009). |
| `areaOfOperations` | `AreaOfOperations` | |
| `units` | list of `UnitDetail` | Umpire: every unit. Player: only their side's units. |

### UnitDetail

Shown in full in the details panel (FR-011).

| Field | Type | Source |
|-------|------|--------|
| `id` | `UnitId` | `Unit.id` |
| `name` | string | `Unit.name` |
| `side` | `Side` | `Unit.side` |
| `type` | `UnitType` | `Unit.type` |
| `position` | `Position` | `Unit.position` (true position) |
| `strength` | `Strength` | `Unit.strength` |
| `parentUnit` | `{ id, name }` or null | Resolved from `parentUnitId`. Null shows as "None". |
| `mostRecentOrder` | `{ kind, location, locationName?, issuedAt }` or null | Null shows as "No orders". |

The response has no field for enemy units in a player's view. Each player view holds only units of that player's side, which is the guarantee behind FR-007 and SC-005.

## Projection rules (to be proven by tests)

1. The umpire's view has exactly `game.units`, each with its true position.
2. A player's view has exactly the units on that player's side.
3. A serialised player view contains no id, name or position of any enemy unit.
4. Two players on the same side get the same units.
5. The function is deterministic: the same game and participant always give the same view, in a stable order (units by id).
6. An unknown participant id gives "not found". It never gives another participant's view. Once sign-in exists, an id the caller may not see must give the same "not found" response, so it can't reveal that the id exists.

## Scenario file

The scenario file is checked at start-up, because it is a trust boundary. Its JSON shape mirrors the domain entities above (`game`, `units[]` with `orders[]`, and `participants[]`). Loading fails, and the API does not start, if any of these hold:
- The JSON doesn't match the schema.
- An enum value is unknown.
- The area of operations is invalid, or a position is outside it.
- A `parentUnitId` points to a missing unit or a unit of the other side, or there is a cycle in the chain of command.
- The game has no umpire or more than one.
- There is no player, or a player has no side.
- An id is duplicated.

The demo scenario (`london-demo`) is set in London. Its area of operations runs from 51.28, −0.51 (south-west) to 51.69, 0.33 (north-east). It has:
- One umpire, a BLUFOR commander and a REDFOR commander.
- At least one unit of each type for each side.
- One unit with no orders, and one top-level headquarters.
- Two units of one side close together, and two units of opposite sides close together.
- One order whose location has no name.

The tests also use a second, test-only scenario with **two BLUFOR players** (spec US3 scenario 4).

## State transitions

None in this feature. Game state is read-only after loading.
