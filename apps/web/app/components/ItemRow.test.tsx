import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { createRoutesStub } from "react-router";
import { describe, expect, it } from "vitest";

import type { components } from "~/lib/api.generated";
import { ItemRow } from "./ItemRow";

type Item = components["schemas"]["ItemDto"];

const milk: Item = {
  id: "0193a1b2-0000-7000-8000-000000000001",
  name: "Milk",
  quantity: 2,
  category: "Dairy",
  checked: false,
};

/** Renders the row in a route whose action records each submitted form. */
function renderRow(item: Item) {
  const submissions: Record<string, FormDataEntryValue>[] = [];
  const Stub = createRoutesStub([
    {
      path: "/",
      Component: () => (
        <ul>
          <ItemRow item={item} />
        </ul>
      ),
      action: async ({ request }) => {
        submissions.push(Object.fromEntries(await request.formData()));
        return { ok: true };
      },
    },
  ]);
  render(<Stub />);
  return { submissions };
}

describe("ItemRow", () => {
  it("shows the name, quantity and category", async () => {
    renderRow(milk);

    const row = await screen.findByRole("listitem");
    expect(row).toHaveTextContent("Milk × 2 · Dairy");
  });

  it("leaves out the category when there is none", async () => {
    renderRow({ ...milk, category: null });

    const row = await screen.findByRole("listitem");
    expect(row).toHaveTextContent("Milk × 2");
    expect(row).not.toHaveTextContent("·");
  });

  it("shows an unchecked item as not pressed", async () => {
    renderRow(milk);

    const toggle = await screen.findByRole("button", { name: "Check Milk" });
    expect(toggle).toHaveAttribute("aria-pressed", "false");
    expect(screen.getByText("Milk")).not.toHaveClass("checked");
  });

  it("shows a checked item as pressed and struck through", async () => {
    renderRow({ ...milk, checked: true });

    const toggle = await screen.findByRole("button", { name: "Uncheck Milk" });
    expect(toggle).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByText("Milk")).toHaveClass("checked");
  });

  it.each([
    { checked: false, label: "Check Milk", sent: "true" },
    { checked: true, label: "Uncheck Milk", sent: "false" },
  ])("posts toggle-item with checked=$sent when $label is clicked", async ({ checked, label, sent }) => {
    const { submissions } = renderRow({ ...milk, checked });

    await userEvent.click(await screen.findByRole("button", { name: label }));

    await expect.poll(() => submissions).toEqual([{ intent: "toggle-item", itemId: milk.id, checked: sent }]);
  });

  it("posts delete-item with the item id when Delete is clicked", async () => {
    const { submissions } = renderRow(milk);

    await userEvent.click(await screen.findByRole("button", { name: "Delete Milk" }));

    await expect.poll(() => submissions).toEqual([{ intent: "delete-item", itemId: milk.id }]);
  });
});
