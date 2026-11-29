# GHQ

General Headquarters - A kriegspiel styled online open game, played on real-world maps.

## Layout

| Path | What it is |
| --- | --- |
| `src/GHQ.Core` | Game model and rules. No web dependencies, so it can be unit tested on its own. |
| `src/GHQ.Server` | ASP.NET Core host. Serves the client and the SignalR hub at `/hubs/game`. |
| `tests/GHQ.Core.Tests` | xUnit tests for `GHQ.Core`. |
| `client` | TypeScript + Vite web client using MapLibre GL JS. |

## Prerequisites

- .NET 10 SDK
- Node.js 22+
- Docker (optional, for the Compose stack)

## Running locally

Run the server and the client dev server in two terminals:

```sh
dotnet run --project src/GHQ.Server      # http://localhost:5073
```

```sh
cd client
npm install
npm run dev                              # http://localhost:5173
```

Open http://localhost:5173 in two browser tabs and drag a unit in one: it moves in the other. Use `?game=<name>` to start separate games.

To run it as a single process, build the client into the server's `wwwroot` and open http://localhost:5073:

```sh
cd client && npm run build && cd ..
dotnet run --project src/GHQ.Server
```

## Running with Docker Compose

This starts the server and a Postgres database with PostGIS, which is how GHQ runs locally end to end (Azure hosts it in production):

```sh
docker compose up --build                # http://localhost:8080
```

The server reads its database connection from `ConnectionStrings:Ghq`. The game does not store anything in the database yet.

## Tests

```sh
dotnet test
cd client && npm run typecheck
```

## Licence

GHQ is licensed under the [GNU Affero General Public License v3.0](LICENSE).

## Map tiles

The client uses free vector tiles from [OpenFreeMap](https://openfreemap.org) (no API key). Map data © OpenStreetMap contributors.
