import { useFetcher } from "react-router";

import type { components } from "~/lib/api.generated";

type Item = components["schemas"]["ItemDto"];

/** One item on the list editor: a check toggle and a delete button, each posting to the route's action. */
export function ItemRow({ item }: { item: Item }) {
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
