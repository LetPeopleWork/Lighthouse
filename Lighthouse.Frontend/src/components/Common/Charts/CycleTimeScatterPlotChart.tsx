import {
	Card,
	CardContent,
	FormControl,
	FormControlLabel,
	MenuItem,
	Select,
	Stack,
	Switch,
	type Theme,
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
} from "@mui/x-charts";
import type React from "react";
import { useEffect, useMemo, useRef, useState } from "react";
import { useChartHeading } from "../../../hooks/useChartHeading";
import { useChartVisibility } from "../../../hooks/useChartVisibility";
import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { ICycleTimeOutliers } from "../../../models/Metrics/CycleTimeOutliers";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../models/WorkItem";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import {
	dateValueFormatter,
	getDateOnlyTimestamp,
	integerValueFormatter,
} from "../../../utils/charts/chartAxisUtils";
import {
	linesAboveAxis,
	markerSpecs,
} from "../../../utils/charts/offScaleLines";
import { axisTop, findOutliers } from "../../../utils/charts/outliers";
import { outlierWording } from "../../../utils/charts/outlierWording";
import {
	getBubbleSize,
	getMarkerColor,
	renderMarkerButton,
	renderMarkerCircle,
} from "../../../utils/charts/scatterMarkerUtils";
import { getWorkItemName } from "../../../utils/featureName";
import { getColorMapForKeys } from "../../../utils/theme/colors";
import { ForecastLevel } from "../Forecasts/ForecastLevel";
import WorkItemsDialog from "../WorkItemsDialog/WorkItemsDialog";
import type { WorkItemsDialogOwnerKind } from "../WorkItemsDialog/workItemsDialogContexts";
import { AT_FIRST, useChartChoice, useOwnToggle } from "./chartSettings";
import type { CycleTimeMeasure, PlottedWorkItem } from "./cycleTimeMeasure";
import LegendChip from "./LegendChip";
import OffScaleLineMarkers, { MARKER_ROW_HEIGHT } from "./OffScaleLineMarkers";
import { outlierHeaderChip } from "./outlierHeaderChip";
import {
	allLineValues,
	buildPlotLines,
	isOfVisibleType,
	reservedMarkerRows,
} from "./outlierPlot";
import PercentileLegend from "./PercentileLegend";
import ShownChoice from "./ShownChoice";
import { type NamedPopulationState, shownPopulation } from "./shownPopulation";
import TimeBlackoutOverlay from "./TimeBlackoutOverlay";
import { useFrameIsReady, useHeaderSlotContent } from "./widgetHeaderSlot";

interface IGroupedWorkItem {
	plottedDateTimestamp: number;
	cycleTime: number;
	items: PlottedWorkItem[];
	type: string;
	hasBlockedItems: boolean;
}

const groupWorkItems = (items: PlottedWorkItem[]): IGroupedWorkItem[] => {
	const groups: Record<string, IGroupedWorkItem> = {};

	for (const item of items) {
		const plottedDateTimestamp = getDateOnlyTimestamp(item.plottedDate);
		const key = `${plottedDateTimestamp}-${item.cycleTime}`;

		if (!groups[key]) {
			groups[key] = {
				plottedDateTimestamp,
				cycleTime: item.cycleTime,
				items: [],
				type: item.type || "Unknown",
				hasBlockedItems: false,
			};
		}

		groups[key].items.push(item);

		if (item.isBlocked) {
			groups[key].hasBlockedItems = true;
		}
	}

	return Object.values(groups).map((g) => ({
		...g,
		type: g.items?.[0]?.type || g.type || "Unknown",
	}));
};

const ScatterMarker = (
	props: ScatterMarkerProps,
	groupedDataPoints: IGroupedWorkItem[],
	theme: Theme,
	workItemsTerm: string,
	blockedTerm: string,
	colorMap: Record<string, string>,
	onShowItems: (items: PlottedWorkItem[]) => void,
) => {
	const dataIndex = props.dataIndex || 0;
	const group = groupedDataPoints[dataIndex];

	if (!group) return null;

	const bubbleSize = getBubbleSize(group.items.length);
	const providedColor = (props as unknown as { color?: string }).color;
	const bubbleColor = getMarkerColor(group, colorMap, theme, providedColor);

	const blockedSuffix = group.hasBlockedItems ? ` (${blockedTerm})` : "";
	const itemsText = group.items.length > 1 ? "s" : "";

	const handleOpenWorkItems = () => {
		if (group.items.length > 0) {
			onShowItems(group.items);
		}
	};

	return (
		<>
			{renderMarkerCircle({
				x: props.x,
				y: props.y,
				size: bubbleSize,
				color: bubbleColor,
				isHighlighted: props.isHighlighted,
				theme,
				title: `${group.items.length} item${itemsText} with cycle time ${group.cycleTime} days${blockedSuffix}`,
			})}
			{renderMarkerButton({
				x: props.x,
				y: props.y,
				size: bubbleSize,
				ariaLabel: `View ${group.items.length} ${workItemsTerm}${itemsText} with cycle time ${group.cycleTime} days${blockedSuffix}`,
				onClick: handleOpenWorkItems,
			})}
		</>
	);
};

/** What the reader has set on the chart; whoever draws it keeps the choices. */
export type CycleTimeScatterplotSettings = {
	/** The Cycle Time the unit defined that is drawn, or null for the default one. */
	readonly definitionId: number | null;
	readonly onDefinitionChange?: (definitionId: number | null) => void;
	readonly hideOutliers: boolean;
	readonly onHideOutliersChange?: (hideOutliers: boolean) => void;
};

/** What the chosen Cycle Time measured, where it is not the default one. */
export type NamedMeasure = NamedPopulationState & {
	/** Empty until they are there for the chosen Cycle Time. */
	readonly percentiles: IPercentileValue[];
};

type CycleTimeScatterPlotChartProps = CycleTimeScatterplotSettings & {
	percentileValues: IPercentileValue[];
	cycleTimeDataPoints: IWorkItem[];
	serviceLevelExpectation?: IPercentileValue | null;
	blackoutPeriods?: IBlackoutPeriod[];
	namedCycleTimeDefinitions?: INamedCycleTimeDefinition[];
	/** Null while the default Cycle Time is drawn. */
	named?: NamedMeasure | null;
	ownerKind: WorkItemsDialogOwnerKind;
	/** Which closed Work Items are outliers for the chosen Cycle Time, or null while that is not known. */
	outliers?: ICycleTimeOutliers | null;
	outliersPending?: boolean;
};

interface OutlierHandling {
	readonly hideOutliers: boolean;
	readonly verdict: ICycleTimeOutliers | null;
	/** A reader who cannot change what happens to outliers is offered no chip either. */
	readonly offersChoice: boolean;
}

// Without limits nobody judged the items, so a count would mislead: the reason takes the chip's place.
function outlierHeaderSlot(
	{ hideOutliers, verdict, offersChoice }: OutlierHandling,
	chip: Parameters<typeof outlierHeaderChip>[0],
): React.ReactNode {
	if (!offersChoice) return null;

	if (hideOutliers && verdict?.status === "NoLimits") {
		return (
			<Typography variant="body2" color="text.secondary">
				{chip.wording.noLimits}
			</Typography>
		);
	}
	return outlierHeaderChip(chip);
}

/** The dots and the lines are always of the same Cycle Time. */
const linesOf = (
	measure: CycleTimeMeasure,
	ofDefault: IPercentileValue[],
	named: NamedMeasure | null,
): IPercentileValue[] =>
	named === null || measure.definitionId === null
		? ofDefault
		: named.percentiles;

const NO_DEFINITIONS: INamedCycleTimeDefinition[] = [];
const DEFAULT_SELECTION = "default";
const PLOT_TOP_MARGIN = 8;

const plotMargin = (markerRows: number) =>
	markerRows > 0
		? { top: PLOT_TOP_MARGIN + markerRows * MARKER_ROW_HEIGHT }
		: undefined;

/** Where nobody can show the outliers again, the reader is told of them in words, also on paper. */
function OutliersNotDrawn({
	sentence,
	isOffered,
	count,
}: {
	readonly sentence: string;
	readonly isOffered: boolean;
	readonly count: number;
}) {
	return !isOffered && count > 0 ? (
		<Typography variant="body2" color="text.secondary">
			{sentence}
		</Typography>
	) : null;
}

function OutlierSwitch({
	label,
	checked,
	onChange,
}: {
	readonly label: string;
	readonly checked: boolean;
	readonly onChange: CycleTimeScatterplotSettings["onHideOutliersChange"];
}) {
	const reportUsage = useUsageDataReporter();
	if (!onChange) return null;

	return (
		<FormControlLabel
			label={label}
			control={
				<Switch
					checked={checked}
					onChange={(event) => {
						if (!event.target.checked) {
							reportUsage({
								name: UsageDataEventName.OutlierHandlingSwitchedOff,
							});
						}
						onChange(event.target.checked);
					}}
				/>
			}
		/>
	);
}

/** Where nobody can choose, the name of the chosen Cycle Time stands for the selector. */
const cycleTimeInWords = (
	definitions: INamedCycleTimeDefinition[],
	selectedId: number | null | undefined,
) => {
	const chosen = definitions.find(({ id }) => id === selectedId);
	return chosen && <ShownChoice>{chosen.name}</ShownChoice>;
};

const CycleTimeScatterPlotChart: React.FC<CycleTimeScatterPlotChartProps> = ({
	percentileValues,
	cycleTimeDataPoints,
	serviceLevelExpectation = null,
	blackoutPeriods = [],
	namedCycleTimeDefinitions = NO_DEFINITIONS,
	named = null,
	ownerKind,
	outliers: verdict = null,
	outliersPending = false,
	definitionId: selectedDefinitionId,
	onDefinitionChange,
	hideOutliers,
	onHideOutliersChange,
}) => {
	const theme = useTheme();
	const { getTerm } = useTerminology();
	const heading = useChartHeading("cycleScatter");

	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const serviceLevelExpectationTerm = getTerm(
		TERMINOLOGY_KEYS.SERVICE_LEVEL_EXPECTATION,
	);
	const sleTerm = getTerm(TERMINOLOGY_KEYS.SLE);
	const cycleTimeTerm = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	const blockedTerm = getTerm(TERMINOLOGY_KEYS.BLOCKED);

	const frameIsReady = useFrameIsReady();
	const reportUsage = useUsageDataReporter();

	useEffect(() => {
		if (selectedDefinitionId === null) {
			return;
		}
		const selected = namedCycleTimeDefinitions.find(
			(definition) => definition.id === selectedDefinitionId,
		);
		if (!selected || selected.isValid === false) {
			onDefinitionChange?.(null);
		}
	}, [selectedDefinitionId, namedCycleTimeDefinitions, onDefinitionChange]);

	const shown = useMemo(
		() =>
			shownPopulation(cycleTimeDataPoints, namedCycleTimeDefinitions, named),
		[cycleTimeDataPoints, namedCycleTimeDefinitions, named],
	);

	const effectiveDataPoints = useMemo(
		() => shown.measure.plot(shown.items),
		[shown],
	);

	const effectivePercentiles = linesOf(shown.measure, percentileValues, named);

	const types = useMemo(() => {
		const typeSet = new Set<string>();
		for (const item of shown.items) {
			if (item.type) typeSet.add(item.type);
		}
		return Array.from(typeSet).sort((a, b) => a.localeCompare(b));
	}, [shown]);

	const colorMap = useMemo(() => getColorMapForKeys(types), [types]);

	const {
		visiblePercentiles: ownPercentiles,
		togglePercentileVisibility: toggleOwnPercentile,
		sleVisible: ownSleVisible,
		toggleSleVisibility: toggleOwnSle,
		visibleTypes,
		toggleTypeVisibility,
	} = useChartVisibility({
		percentiles: effectivePercentiles,
		types,
		canHideEveryType: true,
		sleInitiallyVisible: AT_FIRST.sleLineOnScatterplot,
	});
	const typeToggleOf = useOwnToggle(toggleTypeVisibility);
	const [visiblePercentiles, togglePercentileVisibility] = useChartChoice(
		"percentileLines",
		[ownPercentiles, toggleOwnPercentile],
	);
	const [sleVisible, toggleSleVisibility] = useChartChoice("sleLine", [
		ownSleVisible,
		toggleOwnSle,
	]);

	const chipRef = useRef<HTMLDivElement>(null);
	const [dialogOpen, setDialogOpen] = useState<boolean>(false);
	const [dialogContent, setDialogContent] = useState<{
		title: string;
		items: IWorkItem[];
		scope?: {
			cycleTimeScope: number;
			namedCycleTimeDefinitions: INamedCycleTimeDefinition[];
		};
	}>({ title: "", items: [] });

	const verdictPending = hideOutliers && outliersPending;

	// While the verdict is on its way or has failed, no item is set apart. The limit and the axis come
	// from every item, so hiding a type never moves them.
	const analysis = useMemo(() => {
		if (!hideOutliers || verdict === null) {
			return { cut: null, outliers: [], typical: [...effectiveDataPoints] };
		}
		return {
			cut: verdict.upperNaturalProcessLimit,
			...findOutliers(
				effectiveDataPoints,
				(item) => item.cycleTime,
				(item) => item.id,
				verdict.outlierWorkItemIds,
			),
		};
	}, [effectiveDataPoints, hideOutliers, verdict]);

	const fixedXAxisDomain = useMemo((): [number, number] | null => {
		if (effectiveDataPoints.length === 0) return null;
		const timestamps = effectiveDataPoints.map((item) =>
			getDateOnlyTimestamp(item.plottedDate),
		);
		return [Math.min(...timestamps), Math.max(...timestamps)];
	}, [effectiveDataPoints]);

	const yAxisMax = useMemo(
		() =>
			axisTop({
				typicalValues: analysis.typical.map((item) => item.cycleTime),
				lineValues: allLineValues(
					effectivePercentiles,
					serviceLevelExpectation,
				),
				cut: analysis.cut,
				hasOutliers: analysis.outliers.length > 0,
			}),
		[analysis, effectivePercentiles, serviceLevelExpectation],
	);

	const groupedDataPoints = useMemo(
		() =>
			groupWorkItems(analysis.typical).filter((group) =>
				group.items.some((item) => isOfVisibleType(item, visibleTypes)),
			),
		[analysis, visibleTypes],
	);

	const visibleOutliers = analysis.outliers.filter((item) =>
		isOfVisibleType(item, visibleTypes),
	);

	const plotLines = useMemo(
		() =>
			buildPlotLines({
				percentiles: effectivePercentiles,
				visiblePercentiles,
				sle: serviceLevelExpectation,
				sleVisible,
				sleTerm,
				sleColor: theme.palette.primary.main,
			}),
		[
			effectivePercentiles,
			visiblePercentiles,
			sleVisible,
			serviceLevelExpectation,
			sleTerm,
			theme.palette.primary.main,
		],
	);

	const offScaleLines = linesAboveAxis(plotLines, yAxisMax);
	const markerRows = reservedMarkerRows(
		effectivePercentiles,
		serviceLevelExpectation,
		yAxisMax,
		analysis.outliers.length > 0,
	);

	const handleShowItems = (items: PlottedWorkItem[]) => {
		const [first] = items;
		if (!first) return;
		setDialogContent({
			title: shown.measure.dotListTitle(
				{ workItems: workItemsTerm, cycleTime: cycleTimeTerm },
				first,
			),
			items,
			// The list's Cycle Time column reads the measure the dots were plotted with.
			scope:
				shown.measure.definitionId === null
					? undefined
					: {
							cycleTimeScope: shown.measure.definitionId,
							namedCycleTimeDefinitions,
						},
		});
		setDialogOpen(true);
	};

	const wording = useMemo(
		() =>
			outlierWording({
				workItems: workItemsTerm,
				sle: sleTerm,
				cycleTime: cycleTimeTerm,
			}),
		[workItemsTerm, sleTerm, cycleTimeTerm],
	);

	useHeaderSlotContent(
		outlierHeaderSlot(
			{
				hideOutliers,
				verdict,
				offersChoice: onHideOutliersChange !== undefined,
			},
			{
				wording,
				outliers: visibleOutliers,
				offScaleLines,
				disabled: !frameIsReady,
				verdictPending,
				onOpen: () => {
					reportUsage({ name: UsageDataEventName.OutlierListOpened });
					setDialogContent({
						title: wording.listTitle(analysis.cut ?? 0),
						items: [...visibleOutliers],
					});
					setDialogOpen(true);
				},
				chipRef,
			},
		),
	);

	const cycleTimeSelector =
		onDefinitionChange && namedCycleTimeDefinitions.length > 0 ? (
			<FormControl size="small" sx={{ minWidth: 200 }}>
				<Select
					value={
						selectedDefinitionId === null
							? DEFAULT_SELECTION
							: String(selectedDefinitionId)
					}
					onChange={(event) => {
						const value = event.target.value;
						onDefinitionChange(
							value === DEFAULT_SELECTION ? null : Number(value),
						);
					}}
					SelectDisplayProps={{ "aria-label": cycleTimeTerm }}
				>
					<MenuItem value={DEFAULT_SELECTION}>Default</MenuItem>
					{namedCycleTimeDefinitions.map((definition) => (
						<MenuItem
							key={definition.id}
							value={String(definition.id)}
							disabled={definition.isValid === false}
						>
							{definition.isValid === false
								? `${definition.name} (invalid — fix its states)`
								: definition.name}
						</MenuItem>
					))}
				</Select>
			</FormControl>
		) : (
			cycleTimeInWords(namedCycleTimeDefinitions, selectedDefinitionId)
		);

	if (cycleTimeDataPoints.length === 0) {
		return (
			<Typography variant="body2" color="text.secondary">
				No data available
			</Typography>
		);
	}

	return (
		<>
			<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
				<CardContent
					sx={{ display: "flex", flexDirection: "column", height: "100%" }}
				>
					<Stack
						direction="row"
						spacing={2}
						sx={{
							alignItems: "center",
							mb: 1,
						}}
					>
						<Typography variant="h6">{heading}</Typography>
						{cycleTimeSelector}
						<OutlierSwitch
							label={wording.hideOutliersLabel}
							checked={hideOutliers}
							onChange={onHideOutliersChange}
						/>
					</Stack>

					<OutliersNotDrawn
						sentence={wording.notDrawnLine(visibleOutliers.length)}
						isOffered={onHideOutliersChange !== undefined}
						count={visibleOutliers.length}
					/>

					{effectiveDataPoints.length > 0 ? (
						<>
							<Stack
								direction="row"
								spacing={1}
								sx={{
									mb: 2,
									flexWrap: "wrap",
									gap: 1,
									justifyContent: "space-between",
								}}
							>
								<PercentileLegend
									percentiles={effectivePercentiles}
									visiblePercentiles={visiblePercentiles}
									onTogglePercentile={togglePercentileVisibility}
									serviceLevelExpectation={serviceLevelExpectation}
									serviceLevelExpectationLabel={serviceLevelExpectationTerm}
									sleVisible={sleVisible}
									onToggleSle={toggleSleVisibility}
								/>

								{types.length > 0 && (
									<Stack
										direction="row"
										spacing={1}
										sx={{ flexWrap: "wrap", gap: 1 }}
									>
										{types.map((type) => (
											<LegendChip
												key={`legend-type-${type}`}
												label={type}
												color={colorMap[type]}
												visible={visibleTypes[type] !== false}
												onToggle={typeToggleOf(type)}
											/>
										))}
									</Stack>
								)}
							</Stack>

							{groupedDataPoints.length > 0 ? (
								<ChartsContainer
									sx={{ flex: 1, minHeight: 0, height: "100%" }}
									margin={plotMargin(markerRows)}
									xAxis={[
										{
											id: "timeAxis",
											scaleType: "time",
											label: shown.measure.dateAxisLabel,
											height: 56,
											min: fixedXAxisDomain?.[0],
											max: fixedXAxisDomain?.[1],
											valueFormatter: dateValueFormatter,
										},
									]}
									yAxis={[
										{
											id: "cycleTimeAxis",
											scaleType: "linear",
											label: `${cycleTimeTerm} (days)`,
											min: 1,
											max: yAxisMax,
											valueFormatter: integerValueFormatter,
										},
									]}
									series={[
										{
											type: "scatter",
											data: groupedDataPoints.map((group, index) => ({
												x: group.plottedDateTimestamp,
												y: group.cycleTime,
												id: index,
												itemCount: group.items.length,
												color: getMarkerColor(group, colorMap, theme),
											})),
											xAxisId: "timeAxis",
											yAxisId: "cycleTimeAxis",
											color: theme.palette.primary.main,
											markerSize: 4,
											highlightScope: {
												highlight: "item",
												fade: "global",
											},
											valueFormatter: (item) => {
												if (item?.id === undefined) return "";

												const group = groupedDataPoints[item.id as number];
												if (!group) return "";

												const numberOfItems = group.items.length;

												if (numberOfItems === 1) {
													const workItem = group.items[0];
													return `${getWorkItemName(workItem.name, workItem.referenceId)} (Click for details)`;
												}

												return `${shown.measure.groupLabel(numberOfItems, workItemsTerm)} (Click for details)`;
											},
										},
									]}
								>
									{/* Reference lines for percentiles */}
									{effectivePercentiles.map((p) => {
										const forecastLevel = new ForecastLevel(p.percentile);
										return visiblePercentiles[p.percentile] &&
											p.value <= yAxisMax ? (
											<ChartsReferenceLine
												key={`percentile-${p.percentile}`}
												y={p.value}
												label={`${p.percentile}%`}
												labelAlign="end"
												lineStyle={{
													stroke: forecastLevel.color,
													strokeWidth: 1,
													strokeDasharray: "5 5",
												}}
											/>
										) : null;
									})}

									{/* SLE reference line */}
									{sleVisible &&
										serviceLevelExpectation &&
										serviceLevelExpectation.value <= yAxisMax && (
											<ChartsReferenceLine
												key="sle-reference-line"
												y={serviceLevelExpectation.value}
												label={`${sleTerm}: ${serviceLevelExpectation.percentile}% @ ${serviceLevelExpectation.value} days or less`}
												labelAlign="start"
												lineStyle={{
													stroke: theme.palette.primary.main,
													strokeWidth: 2,
													strokeDasharray: "3 3",
												}}
											/>
										)}

									{offScaleLines.length > 0 && (
										<OffScaleLineMarkers markers={markerSpecs(offScaleLines)} />
									)}
									<ChartsXAxis axisId="timeAxis" />
									<ChartsYAxis axisId="cycleTimeAxis" />
									<TimeBlackoutOverlay
										blackoutPeriods={blackoutPeriods}
										axisId="timeAxis"
									/>
									<ScatterPlot
										slots={{
											marker: (props) =>
												ScatterMarker(
													props,
													groupedDataPoints,
													theme,
													workItemsTerm,
													blockedTerm,
													colorMap,
													handleShowItems,
												),
										}}
									/>

									<ChartsTooltip
										trigger="item"
										sx={{
											zIndex: 1200,
											maxWidth: "400px",
											"& .MuiChartsTooltip-mark": {
												display: "none",
											},
											"& .MuiChartsTooltip-markContainer": {
												display: "none",
											},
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
							) : (
								<Typography
									variant="body2"
									color="text.secondary"
									sx={{ flex: 1 }}
								>
									{visibleOutliers.length > 0
										? wording.allVisibleAreOutliers
										: wording.allTypesHidden}
								</Typography>
							)}
						</>
					) : (
						<Typography variant="body2" color="text.secondary" sx={{ flex: 1 }}>
							No data available
						</Typography>
					)}
				</CardContent>
			</Card>
			<WorkItemsDialog
				title={dialogContent.title}
				items={dialogContent.items}
				open={dialogOpen}
				onClose={() => {
					setDialogOpen(false);
					chipRef.current?.focus();
				}}
				context="closedItems"
				ownerKind={ownerKind}
				{...dialogContent.scope}
			/>
		</>
	);
};

export default CycleTimeScatterPlotChart;
