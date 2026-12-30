import { defineConfig } from "vite";

// In development, Vite serves the client and proxies API and SignalR traffic
// to the ASP.NET Core server. In production the server serves the built files.
const server = process.env.GHQ_SERVER_URL ?? "http://localhost:5073";

export default defineConfig({
  build: {
    outDir: "../src/GHQ.Server/wwwroot",
    emptyOutDir: true,
    chunkSizeWarningLimit: 1500, // maplibre-gl alone is ~1 MB
  },
  server: {
    proxy: {
      "/api": server,
      "/hubs": { target: server, ws: true },
    },
  },
});
