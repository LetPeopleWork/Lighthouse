import type { ForecastFilterChoice } from "../../../generated/graphql";

/** Without a choice of the reader, the unit's settings decide whether its forecast filter counts. */
export const filterChoiceOf = (
	applyFilter: boolean | undefined,
): ForecastFilterChoice => {
	if (applyFilter === undefined) return "AS_CONFIGURED";
	return applyFilter ? "ON" : "OFF";
};
