import { Box, Paper, Typography } from "@mui/material";
import { type ReactNode, useMemo, useState } from "react";
import { WidgetHeaderSlotContext } from "../../../components/Common/Charts/widgetHeaderSlot";
import InfoPopoverButton from "../../../components/Common/InfoPopoverButton/InfoPopoverButton";
import { ChartNaming } from "../../../context/ChartNaming";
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
import type { DayRange } from "../reads/metricRead";
import { useAskAgain } from "../reads/useAskAgain";
import { type ChartWidgetDefinition, chartWidgets } from "./chartWidgets";
import type { LargeChartKey } from "./largeCharts";
import { useChartInfo } from "./useChartInfo";
import { WordsOfUnit } from "./WordsOfUnit";

/** As high as a large chart stands on the Metrics tab, also before there is one, so nothing moves when it arrives. */
const FRAME_HEIGHT = 564;
const COULD_NOT_LOAD = "Could not load.";

type ChartInAFrameProps = {
	readonly chart: LargeChartKey;
	readonly unit: UnitKey;
	readonly range: DayRange;
};

type InsideTheFrameProps = Pick<ChartInAFrameProps, "chart" | "unit"> &
	Pick<ChartView, "status" | "hasContentToDim" | "body" | "isUntitled">;

const InsideTheFrame = ({
	chart,
	unit,
	status,
	hasContentToDim,
	body,
	isUntitled = false,
}: InsideTheFrameProps) => {
	const name = useChartName(chart, useLevelItemWords()(unit.level).itemPlural);
	const info = useChartInfo(unit)(chart);
	const askAgain = useAskAgain(unit);
	const [headerSlot, setHeaderSlot] = useState<ReactNode>(null);
	const frameIsReady = status === "ready";
	const headerSlotOffer = useMemo(
		() => ({ offer: setHeaderSlot, frameIsReady }),
		[frameIsReady],
	);
	const isOnScreen = frameIsReady || (status === "loading" && hasContentToDim);
	const isTitledByTheChart = isOnScreen && !isUntitled;

	return (
		<>
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				{!isTitledByTheChart && <Typography variant="h6">{name}</Typography>}
				<Box sx={{ flex: 1 }} />
				{isOnScreen && headerSlot}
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
					{body}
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
};

const ChartOfUnit = ({ chart, unit, unitStatus, range }: ChartOfUnitProps) => {
	const useChart: ChartWidgetDefinition["useChart"] =
		chartWidgets[chart].useChart;
	const { status, hasContentToDim, body, isUntitled } = useChart(unit, range);
	return (
		<InsideTheFrame
			chart={chart}
			unit={unit}
			status={combineWidgetStatuses([unitStatus, status])}
			hasContentToDim={hasContentToDim}
			body={body}
			isUntitled={isUntitled}
		/>
	);
};

/**
 * A large chart of the Metrics tab on a page of its own: given which chart, unit and days, it finds out the rest once the reader
 * comes near it. It explains the chart and offers Retry, and has none of the tab's list, trend and rating.
 */
export const ChartInAFrame = ({ chart, unit, range }: ChartInAFrameProps) => {
	const { ref, isNear } = useNearViewport<HTMLDivElement>();
	const { unit: chartUnit, status } = useChartUnit(unit);

	return (
		<WordsOfUnit level={unit.level}>
			<ChartNaming value="name">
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
						<ChartOfUnit
							key={chart}
							chart={chart}
							unit={chartUnit}
							unitStatus={status}
							range={range}
						/>
					) : (
						<InsideTheFrame
							chart={chart}
							unit={unit}
							status={status === "error" ? "error" : "loading"}
							hasContentToDim={false}
							body={null}
						/>
					)}
				</Paper>
			</ChartNaming>
		</WordsOfUnit>
	);
};
