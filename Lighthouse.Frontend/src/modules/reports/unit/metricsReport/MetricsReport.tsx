import { Stack, Typography } from "@mui/material";
import type React from "react";
import { ChartInAFrame } from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import MetricsReportHeader from "./MetricsReportHeader";
import { chartNamed } from "./reportCharts";

const NOTHING_KNOWN =
	"This version can show none of the sections of this report.";

/** An open metrics report: its charts one below the other, each asking for its own data. */
const MetricsReport: React.FC<{ readonly report: IMetricsReport }> = ({
	report,
}) => {
	const unit = { level: report.ownerLevel, number: report.ownerId };
	const { from, to, sections } = report.metrics;
	const drawn = sections.flatMap(({ id, chart: name }) => {
		const chart = chartNamed(name);
		return chart === undefined ? [] : [{ id, chart }];
	});

	return (
		<Stack spacing={2}>
			<MetricsReportHeader report={report} unit={unit} />
			{drawn.length === 0 && (
				<Typography color="text.secondary">{NOTHING_KNOWN}</Typography>
			)}
			{drawn.map(({ id, chart }) => (
				<ChartInAFrame
					key={id}
					chart={chart}
					unit={unit}
					range={{ from, to }}
				/>
			))}
		</Stack>
	);
};

export default MetricsReport;
