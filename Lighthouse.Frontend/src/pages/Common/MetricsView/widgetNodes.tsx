import type { ReactNode } from "react";
import BlockedItemsOverTimeChart from "../../../components/Common/Charts/BlockedItemsOverTimeChart";
import CumulativeStateTimeChart from "../../../components/Common/Charts/CumulativeStateTimeChart";
import CumulativeStateTimeItemPicker from "../../../components/Common/Charts/CumulativeStateTimeItemPicker";
import CumulativeStateTimeScopeControl from "../../../components/Common/Charts/CumulativeStateTimeScopeControl";
import CycleTimePercentiles from "../../../components/Common/Charts/CycleTimePercentiles";
import CycleTimeScatterPlotChart from "../../../components/Common/Charts/CycleTimeScatterPlotChart";
import EstimationVsCycleTimeChart from "../../../components/Common/Charts/EstimationVsCycleTimeChart";
import FeatureSizeScatterPlotChart from "../../../components/Common/Charts/FeatureSizeScatterPlotChart";
import LoadBalanceMatrixChart from "../../../components/Common/Charts/LoadBalanceMatrixChart";
import ProcessBehaviourChart, {
	ProcessBehaviourChartType,
} from "../../../components/Common/Charts/ProcessBehaviourChart";
import type { ForecastFilterCondition } from "../../../components/Common/Charts/ThroughputChart/forecastFilterConditions";
import ThroughputChartFilterToggle from "../../../components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle";
import WorkDistributionChart from "../../../components/Common/Charts/WorkDistributionChart";
import WorkItemAgePercentiles from "../../../components/Common/Charts/WorkItemAgePercentiles";
import type { WorkItemsDialogOwnerKind } from "../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import { metricsOwnerKeyOf } from "../../../hooks/metricsOwnerKey";
import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type { BlockedCountSnapshot } from "../../../models/BlockedCountSnapshot";
import type { IStateMapping } from "../../../models/Common/StateMapping";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { ICumulativeStateTimeResponse } from "../../../models/Metrics/CumulativeStateTime";
import type { ICumulativeStateTimeCandidateRow } from "../../../models/Metrics/CumulativeStateTimeCandidates";
import type { ICycleTimeOutliers } from "../../../models/Metrics/CycleTimeOutliers";
import type { IEstimationVsCycleTimeResponse } from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import type { IFeatureSizePercentilesInfo } from "../../../models/Metrics/InfoWidgetData";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { ProcessBehaviourChartData } from "../../../models/Metrics/ProcessBehaviourChartData";
import type { RunChartData } from "../../../models/Metrics/RunChartData";
import type { IWithinSleInfo } from "../../../models/Metrics/WithinSleInfo";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../models/WorkItem";
import { WithinSleBody } from "../../../modules/flow-metrics";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import type { SleRiskAtRiskSummary } from "../../../utils/charts/sleRisk";
import BlockedOverviewWidget from "./BlockedOverviewWidget";
import FeatureSizePercentilesWidget from "./FeatureSizePercentilesWidget";
import FeaturesWorkedOnWidget from "./FeaturesWorkedOnWidget";
import FlowEfficiencyOverviewWidget from "./FlowEfficiencyOverviewWidget";
import type { LoadBalanceMatrixData } from "./loadBalanceMatrix";
import PbcOverTimeWidget from "./PbcOverTimeWidget";
import PercentilesOverTimeWidget from "./PercentilesOverTimeWidget";
import SleRiskWidget from "./SleRiskWidget";
import WithinSleOverTimeWidget from "./WithinSleOverTimeWidget";

function buildPbcNode(
	data: ProcessBehaviourChartData | null,
	titleSuffix: string,
	type: ProcessBehaviourChartType,
	workItemLookup: Map<number, IWorkItem>,
	ownerKind: WorkItemsDialogOwnerKind,
	filterToggle?: ReactNode,
	noDataText?: string,
): ReactNode | null {
	if (!data) return null;
	return (
		<ProcessBehaviourChart
			data={data}
			title={titleSuffix}
			noDataText={noDataText}
			workItemLookup={workItemLookup}
			type={type}
			filterToggle={filterToggle}
			ownerKind={ownerKind}
		/>
	);
}

type PbcNodesCtx = {
	throughputPbcData: ProcessBehaviourChartData | null;
	wipPbcData: ProcessBehaviourChartData | null;
	totalWorkItemAgePbcData: ProcessBehaviourChartData | null;
	cycleTimePbcData: ProcessBehaviourChartData | null;
	featureSizePbcData: ProcessBehaviourChartData | null;
	arrivalsPbcData: ProcessBehaviourChartData | null;
	workItemLookup: Map<number, IWorkItem>;
	ownerType: WorkItemsDialogOwnerKind;
	throughputTerm: string;
	workItemAgeTerm: string;
	workInProgressTerm: string;
	featureTerm: string;
	/** The title of the size of the unit's items, "Epics Size". */
	sizeTitle: string;
	/** What the size charts say when none of the unit's closed items has a size. */
	noneSizedText: string;
	getTerm: (key: string) => string;
	isPremium: boolean;
	hasForecastFilter: boolean;
	forecastFilterConditions: readonly ForecastFilterCondition[];
	setThroughputPbcView: (view: "raw" | "filtered") => void;
};

function buildPbcNodes(ctx: PbcNodesCtx): Record<string, ReactNode | null> {
	const throughputPbcFilterToggle = (
		<ThroughputChartFilterToggle
			isPremium={ctx.isPremium}
			hasFilter={ctx.hasForecastFilter}
			onChange={(filtered) => {
				ctx.setThroughputPbcView(filtered ? "filtered" : "raw");
			}}
		/>
	);

	const pbcConfigs = [
		{
			id: "throughputPbc",
			data: ctx.throughputPbcData,
			titleSuffix: ctx.throughputTerm,
			type: ProcessBehaviourChartType.Throughput,
			filterToggle: throughputPbcFilterToggle as ReactNode | undefined,
		},
		{
			id: "wipPbc",
			data: ctx.wipPbcData,
			titleSuffix: ctx.workInProgressTerm,
			type: ProcessBehaviourChartType.WorkInProgress,
			filterToggle: undefined,
		},
		{
			id: "totalWorkItemAgePbc",
			data: ctx.totalWorkItemAgePbcData,
			titleSuffix: `Total ${ctx.workItemAgeTerm}`,
			type: ProcessBehaviourChartType.TotalWorkItemAge,
			filterToggle: undefined,
		},
		{
			id: "cycleTimePbc",
			data: ctx.cycleTimePbcData,
			titleSuffix: ctx.getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
			type: ProcessBehaviourChartType.CycleTime,
			filterToggle: undefined,
		},
		{
			id: "featureSizePbc",
			data: ctx.featureSizePbcData,
			titleSuffix: ctx.sizeTitle,
			type: ProcessBehaviourChartType.FeatureSize,
			filterToggle: undefined,
			noDataText: ctx.noneSizedText,
		},
		{
			id: "arrivalsPbc",
			data: ctx.arrivalsPbcData,
			titleSuffix: "Arrivals",
			type: ProcessBehaviourChartType.Arrivals,
			filterToggle: undefined,
		},
	];

	const result: Record<string, ReactNode | null> = {};
	for (const config of pbcConfigs) {
		result[config.id] = buildPbcNode(
			config.data,
			config.titleSuffix,
			config.type,
			ctx.workItemLookup,
			ctx.ownerType,
			config.filterToggle,
			"noDataText" in config ? config.noDataText : undefined,
		);
	}
	return result;
}

function buildOverviewScoreNodes(ctx: {
	flowEfficiencyInfo: IFlowEfficiencyInfo | null;
}): Record<string, ReactNode | null> {
	return {
		flowEfficiency: ctx.flowEfficiencyInfo ? (
			<FlowEfficiencyOverviewWidget info={ctx.flowEfficiencyInfo} />
		) : null,
	};
}

function buildInfoNodes(ctx: {
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
}): Record<string, ReactNode | null> {
	return {
		featureSizePercentiles: ctx.featureSizePercentilesInfo ? (
			<FeatureSizePercentilesWidget data={ctx.featureSizePercentilesInfo} />
		) : null,
	};
}

export function buildWidgetNodes(ctx: {
	entity: IFeatureOwner;
	title: string;
	ownerType: "team" | "portfolio";
	startDate: Date;
	endDate: Date;
	inProgressItems: IWorkItem[];
	blockedItems: IWorkItem[];
	blockedTerm: string;
	/** How many Features the Team works on, those the reader may not open included. */
	featuresWorkedOnTotal: number | undefined;
	featureWip: number | undefined;
	featureTerm: string;
	sizeTitle: string;
	noneSizedText: string;
	featuresTerm: string;
	percentileValues: IPercentileValue[];
	workItemAgePercentilesValues: IPercentileValue[];
	serviceLevelExpectation: IPercentileValue | null;
	cycleTimeData: IWorkItem[];
	namedCycleTimeDefinitions: INamedCycleTimeDefinition[];
	onFetchNamedCycleTimePercentiles: (
		definitionId: number,
	) => Promise<IPercentileValue[]>;
	onFetchCycleTimeOutliers?: (
		definitionId: number | null,
	) => Promise<ICycleTimeOutliers>;
	onFetchNamedCycleTimeData: (definitionId: number) => Promise<IWorkItem[]>;
	cycleTimePercentileValues: IPercentileValue[];
	percentilesScopeDefinitionId: number | null;
	onPercentilesScopeChange: (definitionId: number | null) => void;
	throughputData: RunChartData | null;
	wipOverTimeData: RunChartData | null;
	allFeaturesForSizeChart: IFeature[];
	/** Null while nobody knows. */
	hiddenFeaturesForSizeChart: number | null;
	sizePercentileValues: IPercentileValue[];
	featureSizeEstimationData: IFeatureSizeEstimationResponse | null;
	estimationVsCycleTimeData: IEstimationVsCycleTimeResponse | null;
	blackoutPeriods: IBlackoutPeriod[];
	workItemLookup: Map<number, IWorkItem>;
	metricsService: IMetricsService<IWorkItem | IFeature>;
	throughputTerm: string;
	workItemAgeTerm: string;
	workInProgressTerm: string;
	getTerm: (key: string) => string;
	throughputPbcData: ProcessBehaviourChartData | null;
	wipPbcData: ProcessBehaviourChartData | null;
	totalWorkItemAgePbcData: ProcessBehaviourChartData | null;
	cycleTimePbcData: ProcessBehaviourChartData | null;
	featureSizePbcData: ProcessBehaviourChartData | null;
	arrivalsData: RunChartData | null;
	arrivalsPbcData: ProcessBehaviourChartData | null;
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
	loadBalanceData: LoadBalanceMatrixData;
	isPremium: boolean;
	hasForecastFilter: boolean;
	forecastFilterConditions: readonly ForecastFilterCondition[];
	cumulativeStateTime: ICumulativeStateTimeResponse | null;
	displayedCumulativeStateTime: ICumulativeStateTimeResponse | null;
	cumulativeScopeDefinitionId: number | null;
	onCumulativeScopeChange: (definitionId: number | null) => void;
	cumulativeStateTimeCandidates: ICumulativeStateTimeCandidateRow[];
	cumulativeStateTimeCandidatesLoaded: boolean;
	cumulativeStateTimeSelectedItemIds: number[];
	onCumulativeStateTimeSelectionChange: (itemIds: number[]) => void;
	onCumulativeStateTimePickerOpen: () => void;
	onCumulativeStateTimeBarClick: (stateName: string) => void;
	waitStates: string[];
	stateMappings: IStateMapping[];
	setThroughputPbcView: (view: "raw" | "filtered") => void;
	blockedCountHistory: BlockedCountSnapshot[] | null;
	flowEfficiencyInfo: IFlowEfficiencyInfo | null;
	sleRiskAtRisk: SleRiskAtRiskSummary | undefined;
	withinSleInfo: IWithinSleInfo | null;
}): Record<string, ReactNode | null> {
	const nodes: Record<string, ReactNode | null> = {
		sleRisk: <SleRiskWidget atRisk={ctx.sleRiskAtRisk} />,
		withinSle: ctx.withinSleInfo ? (
			<WithinSleBody info={ctx.withinSleInfo} />
		) : null,
		blockedOverview: (
			<BlockedOverviewWidget
				blockedCount={ctx.blockedItems.length}
				title={ctx.blockedTerm}
			/>
		),
		featuresWorkedOnOverview:
			ctx.featuresWorkedOnTotal === undefined ? null : (
				<FeaturesWorkedOnWidget
					featureCount={ctx.featuresWorkedOnTotal}
					featureWip={ctx.featureWip}
					title={`${ctx.featuresTerm} being Worked On`}
				/>
			),
		percentiles: (
			<CycleTimePercentiles
				percentileValues={ctx.cycleTimePercentileValues}
				namedCycleTimeDefinitions={ctx.namedCycleTimeDefinitions}
				scopeDefinitionId={ctx.percentilesScopeDefinitionId}
				onScopeChange={ctx.onPercentilesScopeChange}
			/>
		),
		workItemAgePercentiles: (
			<WorkItemAgePercentiles
				percentileValues={ctx.workItemAgePercentilesValues}
			/>
		),
		cycleScatter: (
			<CycleTimeScatterPlotChart
				cycleTimeDataPoints={ctx.cycleTimeData}
				percentileValues={ctx.percentileValues}
				serviceLevelExpectation={ctx.serviceLevelExpectation}
				blackoutPeriods={ctx.blackoutPeriods}
				namedCycleTimeDefinitions={ctx.namedCycleTimeDefinitions}
				onFetchNamedCycleTimePercentiles={ctx.onFetchNamedCycleTimePercentiles}
				ownerKind={ctx.ownerType}
				onFetchCycleTimeOutliers={ctx.onFetchCycleTimeOutliers}
				onFetchNamedCycleTimeData={ctx.onFetchNamedCycleTimeData}
				ownerId={ctx.entity.id}
				startDate={ctx.startDate}
				endDate={ctx.endDate}
			/>
		),
		workDistribution: (
			<WorkDistributionChart
				workItems={
					[...ctx.cycleTimeData, ...ctx.inProgressItems] as IWorkItem[]
				}
				title="Work Distribution"
				ownerKind={ctx.ownerType}
			/>
		),
		loadBalanceMatrix: <LoadBalanceMatrixChart data={ctx.loadBalanceData} />,
		estimationVsCycleTime:
			ctx.estimationVsCycleTimeData?.status !== "NotConfigured" &&
			ctx.estimationVsCycleTimeData ? (
				<EstimationVsCycleTimeChart
					data={ctx.estimationVsCycleTimeData}
					workItemLookup={ctx.workItemLookup}
					ownerKind={ctx.ownerType}
				/>
			) : null,
		featureSize: (
			<FeatureSizeScatterPlotChart
				sizeDataPoints={ctx.allFeaturesForSizeChart}
				hiddenCount={ctx.hiddenFeaturesForSizeChart}
				sizePercentileValues={ctx.sizePercentileValues}
				estimationData={ctx.featureSizeEstimationData ?? undefined}
				ownerKind={ctx.ownerType}
			/>
		),
		blockedCountHistory: (
			<BlockedItemsOverTimeChart
				snapshots={ctx.blockedCountHistory}
				metricsService={ctx.metricsService}
				ownerId={ctx.entity.id}
				title={`${ctx.blockedTerm} Over Time`}
				ownerKind={ctx.ownerType}
			/>
		),
		percentilesOverTime: (
			<PercentilesOverTimeWidget
				owner={metricsOwnerKeyOf(ctx.entity)}
				metricsService={ctx.metricsService}
				startDate={ctx.startDate}
				endDate={ctx.endDate}
			/>
		),
		withinSleOverTime: (
			<WithinSleOverTimeWidget
				owner={metricsOwnerKeyOf(ctx.entity)}
				metricsService={ctx.metricsService}
				startDate={ctx.startDate}
				endDate={ctx.endDate}
			/>
		),
		pbcOverTime: (
			<PbcOverTimeWidget
				owner={metricsOwnerKeyOf(ctx.entity)}
				metricsService={ctx.metricsService}
				startDate={ctx.startDate}
				endDate={ctx.endDate}
				ownerType={ctx.ownerType}
			/>
		),
		stateTimeCumulative: ctx.displayedCumulativeStateTime ? (
			<CumulativeStateTimeChart
				data={ctx.displayedCumulativeStateTime}
				onBarClick={ctx.onCumulativeStateTimeBarClick}
				waitStates={ctx.waitStates}
				stateMappings={ctx.stateMappings}
				completionFilterEnabled={
					ctx.cumulativeStateTimeSelectedItemIds.length === 0
				}
				scopeSlot={
					<CumulativeStateTimeScopeControl
						namedCycleTimeDefinitions={ctx.namedCycleTimeDefinitions}
						scopeDefinitionId={ctx.cumulativeScopeDefinitionId}
						onScopeChange={ctx.onCumulativeScopeChange}
					/>
				}
				pickerSlot={
					<CumulativeStateTimeItemPicker
						candidates={ctx.cumulativeStateTimeCandidates}
						candidatesLoaded={ctx.cumulativeStateTimeCandidatesLoaded}
						selectedItemIds={ctx.cumulativeStateTimeSelectedItemIds}
						onSelectionChange={ctx.onCumulativeStateTimeSelectionChange}
						onOpen={ctx.onCumulativeStateTimePickerOpen}
					/>
				}
			/>
		) : null,
	};

	Object.assign(
		nodes,
		buildInfoNodes(ctx),
		buildPbcNodes(ctx),
		buildOverviewScoreNodes(ctx),
	);

	return nodes;
}
