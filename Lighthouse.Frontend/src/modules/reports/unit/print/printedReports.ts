import type { OpenedReport } from "../../models/Report";
import { chartLabelOf } from "../metricsReport/chartLabel";
import { drawnSectionsOf } from "../metricsReport/reportCharts";
import { itemWordsOfUnit } from "../wizard/itemWordsOfUnit";
import type { ReportByType, ReportTypeOfWizard } from "../wizard/reportTypes";
import PrintedMetricsReport from "./PrintedMetricsReport";
import type { PrintedReportType } from "./printedReportType";
import ReportPrintDocument from "./ReportPrintDocument";

const printedReports: {
	[K in ReportTypeOfWizard]: PrintedReportType<ReportByType[K]>;
} = {
	// Its answer holds every number it shows.
	"then-and-now": { sectionsOf: () => [], Document: ReportPrintDocument },
	metrics: {
		sectionsOf: (
			{ ownerLevel: level, ownerId: id, metrics },
			{ getTerm, itemWordsOf },
		) => {
			const { itemPlural } = itemWordsOf(level);
			const itemWords = itemWordsOfUnit({ level, id }, itemPlural, getTerm);
			return drawnSectionsOf(metrics).map((section) => ({
				id: section.id,
				title: chartLabelOf(section.chart, { getTerm, itemWords }).name,
			}));
		},
		Document: PrintedMetricsReport,
	},
};

/** What the type of a printable report puts on paper. */
export const printedReportOf = <TReport extends OpenedReport>({
	templateKey,
}: TReport): PrintedReportType<TReport> =>
	// The key of a report says which of the reports it is, which its type leaves open.
	printedReports[
		templateKey as ReportTypeOfWizard
	] as unknown as PrintedReportType<TReport>;
