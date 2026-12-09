import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { createRoutesStub } from "react-router";
import { describe, expect, it } from "vitest";

import { AddItemForm, type AddItemFailure } from "./AddItemForm";

/** Renders the form in a route whose action records each submitted form. */
function renderForm(failed?: AddItemFailure) {
  const submissions: Record<string, FormDataEntryValue>[] = [];
  const Stub = createRoutesStub([
    {
      path: "/",
      Component: () => <AddItemForm failed={failed} />,
      action: async ({ request }) => {
        submissions.push(Object.fromEntries(await request.formData()));
        return { ok: true };
      },
    },
  ]);
  render(<Stub />);
  return { submissions };
}

describe("AddItemForm", () => {
  it("starts empty, with a quantity of 1 and no errors", async () => {
    renderForm();

    expect(await screen.findByLabelText("Name")).toHaveValue("");
    expect(screen.getByLabelText("Quantity")).toHaveValue(1);
    expect(screen.getByLabelText("Category")).toHaveValue("");
    expect(document.querySelector(".error")).toBeNull();
  });

  it("puts back the user's input and shows every error after a failed add", async () => {
    renderForm({
      values: { name: "Milk", quantity: "5000", category: "Dairy" },
      errors: {
        quantity: "Quantity must be a whole number from 1 to 999.",
        category: "Category must be 50 characters or fewer.",
      },
    });

    expect(await screen.findByLabelText("Name")).toHaveValue("Milk");
    expect(screen.getByLabelText("Quantity")).toHaveValue(5000);
    expect(screen.getByLabelText("Category")).toHaveValue("Dairy");
    expect(screen.getByText("Quantity must be a whole number from 1 to 999.")).toBeInTheDocument();
    expect(screen.getByText("Category must be 50 characters or fewer.")).toBeInTheDocument();
  });

  it("posts add-item with the name, quantity and category", async () => {
    const { submissions } = renderForm();
    const user = userEvent.setup();

    await user.type(await screen.findByLabelText("Name"), "Milk");
    await user.clear(screen.getByLabelText("Quantity"));
    await user.type(screen.getByLabelText("Quantity"), "3");
    await user.type(screen.getByLabelText("Category"), "Dairy");
    await user.click(screen.getByRole("button", { name: "Add" }));

    await expect
      .poll(() => submissions)
      .toEqual([{ intent: "add-item", name: "Milk", quantity: "3", category: "Dairy" }]);
  });
});
