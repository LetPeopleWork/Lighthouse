import { Stack, Typography } from "@mui/material";
import type React from "react";
import { ChartInAFrame, useItemFields } from "../../../flow-metrics";
import type { IMetricsReport } from "../../models/Report";
import ItemListTable, { showsAField } from "./ItemListTable";
import type { ListSettings } from "./itemList";
import MetricsReportHeader from "./MetricsReportHeader";
import { drawnSectionsOf, NOTHING_KNOWN } from "./reportCharts";
import { useShownSections } from "./useShownSections";

type ListedChartProps = Omit<
	React.ComponentProps<typeof ChartInAFrame>,
	"renderBelow"
> & { readonly list: ListSettings | null | undefined };

const ListedChart: React.FC<ListedChartProps> = ({ list, ...chart }) => {
	const fields = useItemFields(chart.unit, chart.range, showsAField(list));
	return (
		<ChartInAFrame
			{...chart}
			renderBelow={
				list
					? (behind) => (
							<ItemListTable
								unit={chart.unit}
								list={list}
								behind={behind}
								fields={fields}
							/>
						)
					: undefined
			}
		/>
	);
};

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
				<ListedChart
					key={id}
					{...shownAs(section)}
					list={section.list}
					isChartHidden={section.showChart === false && !!section.list}
					chart={chart}
					unit={unit}
					range={{ from, to }}
				/>
			))}
		</Stack>
	);
};

export default MetricsReport;
