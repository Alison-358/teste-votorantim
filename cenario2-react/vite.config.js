import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Usado apenas pelos testes (Vitest): JSX + ambiente de navegador simulado (jsdom).
export default defineConfig({
  plugins: [react()],
  test: {
    environment: "jsdom",
    include: ["test/**/*.test.{js,jsx}"],
  },
});
