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
    // Only collected with --coverage (`pnpm test:coverage`). Reports go to apps/web/coverage/.
    coverage: {
      provider: "v8",
      include: ["app/**/*.{ts,tsx}"],
      exclude: [
        "app/**/*.test.{ts,tsx}",
        // Generated from openapi.json: types only, nothing to run.
        "app/lib/api.generated.ts",
      ],
      reporter: ["text", "html", "lcov"],
    },
  },
});
