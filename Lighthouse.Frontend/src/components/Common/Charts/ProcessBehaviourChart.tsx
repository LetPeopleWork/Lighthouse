import {
	Box,
	Card,
	CardContent,
	Chip,
	Stack,
	Tooltip,
	Typography,
	useTheme,
} from "@mui/material";
import {
	ChartsContainer,
	ChartsReferenceLine,
	ChartsTooltip,
	ChartsXAxis,
	ChartsYAxis,
	LinePlot,
	type MarkElementProps,
	MarkPlot,
} from "@mui/x-charts";
import type React from "react";
import {
	createContext,
	useCallback,
	useContext,
	useMemo,
	useState,
} from "react";
import { useChartHeading } from "../../../hooks/useChartHeading";
import type {
	ProcessBehaviourChartData,
	ProcessBehaviourChartDataPoint,
	SpecialCauseType,
} from "../../../models/Metrics/ProcessBehaviourChartData";
import type { IWorkItem } from "../../../models/WorkItem";
import { labelledNowAndThen } from "../../../utils/charts/chartAxisUtils";
import type { LargeChart } from "../../../utils/charts/chartWords";
import WorkItemsDialog from "../WorkItemsDialog/WorkItemsDialog";
import type {
	WorkItemsDialogContextId,
	WorkItemsDialogOwnerKind,
} from "../WorkItemsDialog/workItemsDialogContexts";
import { useOwnToggle } from "./chartSettings";
import PbcBlackoutOverlay from "./PbcBlackoutOverlay";

const specialCauseColors: Record<SpecialCauseType, string> = {
	None: "",
	LargeChange: "#f44336",
	ModerateChange: "#ff9800",
	ModerateShift: "#ff9800",
	SmallShift: "#2196f3",
};

const specialCausePriority: SpecialCauseType[] = [
	"LargeChange",
	"ModerateChange",
	"ModerateShift",
	"SmallShift",
];

const specialCauseLabels: Record<SpecialCauseType, string> = {
	None: "",
	LargeChange: "Large Change",
	ModerateChange: "Moderate Change",
	ModerateShift: "Moderate Shift",
	SmallShift: "Small Shift",
};

const specialCauseTooltips: Record<SpecialCauseType, string> = {
	None: "",
	LargeChange:
		"A single point outside the natural process limits indicates an assignable cause with a dominant effect.",
	ModerateChange:
		"Two out of three successive values beyond one of the two sigma lines (on the same side of the average) signal a moderate process change.",
	ModerateShift:
		"Four out of five successive values beyond one of the one sigma lines (on the same side of the average) signal a moderate, sustained shift.",
	SmallShift:
		"Eight successive values on the same side of the average signal a small, sustained shift in the process.",
};

type SpecialCauseMarkContextValue = {
	readonly dataPoints: readonly ProcessBehaviourChartDataPoint[];
	readonly selectedCause: SpecialCauseType | null;
	readonly defaultColor: string;
};

const SpecialCauseMarkContext = createContext<SpecialCauseMarkContextValue>({
	dataPoints: [],
	selectedCause: null,
	defaultColor: "",
});

const getHighestPriorityCause = (
	causes: readonly SpecialCauseType[],
): SpecialCauseType | null => {
	for (const p of specialCausePriority) {
		if (causes.includes(p)) return p;
	}
	return null;
};

const SpecialCauseMark = (props: MarkElementProps) => {
	const { dataPoints, selectedCause, defaultColor } = useContext(
		SpecialCauseMarkContext,
	);
	const { x, y, dataIndex, color: _color, id: _id, ...rest } = props;

	const point = dataPoints[dataIndex];
	const causes = point?.specialCauses ?? [];
	const highestCause = getHighestPriorityCause(causes);

	const isHighlighted =
		selectedCause == null ? false : causes.includes(selectedCause);

	const displayCause =
		selectedCause != null && causes.includes(selectedCause)
			? selectedCause
			: highestCause;

	const fill =
		isHighlighted && displayCause
			? specialCauseColors[displayCause]
			: defaultColor;
	const radius = isHighlighted ? 6 : 4;

	return (
		<circle
			{...(rest as React.SVGProps<SVGCircleElement>)}
			cx={x}
			cy={y}
			r={radius}
			fill={fill}
			stroke={fill}
			strokeWidth={1}
			style={{ cursor: "pointer" }}
		/>
	);
};

export enum ProcessBehaviourChartType {
	Throughput,
	CycleTime,
	TotalWorkItemAge,
	WorkInProgress,
	FeatureSize,
	Arrivals,
}

const DIALOG_CONTEXT_OF_TYPE: Record<
	ProcessBehaviourChartType,
	WorkItemsDialogContextId
> = {
	[ProcessBehaviourChartType.Throughput]: "closedItems",
	[ProcessBehaviourChartType.CycleTime]: "closedItems",
	[ProcessBehaviourChartType.TotalWorkItemAge]: "inProgress",
	[ProcessBehaviourChartType.WorkInProgress]: "inProgress",
	[ProcessBehaviourChartType.FeatureSize]: "featureSize",
	[ProcessBehaviourChartType.Arrivals]: "arrivals",
};

// These two count what was in flight on the clicked day, so their items' ages are read on that day.
const MEASURES_AGE_ON_THE_CLICKED_DAY = new Set([
	ProcessBehaviourChartType.TotalWorkItemAge,
	ProcessBehaviourChartType.WorkInProgress,
]);

const chartOfType = {
	[ProcessBehaviourChartType.Throughput]: "throughputPbc",
	[ProcessBehaviourChartType.Arrivals]: "arrivalsPbc",
	[ProcessBehaviourChartType.WorkInProgress]: "wipPbc",
	[ProcessBehaviourChartType.TotalWorkItemAge]: "totalWorkItemAgePbc",
	[ProcessBehaviourChartType.CycleTime]: "cycleTimePbc",
	[ProcessBehaviourChartType.FeatureSize]: "featureSizePbc",
} as const satisfies Record<ProcessBehaviourChartType, LargeChart>;

interface ProcessBehaviourChartProps {
	data: ProcessBehaviourChartData;
	/** What the chart measures, which names the list behind a point. */
	title: string;
	workItemLookup?: Map<number, IWorkItem>;
	type: ProcessBehaviourChartType;
	filterToggle?: React.ReactNode;
	ownerKind: WorkItemsDialogOwnerKind;
	/** Said instead of the service's own reason when the range holds nothing to chart, in the words of the chart's items. */
	noDataText?: string;
}

const ProcessBehaviourChart: React.FC<ProcessBehaviourChartProps> = ({
	data,
	title,
	workItemLookup,
	type,
	filterToggle,
	ownerKind,
	noDataText,
}) => {
	const theme = useTheme();
	const heading = useChartHeading(chartOfType[type]);

	const [selectedSpecialCause, setSelectedSpecialCause] =
		useState<SpecialCauseType | null>(null);
	const [isDefaultApplied, setIsDefaultApplied] = useState(false);

	const [dialogOpen, setDialogOpen] = useState(false);
	const [dialogItems, setDialogItems] = useState<IWorkItem[]>([]);
	const [selectedDate, setSelectedDate] = useState<Date | null>(null);
	const [dialogTitle, setDialogTitle] = useState("");

	const useEqualSpacing = useMemo(() => {
		return (
			type === ProcessBehaviourChartType.CycleTime ||
			type === ProcessBehaviourChartType.FeatureSize
		);
	}, [type]);

	const availableSpecialCauses = useMemo(() => {
		if (data.status !== "Ready") return new Set<SpecialCauseType>();
		const types = new Set<SpecialCauseType>();
		for (const point of data.dataPoints) {
			for (const cause of point.specialCauses) {
				if (cause !== "None") {
					types.add(cause);
				}
			}
		}
		return types;
	}, [data]);

	const hasAnySpecialCause = availableSpecialCauses.size > 0;

	if (hasAnySpecialCause && !isDefaultApplied) {
		const defaultCause = specialCausePriority.find((cause) =>
			availableSpecialCauses.has(cause),
		);
		if (defaultCause) {
			setSelectedSpecialCause(defaultCause);
		}
		setIsDefaultApplied(true);
	}

	const handleChipClick = useCallback(
		(cause: SpecialCauseType) => {
			if (!availableSpecialCauses.has(cause)) return;
			setSelectedSpecialCause((prev) => (prev === cause ? null : cause));
		},
		[availableSpecialCauses],
	);

	const causeToggleOf = useOwnToggle(handleChipClick);
	// Where nobody can choose a cause, the legend only names the one that is highlighted.
	const causesInLegend = specialCausePriority.filter(
		(cause) => causeToggleOf(cause) || cause === selectedSpecialCause,
	);

	const neutralColor = theme.palette.text.secondary;
	const defaultColor = theme.palette.primary.main;

	const markContext = useMemo<SpecialCauseMarkContextValue>(
		() => ({
			dataPoints: data.dataPoints,
			selectedCause: selectedSpecialCause,
			defaultColor,
		}),
		[data.dataPoints, selectedSpecialCause, defaultColor],
	);

	const chartData = useMemo(() => {
		if (data.status !== "Ready" || data.dataPoints.length === 0) {
			return {
				xValues: [] as number[],
				yValues: [] as number[],
			};
		}

		const xValues = useEqualSpacing
			? data.dataPoints.map((_, index) => index)
			: data.dataPoints.map((p) => new Date(p.xValue).getTime());
		const yValues = data.dataPoints.map((p) => p.yValue);

		return { xValues, yValues };
	}, [data, useEqualSpacing]);

	const yAxisMax = useMemo(() => {
		if (chartData.yValues.length === 0) {
			return 10;
		}

		const maxValue = Math.max(
			...chartData.yValues,
			data.upperNaturalProcessLimit,
			data.average,
		);

		return maxValue * 1.1;
	}, [chartData.yValues, data.upperNaturalProcessLimit, data.average]);

	const handleDotClick = useCallback(
		(_event: React.MouseEvent, params: { dataIndex?: number }) => {
			const dataIndex = params.dataIndex;
			if (
				dataIndex == null ||
				dataIndex < 0 ||
				dataIndex >= data.dataPoints.length
			)
				return;

			const point = data.dataPoints[dataIndex];
			if (!point.workItemIds || point.workItemIds.length === 0) return;
			if (!workItemLookup || workItemLookup.size === 0) return;

			const resolvedItems: IWorkItem[] = [];
			for (const id of point.workItemIds) {
				const item = workItemLookup.get(id);
				if (item) {
					resolvedItems.push(item);
				}
			}

			if (resolvedItems.length === 0) return;

			const day = new Date(point.xValue);
			setDialogTitle(`${title} — ${day.toLocaleDateString()}`);

			setSelectedDate(day);

			setDialogItems(resolvedItems);
			setDialogOpen(true);
		},
		[data, workItemLookup, title],
	);

	if (data.status !== "Ready") {
		return (
			<Card sx={{ p: 2, borderRadius: 2 }}>
				<CardContent>
					<Typography variant="h6">{heading}</Typography>
					<Typography variant="body2" color="text.secondary">
						{data.status === "InsufficientData" && noDataText !== undefined
							? noDataText
							: data.statusReason}
					</Typography>
				</CardContent>
			</Card>
		);
	}

	if (data.dataPoints.length === 0) {
		return (
			<Card sx={{ p: 2, borderRadius: 2 }}>
				<CardContent>
					<Typography variant="h6">{heading}</Typography>
					<Typography variant="body2" color="text.secondary">
						{noDataText ?? "No data available"}
					</Typography>
				</CardContent>
			</Card>
		);
	}

	return (
		<>
			<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
				<CardContent
					sx={{ height: "100%", display: "flex", flexDirection: "column" }}
				>
					<Stack
						direction="row"
						sx={{
							justifyContent: "space-between",
							alignItems: "center",
							mb: 1,
						}}
					>
						<Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
							<Typography variant="h6">{heading}</Typography>
							{filterToggle}
						</Stack>
						{hasAnySpecialCause && (
							<Stack direction="row" spacing={0.5}>
								{causesInLegend.map((cause) => {
									const isAvailable = availableSpecialCauses.has(cause);
									const isSelected = selectedSpecialCause === cause;
									const chipColor = specialCauseColors[cause];

									const chip = (
										<Chip
											key={cause}
											label={specialCauseLabels[cause]}
											size="small"
											disabled={!isAvailable}
											onClick={causeToggleOf(cause)}
											aria-pressed={
												causeToggleOf(cause) ? isSelected : undefined
											}
											aria-disabled={!isAvailable}
											sx={{
												backgroundColor: isSelected ? chipColor : "transparent",
												color: isSelected
													? theme.palette.common.white
													: chipColor,
												border: `1px solid ${chipColor}`,
												opacity: isAvailable ? 1 : 0.5,
												"&:hover": {
													backgroundColor: isSelected
														? chipColor
														: `${chipColor}22`,
												},
											}}
										/>
									);

									return isAvailable ? (
										<Tooltip key={cause} title={specialCauseTooltips[cause]}>
											{chip}
										</Tooltip>
									) : (
										<Tooltip key={cause} title="No matching data points">
											<span>{chip}</span>
										</Tooltip>
									);
								})}
							</Stack>
						)}
					</Stack>

					<Box sx={{ flex: 1, minHeight: 0 }}>
						<SpecialCauseMarkContext.Provider value={markContext}>
							<ChartsContainer
								xAxis={[
									useEqualSpacing
										? {
												id: "xAxis" as const,
												data: chartData.xValues,
												scaleType: "band" as const,
												valueFormatter: labelledNowAndThen(
													chartData.xValues,
													(value) =>
														new Date(
															data.dataPoints[value].xValue,
														).toLocaleDateString(),
												),
											}
										: {
												id: "xAxis" as const,
												data: chartData.xValues,
												scaleType: "time" as const,
												valueFormatter: (value: number) =>
													new Date(value).toLocaleDateString(),
											},
								]}
								yAxis={[
									{
										id: "yAxis",
										min: 0,
										max: yAxisMax,
									},
								]}
								series={[
									{
										type: "line",
										data: chartData.yValues,
										color: defaultColor,
										showMark: true,
										valueFormatter: (
											value: number | null,
											params: { dataIndex: number },
										) => {
											if (!useEqualSpacing) {
												return `${value}`;
											}

											const index = params?.dataIndex ?? 0;
											const point = data.dataPoints[index];

											if (!point || !workItemLookup) {
												return `${value}`;
											}

											const itemId = point.workItemIds?.[0];
											const item =
												itemId == null ? undefined : workItemLookup.get(itemId);

											if (!item) {
												return `${value}`;
											}

											return `${item.referenceId}: ${item.name}`;
										},
									},
								]}
								sx={{ flex: 1, minHeight: 0, height: "100%" }}
							>
								<ChartsXAxis axisId="xAxis" />
								<ChartsYAxis axisId="yAxis" />
								<PbcBlackoutOverlay
									dataPoints={data.dataPoints}
									useEqualSpacing={useEqualSpacing}
								/>
								<LinePlot />
								<MarkPlot
									slots={{ mark: SpecialCauseMark }}
									onItemClick={handleDotClick}
								/>
								<ChartsTooltip />

								<ChartsReferenceLine
									y={data.average}
									label={`Average = ${data.average.toFixed(0)}`}
									labelAlign="end"
									lineStyle={{
										stroke: neutralColor,
										strokeWidth: 1.5,
										strokeDasharray: "5 5",
									}}
									labelStyle={{
										fill: neutralColor,
									}}
								/>

								<ChartsReferenceLine
									y={data.upperNaturalProcessLimit}
									label={`UNPL = ${data.upperNaturalProcessLimit.toFixed(0)}`}
									labelAlign="end"
									lineStyle={{
										stroke: neutralColor,
										strokeWidth: 1.5,
										strokeDasharray: "3 3",
									}}
									labelStyle={{
										fill: neutralColor,
									}}
								/>

								{data.lowerNaturalProcessLimit > 0 && (
									<ChartsReferenceLine
										y={data.lowerNaturalProcessLimit}
										label={`LNPL = ${data.lowerNaturalProcessLimit.toFixed(0)}`}
										labelAlign="end"
										lineStyle={{
											stroke: neutralColor,
											strokeWidth: 1.5,
											strokeDasharray: "3 3",
										}}
										labelStyle={{
											fill: neutralColor,
										}}
									/>
								)}
							</ChartsContainer>
						</SpecialCauseMarkContext.Provider>
					</Box>
				</CardContent>
			</Card>

			<WorkItemsDialog
				title={dialogTitle}
				items={dialogItems}
				open={dialogOpen}
				onClose={() => setDialogOpen(false)}
				context={DIALOG_CONTEXT_OF_TYPE[type]}
				ownerKind={ownerKind}
				ageOn={
					MEASURES_AGE_ON_THE_CLICKED_DAY.has(type)
						? (selectedDate ?? undefined)
						: undefined
				}
			/>
		</>
	);
};

export default ProcessBehaviourChart;
