# Research: Unit Map View

**Feature**: `001-unit-map-view` | **Date**: 2026-12-14 | **Plan**: [plan.md](./plan.md)

Each decision is listed with the reasoning behind it and the alternatives that were rejected. Versions are the current stable majors at the time of writing. Pin exact versions when the projects are created.

## R1. Server runtime and API style

- **Decision**: ASP.NET Core Minimal APIs on .NET 10 (LTS), using typed results, ProblemDetails (RFC 9457) for errors, a generated OpenAPI document, and health checks.
- **Rationale**: .NET 10 is the current long-term-support release, supported until November 2028. .NET 11 (also installed) is a standard-term release with a shorter support window. Minimal APIs with `TypedResults` give compile-time checked responses and an accurate OpenAPI document with little ceremony. ProblemDetails is the ASP.NET Core standard error shape.
- **Alternatives considered**: MVC controllers (more ceremony for two endpoints; no gain), .NET 11 (shorter support), .NET Aspire for local orchestration (pulls in its own dashboard; the user asked for Grafana, and a Docker Compose file is enough).

## R2. Strict typing in C# (constitution Principle IV)

- **Decision**: In `Directory.Build.props`: `Nullable=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild=true`, and `ImplicitUsings=enable`. Use central package management (`Directory.Packages.props`). Domain types are `sealed record`s with `init`-only properties and `ImmutableArray`/`IReadOnlyList` collections.
- **Rationale**: Nullable reference types with warnings as errors is the strictest practical C# mode. Records give value equality and non-destructive updates (`with`), which satisfies the immutability rule.
- **Alternatives considered**: `AnalysisMode=All` (too noisy to be useful at this size; can be raised later).

## R3. Domain model and visibility projection

- **Decision**: A pure `Ghq.Domain` library holds `Game`, `Participant`, `Unit`, `Order` and one pure function, `ParticipantView.For(game, participantId)`. For the umpire it returns the unified view. For a player it returns full records for their side's units and nothing about the enemy. The API only serialises the result.
- **Rationale**: This keeps the hidden-information rule (Principle I) in one pure, deterministic place (Principle III), and it can be tested exhaustively without HTTP. Keying by participant, not side, allows for players on one side who know different things once Fog of War exists. When players sign in later, the same function serves them unchanged (FR-008).
- **Alternatives considered**: Per-side views (cannot represent two players on one side knowing different things), filtering in the API layer (spreads the rule across adapters), filtering in the browser (forbidden by FR-008 and Principle I).

## R4. Storage for this feature

- **Decision**: No database in this feature. The game is loaded at start-up from a JSON scenario file (`scenarios/london-demo.json`). The file is validated against its schema and domain rules before use, and held in memory behind an `IGameRepository` port. If the file is invalid, the app fails to start, with a clear error.
- **Rationale**: Nothing in this feature changes game state. Orders come from the scenario (spec: Clarifications). Principle V forbids dependencies without a current need. The port lets the Azure SQL adapter named in the constitution be added when orders start changing state.
- **Alternatives considered**: Azure SQL Database now (unused write path, a cost and complexity risk, and migrations with nothing to migrate), SQLite (still unused).

## R5. Web app stack

- **Decision**: React 19, TypeScript strict (`strict`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes`), Vite, TanStack Query 5 for server state, and Zod 4 to validate every API response.
- **Rationale**: React is set by the constitution. An API response is data crossing a trust boundary, so it is parsed with a schema before use, and the TypeScript types are inferred from the schemas. TanStack Query provides loading and error states, retry (FR-015), and caching of each view, so switching back is instant (SC-004).
- **Alternatives considered**: Plain `fetch` with hand-written state (reimplements retry and caching), Redux (no client-side game state to manage).

## R6. Map library and tiles

- **Decision**: Leaflet with `react-leaflet`, using the standard OpenStreetMap raster tiles, with attribution shown. The tile URL and attribution are configuration (`VITE_MAP_TILE_URL`, `VITE_MAP_ATTRIBUTION`), so another free tile source can be swapped in without code changes. Tile load errors are counted, and a "map unavailable" banner is shown (FR-016).
  - **Overlapping pins**: a small pure function finds pins whose symbols overlap on screen at the current zoom, and selecting an overlap spreads them in a ring. No clustering library is used, so every unit's symbol stays on the map.
  - **View switching**: the map stays mounted when the view changes, so pan and zoom are kept and only the pins change (FR-006).
- **Rationale**: Leaflet is the simplest, most widely used free map library for raster OpenStreetMap tiles, and it renders custom HTML/SVG markers directly. Light use by an umpire is within the OpenStreetMap tile usage policy (attribution, no bulk prefetching, browser sends a valid Referer).
- **Alternatives considered**: MapLibre GL with free vector tiles such as OpenFreeMap (better looking, but WebGL makes browser tests heavier, and SVG symbols need more work; a good later upgrade), OpenLayers (larger API than needed), `leaflet.markercluster` (replaces pins with a count when zoomed out, hiding side and type), merging overlapping units into one larger symbol (units have no size yet, and the merged symbol would show a formation that may not exist; to be reconsidered once units have an echelon).

## R7. NATO symbols (APP-6)

- **Decision**: Use the `milsymbol` library (MIT licence) to render APP-6D / MIL-STD-2525D symbols as SVG from a 20-digit symbol identification code (SIDC). A pure function maps `(side, unitType)` to a SIDC: standard identity `3` (friend) for BLUFOR and `6` (hostile) for REDFOR, symbol set `10` (land unit), and these entity codes:

  | Unit type | Entity code | Note | Example SIDC (BLUFOR) |
  |-----------|-------------|------|-----------------------|
  | Infantry | `121100` | | `10031000001211000000` |
  | Armour | `120500` | | `10031000001205000000` |
  | Engineers | `140700` | | `10031000001407000000` |
  | Headquarters | `110000` | HQ indicator digit `2` | `10031002001100000000` |
  | Unknown | `000000` | frame only | `10031000000000000000` |

  The identity follows the unit's side in every view, so BLUFOR is always a blue rectangle and REDFOR always a red diamond (FR-004).
- **Rationale**: `milsymbol` implements the standards faithfully, has no dependencies, and is free. Its default friend and hostile fills are the standard blue and red. A tested mapping function keeps the symbol rules in one place.
- **Alternatives considered**: Hand-drawn SVG icons (easy to get wrong and hard to extend to echelons later), image sprites (fixed size and not composable). Check every SIDC visually once, then lock it with a test of the mapping.

## R8. Observability

- **Decision**: OpenTelemetry .NET SDK (`OpenTelemetry.Extensions.Hosting`, ASP.NET Core and HttpClient instrumentation, runtime metrics) for traces, metrics and logs.
  - **Locally**: send to the `grafana/otel-lgtm` Docker image, which bundles an OpenTelemetry Collector, Grafana, Loki (logs), Tempo (traces) and Prometheus (metrics), through OTLP on port 4317/4318.
  - **On Azure, later**: the Azure Monitor OpenTelemetry Distro (`Azure.Monitor.OpenTelemetry.AspNetCore`) sends the same signals to Application Insights. It is turned on only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set.
  - The OTLP endpoint comes from the standard `OTEL_EXPORTER_OTLP_ENDPOINT` variable.
  - Browser telemetry is out of scope for this feature.
  - Tests check FR-017 with in-memory exporters: a successful and a failed request each produce a trace, a log entry and a duration measurement.
- **Rationale**: One instrumentation codebase serves both destinations, chosen by environment (twelve-factor). On Azure Monitor (Log Analytics pay-as-you-go), the first 5 GB of ingestion per billing account per month is free, every month, which the constitution allows. A **daily cap** must be set on the workspace so it stops ingesting, not billing, when the allowance would be exceeded. That is to be checked and approved by the maintainer when the app is deployed.
- **Alternatives considered**: Serilog with sinks (a second, separate pipeline), the Aspire dashboard (not Grafana), and running the Grafana stack as separate containers (more compose work for no gain locally).
- **Principle I note**: Only umpires and administrators can read server logs and telemetry (spec Assumptions, maintainer decision 2026-12-14). They are not a player-visible channel, so they may contain game details. The line that must not be crossed is the HTTP response. ProblemDetails bodies carry no game data beyond the id the caller sent, and exception details are never returned to the browser.

## R9. Testing approach (Principle II)

- **Decision**:
  - **Domain**: xUnit v3 tests in Given/When/Then form, named after the spec's scenarios, with test-data builders (factory functions) that use the real domain records.
  - **API**: xUnit v3 with `WebApplicationFactory`. HTTP-level tests check status codes, the contract shape, and that player-view responses contain no hidden data (SC-005). The hidden-data check scans the raw JSON for every enemy unit's id, name and position.
  - **Web**: Vitest 4 Browser Mode (Playwright provider) with `vitest-browser-react`. The API is mocked with MSW using fixtures that pass the same Zod schemas.
  - **End-to-end**: a small Playwright suite runs against the real API and web app for the main journeys (open the map, select a unit, switch views).
  - **Map tiles in tests**: tiles are served from a local stub, so tests never contact OpenStreetMap.
- **Rationale**: These follow the project's testing preferences: behaviour tests through public interfaces, Browser Mode for UI, and factories rather than shared mutable setup. A Gherkin runner is not needed. The Given/When/Then scenarios live in the spec, and the test names and structure mirror them one to one.
- **Alternatives considered**: Reqnroll with `.feature` files (adds a step-binding layer for little gain at this size; can be introduced if non-developers start writing scenarios), jsdom for UI tests (Leaflet needs real layout).

## R10. CI, release and container

- **Decision**: Two GitHub Actions workflows, with no Azure deployment.
  - **`ci.yml`** runs on every pull request, on `workflow_call`, and in the merge queue. Its jobs are:
    - server: restore, build (warnings as errors), test
    - web: install, type check, lint, Browser Mode tests, production build
    - end-to-end: Playwright against the built app
    - container: build the image without pushing, to prove the Dockerfile works
  - **`release.yml`** runs on push to `main`, which happens only through merged pull requests. It:
    1. calls `ci.yml`
    2. works out the version inside the release job, and stops if that version is already released
    3. builds and pushes the container image to GitHub Container Registry (GHCR) as `ghcr.io/<owner>/ghq`, tagged with the version and `sha-<short>`, and with `latest` only if the commit is still the newest on `main`
    4. creates a GitHub release `v<version>` with generated release notes, with the published app (`ghq-<version>.zip`) and the OpenAPI contract attached.
  - **Versioning**: versions are `MAJOR.MINOR.RUN.ATTEMPT`, for example `0.1.42.1`.
    - `MAJOR.MINOR` comes from a `VERSION` file in the repository (starting `0.1`). Raising it is a reviewed change, and it is never lowered.
    - `RUN` is `github.run_number` and `ATTEMPT` is `github.run_attempt`. GitHub keeps the run number on a rerun and raises only the attempt, so both are needed for a unique version.
    - The version is worked out in the same job that publishes. Otherwise "Re-run failed jobs" would reuse the version from the earlier attempt.
    - Renaming `release.yml` restarts the run number, so it must come with a higher `MAJOR.MINOR`.
    - Four parts are not strict SemVer, but .NET, container tags and GitHub releases all accept them.
  - **One container**: a multi-stage `Dockerfile`. A Node stage builds the web app; a .NET SDK stage publishes the API with the web build in its `wwwroot`. The runtime stage is `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled`: non-root, no shell, small. The API serves the single-page app (static files, with a fallback to `index.html`), so production is same-origin and needs no CORS. The image includes OCI labels (source, version, revision).
  - **Container configuration**: the image's runtime contract is:

    | Setting | Value |
    |---------|-------|
    | Listening port | `8080` (HTTP) |
    | Health check path | `/health` |
    | `OTEL_EXPORTER_OTLP_ENDPOINT` | Optional. Where telemetry is sent. |
    | `APPLICATIONINSIGHTS_CONNECTION_STRING` | Optional. Turns on Application Insights. |

    The map tile URL and attribution (`VITE_*`) are fixed when the image is built. The image has no shell, so the host checks `/health` over HTTP rather than through a Docker `HEALTHCHECK` command.
  - **Security and repeatability**:
    - Workflows use the built-in `GITHUB_TOKEN`, with least-privilege `permissions:` (`contents: write` and `packages: write` only in the release job). There are no stored secrets.
    - Third-party actions are pinned to commit SHAs.
    - Dependency caches are used for NuGet and npm.
    - `concurrency` stops overlapping releases.
  - **Failure handling**: any failed step fails the release workflow and stops it. Nothing is rolled back automatically; the maintainer sees the failed run and fixes it (maintainer decision 2026-12-14). A rerun has a higher attempt number, so it publishes a new version and never overwrites a partly published one. An image pushed by a failed run, without a matching release, is acceptable.
  - **Image retention**: every image is kept, so every GitHub release keeps a working image.
  - **Branch protection**: the `ci.yml` jobs become required checks on `main`. That is a one-off GitHub setting for the maintainer.
  - **Not done here**: Azure deployment. The spec forbids publishing the unprotected umpire page where players could reach it. A pushed image is not a running page. The intended free targets for the later deployment feature are Azure Container Apps (monthly free grant) or App Service F1, both able to run this image.
- **Rationale**: This meets Principle VI and the maintainer's request for a release and a container on every merge. Every release is reproducible from a tag and an image digest.
- **Cost**: the repository is public (checked 2026-12-30), so GitHub Actions minutes on standard runners and GHCR storage are free. If it becomes private, both count against the account's monthly allowance, and image retention must be reconsidered.
- **Alternatives considered**:
  - semantic-release or GitVersion, which work the version out from commit messages (more tooling and commit-message discipline than a one-developer project needs yet)
  - release-please (creates release pull requests instead of releasing on merge)
  - separate web and API images (two things to deploy for no gain)
  - Docker Hub (needs a separate account and secret)

## R11. Local development

- **Decision**: `deploy/local/compose.yaml` runs `grafana/otel-lgtm`. It has an optional `app` profile that runs the released container image. While developing, the API runs with `dotnet run` on `http://localhost:5080`, and the web app with `npm run dev` on `http://localhost:5173`, proxying `/api` to the API. No CORS is needed either way.
- **Rationale**: A fast inner loop with hot reload on both sides, plus a one-command way to run exactly what CI built.
- **Alternatives considered**: Running everything in compose all the time (slower feedback while developing).

## R12. API resource design

- **Decision**: Three flat routes, with no nesting under games:
  - `GET /api/games`: the loaded games, each with its participants (id, name, role, side). This fills the view switcher.
  - `GET /api/views/{participantId}`: the game as that participant sees it. The umpire gets the unified view; a player gets their own view.
  - `GET /health`
  - **Versioning**: by request header, `X-Api-Version: 1`, using the `Asp.Versioning.Http` package. Paths never contain a version.
    - The web app always sends the header. A request without it gets version 1.
    - An unsupported version gets `400` as ProblemDetails.
    - Responses list the supported versions in `api-supported-versions`.
    - `/health` is not versioned.
- **Rationale**: Each player has their own view, so the view's natural key is the participant. Participant ids are globally unique (data model, Identifiers), so the game id is redundant in the path. The route stays the same when observers, or players who command only some units, arrive. Only the projection changes. Authorisation fits the route directly when sign-in is added: a caller may read their own participant's view, and the umpire may read any view in their game. Header versioning was chosen by the maintainer (2026-12-30) and keeps the routes stable.
- **Alternatives considered**:
  - `/api/games/{gameId}/views/{unified|blufor|redfor}` (fixed to two sides and nested; replaced)
  - `/api/games/{gameId}/participants/{participantId}/view` (deeper nesting with no gain)
  - a `?participant=` query on a game resource (makes a protected view look like a filter, not a resource)
- **Later consideration**: once sign-in exists, `GET /api/games` must list only the games the caller takes part in, and a view the caller may not see must return the same `404` as an unknown id.
