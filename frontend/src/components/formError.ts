import { ApiError, type ErrorCode } from "../api/client";
import { errorText } from "../text";
import type { Dictionary } from "../text/ka";

/** Puts the server's refusal next to the field it is about; what belongs to no field goes to the end of the form. */
export function formError(t: Dictionary, error: unknown) {
  const shown = new Set<ErrorCode>();
  const code = error instanceof ApiError ? error.code : undefined;
  return {
    at: (...codes: ErrorCode[]) => {
      codes.forEach((known) => shown.add(known));
      return code !== undefined && codes.includes(code) ? t.errors[code] : undefined;
    },
    rest: () => (error === null || error === undefined || (code !== undefined && shown.has(code)) ? undefined : errorText(t, error)),
  };
}
