import { Box, Typography } from "@mui/material";
import type React from "react";
import { memo, useCallback } from "react";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	type LargeChartKey,
	PrintedChart,
	PrintedCharts,
	type UnitKey,
} from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import { rangeLineOf } from "../metricsReport/metricsReportLines";
import { drawnSectionsOf, NOTHING_KNOWN } from "../metricsReport/reportCharts";
import PrintedPages from "./PrintedPages";
import type { PrintedDocumentProps, TellSection } from "./printedReportType";
import type { PrintLoadState } from "./printLoadState";

/**
 * The text width of A4 within the margins, which fits Letter too, and low enough for a sheet turned on its side, where the
 * chart then stays whole at the same size.
 */
const WHOLE_CHART = { width: "186mm", height: "120mm", breakInside: "avoid" };
const ON_A_PAGE_OF_ITS_OWN = { ...WHOLE_CHART, breakBefore: "page" };

const loadStates: Record<WidgetStatus, PrintLoadState> = {
	loading: "pending",
	ready: "loaded",
	error: "failed",
};

interface SectionProps {
	readonly id: string;
	readonly chart: LargeChartKey;
	readonly unit: UnitKey;
	readonly range: { readonly from: string; readonly to: string };
	readonly tellSection: TellSection;
}

const Section: React.FC<SectionProps> = ({ id, tellSection, ...chart }) => {
	const tell = useCallback(
		(status: WidgetStatus) => tellSection(id, loadStates[status]),
		[id, tellSection],
	);
	return <PrintedChart {...chart} tell={tell} />;
};

/** A metrics report as it goes on paper: its days in the line, and each chart on a page of its own. */
const PrintedMetricsReport: React.FC<PrintedDocumentProps<IMetricsReport>> = ({
	report,
	tellSection,
	...pages
}) => {
	const { from, to } = report.metrics;
	const drawn = drawnSectionsOf(report.metrics);

	return (
		<PrintedPages
			{...pages}
			report={report}
			daysCovered={rangeLineOf(report.metrics)}
			notesStartAPage
		>
			<PrintedCharts>
				{drawn.length === 0 && (
					<Typography color="text.secondary">{NOTHING_KNOWN}</Typography>
				)}
				{drawn.map(({ id, chart }, index) => (
					<Box key={id} sx={index === 0 ? WHOLE_CHART : ON_A_PAGE_OF_ITS_OWN}>
						<Section
							id={id}
							chart={chart}
							unit={{ level: report.ownerLevel, number: report.ownerId }}
							range={{ from, to }}
							tellSection={tellSection}
						/>
					</Box>
				))}
			</PrintedCharts>
		</PrintedPages>
	);
};

// Whatever holds the printed report draws again as the export moves on, such as when the dialog is asked for; the
// report itself has not changed, so its charts are not drawn again under the print dialog.
export default memo(PrintedMetricsReport);
