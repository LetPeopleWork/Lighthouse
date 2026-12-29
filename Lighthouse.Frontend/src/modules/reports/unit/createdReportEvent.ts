import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import {
	usageDataReportSectionsFor,
	usageDataReportTemplateFor,
} from "../../../services/UsageData/usageDataReporter";
import type { ReportMetricKey, ReportTemplateKey } from "../models/Report";

/** What the usage data hears of a created report: its type, and its sections where those are the listed metrics. */
export const createdReportEventOf = ({
	templateKey,
	shownMetricKeys,
}: {
	readonly templateKey: ReportTemplateKey;
	readonly shownMetricKeys: readonly ReportMetricKey[];
}) => {
	const event = {
		name: UsageDataEventName.ReportCreated,
		reportTemplate: usageDataReportTemplateFor(templateKey),
	};
	return templateKey === "then-and-now"
		? { ...event, reportSections: usageDataReportSectionsFor(shownMetricKeys) }
		: event;
};
