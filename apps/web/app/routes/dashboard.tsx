import { data, Form, Link, redirect } from "react-router";

import type { Route } from "./+types/dashboard";
import { getApi, loadOrThrow, mutate, type FieldErrors } from "~/lib/api.server";
import { hasErrors, NAME_MAX, text, validateName } from "~/lib/validation";

export function meta() {
  return [{ title: "Your lists · Grocery list" }];
}

export async function loader({ context }: Route.LoaderArgs) {
  const lists = await loadOrThrow(getApi(context).GET("/lists"));
  return { lists };
}

export async function action({ request, context }: Route.ActionArgs) {
  const form = await request.formData();
  if (text(form, "intent") !== "create-list") throw data("Unknown action", { status: 400 });

  const values = { name: text(form, "name") };
  const errors: FieldErrors = {};
  const name = validateName(values.name, errors);
  if (hasErrors(errors)) return data({ errors, values }, { status: 400 });

  const result = await mutate(getApi(context).POST("/lists", { body: { name } }), { notFound: "list" });
  if (!result.ok) return data({ errors: result.errors, values }, { status: 400 });

  return redirect(`/lists/${encodeURIComponent(result.data!.id)}`);
}

export default function Dashboard({ loaderData, actionData }: Route.ComponentProps) {
  const { lists } = loaderData;

  return (
    <main>
      <h1>Your lists</h1>

      {lists.length === 0 ? (
        <p className="muted">No lists yet.</p>
      ) : (
        <ul>
          {lists.map((list) => (
            <li key={list.id}>
              <Link to={`/lists/${encodeURIComponent(list.id)}`}>{list.name}</Link>{" "}
              <span className="muted">
                ({list.itemCount} {list.itemCount === 1 ? "item" : "items"})
              </span>
            </li>
          ))}
        </ul>
      )}

      <h2>New list</h2>
      <Form method="post">
        <input type="hidden" name="intent" value="create-list" />
        <div className="row">
          <label>
            Name
            <input type="text" name="name" required maxLength={NAME_MAX} defaultValue={actionData?.values.name} />
          </label>
          <button type="submit">Create list</button>
        </div>
        {actionData?.errors.name && <p className="error">{actionData.errors.name}</p>}
        {actionData?.errors.form && <p className="error">{actionData.errors.form}</p>}
      </Form>
    </main>
  );
}
