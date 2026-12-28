import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { IBlackoutPeriodService } from "../../../services/Api/BlackoutPeriodService";
import { type MetricRead, readOf } from "./metricRead";

const reads = new WeakMap<
	IBlackoutPeriodService,
	MetricRead<IBlackoutPeriod[]>
>();

/** The blackout periods, which are the same for every range. Asking the same service twice gives the same read. */
export function blackoutPeriodsRead(
	service: IBlackoutPeriodService,
): MetricRead<IBlackoutPeriod[]> {
	const known = reads.get(service);
	if (known) return known;
	const read = readOf({
		name: "blackoutPeriods",
		askedOf: () => ({}),
		// Without the blackout periods a chart simply marks none, so failing to read them is not a failed chart.
		answer: async () => {
			try {
				return await service.getAll();
			} catch (error) {
				console.error("Error fetching blackout periods:", error);
				return [];
			}
		},
		failureMessage: "Error fetching blackout periods:",
	});
	reads.set(service, read);
	return read;
}
