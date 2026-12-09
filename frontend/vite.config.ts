import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5174,
    strictPort: true,
    // The React app calls /api/...; in development Vite forwards that, live updates included, to the ASP.NET API.
    proxy: {
      "/api": {
        // API_URL lets another API be used, e.g. API_URL=http://localhost:5099 npm run dev
        target: process.env.API_URL ?? "http://localhost:5026",
        changeOrigin: true,
        ws: true,
        rewrite: (path) => path.replace(/^\/api/, ""),
        configure: (proxy) => {
          proxy.on("proxyReq", (proxyReq, req) => {
            proxyReq.setHeader("X-Forwarded-Host", req.headers.host ?? "localhost:5174");
            proxyReq.setHeader("X-Forwarded-Prefix", "/api");
          });
        },
      },
    },
  },
});
