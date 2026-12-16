/**
 * Input rules from PLAN.md, applied in the action before calling the API.
 * The API applies the same rules (apps/api/Validation.cs).
 */
import type { FieldErrors } from "./api.server";

export const NAME_MAX = 100;
export const CATEGORY_MAX = 50;
export const QUANTITY_MIN = 1;
export const QUANTITY_MAX = 999;

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const SHARE_TOKEN = /^[A-Za-z0-9_-]{22}$/;

export function isGuid(value: unknown): value is string {
  return typeof value === "string" && GUID.test(value);
}

export function isShareToken(value: unknown): value is string {
  return typeof value === "string" && SHARE_TOKEN.test(value);
}

export function text(form: FormData, field: string): string {
  const value = form.get(field);
  return typeof value === "string" ? value : "";
}

/** Trimmed, 1–100 characters. */
export function validateName(raw: string, errors: FieldErrors, field = "name"): string {
  const name = raw.trim();
  if (name.length === 0) errors[field] = "Name is required.";
  else if (name.length > NAME_MAX) errors[field] = `Name must be ${NAME_MAX} characters or fewer.`;
  return name;
}

/** A whole number from 1 to 999. Anything else (2.5, 5000, "abc") is a form error. */
export function validateQuantity(raw: string, errors: FieldErrors, field = "quantity"): number {
  const trimmed = raw.trim();
  const quantity = trimmed === "" ? NaN : Number(trimmed);
  if (!Number.isInteger(quantity) || quantity < QUANTITY_MIN || quantity > QUANTITY_MAX) {
    errors[field] = `Quantity must be a whole number from ${QUANTITY_MIN} to ${QUANTITY_MAX}.`;
  }
  return quantity;
}

/** Trimmed, optional, up to 50 characters. Empty becomes null. */
export function validateCategory(raw: string, errors: FieldErrors, field = "category"): string | null {
  const category = raw.trim();
  if (category.length > CATEGORY_MAX) errors[field] = `Category must be ${CATEGORY_MAX} characters or fewer.`;
  return category === "" ? null : category;
}

export function hasErrors(errors: FieldErrors): boolean {
  return Object.keys(errors).length > 0;
}
