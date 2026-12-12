import { defineConfig } from "vitest/config";

// A separate config from vite.config.ts: the React Router Vite plugin builds the app,
// and tests import route modules directly instead.
export default defineConfig({
  resolve: {
    tsconfigPaths: true,
  },
  test: {
    environment: "jsdom",
    include: ["app/**/*.test.{ts,tsx}"],
    setupFiles: ["./test/setup.ts"],
    restoreMocks: true,
  },
});
