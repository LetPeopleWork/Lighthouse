import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { IOrganisationApi } from "../../organisation";
import { type MetricRead, readOf } from "./metricRead";

const reads = new WeakMap<IOrganisationApi, MetricRead<IBlackoutPeriod[]>>();

/** The blackout periods, which are the same for every range. Asking the same API twice gives the same read. */
export function blackoutPeriodsRead(
	organisationApi: IOrganisationApi,
): MetricRead<IBlackoutPeriod[]> {
	const known = reads.get(organisationApi);
	if (known) return known;
	const read = readOf({
		name: "blackoutPeriods",
		askedOf: () => ({}),
		answer: () => organisationApi.getBlackoutPeriods(),
		failureMessage: "Error fetching blackout periods:",
	});
	reads.set(organisationApi, read);
	return read;
}
