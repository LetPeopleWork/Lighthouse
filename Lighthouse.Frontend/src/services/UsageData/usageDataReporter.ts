import { useCallback } from "react";
import { useUsageDataConsentIfKnown } from "../../hooks/useUsageDataConsent";
import type {
	UsageDataLevelPlace,
	UsageDataOptionalFeature,
	UsageDataRefinementVerdict,
	UsageDataReportSection,
	UsageDataReportTemplate,
	UsageDataSizingMoment,
	UsageDataUpdates,
	UsageDataWorkTrackingSystem,
} from "../../models/UsageData/UsageData";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import type { ReportMetricKey, ReportTemplateKey } from "../../modules/reports";
import { UsageDataEventName } from "../Api/UsageDataEventName";
import { notice } from "./usageDataBuffer";

/**
 * One thing somebody did, as a call site hands it in.
 *
 * There is no field here for a page address. The two events that say which page somebody was on
 * are worked out from the router by the detector, which is the only place allowed to read an
 * address at all - so a call site cannot supply one even by mistake.
 */
export interface UsageDataCapabilityUse {
	name: UsageDataEventName;
	workTrackingSystem?: UsageDataWorkTrackingSystem;
	optionalFeature?: UsageDataOptionalFeature;
	enabled?: boolean;
	sizingMoment?: UsageDataSizingMoment;
	refinementVerdict?: UsageDataRefinementVerdict;
	reportTemplate?: UsageDataReportTemplate;
	reportSections?: UsageDataReportSection[];
	updates?: UsageDataUpdates;
	levelPlace?: UsageDataLevelPlace;
}

/**
 * Which kind of system a connection is, said in the words usage data publishes rather than the
 * words the product stores.
 *
 * Written out rather than passed straight through, even though the two lists happen to spell the
 * same names today. They are separate on purpose - what leaves an instance must not change because
 * a storage concern changed - and writing it out is what makes a new kind of system fail to compile
 * here rather than start travelling unannounced. A kind that is not disclosed says so with null.
 */
const asSomethingWeDisclose: Record<
	WorkTrackingSystemType,
	UsageDataWorkTrackingSystem | null
> = {
	AzureDevOps: "AzureDevOps",
	Jira: "Jira",
	Linear: "Linear",
	Csv: "Csv",
	ServiceNow: "ServiceNow",
	// Not offered to users yet, so nothing is said about it.
	KanbanAsCode: null,
};

/**
 * What saving a connection says, or null when it says nothing. Only one being set up counts: somebody changing a
 * password on a connection they have had for a year has not adopted anything.
 */
export const usageOfConnecting = ({
	id,
	workTrackingSystem,
}: Pick<
	IWorkTrackingSystemConnection,
	"id" | "workTrackingSystem"
>): UsageDataCapabilityUse | null => {
	const disclosed = asSomethingWeDisclose[workTrackingSystem];
	return id === null && disclosed !== null
		? {
				name: UsageDataEventName.WorkTrackingSystemConnected,
				workTrackingSystem: disclosed,
			}
		: null;
};

/**
 * Which Type a report is, said in the words usage data publishes. Written out so that a new Type fails
 * to compile here until somebody decides what it discloses, rather than travelling unannounced.
 */
const reportTemplateWeDisclose: Record<
	ReportTemplateKey,
	UsageDataReportTemplate
> = {
	"then-and-now": "ThenAndNow",
	metrics: "Metrics",
};

export const usageDataReportTemplateFor = (
	template: ReportTemplateKey,
): UsageDataReportTemplate => reportTemplateWeDisclose[template];

/** The same, for a Type as the server sends it: one this version does not know discloses nothing. */
export const usageDataReportTemplateOf = (
	templateKey: string,
): UsageDataReportTemplate | undefined =>
	Object.entries(reportTemplateWeDisclose).find(
		([key]) => key === templateKey,
	)?.[1];

/** The same for the metrics a report shows, so that a new metric fails to compile here until somebody decides. */
const reportSectionWeDisclose: Record<ReportMetricKey, UsageDataReportSection> =
	{
		wip: "Wip",
		"cycle-time": "CycleTime",
		"work-item-age": "WorkItemAge",
		throughput: "Throughput",
		arrivals: "Arrivals",
	};

export const usageDataReportSectionsFor = (
	shownMetrics: readonly ReportMetricKey[],
): UsageDataReportSection[] =>
	shownMetrics.map((key) => reportSectionWeDisclose[key]);

/**
 * How a screen says that somebody used something, rather than that somebody looked at something.
 *
 * It is a hook rather than a plain function because what decides whether anything is recorded is
 * the answer this instance gave about this browser, and that answer lives in React state that is
 * refreshed on a clock. A plain function would have to read a token lying around instead - and a
 * browser that refused holds one of those too, so it would collect on behalf of exactly the person
 * who asked us not to.
 *
 * Handing a call site a function that quietly does nothing is the point: every screen calls it the
 * same way, and none of them has to carry a branch about consent that could be got wrong. It answers
 * whether the use was recorded, for a screen that reports something once and must not spend that once
 * before this browser's answer has arrived.
 */
export const useUsageDataReporter = (): ((
	use: UsageDataCapabilityUse,
) => boolean) => {
	const consent = useUsageDataConsentIfKnown();

	// What decides is the answer the server gave about this browser, never whether a token is lying
	// around. Refusing mints a token too, so a browser that said no holds one - and an answer that
	// has not arrived yet is not a yes either, nor is a screen mounted where nothing asked.
	const isSending = consent?.indicatorState === "sending";

	return useCallback(
		(use: UsageDataCapabilityUse): boolean => {
			if (!isSending) {
				return false;
			}

			notice({ ...use, noticedAt: Date.now() });
			return true;
		},
		[isSending],
	);
};
