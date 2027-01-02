import type { IOrganisationApi } from "../../organisation";
import { type MetricRead, readOf } from "./metricRead";

const reads = new WeakMap<IOrganisationApi, MetricRead<string[]>>();

/** The days of the range on which the organisation marks a blackout. Asking the same API twice gives the same read. */
export function blackoutDaysRead(
	organisationApi: IOrganisationApi,
): MetricRead<string[]> {
	const known = reads.get(organisationApi);
	if (known) return known;
	const read = readOf({
		name: "blackoutDays",
		askedOf: ({ from, to }) => ({ from, to }),
		answer: (_unit, { from, to }) => organisationApi.getBlackoutDays(from, to),
		failureMessage: "Error fetching blackout days:",
	});
	reads.set(organisationApi, read);
	return read;
}
