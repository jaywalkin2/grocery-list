/**
 * Hand-written wrapper around the generated client. Never overwritten by `pnpm gen:api`.
 *
 * - Base URL from API_URL.
 * - Path params are encoded by openapi-fetch (encodeURIComponent).
 * - Sends the request id on every call and logs each call.
 * - Maps API responses to what a loader or action should do (see "Error mapping" in PLAN.md).
 */
import createClient, { type Client } from "openapi-fetch";
import { data, type RouterContextProvider } from "react-router";
import type { paths } from "./api.generated";
import { log, REQUEST_ID_HEADER, requestIdContext } from "./request-id.server";

const API_URL = resolveApiUrl();

function resolveApiUrl() {
  const url = process.env.API_URL;
  if (url) return url.replace(/\/+$/, "");
  if (process.env.NODE_ENV === "production") throw new Error("API_URL is not set");
  return "http://localhost:5080";
}

export type Api = Client<paths>;

export function getApi(context: Readonly<RouterContextProvider>): Api {
  const requestId = context.get(requestIdContext);
  const client = createClient<paths>({
    baseUrl: API_URL,
    headers: { [REQUEST_ID_HEADER]: requestId },
  });

  const started = new WeakMap<Request, number>();
  client.use({
    onRequest({ request }) {
      started.set(request, performance.now());
    },
    onResponse({ request, response }) {
      log({
        requestId,
        msg: "api call",
        method: request.method,
        path: new URL(request.url).pathname,
        status: response.status,
        ms: Math.round(performance.now() - (started.get(request) ?? performance.now())),
      });
    },
    onError({ request, error }) {
      log({ requestId, msg: "api call failed", method: request.method, path: new URL(request.url).pathname, error: String(error) });
    },
  });
  return client;
}

type ApiResult<T> = { data?: T; error?: unknown; response: Response };

/** Field name -> first error message. */
export type FieldErrors = Partial<Record<string, string>>;

export type MutationResult<T> = { ok: true; data: T | undefined } | { ok: false; errors: FieldErrors };

/**
 * For loaders: returns the data, or throws the response for the route's error boundary.
 * A 404 means the page's own resource isn't there (or isn't yours).
 */
export async function loadOrThrow<T>(call: Promise<ApiResult<T>>, notFoundMessage = "Not found"): Promise<T> {
  const { data: body, response } = await settle(call);
  if (response.ok) return body as T;
  if (response.status === 404) throw data(notFoundMessage, { status: 404 });
  // 401: Phase 3 destroys the session and redirects to /login.
  // 400: a loader sent a bad request, which is our bug, not the user's. Falls through to 502.
  throw upstreamError();
}

/**
 * For actions.
 * - 400 becomes form errors, so the page can show them and keep the user's input.
 * - 404 on an item counts as done (double-click delete, item deleted in another tab).
 * - 404 on the page's own list throws a 404.
 */
export async function mutate<T>(
  call: Promise<ApiResult<T>>,
  { notFound }: { notFound: "list" | "item" },
): Promise<MutationResult<T>> {
  const { data: body, error, response } = await settle(call);
  if (response.ok) return { ok: true, data: body };
  if (response.status === 400) return { ok: false, errors: toFieldErrors(error) };
  if (response.status === 404) {
    if (notFound === "item") return { ok: true, data: undefined };
    throw data("List not found", { status: 404 });
  }
  // 401: Phase 3 destroys the session and redirects to /login.
  throw upstreamError();
}

async function settle<T>(call: Promise<ApiResult<T>>): Promise<ApiResult<T>> {
  try {
    return await call;
  } catch {
    // Network error, DNS, connection refused: already logged by onError.
    throw upstreamError();
  }
}

function upstreamError() {
  return data("Something went wrong on our side. Please try again.", { status: 502 });
}

function toFieldErrors(error: unknown): FieldErrors {
  const errors = (error as { errors?: Record<string, string[]> } | undefined)?.errors;
  if (!errors) return { form: "The request was invalid." };
  const result: FieldErrors = {};
  for (const [field, messages] of Object.entries(errors)) {
    if (messages[0]) result[field] = messages[0];
  }
  return result;
}
