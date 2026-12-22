import type { BlockedCountSnapshot } from "../../models/BlockedCountSnapshot";
import type { IFeature } from "../../models/Feature";
import type { IForecastInputCandidates } from "../../models/Forecasts/ForecastInputCandidates";
import type { ForecastPredictabilityScore } from "../../models/Forecasts/ForecastPredictabilityScore";
import type { ICumulativeStateTimeResponse } from "../../models/Metrics/CumulativeStateTime";
import type { ICumulativeStateTimeCandidatesResponse } from "../../models/Metrics/CumulativeStateTimeCandidates";
import type { ICumulativeStateTimeItemsResponse } from "../../models/Metrics/CumulativeStateTimeItems";
import type { ICycleTimeOutliers } from "../../models/Metrics/CycleTimeOutliers";
import type { IEstimationVsCycleTimeResponse } from "../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../models/Metrics/FeatureSizeEstimationData";
import type { IFlowEfficiencyInfo } from "../../models/Metrics/FlowEfficiencyInfo";
import type {
	IArrivalsInfo,
	ICycleTimePercentilesInfo,
	IFeaturesWorkedOnInfo,
	IPredictabilityScoreInfo,
	IThroughputInfo,
	ITotalWorkItemAgeInfo,
	IWipOverviewInfo,
} from "../../models/Metrics/InfoWidgetData";
import type { ProcessBehaviourChartData } from "../../models/Metrics/ProcessBehaviourChartData";
import type { RunChartData } from "../../models/Metrics/RunChartData";
import type { ISleRisk } from "../../models/Metrics/SleRisk";
import type { IWithinSleInfo } from "../../models/Metrics/WithinSleInfo";
import type { OpenToReader } from "../../models/OpenToReader";
import type { IPercentileValue } from "../../models/PercentileValue";
import type { IPerStatePercentileValues } from "../../models/PerStatePercentileValues";
import type { IWorkItem } from "../../models/WorkItem";
import type { IFeatureSizeMetricsService } from "./FeatureSizeMetricsService";
import type { IOverTimeMetricsService } from "./OverTimeMetricsService";

export interface IMetricsService<T extends IWorkItem | IFeature>
	extends IOverTimeMetricsService {
	getThroughput(
		id: number,
		startDate: Date,
		endDate: Date,
		view?: "raw" | "filtered",
	): Promise<RunChartData>;

	getWorkInProgressOverTime(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<RunChartData>;

	getInProgressItems(id: number, asOfDate: Date): Promise<IWorkItem[]>;

	/** Without a definition, the items closed in the range; with one, those that reached its end state in the range. */
	getCycleTimeData(
		id: number,
		startDate: Date,
		endDate: Date,
		definitionId?: number,
	): Promise<T[]>;

	getCycleTimePercentiles(
		id: number,
		startDate: Date,
		endDate: Date,
		definitionId?: number,
	): Promise<IPercentileValue[]>;

	getWorkItemAgePercentiles(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IPercentileValue[]>;

	getAgeInStatePercentiles(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IPerStatePercentileValues[]>;

	getCumulativeStateTimeForTeam(
		id: number,
		startDate: Date,
		endDate: Date,
		itemIds?: number[],
		definitionId?: number,
	): Promise<ICumulativeStateTimeResponse>;

	getCumulativeStateTimeItemsForTeam(
		id: number,
		state: string,
		startDate: Date,
		endDate: Date,
		itemIds?: number[],
	): Promise<ICumulativeStateTimeItemsResponse>;

	getCumulativeStateTimeItemsForPortfolio(
		id: number,
		state: string,
		startDate: Date,
		endDate: Date,
		itemIds?: number[],
	): Promise<ICumulativeStateTimeItemsResponse>;

	getCumulativeStateTimeCandidatesForTeam(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ICumulativeStateTimeCandidatesResponse>;

	getCumulativeStateTimeCandidatesForPortfolio(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ICumulativeStateTimeCandidatesResponse>;

	getMultiItemForecastPredictabilityScore(
		id: number,
		startDate: Date,
		endDate: Date,
		view?: "raw" | "filtered",
	): Promise<ForecastPredictabilityScore>;

	getTotalWorkItemAge(id: number, asOfDate: Date): Promise<number>;

	getThroughputPbc(
		id: number,
		startDate: Date,
		endDate: Date,
		view?: "raw" | "filtered",
	): Promise<ProcessBehaviourChartData>;

	getWipPbc(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ProcessBehaviourChartData>;

	getTotalWorkItemAgePbc(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ProcessBehaviourChartData>;

	getCycleTimePbc(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ProcessBehaviourChartData>;

	/** Absent on a service that cannot judge outliers; the scatterplot then sets nothing apart. */
	getCycleTimeOutliers?(
		id: number,
		startDate: Date,
		endDate: Date,
		definitionId: number | null,
	): Promise<ICycleTimeOutliers>;

	getEstimationVsCycleTimeData(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IEstimationVsCycleTimeResponse>;

	getArrivals(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<RunChartData>;

	getArrivalsPbc(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ProcessBehaviourChartData>;

	getThroughputInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IThroughputInfo>;

	getArrivalsInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IArrivalsInfo>;

	getWipOverviewInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IWipOverviewInfo>;

	getTotalWorkItemAgeInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<ITotalWorkItemAgeInfo>;

	getPredictabilityScoreInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IPredictabilityScoreInfo>;

	getCycleTimePercentilesInfo(
		id: number,
		startDate: Date,
		endDate: Date,
		definitionId?: number,
	): Promise<ICycleTimePercentilesInfo>;

	getWithinSleInfo(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IWithinSleInfo>;

	getBlockedCountHistory(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<BlockedCountSnapshot[]>;

	getBlockedItemsAtDate(id: number, date: Date | string): Promise<IWorkItem[]>;

	getFlowEfficiencyInfoForTeam(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IFlowEfficiencyInfo>;

	getFlowEfficiencyInfoForPortfolio(
		id: number,
		startDate: Date,
		endDate: Date,
	): Promise<IFlowEfficiencyInfo>;
}

export interface ITeamMetricsService
	extends IMetricsService<IWorkItem>,
		IFeatureSizeMetricsService {
	getFeaturesInProgress(
		teamId: number,
		asOfDate: Date,
	): Promise<OpenToReader<IWorkItem>>;
	/**
	 * Teams only. A feature can sit in several portfolios, each with its own target and its own
	 * history, so it would have several answers and no way to pick one — which is why this lives on
	 * the team service rather than on the shared one.
	 *
	 * No dates. The evidence is the team's configured history and the question is about today, so
	 * there is no window for a caller to choose and nothing for the range picker to move.
	 */
	getSleRisk(teamId: number): Promise<ISleRisk[]>;
	getForecastInputCandidates(teamId: number): Promise<IForecastInputCandidates>;
	getFeaturesWorkedOnInfo(
		teamId: number,
		startDate: Date,
		endDate: Date,
	): Promise<IFeaturesWorkedOnInfo>;
}

export interface IProjectMetricsService
	extends IMetricsService<IFeature>,
		IFeatureSizeMetricsService {
	getFeatureSizePbc(
		projectId: number,
		startDate: Date,
		endDate: Date,
	): Promise<ProcessBehaviourChartData>;

	getFeatureSizeEstimation(
		projectId: number,
		startDate: Date,
		endDate: Date,
	): Promise<IFeatureSizeEstimationResponse>;
}
