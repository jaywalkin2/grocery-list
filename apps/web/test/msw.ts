import { setupServer } from "msw/node";

/**
 * The API base URL the app is configured with in tests. MSW handlers match on it.
 * A request with no handler fails the test: see test/setup.ts (`onUnhandledFrame` and the afterEach check).
 */
export const API_URL = "http://api.test";

/** Builds an absolute API URL for an MSW handler, e.g. `api("/lists/:id")`. */
export const api = (path: string) => `${API_URL}${path}`;

/** No default handlers: each test declares the API responses it relies on. */
export const server = setupServer();
