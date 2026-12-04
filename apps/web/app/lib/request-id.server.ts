import { createContext, type MiddlewareFunction } from "react-router";

export const REQUEST_ID_HEADER = "X-Request-Id";

/** The id of the incoming request, sent to the API on every call. */
export const requestIdContext = createContext<string>();

// Only forward ids that are safe to put in a header and a log line.
const SAFE_ID = /^[A-Za-z0-9._:-]{1,128}$/;

export const requestIdMiddleware: MiddlewareFunction<Response> = async ({ request, context }, next) => {
  const incoming = request.headers.get(REQUEST_ID_HEADER);
  const requestId = incoming && SAFE_ID.test(incoming) ? incoming : crypto.randomUUID();
  context.set(requestIdContext, requestId);

  const started = performance.now();
  const response = await next();
  response.headers.set(REQUEST_ID_HEADER, requestId);

  log({
    requestId,
    msg: "request",
    method: request.method,
    path: new URL(request.url).pathname,
    status: response.status,
    ms: Math.round(performance.now() - started),
  });
  return response;
};

export function log(fields: Record<string, unknown>) {
  console.log(JSON.stringify({ time: new Date().toISOString(), service: "web", ...fields }));
}
