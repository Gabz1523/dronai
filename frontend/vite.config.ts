import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Kūrimo metu /api užklausos persiunčiamos į ASP.NET Core serverį (http://localhost:5080).
// „npm run build“ sukompiliuotą sąsają įrašo į backend wwwroot – tada visą sistemą aptarnauja vienas serveris.
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, proxy: { "/api": "http://localhost:5080" } },
  build: { outDir: "../backend/Dronai.Api/wwwroot", emptyOutDir: true },
});
