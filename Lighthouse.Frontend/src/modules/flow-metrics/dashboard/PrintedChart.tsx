import { Box, Typography } from "@mui/material";
import { useEffect, useMemo } from "react";
import {
	type ChartSettings,
	ChartSettingsContext,
} from "../../../components/Common/Charts/chartSettings";
import { PaperContext } from "../../../components/Common/Charts/paperContext";
import { useChartName } from "../../../hooks/useChartHeading";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type { ChartUnit, UnitKey } from "../charts/chartUnit";
import { useChartUnit } from "../charts/useChartUnit";
import type { DayRange } from "../reads/metricRead";
import { type ChartWidgetDefinition, chartWidgets } from "./chartWidgets";
import type { LargeChartKey } from "./largeCharts";
import { WordsOfUnit } from "./WordsOfUnit";
import { WITHOUT_ITS_OWN_TITLE } from "./withoutItsOwnTitle";

const NAME_ABOVE_THE_CHART = {
	height: "100%",
	display: "flex",
	flexDirection: "column",
};
const WHAT_THE_NAME_LEAVES = {
	...WITHOUT_ITS_OWN_TITLE,
	flex: 1,
	minHeight: 0,
};

type Tell = {
	/** Hears how far the chart is, each time that changes. */
	readonly tell: (status: WidgetStatus) => void;
};

const Told = ({ status, tell }: Tell & { readonly status: WidgetStatus }) => {
	useEffect(() => tell(status), [status, tell]);
	return null;
};

type DrawnChartProps = Tell & {
	readonly chart: LargeChartKey;
	readonly unit: ChartUnit;
	readonly unitStatus: WidgetStatus;
	readonly range: DayRange;
	readonly roomForTheList: HTMLElement | null;
	readonly headingOf?: (chartName: string) => string;
};

const DrawnChart = ({
	chart,
	unit,
	unitStatus,
	range,
	tell,
	roomForTheList,
	headingOf,
}: DrawnChartProps) => {
	const useChart: ChartWidgetDefinition["useChart"] =
		chartWidgets[chart].useChart;
	const { status, body, isIncomplete = false } = useChart(unit, range);
	const chartName = useChartName(
		chart,
		useLevelItemWords()(unit.level).itemPlural,
	);
	const paper = useMemo(() => ({ roomForTheList }), [roomForTheList]);
	return (
		<Box sx={NAME_ABOVE_THE_CHART}>
			<Typography variant="h6">
				{headingOf?.(chartName) ?? chartName}
			</Typography>
			<Box sx={WHAT_THE_NAME_LEAVES}>
				<PaperContext value={paper}>{body}</PaperContext>
			</Box>
			<Told
				status={combineWidgetStatuses([
					unitStatus,
					status,
					isIncomplete ? "error" : "ready",
				])}
				tell={tell}
			/>
		</Box>
	);
};

type PrintedChartProps = Tell & {
	readonly chart: LargeChartKey;
	readonly unit: UnitKey;
	readonly range: DayRange;
	/** Where the chart puts a list that may be longer than the chart is high; null until it is on the page. */
	readonly roomForTheList: HTMLElement | null;
	readonly headingOf?: (chartName: string) => string;
	/** What the report says the chart shows. */
	readonly settings?: ChartSettings;
};

/**
 * A large chart on paper: its name, also when there is nothing to draw, and what the chart draws below its own title. It asks at
 * once wherever on the page it stands, and whoever prints it hears how far it is. A chart that lacks something counts as failed, because paper cannot say so.
 */
export const PrintedChart = ({
	chart,
	unit,
	range,
	tell,
	roomForTheList,
	headingOf,
	settings,
}: PrintedChartProps) => {
	const { unit: chartUnit, status } = useChartUnit(unit);
	return (
		<WordsOfUnit level={unit.level}>
			{chartUnit === null ? (
				<Told status={status} tell={tell} />
			) : (
				<ChartSettingsContext value={settings ?? null}>
					<DrawnChart
						chart={chart}
						unit={chartUnit}
						unitStatus={status}
						range={range}
						tell={tell}
						roomForTheList={roomForTheList}
						headingOf={headingOf}
					/>
				</ChartSettingsContext>
			)}
		</WordsOfUnit>
	);
};
