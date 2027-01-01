import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { IOrganisationApi } from "../../organisation";
import { type MetricRead, readOf } from "./metricRead";

const reads = new WeakMap<IOrganisationApi, MetricRead<IBlackoutPeriod[]>>();

/** The blackout periods, which are the same for every range. Asking the same service twice gives the same read. */
export function blackoutPeriodsRead(
	service: IOrganisationApi,
): MetricRead<IBlackoutPeriod[]> {
	const known = reads.get(service);
	if (known) return known;
	const read = readOf({
		name: "blackoutPeriods",
		askedOf: () => ({}),
		answer: () => service.getBlackoutPeriods(),
		failureMessage: "Error fetching blackout periods:",
	});
	reads.set(service, read);
	return read;
}
