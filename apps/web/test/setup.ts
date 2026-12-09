import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterAll, afterEach, beforeAll, expect } from "vitest";

import { API_URL, server } from "./msw";

// api.server.ts reads API_URL once, when it is first imported. Setup files run before
// each test file is imported, and nothing above imports app code, so this is in time.
process.env.API_URL = API_URL;

// MSW 3 renamed `onUnhandledRequest` to `onUnhandledFrame`. "error" makes the fetch reject,
// but api.server.ts turns any rejected fetch into a 502, so a test expecting a 502 could still
// pass. Recording unhandled requests and failing in afterEach closes that gap.
const unhandled: string[] = [];
server.events.on("request:unhandled", ({ request }) => {
  unhandled.push(`${request.method} ${request.url}`);
});

beforeAll(() => server.listen({ onUnhandledFrame: "error" }));
afterEach(() => {
  const requests = unhandled.splice(0);
  server.resetHandlers();
  cleanup();
  expect(requests, "requests with no MSW handler").toEqual([]);
});
afterAll(() => server.close());
