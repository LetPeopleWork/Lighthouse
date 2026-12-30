import { Box, Typography } from "@mui/material";
import type React from "react";
import { memo, useEffect, useState } from "react";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	type LargeChartKey,
	PrintedChart,
	PrintedCharts,
	type UnitKey,
	useItemFields,
} from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import ItemListTable, { showsAField } from "../metricsReport/ItemListTable";
import { rangeLineOf } from "../metricsReport/metricsReportLines";
import { drawnSectionsOf, NOTHING_KNOWN } from "../metricsReport/reportCharts";
import type { NamedSection } from "../metricsReport/sectionName";
import { useShownSections } from "../metricsReport/useShownSections";
import PrintedPages from "./PrintedPages";
import type { PrintedDocumentProps, TellSection } from "./printedReportType";
import type { PrintLoadState } from "./printLoadState";

/**
 * Low enough for two charts to share a page: Letter, the lower of the two usual papers, leaves about 206mm under the report's
 * name, the gap between the charts takes 4mm, and a name on two lines another 11mm. A sheet turned on its side holds one, at
 * the same size.
 */
const WHOLE_CHART = { height: "95mm", breakInside: "avoid" };

/**
 * The text width of A4 within the margins, which fits Letter too. The room for a list takes half of it, and none while the chart
 * has no list. Only the chart has a height, so a long list goes on to the next page and never runs into the next section.
 */
const SECTION = {
	width: "186mm",
	display: "grid",
	gridAutoFlow: "column",
	gridAutoColumns: "minmax(0, 1fr)",
	alignItems: "start",
};
const ROOM_FOR_THE_LIST = {
	"&:empty": { display: "none" },
	"& tr": { breakInside: "avoid" },
};

const LIST_ALONE = { width: "186mm" };
/** A heading never stands at the foot of a page with its list on the next. */
const HEADING_OF_A_LIST = { ...LIST_ALONE, breakAfter: "avoid" };

const fieldsStatusOf = ({
	isPending,
	isFailed,
}: ReturnType<typeof useItemFields>): WidgetStatus => {
	if (isFailed) return "error";
	return isPending ? "loading" : "ready";
};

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
	readonly section: NamedSection;
	readonly sections: readonly NamedSection[];
}

const Section: React.FC<SectionProps> = ({
	id,
	tellSection,
	section,
	sections,
	...chart
}) => {
	const shownAs = useShownSections(chart.unit, sections);
	const [room, setRoom] = useState<HTMLElement | null>(null);
	const { list } = section;
	const isChartHidden = section.showChart === false && !!list;
	const fields = useItemFields(chart.unit, chart.range, showsAField(list));
	const [chartStatus, setChartStatus] = useState<WidgetStatus>("loading");
	const status = combineWidgetStatuses([chartStatus, fieldsStatusOf(fields)]);
	useEffect(
		() => tellSection(id, loadStates[status]),
		[id, status, tellSection],
	);
	return (
		<PrintedChart
			{...chart}
			{...shownAs(section)}
			tell={setChartStatus}
			roomForTheList={room}
			renderPrinted={({ heading, chart: drawn, behind }) => (
				<>
					{isChartHidden && behind ? (
						<Box sx={HEADING_OF_A_LIST}>{heading}</Box>
					) : (
						<Box sx={SECTION}>
							<Box sx={WHOLE_CHART}>{drawn}</Box>
							<Box ref={setRoom} sx={ROOM_FOR_THE_LIST} />
						</Box>
					)}
					{list && behind && (
						<Box sx={LIST_ALONE}>
							<ItemListTable
								unit={chart.unit}
								list={list}
								behind={behind}
								fields={fields}
							/>
						</Box>
					)}
				</>
			)}
		/>
	);
};

/** A metrics report as it goes on paper: its days in the line, and its charts one below the other, none split between two pages. */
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
		>
			<PrintedCharts>
				{drawn.length === 0 && (
					<Typography color="text.secondary">{NOTHING_KNOWN}</Typography>
				)}
				{drawn.map(({ id, chart, section }) => (
					<Section
						key={id}
						id={id}
						chart={chart}
						unit={{ level: report.ownerLevel, number: report.ownerId }}
						range={{ from, to }}
						tellSection={tellSection}
						section={section}
						sections={report.metrics.sections}
					/>
				))}
			</PrintedCharts>
		</PrintedPages>
	);
};

// Whatever holds the printed report draws again as the export moves on, such as when the dialog is asked for; the
// report itself has not changed, so its charts are not drawn again under the print dialog.
export default memo(PrintedMetricsReport);
