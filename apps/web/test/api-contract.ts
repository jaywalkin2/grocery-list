import type { paths } from "~/lib/api.generated";

/**
 * Types for MSW response bodies, read from the API contract (`~/lib/api.generated.ts`),
 * so a fixture that drifts from the contract fails `pnpm typecheck`.
 *
 * Only statuses the contract declares with a body can be named. Statuses without one
 * (e.g. 404, 204) and undeclared ones (e.g. 500) are rejected: send those with
 * `new HttpResponse(null, { status })`.
 */

type HttpMethod = "get" | "put" | "post" | "delete" | "options" | "head" | "patch" | "trace";

/** Methods the contract defines for a path. */
type MethodOf<P extends keyof paths> = {
  [M in HttpMethod]-?: [NonNullable<paths[P][M]>] extends [never] ? never : M;
}[HttpMethod];

type ResponsesOf<P extends keyof paths, M extends MethodOf<P>> =
  NonNullable<paths[P][M]> extends { responses: infer R } ? R : never;

/** Statuses the contract declares with a response body for this path and method. */
type StatusWithBody<P extends keyof paths, M extends MethodOf<P>, R = ResponsesOf<P, M>> = {
  [S in keyof R]: R[S] extends { content: object } ? S : never;
}[keyof R];

type ContentOf<P extends keyof paths, M extends MethodOf<P>, S extends StatusWithBody<P, M>> =
  ResponsesOf<P, M>[S] extends { content: infer C } ? C : never;

/**
 * The response body the contract declares for a path, method and status.
 * The media type defaults to whichever the status declares; name it to pin it.
 *
 * @example
 * HttpResponse.json<ApiBody<"/lists/{id}", "get", 200>>(list)
 * ApiBody<"/lists/{listId}/items", "post", 400, "application/problem+json">
 */
export type ApiBody<
  P extends keyof paths,
  M extends MethodOf<P>,
  S extends StatusWithBody<P, M>,
  MediaType extends keyof ContentOf<P, M, S> = keyof ContentOf<P, M, S>,
> = ContentOf<P, M, S>[MediaType];
