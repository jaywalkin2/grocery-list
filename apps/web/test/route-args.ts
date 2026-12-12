import { RouterContextProvider } from "react-router";

import { requestIdContext } from "~/lib/request-id.server";

export const TEST_REQUEST_ID = "test-request-id";

/**
 * The context the root middleware would build: getApi reads the request id from it.
 * Also passed to createRoutesStub, whose loaders and actions don't run the root middleware.
 */
export function testContext(): RouterContextProvider {
  const context = new RouterContextProvider();
  context.set(requestIdContext, TEST_REQUEST_ID);
  return context;
}

/** Arguments for calling a loader or action directly, as React Router would. */
export function routeArgs<Params>(request: Request, pattern: string, params: Params) {
  return { request, url: new URL(request.url), pattern, params, context: testContext() };
}

/** A POST with a URL-encoded form body, as a `<Form method="post">` sends. */
export function formPost(url: string, fields: Record<string, string>): Request {
  return new Request(url, { method: "POST", body: new URLSearchParams(fields) });
}

/** Awaits a promise that should reject, and returns what it threw. */
export async function thrown(promise: Promise<unknown>): Promise<unknown> {
  try {
    await promise;
  } catch (error) {
    return error;
  }
  throw new Error("Expected the promise to throw, but it resolved.");
}
