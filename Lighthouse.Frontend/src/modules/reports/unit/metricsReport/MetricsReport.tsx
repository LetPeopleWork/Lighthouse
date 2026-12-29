import { Stack, Typography } from "@mui/material";
import type React from "react";
import { ChartInAFrame } from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import MetricsReportHeader from "./MetricsReportHeader";
import { drawnSectionsOf, NOTHING_KNOWN } from "./reportCharts";
import { useShownSections } from "./useSectionHeadings";

/** An open metrics report: its charts one below the other, each asking for its own data. */
const MetricsReport: React.FC<{ readonly report: IMetricsReport }> = ({
	report,
}) => {
	const unit = { level: report.ownerLevel, number: report.ownerId };
	const { from, to } = report.metrics;
	const drawn = drawnSectionsOf(report.metrics);
	const shownAs = useShownSections(unit, report.metrics.sections);

	return (
		<Stack spacing={2}>
			<MetricsReportHeader report={report} unit={unit} />
			{drawn.length === 0 && (
				<Typography color="text.secondary">{NOTHING_KNOWN}</Typography>
			)}
			{drawn.map(({ id, chart, section }) => (
				<ChartInAFrame
					key={id}
					{...shownAs(section)}
					chart={chart}
					unit={unit}
					range={{ from, to }}
				/>
			))}
		</Stack>
	);
};

export default MetricsReport;
