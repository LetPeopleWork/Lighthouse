import type React from "react";
import type { OpenedReport } from "../models/Report";
import MetricsReport from "./metricsReport/MetricsReport";
import ThenAndNowReport from "./ThenAndNowReport";

/** What a report of its type shows below its name and notes. */
const ReportContent: React.FC<{ readonly report: OpenedReport }> = ({
	report,
}) =>
	"metrics" in report ? (
		<MetricsReport report={report} />
	) : (
		<ThenAndNowReport report={report} />
	);

export default ReportContent;
