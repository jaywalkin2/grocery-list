import { Form } from "react-router";

import type { FieldErrors } from "~/lib/api.server";
import { CATEGORY_MAX, NAME_MAX, QUANTITY_MAX, QUANTITY_MIN } from "~/lib/validation";

/** A failed add, from the action: the errors to show and the input to put back. */
export type AddItemFailure = {
  errors: FieldErrors;
  values: { name: string; quantity: string; category: string };
};

/**
 * The add-item form on the list editor. It posts to the route's action with intent "add-item".
 * The parent resets it after a successful add by changing its `key`.
 */
export function AddItemForm({ failed }: { failed?: AddItemFailure }) {
  return (
    <Form method="post">
      <input type="hidden" name="intent" value="add-item" />
      <div className="row">
        <label>
          Name
          <input type="text" name="name" required maxLength={NAME_MAX} defaultValue={failed?.values.name} />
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
            defaultValue={failed?.values.quantity ?? "1"}
          />
        </label>
        <label>
          Category
          <input type="text" name="category" maxLength={CATEGORY_MAX} defaultValue={failed?.values.category} />
        </label>
        <button type="submit">Add</button>
      </div>
      {failed &&
        Object.values(failed.errors).map((message) => (
          <p key={message} className="error">
            {message}
          </p>
        ))}
    </Form>
  );
}
