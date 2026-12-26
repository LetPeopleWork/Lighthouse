import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import {
	usageDataReportSectionsFor,
	usageDataReportTemplateFor,
	useUsageDataReporter,
} from "../../../services/UsageData/usageDataReporter";
import type {
	INewReportsForOwners,
	IReportCreationOutcome,
} from "../models/ReportsAcrossOwners";
import { EVERY_REPORT_LIST_QUERY_KEY } from "../unit/reportOwner";

/** What the usage data hears of an answered run: one created report per report it made. */
export const createdReportEventsOf = (
	outcomes: readonly IReportCreationOutcome[],
	{
		templateKey,
		shownMetricKeys,
	}: Pick<INewReportsForOwners, "templateKey" | "shownMetricKeys">,
) => {
	const event = {
		name: UsageDataEventName.ReportCreated,
		reportTemplate: usageDataReportTemplateFor(templateKey),
		reportSections: usageDataReportSectionsFor(shownMetricKeys),
	};
	return outcomes
		.filter((outcome) => outcome.status === "created")
		.map(() => event);
};

/**
 * One report created for several owners in one request; every report list is read again afterwards. The usage data
 * hears of every sent run, also one that creates nothing, and of each report it made; a lost answer tells of none.
 */
export const useBulkReportCreation = () => {
	const { reportsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const reportUsage = useUsageDataReporter();
	return useMutation({
		mutationFn: (request: INewReportsForOwners) => {
			reportUsage({ name: UsageDataEventName.ReportBulkCreationStarted });
			return reportsApi.createReportsInBulk(request);
		},
		onSuccess: (outcomes, request) => {
			for (const event of createdReportEventsOf(outcomes, request)) {
				reportUsage(event);
			}
		},
		// Also after a failure: some reports may have been created before the answer was lost.
		onSettled: () =>
			queryClient.invalidateQueries({
				queryKey: EVERY_REPORT_LIST_QUERY_KEY,
			}),
	});
};
