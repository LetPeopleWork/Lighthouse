import type { ReactNode } from "react";
import BlockedItemsOverTimeChart from "../../../components/Common/Charts/BlockedItemsOverTimeChart";
import CumulativeStateTimeChart from "../../../components/Common/Charts/CumulativeStateTimeChart";
import CumulativeStateTimeItemPicker from "../../../components/Common/Charts/CumulativeStateTimeItemPicker";
import CumulativeStateTimeScopeControl from "../../../components/Common/Charts/CumulativeStateTimeScopeControl";
import EstimationVsCycleTimeChart from "../../../components/Common/Charts/EstimationVsCycleTimeChart";
import FeatureSizeScatterPlotChart from "../../../components/Common/Charts/FeatureSizeScatterPlotChart";
import WorkDistributionChart from "../../../components/Common/Charts/WorkDistributionChart";
import type { BlockedCountSnapshot } from "../../../models/BlockedCountSnapshot";
import type { IStateMapping } from "../../../models/Common/StateMapping";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { ICumulativeStateTimeResponse } from "../../../models/Metrics/CumulativeStateTime";
import type { ICumulativeStateTimeCandidateRow } from "../../../models/Metrics/CumulativeStateTimeCandidates";
import type { IEstimationVsCycleTimeResponse } from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import type { IFeatureSizePercentilesInfo } from "../../../models/Metrics/InfoWidgetData";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IWorkItem } from "../../../models/WorkItem";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import type { SleRiskAtRiskSummary } from "../../../utils/charts/sleRisk";
import BlockedOverviewWidget from "./BlockedOverviewWidget";
import FeatureSizePercentilesWidget from "./FeatureSizePercentilesWidget";
import FeaturesWorkedOnWidget from "./FeaturesWorkedOnWidget";
import FlowEfficiencyOverviewWidget from "./FlowEfficiencyOverviewWidget";
import SleRiskWidget from "./SleRiskWidget";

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
	ownerType: "team" | "portfolio";
	startDate: Date;
	endDate: Date;
	inProgressItems: IWorkItem[];
	blockedItems: IWorkItem[];
	blockedTerm: string;
	/** How many Features the Team works on, those the reader may not open included. */
	featuresWorkedOnTotal: number | undefined;
	featureWip: number | undefined;
	sizeTitle: string;
	noneSizedText: string;
	featuresTerm: string;
	cycleTimeData: IWorkItem[];
	namedCycleTimeDefinitions: INamedCycleTimeDefinition[];
	allFeaturesForSizeChart: IFeature[];
	/** Null while nobody knows. */
	hiddenFeaturesForSizeChart: number | null;
	sizePercentileValues: IPercentileValue[];
	featureSizeEstimationData: IFeatureSizeEstimationResponse | null;
	estimationVsCycleTimeData: IEstimationVsCycleTimeResponse | null;
	workItemLookup: Map<number, IWorkItem>;
	metricsService: IMetricsService<IWorkItem | IFeature>;
	throughputTerm: string;
	workItemAgeTerm: string;
	workInProgressTerm: string;
	getTerm: (key: string) => string;
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
	isPremium: boolean;
	hasForecastFilter: boolean;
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
	blockedCountHistory: BlockedCountSnapshot[] | null;
	flowEfficiencyInfo: IFlowEfficiencyInfo | null;
	sleRiskAtRisk: SleRiskAtRiskSummary | undefined;
}): Record<string, ReactNode | null> {
	const nodes: Record<string, ReactNode | null> = {
		sleRisk: <SleRiskWidget atRisk={ctx.sleRiskAtRisk} />,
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
		workDistribution: (
			<WorkDistributionChart
				workItems={
					[...ctx.cycleTimeData, ...ctx.inProgressItems] as IWorkItem[]
				}
				title="Work Distribution"
				ownerKind={ctx.ownerType}
			/>
		),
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

	Object.assign(nodes, buildInfoNodes(ctx), buildOverviewScoreNodes(ctx));

	return nodes;
}
