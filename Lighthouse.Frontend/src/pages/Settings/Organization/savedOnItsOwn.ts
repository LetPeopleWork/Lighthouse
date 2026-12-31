import { ApiError } from "../../../services/Api/ApiError";

export const isStale = (error: unknown): boolean =>
	error instanceof ApiError && error.code === 409;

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
