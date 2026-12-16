import { data } from "react-router";

import type { Route } from "./+types/shared";
import { getApi, loadOrThrow } from "~/lib/api.server";
import { isShareToken } from "~/lib/validation";

export function meta({ loaderData }: Route.MetaArgs) {
  return [{ title: loaderData ? `${loaderData.list.name} · Grocery list` : "List not found · Grocery list" }];
}

export async function loader({ params, context }: Route.LoaderArgs) {
  if (!isShareToken(params.token)) throw data("List not found", { status: 404 });

  // The public DTO has no ids and nothing about the owner, so nothing private reaches this page.
  const list = await loadOrThrow(
    getApi(context).GET("/shared/{token}", { params: { path: { token: params.token } } }),
    "List not found",
  );
  return { list };
}

export default function SharedList({ loaderData }: Route.ComponentProps) {
  const { list } = loaderData;

  return (
    <main>
      <h1>{list.name}</h1>
      {list.items.length === 0 ? (
        <p className="muted">This list is empty.</p>
      ) : (
        <ul className="items">
          {/* The public DTO has no ids. The list is read-only and never reorders, so the index is a safe key. */}
          {list.items.map((item, index) => (
            <li key={index}>
              <span aria-hidden="true">{item.checked ? "☑" : "☐"}</span>
              <span className={item.checked ? "name checked" : "name"}>
                {item.name} <span className="muted">× {item.quantity}</span>
                {item.category && <span className="muted"> · {item.category}</span>}
              </span>
            </li>
          ))}
        </ul>
      )}
    </main>
  );
}
