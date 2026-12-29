import {
	Card,
	CardContent,
	Stack,
	type Theme,
	ToggleButton,
	ToggleButtonGroup,
	Typography,
	useTheme,
} from "@mui/material";
import {
	ChartsContainer,
	ChartsReferenceLine,
	ChartsTooltip,
	ChartsXAxis,
	ChartsYAxis,
	type ScatterMarkerProps,
	ScatterPlot,
	type ScatterValueType,
} from "@mui/x-charts";
import type React from "react";
import { type JSX, useCallback, useEffect, useMemo, useState } from "react";
import { useChartHeading } from "../../../hooks/useChartHeading";
import { useChartVisibility } from "../../../hooks/useChartVisibility";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IWorkItem, StateCategory } from "../../../models/WorkItem";
import { useTerminology } from "../../../services/TerminologyContext";
import {
	dateValueFormatter,
	getMaxYAxisHeight,
	integerValueFormatter,
} from "../../../utils/charts/chartAxisUtils";
import {
	type BaseGroupedItem,
	getBubbleSize,
	renderMarkerButton,
	renderMarkerCircle,
} from "../../../utils/charts/scatterMarkerUtils";
import { getWorkItemName } from "../../../utils/featureName";
import { errorColor, getColorMapForKeys } from "../../../utils/theme/colors";
import { ForecastLevel } from "../Forecasts/ForecastLevel";
import HiddenItemsLine from "../WorkItemsDialog/HiddenItemsLine";
import WorkItemsDialog from "../WorkItemsDialog/WorkItemsDialog";
import type { WorkItemsDialogOwnerKind } from "../WorkItemsDialog/workItemsDialogContexts";
import { AT_FIRST, type ChartMode, useChartChoice } from "./chartSettings";
import LegendChip from "./LegendChip";
import PercentileLegend from "./PercentileLegend";

/** All the chart reads of a Feature, so that a row of any answer with a size can be plotted. */
type SizedItem = IWorkItem & Pick<IFeature, "size">;

interface IGroupedFeature extends BaseGroupedItem<SizedItem> {
	cycleTime: number;
	size: number;
	items: SizedItem[];
	state: string;
	hasBlockedItems?: boolean;
	type?: string;
	estimationValue?: number;
}

type ScatterDatum = {
	item?: Record<string, unknown>;
	color?: string;
	groupIndex?: number;
	groupKey?: string;
	x?: number;
	y?: number;
	[key: string]: unknown;
};

type ScatterPropsExtended = ScatterMarkerProps & {
	data?: ScatterDatum;
	datum?: ScatterDatum;
	item?: ScatterDatum;
	dataIndex?: number;
	seriesIndex?: number | string;
	seriesId?: string;
	color?: string;
};

type MarkerOptions = {
	seriesGroupedDataMap?: Map<string, IGroupedFeature[]>;
	theme: Theme;
	featuresTerm: string;
	colorMap: Record<string, string>;
	onShowItems: (items: SizedItem[]) => void;
	describeBubble: BubbleDescriber;
};

type BubbleText = { title: string; ariaLabel: string };

type BubbleDescriber = (featureCount: number, size: number) => BubbleText;

const describePortfolioBubble =
	(featuresTerm: string): BubbleDescriber =>
	(featureCount, size) => {
		const itemCountText = featureCount > 1 ? "s" : "";
		const featureTerm =
			featureCount > 1 ? featuresTerm : featuresTerm.slice(0, -1);
		return {
			title: `${featureCount} item${itemCountText} with size ${size} child items`,
			ariaLabel: `View ${featureCount} ${featureTerm} with size ${size} child items`,
		};
	};

const describeTeamBubble =
	(
		featureTerm: string,
		featuresTerm: string,
		teamWorkItems: string,
	): BubbleDescriber =>
	(featureCount, size) => {
		const features = featureCount === 1 ? featureTerm : featuresTerm;
		const share = `${featureCount} ${features} with ${size} of ${teamWorkItems}`;
		return { title: share, ariaLabel: `View ${share}` };
	};

const renderFallbackMarker = (
	props: ScatterPropsExtended,
	theme: Theme,
	featuresTerm: string,
): JSX.Element => {
	const providedColor = props.color;
	const fallbackColor = providedColor ?? theme.palette.primary.main;
	const fallbackSize = 6;

	return (
		<>
			{renderMarkerCircle({
				x: props.x,
				y: props.y,
				size: fallbackSize,
				color: fallbackColor,
				isHighlighted: props.isHighlighted,
				theme,
				title: `${featuresTerm} (unknown group) - click for details`,
			})}
			{renderMarkerButton({
				x: props.x,
				y: props.y,
				size: fallbackSize,
				ariaLabel: `View ${featuresTerm.toLowerCase()} details`,
				onClick: () => {},
			})}
		</>
	);
};

const ScatterMarker = (props: ScatterMarkerProps, options: MarkerOptions) => {
	const {
		seriesGroupedDataMap,
		theme,
		featuresTerm,
		colorMap,
		onShowItems,
		describeBubble,
	} = options;

	// v9: use seriesId (string) + dataIndex for direct lookup
	const group = (seriesGroupedDataMap?.get(props.seriesId) ?? [])[
		props.dataIndex
	];

	if (!group) {
		return renderFallbackMarker(
			props as ScatterPropsExtended,
			theme,
			featuresTerm,
		);
	}

	const bubbleSize = getBubbleSize(group.items.length);
	const stateCategory = group.items[0]?.stateCategory || group.state || "ToDo";
	const hasBlockedItems = group.items.some((i) => i.isBlocked);
	const bubbleColor = hasBlockedItems
		? errorColor
		: (props.color ?? colorMap[stateCategory] ?? theme.palette.primary.main);

	const handleOpenFeatures = () => {
		if (group.items.length > 0) {
			onShowItems(group.items);
		}
	};

	const { title, ariaLabel } = describeBubble(group.items.length, group.size);

	return (
		<>
			{renderMarkerCircle({
				x: props.x,
				y: props.y,
				size: bubbleSize,
				color: bubbleColor,
				isHighlighted: props.isHighlighted,
				theme,
				title,
			})}
			{renderMarkerButton({
				x: props.x,
				y: props.y,
				size: bubbleSize,
				ariaLabel,
				onClick: handleOpenFeatures,
			})}
		</>
	);
};

const getStateCategoryDisplayName = (stateCategory: StateCategory): string => {
	if (stateCategory === "ToDo") return "To Do";
	if (stateCategory === "Doing") return "In Progress";
	if (stateCategory === "Done") return "Done";
	return stateCategory;
};

const groupFeatures = (
	items: SizedItem[],
	estimationLookup?: Map<number, number>,
): IGroupedFeature[] => {
	const groups: Record<string, IGroupedFeature> = {};

	for (const item of items) {
		let cycleTime: number;
		if (item.stateCategory === "Done") {
			cycleTime = item.cycleTime ?? 0;
		} else if (item.stateCategory === "Doing") {
			cycleTime = item.workItemAge ?? 0;
		} else {
			cycleTime = 0;
		}

		const estimationValue = estimationLookup?.get(item.id);

		const key = `${item.stateCategory ?? item.state ?? "Unknown"}-${cycleTime}-${item.size}`;

		if (!groups[key]) {
			groups[key] = {
				cycleTime,
				size: item.size,
				items: [],
				state: item.stateCategory || item.state || "Unknown",
				estimationValue,
			};
		}

		groups[key].items.push(item);
	}

	return Object.values(groups);
};

interface FeatureSizeScatterPlotChartProps {
	sizeDataPoints: SizedItem[];
	/**
	 * How many more Features there are that the reader may not open; none when left out, null while
	 * nobody knows. Only a known 0 lets the chart say that there are no Features.
	 */
	hiddenCount?: number | null;
	sizePercentileValues?: IPercentileValue[];
	estimationData?: IFeatureSizeEstimationResponse;
	ownerKind: WorkItemsDialogOwnerKind;
}

const getClosedTimestamp = (item: SizedItem, fallbackToday: number): number => {
	if (item.stateCategory !== "Done") {
		return fallbackToday;
	}
	const closed = item.closedDate;
	if (closed instanceof Date && !Number.isNaN(closed.getTime())) {
		return closed.getTime();
	}
	return fallbackToday;
};

type SeriesDataPointOptions = {
	group: IGroupedFeature;
	allGroupedDataPoints: IGroupedFeature[];
	getGroupKey: (g: IGroupedFeature) => string;
	stateCategory: StateCategory;
	colorMap: Record<string, string>;
	theme: Theme;
	mode: ChartMode;
	today: number;
};

const createSeriesDataPoint = ({
	group,
	allGroupedDataPoints,
	getGroupKey,
	stateCategory,
	colorMap,
	theme,
	mode,
	today,
}: SeriesDataPointOptions) => {
	const hasBlockedItems = group.items.some((i) => i.isBlocked);
	const fillColor = hasBlockedItems
		? errorColor
		: colorMap[stateCategory] || theme.palette.primary.main;
	const idx = allGroupedDataPoints.indexOf(group);

	if (mode === "closedDate") {
		const representativeItem = group.items[0];
		const xValue = representativeItem
			? getClosedTimestamp(representativeItem, today)
			: today;
		return {
			x: xValue,
			y: group.size,
			groupIndex: idx,
			groupKey: getGroupKey(group),
			itemCount: group.items.length,
			color: fillColor,
		};
	}

	const yValue =
		mode === "estimation" && group.estimationValue !== undefined
			? group.estimationValue
			: group.cycleTime;

	return {
		x: group.size,
		y: yValue,
		groupIndex: idx,
		groupKey: getGroupKey(group),
		itemCount: group.items.length,
		color: fillColor,
	};
};

const formatSeriesValue = (
	item: ScatterValueType | null,
	allGroupedDataPoints: IGroupedFeature[],
	groupKeyMap: Map<string, number>,
	featuresTerm: string,
): string => {
	if (!item) return "";

	const groupIndexVal = (item as unknown as { groupIndex?: number })
		?.groupIndex;
	const itemKey = (item as unknown as { groupKey?: string })?.groupKey;

	let group: IGroupedFeature | undefined;
	if (typeof groupIndexVal === "number") {
		group = allGroupedDataPoints[groupIndexVal];
	}
	if (!group && typeof itemKey === "string") {
		const idx = groupKeyMap.get(itemKey);
		if (typeof idx === "number") {
			group = allGroupedDataPoints[idx];
		}
	}
	if (!group) return "";

	const numberOfClosedItems = group.items.length ?? 0;
	if (numberOfClosedItems === 1) {
		const single = group.items[0];
		return `${getWorkItemName(single.name, single.referenceId)} - ${single.state} (Click for details)`;
	}
	return `${numberOfClosedItems} Closed ${featuresTerm} (Click for details)`;
};

type YAxisLabelOptions = {
	isClosedDateMode: boolean;
	useEstimationYAxis: boolean;
	sizeAxisLabel: string;
	cycleTimeTerm: string;
	estimationUnit: string | null | undefined;
};

const getYAxisLabel = ({
	isClosedDateMode,
	useEstimationYAxis,
	sizeAxisLabel,
	cycleTimeTerm,
	estimationUnit,
}: YAxisLabelOptions): string => {
	if (isClosedDateMode) {
		return sizeAxisLabel;
	}
	if (useEstimationYAxis) {
		return estimationUnit ?? "Estimation";
	}
	return `${cycleTimeTerm} (days)`;
};

const FeatureSizeScatterPlotChart: React.FC<
	FeatureSizeScatterPlotChartProps
> = ({
	sizeDataPoints,
	hiddenCount = 0,
	sizePercentileValues = [],
	estimationData,
	ownerKind,
}) => {
	const theme = useTheme();
	const { getTerm } = useTerminology();
	const heading = useChartHeading("featureSize");
	const featuresTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	const cycleTimeTerm = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	const sizeTerm = "Size";
	const isTeam = ownerKind === "team";
	const teamWorkItems = `this ${getTerm(TERMINOLOGY_KEYS.TEAM)}'s ${getTerm(TERMINOLOGY_KEYS.WORK_ITEMS)}`;
	const sizeAxisLabel = isTeam
		? `${sizeTerm} (${teamWorkItems})`
		: `${sizeTerm} (Child Items)`;
	const describeBubble = isTeam
		? describeTeamBubble(
				getTerm(TERMINOLOGY_KEYS.FEATURE),
				featuresTerm,
				teamWorkItems,
			)
		: describePortfolioBubble(featuresTerm);

	const showEstimationToggle =
		estimationData?.status === "Ready" && !!estimationData?.estimationUnit;

	const [chartMode, setChartMode] = useChartChoice(
		"sizeAgainst",
		useState<ChartMode>(showEstimationToggle ? "estimation" : "cycleTime"),
	);

	const today = useMemo(() => Date.now(), []);
	const isClosedDateMode = chartMode === "closedDate";

	const estimationLookup = useMemo(() => {
		if (estimationData?.status !== "Ready") {
			return undefined;
		}
		const lookup = new Map<number, number>();
		for (const fe of estimationData.featureEstimations) {
			lookup.set(fe.featureId, fe.estimationNumericValue);
		}
		return lookup;
	}, [estimationData]);

	const useEstimationYAxis = chartMode === "estimation" && showEstimationToggle;

	const percentiles = sizePercentileValues ?? [];

	const [fixedXAxisMax, setFixedXAxisMax] = useState<number | null>(null);
	const [fixedYAxisMax, setFixedYAxisMax] = useState<number | null>(null);

	const stateCategories = useMemo(() => {
		const stateCategorySet = new Set<StateCategory>();
		for (const item of sizeDataPoints) {
			stateCategorySet.add(item.stateCategory);
		}
		const logicalOrder: StateCategory[] = ["ToDo", "Doing", "Done"];
		return logicalOrder.filter((state) => stateCategorySet.has(state));
	}, [sizeDataPoints]);

	const colorMap = useMemo(
		() => getColorMapForKeys(stateCategories),
		[stateCategories],
	);

	const {
		visiblePercentiles: ownPercentiles,
		togglePercentileVisibility: toggleOwnPercentile,
		visibleTypes: ownStateCategories,
		toggleTypeVisibility: toggleOwnStateCategory,
	} = useChartVisibility({
		percentiles,
		types: stateCategories,
		initialTypeVisibility: Object.fromEntries(
			stateCategories.map((state) => [state, AT_FIRST.states[state]]),
		) as Record<StateCategory, boolean>,
	});
	const [visiblePercentiles, togglePercentileVisibility] = useChartChoice(
		"percentileLines",
		[ownPercentiles, toggleOwnPercentile],
	);
	const [visibleStateCategories, toggleStateCategoryVisibility] =
		useChartChoice("states", [ownStateCategories, toggleOwnStateCategory]);

	useEffect(() => {
		if (sizeDataPoints.length === 0) {
			setFixedXAxisMax(null);
			setFixedYAxisMax(null);
			return;
		}

		if (isClosedDateMode) {
			setFixedXAxisMax(null);
			const sizeMax = getMaxYAxisHeight({
				percentiles,
				dataPoints: sizeDataPoints,
				getDataValue: (item) => item.size,
			});
			setFixedYAxisMax(sizeMax);
			return;
		}

		const xMax = getMaxYAxisHeight({
			percentiles,
			dataPoints: sizeDataPoints,
			getDataValue: (item) => item.size,
		});
		setFixedXAxisMax(xMax);

		if (useEstimationYAxis && estimationLookup) {
			const estimationValues = sizeDataPoints
				.map((item) => estimationLookup.get(item.id) ?? 0)
				.filter((v) => v > 0);
			const maxEstimation = Math.max(...estimationValues, 0);
			setFixedYAxisMax(maxEstimation * 1.1);
		} else {
			const cycleTimes = sizeDataPoints.map((item) => {
				if (item.stateCategory === "Done") {
					return item.cycleTime ?? 0;
				}
				if (item.stateCategory === "Doing") {
					return item.workItemAge ?? 0;
				}
				return 0;
			});
			const maxCycleTime = Math.max(...cycleTimes, 0);
			setFixedYAxisMax(maxCycleTime * 1.1);
		}
	}, [
		sizeDataPoints,
		percentiles,
		useEstimationYAxis,
		estimationLookup,
		isClosedDateMode,
	]);

	const allGroupedDataPoints = useMemo(
		() => groupFeatures(sizeDataPoints, estimationLookup),
		[sizeDataPoints, estimationLookup],
	);

	const getGroupKey = useCallback(
		(g: IGroupedFeature) => `${g.state}-${g.cycleTime}-${g.size}`,
		[],
	);

	const groupKeyMap = useMemo(
		() => new Map(allGroupedDataPoints.map((g, idx) => [getGroupKey(g), idx])),
		[allGroupedDataPoints, getGroupKey],
	);

	const groupedDataPoints = useMemo(() => {
		return allGroupedDataPoints.filter((group) => {
			return group.items.some((item) => {
				if (visibleStateCategories[item.stateCategory] === false) return false;

				if (
					item.stateCategory === "ToDo" &&
					(item.size === 0 || item.size === null)
				) {
					return false;
				}

				return item.size !== null;
			});
		});
	}, [allGroupedDataPoints, visibleStateCategories]);

	const [dialogOpen, setDialogOpen] = useState<boolean>(false);
	const [selectedItems, setSelectedItems] = useState<SizedItem[]>([]);

	const handleShowItems = useCallback((items: SizedItem[]) => {
		setSelectedItems(items);
		setDialogOpen(true);
	}, []);

	const dialogTitle =
		selectedItems.length && selectedItems[0]?.cycleTime !== null
			? `${featuresTerm} Details`
			: `Selected ${featuresTerm}`;

	const { series, seriesGroupedDataMap } = useMemo(() => {
		const dataMap = new Map<string, IGroupedFeature[]>();
		const keyMapMap = new Map<string, Map<string, number>>();

		const s = stateCategories
			.filter((state) => visibleStateCategories[state] !== false)
			.map((stateCategory, seriesIndex) => {
				const seriesGrouped = groupedDataPoints.filter(
					(g) =>
						(g.items[0]?.stateCategory || g.state || "ToDo") === stateCategory,
				);

				dataMap.set(String(seriesIndex), seriesGrouped);

				const seriesKeyMap = new Map<string, number>();
				for (const group of seriesGrouped) {
					const globalIdx = allGroupedDataPoints.indexOf(group);
					seriesKeyMap.set(getGroupKey(group), globalIdx);
				}
				keyMapMap.set(String(seriesIndex), seriesKeyMap);

				const seriesData = seriesGrouped.map((group) =>
					createSeriesDataPoint({
						group,
						allGroupedDataPoints,
						getGroupKey,
						stateCategory,
						colorMap,
						theme,
						mode: chartMode,
						today,
					}),
				);

				return {
					type: "scatter" as const,
					id: String(seriesIndex),
					label: getStateCategoryDisplayName(stateCategory),
					data: seriesData,
					xAxisId: "sizeAxis",
					yAxisId: "timeAxis",
					color: colorMap[stateCategory] || theme.palette.primary.main,
					markerSize: 4,
					highlightScope: {
						highlight: "item" as const,
						fade: "global" as const,
					},
					valueFormatter: (item: ScatterValueType | null) =>
						formatSeriesValue(
							item,
							allGroupedDataPoints,
							groupKeyMap,
							featuresTerm,
						),
				};
			});
		return {
			series: s.filter((entry) => entry.data.length > 0),
			seriesGroupedDataMap: dataMap,
			seriesGroupKeyMapMap: keyMapMap,
		};
	}, [
		stateCategories,
		visibleStateCategories,
		groupedDataPoints,
		colorMap,
		theme,
		allGroupedDataPoints,
		getGroupKey,
		groupKeyMap,
		featuresTerm,
		chartMode,
		today,
	]);

	const xAxisConfig = isClosedDateMode
		? {
				id: "sizeAxis",
				scaleType: "time" as const,
				label: "Closed Date",
				height: 56,
				max: today,
				valueFormatter: dateValueFormatter,
			}
		: {
				id: "sizeAxis",
				scaleType: "linear" as const,
				label: sizeAxisLabel,
				height: 56,
				min: 0,
				max:
					fixedXAxisMax ??
					getMaxYAxisHeight({
						percentiles,
						dataPoints: sizeDataPoints,
						getDataValue: (item) => item.size,
					}),
				valueFormatter: integerValueFormatter,
			};

	const yAxisLabel = getYAxisLabel({
		isClosedDateMode,
		useEstimationYAxis,
		sizeAxisLabel,
		cycleTimeTerm,
		estimationUnit: estimationData?.estimationUnit,
	});

	const yAxisValueFormatter =
		!isClosedDateMode &&
		useEstimationYAxis &&
		estimationData?.useNonNumericEstimation &&
		estimationData.categoryValues.length > 0
			? (v: unknown) => {
					const index = Math.round(v as number);
					return estimationData.categoryValues[index] ?? "";
				}
			: integerValueFormatter;

	return sizeDataPoints.length > 0 ? (
		<>
			<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
				<CardContent
					sx={{ height: "100%", display: "flex", flexDirection: "column" }}
				>
					<Typography variant="h6">{heading}</Typography>
					<Stack
						direction="row"
						spacing={1}
						sx={{
							mb: 2,
							flexWrap: "wrap",
							gap: 1,
							justifyContent: "space-between",
							alignItems: "center",
						}}
					>
						<PercentileLegend
							percentiles={percentiles}
							visiblePercentiles={visiblePercentiles}
							onTogglePercentile={togglePercentileVisibility}
						/>
						{setChartMode && (
							<ToggleButtonGroup
								value={chartMode}
								exclusive
								onChange={(_e, newMode) => {
									if (newMode !== null) {
										setChartMode(newMode as ChartMode);
									}
								}}
								size="small"
								aria-label="Y-axis mode"
								sx={{
									height: 28,
									"& .MuiToggleButton-root": {
										fontSize: "0.75rem",
										py: 0,
										px: 1,
										textTransform: "none",
									},
								}}
							>
								{showEstimationToggle ? (
									<ToggleButton
										value="estimation"
										aria-label={estimationData?.estimationUnit ?? "Estimation"}
									>
										{estimationData?.estimationUnit ?? "Estimation"}
									</ToggleButton>
								) : null}
								<ToggleButton value="cycleTime" aria-label={cycleTimeTerm}>
									{cycleTimeTerm}
								</ToggleButton>
								<ToggleButton value="closedDate" aria-label="Closed Date">
									Closed Date
								</ToggleButton>
							</ToggleButtonGroup>
						)}
						{stateCategories.length > 0 && (
							<Stack
								direction="row"
								spacing={1}
								sx={{ flexWrap: "wrap", gap: 1, ml: "auto" }}
							>
								{stateCategories.map((stateCategory) => (
									<LegendChip
										key={`legend-state-category-${stateCategory}`}
										label={getStateCategoryDisplayName(stateCategory)}
										color={
											colorMap[stateCategory] ?? theme.palette.primary.main
										}
										visible={visibleStateCategories[stateCategory] !== false}
										onToggle={
											toggleStateCategoryVisibility &&
											(() => toggleStateCategoryVisibility(stateCategory))
										}
									/>
								))}
							</Stack>
						)}
					</Stack>
					<ChartsContainer
						sx={{ flex: 1, minHeight: 0, height: "100%" }}
						xAxis={[xAxisConfig]}
						yAxis={[
							{
								id: "timeAxis",
								scaleType: "linear",
								label: yAxisLabel,
								min: 0,
								max: fixedYAxisMax ?? undefined,
								valueFormatter: yAxisValueFormatter,
							},
						]}
						series={series}
					>
						{percentiles.map((p) => {
							const forecastLevel = new ForecastLevel(p.percentile);
							if (!visiblePercentiles[p.percentile]) return null;
							const lineStyle = {
								stroke: forecastLevel.color,
								strokeWidth: 1,
								strokeDasharray: "5 5",
							};
							return isClosedDateMode ? (
								<ChartsReferenceLine
									key={`percentile-${p.percentile}`}
									y={p.value}
									label={`${p.percentile}%`}
									labelAlign="end"
									lineStyle={lineStyle}
								/>
							) : (
								<ChartsReferenceLine
									key={`percentile-${p.percentile}`}
									x={p.value}
									label={`${p.percentile}%`}
									labelAlign="end"
									lineStyle={lineStyle}
								/>
							);
						})}
						<ChartsXAxis axisId="sizeAxis" />
						<ChartsYAxis axisId="timeAxis" />
						<ScatterPlot
							slots={{
								marker: (props) =>
									ScatterMarker(props, {
										seriesGroupedDataMap,
										theme,
										featuresTerm,
										colorMap,
										onShowItems: handleShowItems,
										describeBubble,
									}),
							}}
						/>
						<ChartsTooltip
							trigger="item"
							sx={{
								zIndex: 1200,
								maxWidth: "400px",
								"& .MuiChartsTooltip-table": {
									maxWidth: "100%",
									wordBreak: "break-word",
								},
								"& .MuiChartsTooltip-valueCell": {
									whiteSpace: "pre-line",
									maxWidth: "300px",
									overflowWrap: "break-word",
								},
								"& .MuiPopper-root": {
									transition: "opacity 0.2s ease-in-out",
									transitionDelay: "150ms",
								},
							}}
						/>
					</ChartsContainer>
					<HiddenItemsLine count={hiddenCount ?? 0} word="feature" />
				</CardContent>
			</Card>
			{dialogOpen && selectedItems.length > 0 && (
				<WorkItemsDialog
					title={dialogTitle}
					items={selectedItems}
					open={dialogOpen}
					context="featureSize"
					ownerKind={ownerKind}
					onClose={() => setDialogOpen(false)}
				/>
			)}
		</>
	) : (
		<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
			<CardContent>
				<Typography variant="h6">{heading}</Typography>
				{hiddenCount === 0 && (
					<Typography variant="body2" color="text.secondary">
						No {featuresTerm} to show.
					</Typography>
				)}
				<HiddenItemsLine count={hiddenCount ?? 0} word="feature" />
			</CardContent>
		</Card>
	);
};

export default FeatureSizeScatterPlotChart;
