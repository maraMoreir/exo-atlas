import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";

// The API (src/ExoAtlas.Api) has no CORS: in dev, Vite proxies /api to it, so the browser sees one origin.
// Override the target with EXOATLAS_API_URL (e.g. http://localhost:5008 when started via launchSettings).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const target = env.EXOATLAS_API_URL ?? "http://localhost:5080";
  return {
    plugins: [react()],
    server: { port: 5173, proxy: { "/api": { target, changeOrigin: true }, "/health": { target, changeOrigin: true } } },
    preview: { port: 4173, proxy: { "/api": { target, changeOrigin: true } } },
  };
});
