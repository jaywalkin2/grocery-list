import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { createRoutesStub } from "react-router";
import { describe, expect, it } from "vitest";

import App, { ErrorBoundary } from "~/root";
import type { ApiBody } from "../../test/api-contract";
import { api, server } from "../../test/msw";
import { formPost, routeArgs, TEST_REQUEST_ID, testContext, thrown } from "../../test/route-args";
import ListEditor, { action, loader } from "./list-editor";

const LIST_ID = "0193a1b2-0000-7000-8000-00000000000a";
const ITEM_ID = "0193a1b2-0000-7000-8000-000000000001";
const PAGE_URL = `http://localhost/lists/${LIST_ID}`;
const PATTERN = "/lists/:id";

const list: ApiBody<"/lists/{id}", "get", 200> = {
  id: LIST_ID,
  name: "Weekly shop",
  shareToken: "AAAAAAAAAAAAAAAAAAAAAA",
  createdAt: "2026-12-01T00:00:00Z",
  items: [{ id: ITEM_ID, name: "Milk", quantity: 2, category: "Dairy", checked: false }],
};

/**
 * The 400 the API sends for a validation failure (`TypedResults.ValidationProblem`),
 * with its `application/problem+json` content type.
 */
function validationProblem(errors: Record<string, string[]>) {
  return HttpResponse.json<ApiBody<"/lists/{listId}/items", "post", 400, "application/problem+json">>(
    { type: "https://tools.ietf.org/html/rfc9110#section-15.5.1", title: "One or more validation errors occurred.", status: 400, errors },
    { status: 400, headers: { "Content-Type": "application/problem+json" } },
  );
}

const callLoader = (id = LIST_ID) => loader(routeArgs(new Request(PAGE_URL), PATTERN, { id }));
const callAction = (fields: Record<string, string>) =>
  action(routeArgs(formPost(PAGE_URL, fields), PATTERN, { id: LIST_ID }));

/** The real list editor route under the real root, as the app would render /lists/:id. */
function renderListEditor() {
  const Stub = createRoutesStub(
    [
      {
        id: "root",
        path: "/",
        Component: App,
        ErrorBoundary,
        children: [
          {
            path: "lists/:id",
            Component: ListEditor,
            // The stub types params loosely; the route path guarantees `id`.
            loader: (args) => loader(args as Parameters<typeof loader>[0]),
            action: (args) => action(args as Parameters<typeof action>[0]),
          },
        ],
      },
    ],
    testContext(),
  );
  render(<Stub initialEntries={[`/lists/${LIST_ID}`]} />);
}

describe("list editor loader", () => {
  it("loads the list from the API and sends the request id", async () => {
    let requestId: string | null = null;
    server.use(
      http.get(api("/lists/:id"), ({ request, params }) => {
        requestId = request.headers.get("X-Request-Id");
        return params.id === LIST_ID ? HttpResponse.json(list) : new HttpResponse(null, { status: 404 });
      }),
    );

    const result = await callLoader();

    expect(result.list).toEqual(list);
    expect(requestId).toBe(TEST_REQUEST_ID);
  });

  it("throws a 404 when the API says the list doesn't exist", async () => {
    server.use(http.get(api("/lists/:id"), () => new HttpResponse(null, { status: 404 })));

    expect(await thrown(callLoader())).toMatchObject({ data: "List not found", init: { status: 404 } });
  });

  it("throws a 404 without calling the API when the id isn't a GUID", async () => {
    // No handler: a call to the API would fail the test.
    expect(await thrown(callLoader("not-a-guid"))).toMatchObject({ init: { status: 404 } });
  });

  it("throws a 502 when the API fails with a 500", async () => {
    server.use(http.get(api("/lists/:id"), () => new HttpResponse(null, { status: 500 })));

    expect(await thrown(callLoader())).toMatchObject({ init: { status: 502 } });
  });

  it("throws a 502 when the API can't be reached", async () => {
    server.use(http.get(api("/lists/:id"), () => HttpResponse.error()));

    expect(await thrown(callLoader())).toMatchObject({ init: { status: 502 } });
  });
});

describe("list editor page", () => {
  it("shows the error boundary with a 502 when the API fails with a 500", async () => {
    server.use(http.get(api("/lists/:id"), () => new HttpResponse(null, { status: 500 })));

    renderListEditor();

    expect(await screen.findByRole("heading", { name: "Error 502" })).toBeInTheDocument();
    expect(screen.getByText("Something went wrong on our side. Please try again.")).toBeInTheDocument();
  });

  it("shows the API's error on the add-item form when the API rejects the item with a 400", async () => {
    server.use(
      http.get(api("/lists/:id"), () => HttpResponse.json(list)),
      http.post(api("/lists/:listId/items"), () => validationProblem({ name: ["Name was rejected by the API."] })),
    );
    renderListEditor();
    const user = userEvent.setup();

    await user.type(await screen.findByLabelText("Name"), "Eggs");
    await user.click(screen.getByRole("button", { name: "Add" }));

    expect(await screen.findByText("Name was rejected by the API.")).toBeInTheDocument();
    expect(screen.getByLabelText("Name")).toHaveValue("Eggs");
  });
});

describe("list editor action: add-item", () => {
  it("sends the trimmed values to the API and returns the new item's id", async () => {
    let body: unknown;
    server.use(
      http.post(api("/lists/:listId/items"), async ({ request }) => {
        body = await request.json();
        return HttpResponse.json<ApiBody<"/lists/{listId}/items", "post", 201>>(
          { id: "0193a1b2-0000-7000-8000-000000000002", name: "Eggs", quantity: 12, category: null, checked: false },
          { status: 201 },
        );
      }),
    );

    const result = await callAction({ intent: "add-item", name: "  Eggs ", quantity: "12", category: " " });

    expect(body).toEqual({ name: "Eggs", quantity: 12, category: null });
    expect(result).toEqual({ intent: "add-item", ok: true, addedId: "0193a1b2-0000-7000-8000-000000000002" });
  });

  it("returns the API's field errors and the user's input when the API answers 400", async () => {
    server.use(
      http.post(api("/lists/:listId/items"), () => validationProblem({ name: ["Name was rejected by the API."] })),
    );
    const values = { name: "Eggs", quantity: "12", category: "" };

    const result = await callAction({ intent: "add-item", ...values });

    expect(result).toMatchObject({
      init: { status: 400 },
      data: { intent: "add-item", ok: false, errors: { name: "Name was rejected by the API." }, values },
    });
  });

  it("returns form errors without calling the API when the input is invalid", async () => {
    // No handler: a call to the API would fail the test.
    const result = await callAction({ intent: "add-item", name: "", quantity: "0", category: "" });

    expect(result).toMatchObject({
      init: { status: 400 },
      data: { ok: false, errors: { name: "Name is required.", quantity: expect.any(String) } },
    });
  });
});

describe("list editor action: toggle-item", () => {
  it.each([
    { checked: "true", sent: true },
    { checked: "false", sent: false },
  ])("sends checked=$sent with only that field set when the form posts $checked", async ({ checked, sent }) => {
    let patched: string | undefined;
    let body: unknown;
    server.use(
      http.patch(api("/lists/:listId/items/:itemId"), async ({ request, params }) => {
        patched = `${params.listId}/${params.itemId}`;
        body = await request.json();
        return HttpResponse.json<ApiBody<"/lists/{listId}/items/{itemId}", "patch", 200>>({
          id: ITEM_ID,
          name: "Milk",
          quantity: 2,
          category: "Dairy",
          checked: sent,
        });
      }),
    );

    const result = await callAction({ intent: "toggle-item", itemId: ITEM_ID, checked });

    expect(patched).toBe(`${LIST_ID}/${ITEM_ID}`);
    expect(body).toEqual({ name: null, quantity: null, category: null, checked: sent });
    expect(result).toEqual({ intent: "toggle-item", ok: true });
  });

  it("treats a 404 as success: the item is already gone", async () => {
    server.use(http.patch(api("/lists/:listId/items/:itemId"), () => new HttpResponse(null, { status: 404 })));

    const result = await callAction({ intent: "toggle-item", itemId: ITEM_ID, checked: "true" });

    expect(result).toEqual({ intent: "toggle-item", ok: true });
  });
});

describe("list editor action: delete-item", () => {
  it("deletes the item through the API", async () => {
    let deleted: string | undefined;
    server.use(
      http.delete(api("/lists/:listId/items/:itemId"), ({ params }) => {
        deleted = `${params.listId}/${params.itemId}`;
        return new HttpResponse(null, { status: 204 });
      }),
    );

    const result = await callAction({ intent: "delete-item", itemId: ITEM_ID });

    expect(deleted).toBe(`${LIST_ID}/${ITEM_ID}`);
    expect(result).toEqual({ intent: "delete-item", ok: true });
  });

  it("treats a 404 as success: the item is already gone", async () => {
    server.use(http.delete(api("/lists/:listId/items/:itemId"), () => new HttpResponse(null, { status: 404 })));

    const result = await callAction({ intent: "delete-item", itemId: ITEM_ID });

    expect(result).toEqual({ intent: "delete-item", ok: true });
  });

  it("throws a 502 when the API fails with a 500", async () => {
    server.use(http.delete(api("/lists/:listId/items/:itemId"), () => new HttpResponse(null, { status: 500 })));

    expect(await thrown(callAction({ intent: "delete-item", itemId: ITEM_ID }))).toMatchObject({
      init: { status: 502 },
    });
  });

  it("throws a 400 without calling the API when the item id isn't a GUID", async () => {
    // No handler: a call to the API would fail the test.
    expect(await thrown(callAction({ intent: "delete-item", itemId: "../other" }))).toMatchObject({
      init: { status: 400 },
    });
  });
});
