# Implementation Plan: Unit Map View

**Branch**: `001-unit-map-view` | **Date**: 2026-12-14 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-unit-map-view/spec.md`

## Summary

The umpire's first view of a GHQ game.
- **Server**: a .NET 10 Web API loads a fixed scenario at start-up and serves one read-only view per participant. The umpire's view is the truth. Each player's view shows only their own side's units; enemy units appear there once Fog of War exists. Views are built by one pure function in a domain library, so hidden information never leaves the server, and the same function will later serve signed-in players.
- **Routes**: flat, and versioned by the `X-Api-Version` header. `GET /api/games` lists games and participants, and `GET /api/views/{participantId}` returns a view.
- **Web app**: React and TypeScript, showing the chosen view on an OpenStreetMap map through Leaflet. It draws each unit as an APP-6 symbol using `milsymbol`, shows unit details in a right-hand panel, and lets the umpire switch between participants' views.
- **Telemetry**: OpenTelemetry sends traces, metrics and logs to Grafana locally, and later to Application Insights.
- **CI**: GitHub Actions builds and tests every pull request. Each merge to `main` publishes a GitHub release and a container image to GHCR. There is no Azure deployment in this feature.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (LTS) for the server; TypeScript 5.x in strict mode for the web app

**Primary Dependencies**:
- Server: ASP.NET Core Minimal APIs, built-in OpenAPI, `Asp.Versioning.Http` (header versioning), OpenTelemetry .NET (hosting, ASP.NET Core and HttpClient instrumentation, OTLP exporter), Azure Monitor OpenTelemetry Distro (used only when configured)
- Web: React 19, Vite, react-leaflet and Leaflet, milsymbol, TanStack Query 5, Zod 4

**Storage**: None in this feature. The scenario JSON is loaded and validated at start-up and held in memory behind the `IGameRepository` port (research R4).

**Testing**:
- Server: xUnit v3, with `WebApplicationFactory` for API tests
- Web: Vitest 4 Browser Mode, `vitest-browser-react`, MSW
- End-to-end: Playwright

**Target Platform**: Desktop browsers (current Chrome, Edge and Firefox). The app ships as one Linux container: the API serves the built web app. In this feature it runs locally only.

**Project Type**: Web application (API and single-page app, shipped as one container)

**Performance Goals**:
- The map is fully drawn within 3 seconds for 50 units (SC-001).
- The details panel opens within 0.5 seconds of selecting a pin (SC-003).
- Switching views takes under 1 second (SC-004).

A view arrives in one response with all its unit details, so selecting a pin needs no further request.

**Constraints**:
- No enemy information in player-view responses (FR-007, FR-008, SC-005).
- No running cost: OpenStreetMap tiles within their usage policy, and GitHub Actions and GHCR free for a public repository. Application Insights is off unless configured, and then limited to the monthly free 5 GB with a daily cap.
- No secrets in the repository; CI uses only `GITHUB_TOKEN`.

**Scale/Scope**: One scenario, about 50 units, three participants, one umpire using the page. Three API routes and a single-page app with three main components: map, details panel and view switcher. Two workflows.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Status | How this plan complies |
|-----------|--------|------------------------|
| I. Hidden Information Integrity | ✅ Pass | Views are built on the server by `ParticipantView.For`. A player's view holds only their own side's units. API tests scan raw player-view JSON for every enemy unit's id, name and position (SC-005). Error responses carry no game data. Server logs may hold game details, because only umpires and administrators can read them (spec Assumptions). With no access control, any participant's view can be read. This is accepted because only the umpire uses the page and nothing is deployed (spec Assumptions); the route is designed so authorisation can be added without changing it (research R12). |
| II. Behaviour-Driven and Test-First | ✅ Pass | Every spec scenario maps to a test named after it: domain and API tests in xUnit, UI tests in Vitest Browser Mode, journeys in Playwright. Tests are written first. Test data comes from builders that use the real domain records and Zod schemas. |
| III. Deterministic Rules Engine | ✅ Pass | The projection is a pure function in `Ghq.Domain`, with no I/O, clock or randomness. Its output order is stable. |
| IV. Typed Boundaries and Immutable Data | ✅ Pass | C#: nullable enabled, warnings as errors, recommended analysers; `sealed record` types, strongly typed ids and immutable collections. TypeScript: `strict`, `noUncheckedIndexedAccess`, and no `any`. Schemas at every trust boundary: the scenario file (server), API responses (Zod in the browser), and the path parameter (pattern check). |
| V. Small Increments and Simplicity | ✅ Pass | No database, authentication or Azure deployment. One container, two workflows, and versioning from a file plus the run number instead of a release tool. |
| VI. Feature Branches and Pull Requests | ✅ Pass | Work is on `001-unit-map-view`. `ci.yml` runs builds, tests, type checks, lint and a container build on every pull request. `release.yml` runs only on merge to `main`. **Maintainer follow-up**: mark the `ci.yml` jobs as required checks in `main`'s branch protection. |
| VII. Living Documentation | ✅ Pass | The pull request adds: `docs/domain/glossary.md`; `docs/domain/visibility.md` with `visibility.puml`; `docs/architecture/c4/context.puml` and `container.puml`; `docs/architecture/sequence/load-view.puml`; and `docs/architecture/deployment/ci-release.puml` for the release pipeline. The spec's terms match the glossary. |
| Technology constraints | ✅ Pass | React with TypeScript, a .NET server, and GitHub Actions for builds, tests and releases. Azure SQL and Azure hosting are not needed yet. |
| Cost | ✅ Pass | OpenStreetMap tiles and Grafana in Docker cost nothing. GitHub Actions and GHCR cost nothing, because the repository is public (research R10). Application Insights is off by default; if enabled later, it needs a daily cap, which the maintainer approves when deploying. |
| Quality gates | ✅ Pass | The spec and plan exist before code. Commits wait for the maintainer's approval. ADRs record the map and symbol libraries (`docs/adr/0001-map-and-symbology.md`) and the participant-keyed view API (`docs/adr/0002-participant-views.md`). |

**Post-design re-check (after the 2026-12-30 requirements review)**: ✅ Still passes. The data model's projection rules 1–6 and the hidden-data tests enforce Principle I. No exceptions are needed, so Complexity Tracking is empty.

## Project Structure

### Documentation (this feature)

```text
specs/001-unit-map-view/
├── plan.md                         # This file
├── research.md                     # Phase 0: decisions R1–R12
├── data-model.md                   # Phase 1: entities, projections, scenario rules
├── quickstart.md                   # Phase 1: run, container and release checks
├── contracts/
│   └── game-views.openapi.yaml     # Phase 1: HTTP contract
├── checklists/                     # requirements.md, review.md
└── tasks.md                        # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
VERSION                              # MAJOR.MINOR, e.g. 0.1
Dockerfile                           # web build → API publish → chiseled runtime
.dockerignore

server/
├── Ghq.slnx
├── Directory.Build.props            # nullable, warnings as errors, analysers
├── Directory.Packages.props         # central package versions
├── src/
│   ├── Ghq.Domain/                  # pure: Game, Participant, Unit, Order, ParticipantView
│   └── Ghq.Api/
│       ├── Program.cs               # composition root, OpenTelemetry, ProblemDetails, health, SPA hosting
│       ├── Games/                   # GET /api/games
│       ├── Views/                   # GET /api/views/{participantId}, response mapping
│       ├── Scenarios/               # IGameRepository, JSON scenario loader and validation
│       └── scenarios/london-demo.json
└── tests/
    ├── Ghq.Domain.Tests/            # projection rules, scenario validation, builders
    └── Ghq.Api.Tests/               # HTTP behaviour, contract shape, hidden-data scans, test scenarios

web/
├── package.json, tsconfig.json, vite.config.ts, vitest.config.ts, playwright.config.ts
├── src/
│   ├── main.tsx, App.tsx
│   ├── game/                        # Zod schemas, API client, useGames and useParticipantView hooks
│   ├── map/                         # GameMap, UnitPin, symbol mapping (side, type → SIDC), overlap spreading
│   ├── units/                       # UnitDetailsPanel
│   └── views/                       # ViewSwitcher (from participants), view label
├── test/                            # factories, MSW handlers, tile stub
└── e2e/                             # Playwright journeys

deploy/local/compose.yaml            # grafana/otel-lgtm, plus an optional "app" profile running the image

.github/workflows/
├── ci.yml                           # PR: server, web, e2e, container build
└── release.yml                      # push to main: ci → version → push image to GHCR → GitHub release

docs/
├── adr/0001-map-and-symbology.md, 0002-participant-views.md
├── domain/glossary.md, visibility.md, visibility.puml
└── architecture/
    ├── c4/context.puml, container.puml
    ├── sequence/load-view.puml
    └── deployment/ci-release.puml
```

**Structure Decision**: The server is split into a pure domain library and an API (adapter) project, so the visibility rules can be tested without HTTP and reused by later features. The web app is organised by feature area (game data, map, unit details, views), not by technical layer. Tests sit beside the code in each area, plus shared factories in `web/test/`. Server tests are in separate test projects, as .NET convention expects. One root `Dockerfile` builds both parts into a single image, so the shipped app is same-origin.

## Phase summary

- **Phase 0, research**: [research.md](./research.md) records 12 decisions (R1–R12). There are no open NEEDS CLARIFICATION items.
- **Phase 1, design**:
  - [data-model.md](./data-model.md): entities, participant-keyed projection and scenario validation.
  - [contracts/game-views.openapi.yaml](./contracts/game-views.openapi.yaml): flat HTTP contract.
  - [quickstart.md](./quickstart.md): run, container and release checks.
- **Suggested delivery order**, one small increment each:
  1. Solution skeleton, `ci.yml` and the `Dockerfile`, so every later step is built, tested and containerised.
  2. `release.yml` and `VERSION`.
  3. Domain projection and its tests.
  4. Scenario loading and validation.
  5. API routes with hidden-data tests.
  6. Web app: map and symbols (US1).
  7. Details panel (US2).
  8. View switcher (US3).
  9. Telemetry and local Grafana.
  10. Documentation and ADRs (written alongside each step, completed here).

  `/speckit-tasks` turns this into tasks.

## Complexity Tracking

No constitution violations to justify.
