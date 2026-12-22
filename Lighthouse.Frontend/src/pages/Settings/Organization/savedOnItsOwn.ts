import { ApiError } from "../../../services/Api/ApiError";

// The server's own sentence names the field and who still uses it, so it is shown as it stands.
const FIELD_STILL_IN_USE_CODE = "additional-field-in-use";

export const isStale = (error: unknown): boolean =>
	error instanceof ApiError &&
	error.code === 409 &&
	error.problemCode !== FIELD_STILL_IN_USE_CODE;

/** What a block that saves on its own says when its save is refused. */
export const refusalOfASave = (error: unknown, overThePlan: string): string => {
	if (isStale(error)) {
		return "Someone changed this meanwhile. Check the list and save again.";
	}
	if (error instanceof ApiError && error.code === 403) {
		return overThePlan;
	}
	return error instanceof Error ? error.message : String(error);
};
