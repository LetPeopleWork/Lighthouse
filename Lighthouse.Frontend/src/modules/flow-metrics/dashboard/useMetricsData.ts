import { useEffect, useMemo, useState } from "react";
import {
	applicabilityFor,
	isTeamOwnedMetricsService,
} from "../../../hooks/metricsApplicability";
import type { MetricsFetchKey } from "../../../hooks/metricsFetchKeys";
import {
	type MetricsOwnerRequest,
	metricsOwnerKeyOf,
	type OwnerType,
	type WindowRequest,
} from "../../../hooks/metricsOwnerKey";
import {
	dayOf,
	listOf,
	type QueryProgress,
	useMetricsQuery,
} from "../../../hooks/useMetricsQuery";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { IEstimationVsCycleTimeResponse } from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type {
	IFeatureSizePercentilesInfo,
	IFeaturesWorkedOnInfo,
} from "../../../models/Metrics/InfoWidgetData";
import type { RunChartData } from "../../../models/Metrics/RunChartData";
import type { ISleRisk } from "../../../models/Metrics/SleRisk";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import type { IWorkItem } from "../../../models/WorkItem";
import { getMetricsFetchKeys } from "../../../pages/Common/MetricsView/categoryMetadata";
import {
	type FetchKeyStates,
	fetchKeyStateOf,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type {
	IFeatureSizeMetricsService,
	IMetricsService,
	IProjectMetricsService,
	ITeamMetricsService,
} from "../../../services/Api/MetricsService";
import { formatLocalDate } from "../../../utils/date/localDate";
import { closedItemsRead } from "../reads/closedItemsRead";
import { itemsInProgressRead } from "../reads/itemsInProgressRead";
import type { UnitAsked } from "../reads/metricRead";
import { throughputRead } from "../reads/throughputRead";
import { useMetricRead } from "../reads/useMetricRead";
import { workInProgressRead } from "../reads/workInProgressRead";

/**
 * Fetch-everything fallback for callers that do not scope their fetches (tests, and any view that
 * genuinely shows every widget at once). Frozen at module level so the default argument is one
 * stable identity rather than a fresh Set per render.
 */
const allMetricsFetchKeys: ReadonlySet<MetricsFetchKey> = new Set(
	getMetricsFetchKeys(),
);

export interface MetricsData {
	throughputData: RunChartData | null;
	wipOverTimeData: RunChartData | null;
	inProgressItems: IWorkItem[];
	cycleTimeData: IWorkItem[];
	/**
	 * Empty for a portfolio and for a team that published no target — the two cases the risk column
	 * is meant to be absent in, which is why they are not told apart here.
	 */
	sleRiskValues: ISleRisk[];
	/** Cumulative Time per State counted for the chosen Work Items only; null while none are chosen. */
	/** Cumulative Time per State counted for the chosen stretch only; null while none is chosen. */
	sizePercentileValues: IPercentileValue[];
	allFeaturesForSizeChart: IFeature[];
	/** How many more there are that the reader may not open; counted for the same dates as the Features above. */
	hiddenFeaturesForSizeChart: number;
	estimationVsCycleTimeData: IEstimationVsCycleTimeResponse | null;
	featureSizeEstimationData: IFeatureSizeEstimationResponse | null;
	serviceLevelExpectation: IPercentileValue | null;
	featureSizeTarget: IPercentileValue | null;
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
	featuresWorkedOnInfo: IFeaturesWorkedOnInfo | null;
	/** How far each request for the selected window has got, by the fetch key that asks for it. */
	fetchStates: FetchKeyStates;
}

/** How the reader narrowed Cumulative Time per State: to some Work Items, or to one stretch. */
export function useMetricsData<
	T extends IWorkItem | IFeature,
	E extends IFeatureOwner,
>(
	entity: E,
	level: number,
	metricsService: IMetricsService<T>,
	startDate: Date,
	endDate: Date,
	activeFetchKeys: ReadonlySet<MetricsFetchKey> = allMetricsFetchKeys,
): MetricsData {
	const [serviceLevelExpectation, setServiceLevelExpectation] =
		useState<IPercentileValue | null>(null);
	const [featureSizeTarget, setFeatureSizeTarget] =
		useState<IPercentileValue | null>(null);
	const applicable = useMemo(
		() => applicabilityFor(metricsService),
		[metricsService],
	);
	const isAsked = (key: MetricsFetchKey) =>
		activeFetchKeys.has(key) && applicable[key];

	const ownerType: OwnerType = isTeamOwnedMetricsService(metricsService)
		? "team"
		: "portfolio";
	const owner: MetricsOwnerRequest = {
		ownerType,
		...metricsOwnerKeyOf(entity),
	};
	const selectedWindow: WindowRequest = {
		...owner,
		from: formatLocalDate(startDate),
		to: formatLocalDate(endDate),
	};
	const unit: UnitAsked = {
		level,
		number: owner.ownerId,
		updatedAt: owner.ownerUpdatedAt,
	};

	const throughput = useMetricRead(
		throughputRead,
		unit,
		selectedWindow,
		isAsked("throughput"),
	);

	const inProgressItems = useMetricRead(
		itemsInProgressRead,
		unit,
		selectedWindow,
		isAsked("inProgressItems"),
	);

	const wipOverTime = useMetricRead(
		workInProgressRead,
		unit,
		selectedWindow,
		isAsked("wipOverTime"),
	);

	const cycleTimeData = useMetricRead(
		closedItemsRead(),
		unit,
		selectedWindow,
		isAsked("cycleTimeData"),
	);

	// No dates in this request. The risk is a claim about today over the team's own configured
	// history, so moving the range picker must not ask for it again.
	const sleRisk = useMetricsQuery(
		"getSleRisk",
		owner,
		({ ownerId }) =>
			(metricsService as unknown as ITeamMetricsService).getSleRisk(ownerId),
		isAsked("sleRisk"),
		"Error fetching SLE risk:",
	);

	// Each is asked only of a service that has it, which is what `applicable` already says.
	const featureSizeService =
		metricsService as unknown as IFeatureSizeMetricsService;
	const portfolioService = metricsService as unknown as IProjectMetricsService;
	const sizePercentileFailure = "Error fetching Size Percentile Data:";

	const sizePercentiles = useMetricsQuery(
		"getSizePercentiles",
		selectedWindow,
		({ ownerId, from, to }) =>
			featureSizeService.getSizePercentiles(ownerId, dayOf(from), dayOf(to)),
		isAsked("featureSizeData"),
		sizePercentileFailure,
	);

	const featuresForSizeChart = useMetricsQuery(
		"getAllFeaturesForSizeChart",
		selectedWindow,
		({ ownerId, from, to }) =>
			featureSizeService.getAllFeaturesForSizeChart(
				ownerId,
				dayOf(from),
				dayOf(to),
			),
		isAsked("featureSizeData"),
		sizePercentileFailure,
	);

	const featureSizeEstimation = useMetricsQuery(
		"getFeatureSizeEstimation",
		selectedWindow,
		({ ownerId, from, to }) =>
			portfolioService.getFeatureSizeEstimation(
				ownerId,
				dayOf(from),
				dayOf(to),
			),
		isAsked("featureSizeEstimation"),
		"Error fetching feature size estimation data:",
	);

	const featureSizePercentilesInfo = useMetricsQuery(
		"getFeatureSizePercentilesInfo",
		selectedWindow,
		({ ownerId, from, to }) =>
			featureSizeService.getFeatureSizePercentilesInfo(
				ownerId,
				dayOf(from),
				dayOf(to),
			),
		isAsked("featureSizePercentilesInfo"),
		"Error fetching feature size percentiles info:",
	);

	useEffect(() => {
		if (
			entity.serviceLevelExpectationProbability > 0 &&
			entity.serviceLevelExpectationRange > 0
		) {
			setServiceLevelExpectation({
				value: entity.serviceLevelExpectationRange,
				percentile: entity.serviceLevelExpectationProbability,
			});
		}

		if (entity as unknown as IUpperUnit) {
			const portfolio = entity as unknown as IUpperUnit;
			if (
				portfolio.featureSizeTargetProbability &&
				portfolio.featureSizeTargetRange
			) {
				setFeatureSizeTarget({
					percentile: portfolio.featureSizeTargetProbability,
					value: portfolio.featureSizeTargetRange,
				});
			}
		}
	}, [entity]);

	const estimationVsCycleTime = useMetricsQuery(
		"getEstimationVsCycleTimeData",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getEstimationVsCycleTimeData(
				ownerId,
				dayOf(from),
				dayOf(to),
			),
		isAsked("estimationVsCycleTime"),
		"Error fetching estimation vs cycle time data:",
	);

	const featuresWorkedOnInfo = useMetricsQuery(
		"getFeaturesWorkedOnInfo",
		selectedWindow,
		({ ownerId, from, to }) =>
			(
				metricsService as unknown as ITeamMetricsService
			).getFeaturesWorkedOnInfo(ownerId, dayOf(from), dayOf(to)),
		isAsked("featuresWorkedOnInfo"),
		"Error fetching features worked on info:",
	);

	const queriesByFetchKey: Record<MetricsFetchKey, readonly QueryProgress[]> = {
		throughput: [throughput.progress],
		inProgressItems: [inProgressItems.progress],
		wipOverTime: [wipOverTime.progress],
		cycleTimeData: [cycleTimeData.progress],
		sleRisk: [sleRisk.progress],
		featureSizeData: [sizePercentiles.progress, featuresForSizeChart.progress],
		featureSizeEstimation: [featureSizeEstimation.progress],
		featureSizePercentilesInfo: [featureSizePercentilesInfo.progress],
		estimationVsCycleTime: [estimationVsCycleTime.progress],
		featuresWorkedOnInfo: [featuresWorkedOnInfo.progress],
	};
	const fetchStates: FetchKeyStates = Object.fromEntries(
		Object.entries(queriesByFetchKey).map(([key, queries]) => {
			const state = fetchKeyStateOf(
				queries,
				applicable[key as MetricsFetchKey],
			);
			return [key, state];
		}),
	);

	return {
		throughputData: throughput.answer,
		wipOverTimeData: wipOverTime.answer,
		inProgressItems: listOf(inProgressItems),
		cycleTimeData: listOf(cycleTimeData),
		sleRiskValues: listOf(sleRisk),
		sizePercentileValues: listOf(sizePercentiles),
		allFeaturesForSizeChart: featuresForSizeChart.answer?.items ?? [],
		hiddenFeaturesForSizeChart: featuresForSizeChart.answer?.hiddenCount ?? 0,
		estimationVsCycleTimeData: estimationVsCycleTime.answer,
		featureSizeEstimationData: featureSizeEstimation.answer,
		serviceLevelExpectation,
		featureSizeTarget,
		featureSizePercentilesInfo: featureSizePercentilesInfo.answer,
		featuresWorkedOnInfo: featuresWorkedOnInfo.answer,
		fetchStates,
	};
}
