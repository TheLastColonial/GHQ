import * as maplibregl from "maplibre-gl";
import maplibreWorkerUrl from "maplibre-gl/dist/maplibre-gl-worker.mjs?url";
import "maplibre-gl/dist/maplibre-gl.css";
import "./style.css";
import { GameConnection, type UnitDto } from "./game";

// Free vector tiles, no API key needed. Swap for a custom "staff map" style later.
const MAP_STYLE = "https://tiles.openfreemap.org/styles/liberty";

// The ES module build of maplibre-gl needs to be told where its worker lives.
maplibregl.setWorkerUrl(maplibreWorkerUrl);

const gameId = new URLSearchParams(location.search).get("game") ?? "demo";
const statusEl = document.getElementById("status")!;
const setStatus = (text: string) => (statusEl.textContent = text);

const map = new maplibregl.Map({
  container: "map",
  style: MAP_STYLE,
  center: [9.8, 50.6], // Fulda Gap
  zoom: 9,
});
map.addControl(new maplibregl.NavigationControl(), "top-right");
map.addControl(new maplibregl.ScaleControl({ unit: "metric" }), "bottom-left");

const markers = new Map<string, maplibregl.Marker>();
const game = new GameConnection(gameId);

function upsertUnit(unit: UnitDto): void {
  const existing = markers.get(unit.id);
  if (existing) {
    existing.setLngLat([unit.lng, unit.lat]);
    return;
  }

  const el = document.createElement("div");
  el.className = `unit ${unit.side.toLowerCase()}`;
  el.title = unit.name;
  el.textContent = "X"; // placeholder NATO-style infantry box

  const marker = new maplibregl.Marker({ element: el, draggable: true })
    .setLngLat([unit.lng, unit.lat])
    .addTo(map);

  marker.on("dragend", () => {
    const { lat, lng } = marker.getLngLat();
    game.moveUnit(unit.id, lat, lng).catch((err) => setStatus(`Move failed: ${err}`));
  });

  markers.set(unit.id, marker);
}

game.onUnitMoved(upsertUnit);
game.onStateChange(setStatus);

game
  .start()
  .then((units) => {
    units.forEach(upsertUnit);
    setStatus(`Connected to game ${gameId}`);
  })
  .catch((err) => setStatus(`Could not connect: ${err}`));
