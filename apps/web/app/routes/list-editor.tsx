import { data, Form, Link, redirect, useFetcher, useSearchParams, useSubmit } from "react-router";

import type { Route } from "./+types/list-editor";
import type { components } from "~/lib/api.generated";
import { getApi, loadOrThrow, mutate, type FieldErrors } from "~/lib/api.server";
import {
  CATEGORY_MAX,
  hasErrors,
  isGuid,
  NAME_MAX,
  QUANTITY_MAX,
  QUANTITY_MIN,
  text,
  validateCategory,
  validateName,
  validateQuantity,
} from "~/lib/validation";

type Item = components["schemas"]["ItemDto"];

export function meta({ loaderData }: Route.MetaArgs) {
  return [{ title: loaderData ? `${loaderData.list.name} · Grocery list` : "List not found · Grocery list" }];
}

export async function loader({ params, request, context }: Route.LoaderArgs) {
  if (!isGuid(params.id)) throw data("List not found", { status: 404 });

  const list = await loadOrThrow(
    getApi(context).GET("/lists/{id}", { params: { path: { id: params.id } } }),
    "List not found",
  );
  const shareUrl = new URL(`/s/${encodeURIComponent(list.shareToken)}`, request.url).href;
  return { list, shareUrl };
}

export async function action({ params, request, context }: Route.ActionArgs) {
  if (!isGuid(params.id)) throw data("List not found", { status: 404 });
  const listId = params.id;
  const api = getApi(context);
  const form = await request.formData();
  const intent = text(form, "intent");

  switch (intent) {
    case "add-item": {
      const values = { name: text(form, "name"), quantity: text(form, "quantity"), category: text(form, "category") };
      const errors: FieldErrors = {};
      const name = validateName(values.name, errors);
      const quantity = validateQuantity(values.quantity, errors);
      const category = validateCategory(values.category, errors);
      if (hasErrors(errors)) return data({ intent, ok: false as const, errors, values }, { status: 400 });

      const result = await mutate(
        api.POST("/lists/{listId}/items", { params: { path: { listId } }, body: { name, quantity, category } }),
        { notFound: "list" },
      );
      if (!result.ok) return data({ intent, ok: false as const, errors: result.errors, values }, { status: 400 });
      // The new item's id keys the add form, so the form resets only after a successful add.
      return { intent, ok: true as const, addedId: result.data!.id };
    }

    case "toggle-item": {
      const itemId = requireGuid(form, "itemId");
      const checked = text(form, "checked") === "true";
      await mutate(
        api.PATCH("/lists/{listId}/items/{itemId}", {
          params: { path: { listId, itemId } },
          body: { name: null, quantity: null, category: null, checked },
        }),
        { notFound: "item" },
      );
      return { intent, ok: true as const };
    }

    case "delete-item": {
      const itemId = requireGuid(form, "itemId");
      // A 404 here means it's already gone (double-click, another tab): that's success.
      await mutate(api.DELETE("/lists/{listId}/items/{itemId}", { params: { path: { listId, itemId } } }), {
        notFound: "item",
      });
      return { intent, ok: true as const };
    }

    case "rename-list": {
      const values = { name: text(form, "name") };
      const errors: FieldErrors = {};
      const name = validateName(values.name, errors);
      if (hasErrors(errors)) return data({ intent, ok: false as const, errors, values }, { status: 400 });

      const result = await mutate(api.PATCH("/lists/{id}", { params: { path: { id: listId } }, body: { name } }), {
        notFound: "list",
      });
      if (!result.ok) return data({ intent, ok: false as const, errors: result.errors, values }, { status: 400 });
      return { intent, ok: true as const };
    }

    case "delete-list": {
      await mutate(api.DELETE("/lists/{id}", { params: { path: { id: listId } } }), { notFound: "list" });
      return redirect("/");
    }

    default:
      throw data("Unknown action", { status: 400 });
  }
}

/** Ids from forms are checked before they go anywhere near the API. */
function requireGuid(form: FormData, field: string): string {
  const value = text(form, field);
  if (!isGuid(value)) throw data("Invalid request", { status: 400 });
  return value;
}

export default function ListEditor({ loaderData, actionData }: Route.ComponentProps) {
  const { list, shareUrl } = loaderData;
  const [searchParams] = useSearchParams();
  const submit = useSubmit();

  const addResult = actionData?.intent === "add-item" ? actionData : undefined;
  const addFailed = addResult && !addResult.ok ? addResult : undefined;
  const addFormKey = addResult?.ok ? addResult.addedId : "add-item";

  return (
    <main>
      <p>
        <Link to="/">← Your lists</Link>
      </p>

      <h1>{list.name}</h1>
      <RenameForm name={list.name} noJsResult={actionData?.intent === "rename-list" ? actionData : undefined} />

      <ul className="items">
        {list.items.map((item) => (
          <ItemRow key={item.id} item={item} />
        ))}
      </ul>
      {list.items.length === 0 && <p className="muted">No items yet.</p>}

      <h2>Add an item</h2>
      <Form method="post" key={addFormKey}>
        <input type="hidden" name="intent" value="add-item" />
        <div className="row">
          <label>
            Name
            <input type="text" name="name" required maxLength={NAME_MAX} defaultValue={addFailed?.values.name} />
          </label>
          <label>
            Quantity
            <input
              type="number"
              name="quantity"
              required
              min={QUANTITY_MIN}
              max={QUANTITY_MAX}
              step={1}
              defaultValue={addFailed?.values.quantity ?? "1"}
            />
          </label>
          <label>
            Category
            <input type="text" name="category" maxLength={CATEGORY_MAX} defaultValue={addFailed?.values.category} />
          </label>
          <button type="submit">Add</button>
        </div>
        {addFailed &&
          Object.values(addFailed.errors).map((message) => (
            <p key={message} className="error">
              {message}
            </p>
          ))}
      </Form>

      <h2>Share</h2>
      <p className="muted">Anyone with this link can see the list, read-only.</p>
      <div className="row">
        <input type="url" readOnly value={shareUrl} aria-label="Share link" size={50} />
        <a href={shareUrl}>Open</a>
      </div>

      <h2>Delete</h2>
      {/*
        Without JS this GET form adds ?confirm-delete=1 and the server renders a confirm step.
        With JS, a browser dialog asks instead.
      */}
      <Form
        method="get"
        onSubmit={(event) => {
          event.preventDefault();
          if (window.confirm(`Delete "${list.name}" and all its items?`)) {
            submit({ intent: "delete-list" }, { method: "post" });
          }
        }}
      >
        <input type="hidden" name="confirm-delete" value="1" />
        <button type="submit">Delete list</button>
      </Form>

      {searchParams.has("confirm-delete") && (
        <section className="danger" aria-labelledby="confirm-delete-title">
          <p id="confirm-delete-title">
            Delete <strong>{list.name}</strong> and all its items? This can't be undone.
          </p>
          <Form method="post" className="inline">
            <input type="hidden" name="intent" value="delete-list" />
            <button type="submit">Confirm delete</button>
          </Form>{" "}
          <Link to=".">Cancel</Link>
        </section>
      )}
    </main>
  );
}

function RenameForm({
  name,
  noJsResult,
}: {
  name: string;
  noJsResult?: { ok: false; errors: FieldErrors; values: { name: string } } | { ok: true };
}) {
  const fetcher = useFetcher<typeof action>();
  // With JS the result comes back on the fetcher; without JS it's the page's actionData.
  const result = fetcher.data?.intent === "rename-list" ? fetcher.data : noJsResult;
  const failed = result && !result.ok && "values" in result ? result : undefined;

  return (
    <fetcher.Form method="post">
      <input type="hidden" name="intent" value="rename-list" />
      <div className="row">
        <label>
          List name
          <input type="text" name="name" required maxLength={NAME_MAX} defaultValue={failed?.values.name ?? name} key={name} />
        </label>
        <button type="submit">Rename</button>
      </div>
      {failed?.errors.name && <p className="error">{failed.errors.name}</p>}
    </fetcher.Form>
  );
}

function ItemRow({ item }: { item: Item }) {
  const toggle = useFetcher();
  const remove = useFetcher();

  return (
    <li>
      <toggle.Form method="post">
        <input type="hidden" name="intent" value="toggle-item" />
        <input type="hidden" name="itemId" value={item.id} />
        <input type="hidden" name="checked" value={String(!item.checked)} />
        <button
          type="submit"
          className="check"
          aria-label={item.checked ? `Uncheck ${item.name}` : `Check ${item.name}`}
          aria-pressed={item.checked}
        >
          {item.checked ? "☑" : "☐"}
        </button>
      </toggle.Form>
      <span className={item.checked ? "name checked" : "name"}>
        {item.name} <span className="muted">× {item.quantity}</span>
        {item.category && <span className="muted"> · {item.category}</span>}
      </span>
      <remove.Form method="post">
        <input type="hidden" name="intent" value="delete-item" />
        <input type="hidden" name="itemId" value={item.id} />
        <button type="submit" aria-label={`Delete ${item.name}`}>
          Delete
        </button>
      </remove.Form>
    </li>
  );
}
