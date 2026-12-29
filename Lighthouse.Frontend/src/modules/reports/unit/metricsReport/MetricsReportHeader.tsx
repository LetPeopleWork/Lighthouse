import { Box, Typography } from "@mui/material";
import type React from "react";
import { type UnitKey, useChartUnit } from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import { rangeLineOf, updatedLineOf } from "./metricsReportLines";

const LOADING = "Data updated …";
const COULD_NOT_LOAD = "Could not load when the data was updated";

const useUpdatedLine = (unitKey: UnitKey): string => {
	const { unit, status } = useChartUnit(unitKey);
	if (status === "error") return COULD_NOT_LOAD;
	return unit === null || status === "loading"
		? LOADING
		: updatedLineOf(unit.updatedAt);
};

/** Which days the report covers and how current its data is. */
const MetricsReportHeader: React.FC<{
	readonly report: IMetricsReport;
	readonly unit: UnitKey;
}> = ({ report, unit }) => (
	<Box sx={{ display: "flex", flexWrap: "wrap", columnGap: 2 }}>
		<Typography color="text.secondary">
			{rangeLineOf(report.metrics)}
		</Typography>
		<Typography color="text.secondary">{useUpdatedLine(unit)}</Typography>
	</Box>
);

export default MetricsReportHeader;
