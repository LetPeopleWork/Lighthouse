import { Grid } from "@mui/material";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import type { IStateMapping } from "../../../models/Common/StateMapping";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { ICycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import {
	ChartWidget,
	chartUnitOf,
	hasStaleConfigOf,
	KeptReads,
	offeredCycleTimes,
	ownerKindOf,
	useChartInfo,
	useIsEstimationChartPlaced,
} from "../../../modules/flow-metrics";
import { useScopeChoice } from "../../../modules/flow-metrics/charts/useScopeChoice";
import { formatLocalDate } from "../../../utils/date/localDate";
import { getWidgetsForCategory } from "./categoryMetadata";
import type { DashboardItem } from "./Dashboard";
import Dashboard from "./Dashboard";
import DashboardHeader from "./DashboardHeader";
import { frameStateOf } from "./dashboardFrame";
import {
	useCategorySelection,
	useVisitedCategories,
} from "./useCategorySelection";
import { useDateRange } from "./useDateRange";
import { useShowTips } from "./useShowTips";
import type { WidgetStatus } from "./widgetStatus";

export interface BaseMetricsViewProps<E extends IFeatureOwner> {
	entity: E;
	/** The level of the unit, the leaf units being the lowest. */
	level: number;
	title: string;
	defaultDateRange?: number;
	featureWip?: number;
	hasBlockedConfig?: boolean;
	doingStates: string[];
	/** Whether the Doing columns have arrived; the aging chart never reads a pending or failed fetch as an empty Doing list. */
	doingStatesStatus?: WidgetStatus;
	hasForecastFilter?: boolean;
	stalenessThresholdDays?: number;
	blockedStalenessThresholdDays?: number;
	waitStates?: string[];
	stateMappings?: IStateMapping[];
	cycleTimeDefinitions?: ICycleTimeDefinition[];
}

export const BaseMetricsView = <E extends IFeatureOwner>({
	entity,
	level,
	title,
	defaultDateRange = 30,
	featureWip,
	hasBlockedConfig = false,
	doingStates,
	doingStatesStatus = "ready",
	hasForecastFilter = false,
	stalenessThresholdDays,
	blockedStalenessThresholdDays,
	waitStates = [],
	stateMappings = [],
	cycleTimeDefinitions = [],
}: BaseMetricsViewProps<E>) => {
	const ownerType = ownerKindOf({ level, number: entity.id });

	const {
		startDate,
		endDate,
		pendingStartDate,
		pendingEndDate,
		isCommitPending,
		canStepForward,
		stepDays,
		stepWindow,
		presets,
		selectedPresetDays,
		applyPreset,
		handleStartDateChange,
		handleEndDateChange,
	} = useDateRange(ownerType, defaultDateRange);

	const { licenseStatus } = useLicenseRestrictions();
	const isPremium = licenseStatus?.canUsePremiumFeatures ?? false;

	const { selectedCategory, setSelectedCategory } = useCategorySelection(
		ownerType,
		entity.id,
	);

	// Built from local Y/M/D, never toISOString: at a negative UTC offset the UTC day flips
	// first, which would read as a new question and refetch everything for no reason.
	const selectedQuestion = `${entity.id}:${formatLocalDate(startDate)}:${formatLocalDate(endDate)}`;

	// Only the categories the user has actually opened get their data fetched. The set grows as
	// they explore and resets when the question changes — a different entity or date window.
	const visitedCategories = useVisitedCategories(
		selectedCategory,
		selectedQuestion,
	);
	const {
		scopeDefinitionId: percentilesDefinitionId,
		chooseScope: choosePercentilesOf,
	} = useScopeChoice(selectedQuestion);

	const namedCycleTimeDefinitions = offeredCycleTimes(
		cycleTimeDefinitions,
		isPremium,
	);

	const chartWidgetExtras = {
		hasBlockedConfig,
		percentilesOf: {
			definitionId: percentilesDefinitionId,
			onDefinitionChange: choosePercentilesOf,
		},
	};
	const { showTips, toggleShowTips } = useShowTips(ownerType, entity.id);

	const chartUnit = chartUnitOf(entity, level, {
		itemsWord: title,
		hasThroughputFilter: hasForecastFilter,
		featureWip,
		doingStates,
		hasStaleConfig: hasStaleConfigOf({
			stalenessThresholdDays,
			blockedStalenessThresholdDays,
		}),
		cycleTimeDefinitions: namedCycleTimeDefinitions,
		waitStates,
		stateMappings,
		hasBlockedConfig,
		blockedStalenessThresholdDays,
	});

	const infoOf = useChartInfo(chartUnit);
	const selectedRange = {
		from: formatLocalDate(startDate),
		to: formatLocalDate(endDate),
	};
	const activeWidgets = getWidgetsForCategory(selectedCategory, ownerType);
	const isEstimationPlaced = useIsEstimationChartPlaced(
		chartUnit,
		selectedRange,
		activeWidgets.some((w) => w.widgetKey === "estimationVsCycleTime"),
	);
	const dashboardItems: DashboardItem[] = activeWidgets
		.filter(
			(w) => w.widgetKey !== "estimationVsCycleTime" || isEstimationPlaced,
		)
		.map((w) => ({
			id: w.widgetKey,
			size: w.size,
			node: (
				<ChartWidget
					widgetKey={w.widgetKey}
					unit={chartUnit}
					range={selectedRange}
					isCommitPending={isCommitPending}
					showTips={showTips}
					info={infoOf(w.widgetKey)}
					extras={chartWidgetExtras}
					tabState={frameStateOf(w.widgetKey, doingStatesStatus)}
				/>
			),
		}));

	return (
		<Grid container spacing={2}>
			<DashboardHeader
				startDate={startDate}
				endDate={endDate}
				onStartDateChange={handleStartDateChange}
				onEndDateChange={handleEndDateChange}
				presets={presets}
				selectedPresetDays={selectedPresetDays}
				onSelectPreset={applyPreset}
				pendingStartDate={pendingStartDate}
				pendingEndDate={pendingEndDate}
				isCommitPending={isCommitPending}
				stepDays={stepDays}
				canStepForward={canStepForward}
				onStepWindow={stepWindow}
				selectedCategory={selectedCategory}
				onSelectCategory={setSelectedCategory}
				showTips={showTips}
				onToggleTips={toggleShowTips}
			/>

			<KeptReads
				unit={chartUnit}
				range={selectedRange}
				categories={visitedCategories}
				percentilesDefinitionId={percentilesDefinitionId}
			>
				<Dashboard items={dashboardItems} />
			</KeptReads>
		</Grid>
	);
};
