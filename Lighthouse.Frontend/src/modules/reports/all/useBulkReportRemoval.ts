import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import type { IReportListItem } from "../models/Report";
import type { IReportRemovalOutcome } from "../models/ReportsAcrossOwners";
import {
	EVERY_REPORT_LIST_QUERY_KEY,
	ownerOfReport,
	reportQueryKeyOf,
} from "../unit/reportOwner";

/** What the usage data hears of an answered removal: one deleted report per report this run removed itself. */
export const deletedReportEventsOf = (
	outcomes: readonly IReportRemovalOutcome[],
) =>
	outcomes
		.filter(
			(outcome) => outcome.status === "removed" && outcome.code === undefined,
		)
		.map(() => ({ name: UsageDataEventName.ReportDeleted }));

/**
 * Several reports removed in one request; every report list is read again afterwards, and each removed report, also
 * one already gone, is forgotten. The usage data hears of every sent removal and of each report this run removed;
 * one that was already gone was removed by somebody else.
 */
export const useBulkReportRemoval = () => {
	const { reportsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const reportUsage = useUsageDataReporter();
	return useMutation({
		mutationFn: (reports: readonly IReportListItem[]) => {
			reportUsage({ name: UsageDataEventName.ReportBulkRemovalStarted });
			return reportsApi.removeReportsInBulk(reports.map((report) => report.id));
		},
		onSuccess: (outcomes, reports) => {
			for (const event of deletedReportEventsOf(outcomes)) {
				reportUsage(event);
			}
			for (const outcome of outcomes) {
				if (outcome.status !== "removed") continue;
				const report = reports.find((picked) => picked.id === outcome.reportId);
				if (report !== undefined) {
					queryClient.removeQueries({
						queryKey: reportQueryKeyOf(ownerOfReport(report), report.id),
						exact: true,
					});
				}
			}
		},
		// Also after a failure: some reports may have been removed before the answer was lost.
		onSettled: () =>
			queryClient.invalidateQueries({
				queryKey: EVERY_REPORT_LIST_QUERY_KEY,
			}),
	});
};
