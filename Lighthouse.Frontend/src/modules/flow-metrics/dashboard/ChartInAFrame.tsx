import { Box, Paper, Typography } from "@mui/material";
import { type ReactNode, useMemo, useState } from "react";
import {
	type ChartSettings,
	ChartSettingsContext,
} from "../../../components/Common/Charts/chartSettings";
import { WidgetHeaderSlotContext } from "../../../components/Common/Charts/widgetHeaderSlot";
import InfoPopoverButton from "../../../components/Common/InfoPopoverButton/InfoPopoverButton";
import { useChartName } from "../../../hooks/useChartHeading";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import { useNearViewport } from "../../../hooks/useNearViewport";
import { WidgetBody } from "../../../pages/Common/MetricsView/WidgetShell";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type { ChartUnit, UnitKey } from "../charts/chartUnit";
import type { ChartView } from "../charts/standAloneChart";
import { useChartUnit } from "../charts/useChartUnit";
import { type DayRange, questionOf } from "../reads/metricRead";
import { useAskAgain } from "../reads/useAskAgain";
import { type ChartWidgetDefinition, chartWidgets } from "./chartWidgets";
import type { LargeChartKey } from "./largeCharts";
import { useChartInfo } from "./useChartInfo";
import { WordsOfUnit } from "./WordsOfUnit";
import { WITHOUT_ITS_OWN_TITLE } from "./withoutItsOwnTitle";

/** As high as a large chart stands on the Metrics tab, also before there is one, so nothing moves when it arrives. */
const FRAME_HEIGHT = 564;
const COULD_NOT_LOAD = "Could not load.";

type ChartInAFrameProps = {
	readonly chart: LargeChartKey;
	readonly unit: UnitKey;
	readonly range: DayRange;
	/** What a report calls the chart; without it the chart goes by its own name. */
	readonly headingOf?: (chartName: string) => string;
	/** Set where a report says what the chart shows; the reader then has nothing to change. */
	readonly settings?: ChartSettings;
};

type InsideTheFrameProps = Pick<
	ChartInAFrameProps,
	"chart" | "unit" | "headingOf"
> &
	Pick<ChartView, "status" | "hasContentToDim" | "body">;

const InsideTheFrame = ({
	chart,
	unit,
	headingOf,
	status,
	hasContentToDim,
	body,
}: InsideTheFrameProps) => {
	const chartName = useChartName(
		chart,
		useLevelItemWords()(unit.level).itemPlural,
	);
	const name = headingOf?.(chartName) ?? chartName;
	const info = useChartInfo(unit)(chart);
	const askAgain = useAskAgain(unit);
	const [headerSlot, setHeaderSlot] = useState<ReactNode>(null);
	const frameIsReady = status === "ready";
	const headerSlotOffer = useMemo(
		() => ({ offer: setHeaderSlot, frameIsReady }),
		[frameIsReady],
	);
	const isOnScreen = frameIsReady || (status === "loading" && hasContentToDim);

	return (
		<>
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				<Typography
					variant="h6"
					sx={{ flex: "1 1 auto", overflowWrap: "break-word" }}
				>
					{name}
				</Typography>
				{isOnScreen && headerSlot && (
					<Box sx={{ flex: "0 1 auto", textAlign: "right" }}>{headerSlot}</Box>
				)}
				{info && (
					<InfoPopoverButton
						label={`About ${name}`}
						text={info.description}
						learnMoreUrl={info.learnMoreUrl}
					/>
				)}
			</Box>
			<WidgetBody
				widgetKey={chart}
				status={status}
				hasContentToDim={hasContentToDim}
				failureMessage={COULD_NOT_LOAD}
				onRetry={askAgain}
			>
				<WidgetHeaderSlotContext value={headerSlotOffer}>
					<Box sx={WITHOUT_ITS_OWN_TITLE}>{body}</Box>
				</WidgetHeaderSlotContext>
			</WidgetBody>
		</>
	);
};

type ChartOfUnitProps = {
	readonly chart: LargeChartKey;
	readonly unit: ChartUnit;
	readonly unitStatus: WidgetStatus;
	readonly range: DayRange;
	readonly headingOf: ChartInAFrameProps["headingOf"];
};

const ChartOfUnit = ({
	chart,
	unit,
	unitStatus,
	range,
	headingOf,
}: ChartOfUnitProps) => {
	const useChart: ChartWidgetDefinition["useChart"] =
		chartWidgets[chart].useChart;
	const { status, hasContentToDim, body } = useChart(unit, range);
	return (
		<InsideTheFrame
			chart={chart}
			unit={unit}
			headingOf={headingOf}
			status={combineWidgetStatuses([unitStatus, status])}
			hasContentToDim={hasContentToDim}
			body={body}
		/>
	);
};

/**
 * A large chart of the Metrics tab on a page of its own: given which chart, unit and days, it finds out the rest once the reader
 * comes near it. It explains the chart and offers Retry, and has none of the tab's list, trend and rating.
 */
export const ChartInAFrame = ({
	chart,
	unit,
	range,
	headingOf,
	settings,
}: ChartInAFrameProps) => {
	const { ref, isNear } = useNearViewport<HTMLDivElement>();
	const { unit: chartUnit, status } = useChartUnit(unit);

	return (
		<WordsOfUnit level={unit.level}>
			<Paper
				ref={ref}
				variant="outlined"
				sx={{
					height: FRAME_HEIGHT,
					overflow: "auto",
					display: "flex",
					flexDirection: "column",
					p: 1,
				}}
			>
				{isNear && chartUnit !== null ? (
					<ChartSettingsContext value={settings ?? null}>
						<ChartOfUnit
							// Other days start the chart anew, so nothing of the days before stands in while they load.
							key={`${chart}:${questionOf(unit, range)}`}
							chart={chart}
							unit={chartUnit}
							unitStatus={status}
							range={range}
							headingOf={headingOf}
						/>
					</ChartSettingsContext>
				) : (
					<InsideTheFrame
						chart={chart}
						unit={unit}
						headingOf={headingOf}
						status={status === "error" ? "error" : "loading"}
						hasContentToDim={false}
						body={null}
					/>
				)}
			</Paper>
		</WordsOfUnit>
	);
};
