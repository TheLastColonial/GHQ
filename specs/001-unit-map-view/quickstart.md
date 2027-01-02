# Quickstart: Unit Map View

**Feature**: `001-unit-map-view` | **Plan**: [plan.md](./plan.md)

This guide shows how to run the feature locally and check that it meets the spec. For the API shape, see [contracts/game-views.openapi.yaml](./contracts/game-views.openapi.yaml). For the entities and projection rules, see [data-model.md](./data-model.md).

## Prerequisites

- .NET SDK 10.0.x (`dotnet --list-sdks`)
- Node.js 22 LTS or later (`node --version`)
- Docker Desktop, for local Grafana and the container check. It is optional for development.
- The Playwright browsers, for the end-to-end tests: `npx playwright install chromium`, run once in `web/`

## 1. Start the telemetry stack (optional)

```powershell
docker compose -f deploy/local/compose.yaml up -d
```

Grafana is at http://localhost:3000. Traces are in Tempo, logs in Loki and metrics in Prometheus.

## 2. Run the API

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"   # omit if Grafana is not running
dotnet run --project server/src/Ghq.Api
```

**Expected**:
- The log shows that the scenario `london-demo` loaded.
- http://localhost:5080/health returns `200`.
- http://localhost:5080/api/games returns `london-demo`, with participants `ld-umpire` (umpire), `ld-blufor-cmd` (player, BLUFOR) and `ld-redfor-cmd` (player, REDFOR).
- `/api/views/ld-umpire` returns every unit.
- `/api/views/ld-blufor-cmd` returns only BLUFOR units.
- `/api/views/NOT_VALID!` returns `400` as ProblemDetails.
- `/api/views/nobody` returns `404`.
- Any `/api` request with the header `X-Api-Version: 99` returns `400` as ProblemDetails.

## 3. Run the web app

```powershell
cd web
npm install
npm run dev
```

Open http://localhost:5173.

## 4. Manual checks against the spec

| # | Do | Expect | Spec |
|---|----|--------|------|
| 1 | Open the page | A loading state, then a map fitted to London; label "Unified view"; blue rectangles for BLUFOR, red diamonds for REDFOR, distinct icons for infantry, armour, engineers and headquarters | US1 1–3, 5, FR-001, FR-015 |
| 2 | Pan and zoom | Pins stay on their positions | US1 4 |
| 3 | Select "1st Battalion" | Right panel shows name, 620 / 800, parent "3rd Brigade", Infantry, "March to Shooters Hill" and its issue time in UTC; pin outlined | US2 1, FR-010, FR-011 |
| 4 | Select a REDFOR unit | Full details are shown | US2 2 |
| 5 | Select the top-level headquarters, then a unit with no orders | Parent unit reads "None"; most recent order reads "No orders" | US2 5–6 |
| 6 | Look for order controls | There are no order buttons anywhere | US2 7, FR-014 |
| 7 | Open the view switcher | It lists "Unified view", "BLUFOR commander" and "REDFOR commander", in that order, taken from the game's participants | FR-006 |
| 8 | Pan and zoom, then switch to "BLUFOR commander" | Label names that player; all BLUFOR units and no REDFOR units; the map keeps its position and zoom | US3 1, 3, 7 |
| 9 | Select a BLUFOR unit in that view | Full details are shown | US3 5 |
| 10 | With a BLUFOR unit selected in the unified view, switch to "BLUFOR commander" | Selection is cleared, even though the unit is also in that view | US3 8 |
| 11 | Switch to "REDFOR commander", then back to unified | Only REDFOR units are shown, then both sides again, each within 1 second | US3 2, 6, SC-004 |
| 12 | Select each pair of overlapping units | The pins spread out and both can be selected | Edge cases |
| 13 | Stop the API and reload | Error message with a Retry button, not an empty map | FR-015 |
| 14 | Block `tile.openstreetmap.org` in the browser's dev tools and reload | "Map unavailable" notice; units can still be selected | FR-016 |

US3 scenario 4 (two players on one side) is covered by automated tests that use a test-only scenario.

## 5. Automated checks

```powershell
dotnet test server                 # domain and API tests, including the hidden-information tests (SC-005)
cd web; npm run typecheck; npm run lint; npm test   # Vitest Browser Mode
cd web; npm run test:e2e           # Playwright, starts the API and the web app
```

Every command must pass. The same commands run in `.github/workflows/ci.yml`.

## 6. Container check

```powershell
docker build -t ghq:local .
docker run --rm -p 8080:8080 ghq:local
```

Open http://localhost:8080. The page and the API are served together, and checks 1–11 above behave the same. To run a released image instead: `docker compose -f deploy/local/compose.yaml --profile app up`.

## 7. Release check (after merging to `main`)

- The **Release** workflow succeeds.
- The repository's Releases page shows `v0.1.<run>.<attempt>`, with release notes, `ghq-0.1.<run>.<attempt>.zip` and the OpenAPI file attached.
- The repository's Packages page shows `ghq`, tagged `0.1.<run>.<attempt>`, `sha-<short>` and `latest`.

## 8. Telemetry check (optional)

With Grafana running, load the page and switch views a few times. In Grafana's Explore view:
- Tempo shows `GET /api/views/{participantId}` traces.
- Loki shows request logs with the participant id.

Logs may contain game details, because only umpires and administrators can read them (research R8).
