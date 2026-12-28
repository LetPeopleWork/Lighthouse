import { useEffect, useMemo, useState } from "react";
import {
	applicabilityFor,
	isTeamOwnedMetricsService,
	narrowsAChartAlreadyDrawn,
} from "../../../hooks/metricsApplicability";
import type { MetricsFetchKey } from "../../../hooks/metricsFetchKeys";
import {
	type AsOfRequest,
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
import type { BlockedCountSnapshot } from "../../../models/BlockedCountSnapshot";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { ICumulativeStateTimeResponse } from "../../../models/Metrics/CumulativeStateTime";
import type { IEstimationVsCycleTimeResponse } from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import type {
	IFeatureSizePercentilesInfo,
	IFeaturesWorkedOnInfo,
} from "../../../models/Metrics/InfoWidgetData";
import type { ProcessBehaviourChartData } from "../../../models/Metrics/ProcessBehaviourChartData";
import type { RunChartData } from "../../../models/Metrics/RunChartData";
import type { ISleRisk } from "../../../models/Metrics/SleRisk";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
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
import { useTerminology } from "../../../services/TerminologyContext";
import { formatLocalDate } from "../../../utils/date/localDate";
import { arrivalsRead } from "../reads/arrivalsRead";
import { closedItemsRead } from "../reads/closedItemsRead";
import { itemsInProgressRead } from "../reads/itemsInProgressRead";
import type { UnitAsked } from "../reads/metricRead";
import { throughputRead } from "../reads/throughputRead";
import { totalWorkItemAgeRead } from "../reads/totalWorkItemAgeRead";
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
	blockedItems: IWorkItem[];
	cycleTimeData: IWorkItem[];
	/**
	 * Empty for a portfolio and for a team that published no target — the two cases the risk column
	 * is meant to be absent in, which is why they are not told apart here.
	 */
	sleRiskValues: ISleRisk[];
	cumulativeStateTime: ICumulativeStateTimeResponse | null;
	/** Cumulative Time per State counted for the chosen Work Items only; null while none are chosen. */
	cumulativeStateTimeForSelection: ICumulativeStateTimeResponse | null;
	/** Cumulative Time per State counted for the chosen stretch only; null while none is chosen. */
	cumulativeStateTimeForScope: ICumulativeStateTimeResponse | null;
	sizePercentileValues: IPercentileValue[];
	allFeaturesForSizeChart: IFeature[];
	/** How many more there are that the reader may not open; counted for the same dates as the Features above. */
	hiddenFeaturesForSizeChart: number;
	throughputPbcData: ProcessBehaviourChartData | null;
	wipPbcData: ProcessBehaviourChartData | null;
	totalWorkItemAgePbcData: ProcessBehaviourChartData | null;
	cycleTimePbcData: ProcessBehaviourChartData | null;
	featureSizePbcData: ProcessBehaviourChartData | null;
	estimationVsCycleTimeData: IEstimationVsCycleTimeResponse | null;
	featureSizeEstimationData: IFeatureSizeEstimationResponse | null;
	serviceLevelExpectation: IPercentileValue | null;
	featureSizeTarget: IPercentileValue | null;
	totalWorkItemAge: number | null;
	arrivalsData: RunChartData | null;
	arrivalsPbcData: ProcessBehaviourChartData | null;
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
	featuresWorkedOnInfo: IFeaturesWorkedOnInfo | null;
	flowEfficiencyInfo: IFlowEfficiencyInfo | null;
	blockedCountHistory: BlockedCountSnapshot[] | null;
	/** How far each request for the selected window has got, by the fetch key that asks for it. */
	fetchStates: FetchKeyStates;
	/** Asks the Throughput process behaviour chart again, for the filtered or the raw view. */
	setThroughputPbcView: (view: "raw" | "filtered") => void;
}

/** How the reader narrowed Cumulative Time per State: to some Work Items, or to one stretch. */
export type CumulativeStateTimeChoices = {
	readonly itemIds: readonly number[];
	readonly scopeDefinitionId: number | null;
};

const noCumulativeStateTimeChoices: CumulativeStateTimeChoices = {
	itemIds: [],
	scopeDefinitionId: null,
};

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
	cumulativeStateTimeChoices: CumulativeStateTimeChoices = noCumulativeStateTimeChoices,
): MetricsData {
	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const cycleTimeTerm = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);

	const [serviceLevelExpectation, setServiceLevelExpectation] =
		useState<IPercentileValue | null>(null);
	const [featureSizeTarget, setFeatureSizeTarget] =
		useState<IPercentileValue | null>(null);
	const [throughputPbcView, setThroughputPbcView] = useState<
		"raw" | "filtered" | undefined
	>(undefined);

	const selectionChosen = cumulativeStateTimeChoices.itemIds.length > 0;
	const scopeChosen = cumulativeStateTimeChoices.scopeDefinitionId !== null;
	const applicable = useMemo(
		() =>
			applicabilityFor(metricsService, {
				selection: selectionChosen,
				scope: scopeChosen,
			}),
		[metricsService, selectionChosen, scopeChosen],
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
	const asOfEnd: AsOfRequest = { ...owner, asOf: selectedWindow.to };

	const totalWorkItemAge = useMetricRead(
		totalWorkItemAgeRead,
		unit,
		selectedWindow,
		isAsked("totalWorkItemAge"),
	);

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

	// The blocked overview spans BOTH open state categories (To Do + In Progress) — an item can be
	// stuck in To Do because it is blocked — so it is sourced from the blocked-eligible endpoint,
	// not filtered out of the WIP (in-progress-only) set.
	const blockedItems = useMetricsQuery(
		"getBlockedItemsAtDate",
		asOfEnd,
		({ ownerId, asOf }) =>
			metricsService.getBlockedItemsAtDate(ownerId, dayOf(asOf)),
		isAsked("blockedItems"),
		`Error getting blocked ${workItemsTerm}:`,
	);

	const wipOverTime = useMetricRead(
		workInProgressRead,
		unit,
		selectedWindow,
		isAsked("wipOverTime"),
	);

	const cycleTimeFailure = `Error fetching ${cycleTimeTerm} data:`;

	const cycleTimeData = useMetricRead(
		closedItemsRead(),
		unit,
		selectedWindow,
		isAsked("cycleTimeData"),
	);

	const flowEfficiency = useMetricsQuery(
		"getFlowEfficiencyInfo",
		selectedWindow,
		({ ownerType: askedFor, ownerId, from, to }) =>
			askedFor === "team"
				? metricsService.getFlowEfficiencyInfoForTeam(
						ownerId,
						dayOf(from),
						dayOf(to),
					)
				: metricsService.getFlowEfficiencyInfoForPortfolio(
						ownerId,
						dayOf(from),
						dayOf(to),
					),
		isAsked("flowEfficiency"),
		cycleTimeFailure,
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

	const cumulativeStateTime = useMetricsQuery(
		"getCumulativeStateTime",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getCumulativeStateTimeForTeam(
				ownerId,
				dayOf(from),
				dayOf(to),
			),
		isAsked("cumulativeStateTime"),
		"Error fetching cumulative state time:",
	);

	const cumulativeStateTimeSelection = useMetricsQuery(
		"getCumulativeStateTimeForItems",
		{ ...selectedWindow, itemIds: cumulativeStateTimeChoices.itemIds },
		({ ownerId, from, to, itemIds }) =>
			metricsService.getCumulativeStateTimeForTeam(
				ownerId,
				dayOf(from),
				dayOf(to),
				[...itemIds],
			),
		isAsked("cumulativeStateTimeSelection"),
		"Error fetching cumulative state time for the chosen work items:",
	);

	const cumulativeStateTimeScope = useMetricsQuery(
		"getCumulativeStateTimeForScope",
		{
			...selectedWindow,
			definitionId: cumulativeStateTimeChoices.scopeDefinitionId,
		},
		({ ownerId, from, to, definitionId }) =>
			metricsService.getCumulativeStateTimeForTeam(
				ownerId,
				dayOf(from),
				dayOf(to),
				undefined,
				definitionId ?? undefined,
			),
		isAsked("cumulativeStateTimeScope"),
		"Error fetching cumulative state time for the chosen stretch:",
	);

	const arrivals = useMetricRead(
		arrivalsRead,
		unit,
		selectedWindow,
		isAsked("arrivals"),
	);

	// The blocked trend looks for its baseline the day before the window starts, while the backend
	// only returns days on or after the start it is given — so the history is asked from one day
	// earlier, or the trend never finds its baseline.
	const blockedCountHistory = useMetricsQuery(
		"getBlockedCountHistory",
		selectedWindow,
		({ ownerId, from, to }) => {
			const baselineStart = dayOf(from);
			baselineStart.setDate(baselineStart.getDate() - 1);
			return metricsService.getBlockedCountHistory(
				ownerId,
				baselineStart,
				dayOf(to),
			);
		},
		isAsked("blockedCountHistory"),
		"Error fetching blocked count history:",
	);

	const coreProcessBehaviourFailure =
		"Error fetching core process behaviour chart data:";

	const wipPbc = useMetricsQuery(
		"getWipPbc",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getWipPbc(ownerId, dayOf(from), dayOf(to)),
		isAsked("pbcCore"),
		coreProcessBehaviourFailure,
	);

	const totalWorkItemAgePbc = useMetricsQuery(
		"getTotalWorkItemAgePbc",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getTotalWorkItemAgePbc(ownerId, dayOf(from), dayOf(to)),
		isAsked("pbcCore"),
		coreProcessBehaviourFailure,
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

	const featureSizePbc = useMetricsQuery(
		"getFeatureSizePbc",
		selectedWindow,
		({ ownerId, from, to }) =>
			portfolioService.getFeatureSizePbc(ownerId, dayOf(from), dayOf(to)),
		isAsked("featureSizePbc"),
		"Error fetching feature size PBC data:",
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

	const processBehaviourFailure =
		"Error fetching process behaviour chart data:";

	const cycleTimePbc = useMetricsQuery(
		"getCycleTimePbc",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getCycleTimePbc(ownerId, dayOf(from), dayOf(to)),
		isAsked("pbcCharts"),
		processBehaviourFailure,
	);

	const arrivalsPbc = useMetricsQuery(
		"getArrivalsPbc",
		selectedWindow,
		({ ownerId, from, to }) =>
			metricsService.getArrivalsPbc(ownerId, dayOf(from), dayOf(to)),
		isAsked("pbcCharts"),
		processBehaviourFailure,
	);

	// The filter is part of the request, so flipping it asks again for this chart alone, and an
	// answer for the view the reader has just left never lands.
	const throughputPbc = useMetricsQuery(
		"getThroughputPbc",
		{ ...selectedWindow, view: throughputPbcView },
		({ ownerId, from, to, view }) =>
			view === undefined
				? metricsService.getThroughputPbc(ownerId, dayOf(from), dayOf(to))
				: metricsService.getThroughputPbc(
						ownerId,
						dayOf(from),
						dayOf(to),
						view,
					),
		isAsked("throughputPbc"),
		processBehaviourFailure,
	);
	const queriesByFetchKey: Record<MetricsFetchKey, readonly QueryProgress[]> = {
		totalWorkItemAge: [totalWorkItemAge.progress],
		throughput: [throughput.progress],
		inProgressItems: [inProgressItems.progress],
		blockedItems: [blockedItems.progress],
		wipOverTime: [wipOverTime.progress],
		cycleTimeData: [cycleTimeData.progress],
		flowEfficiency: [flowEfficiency.progress],
		sleRisk: [sleRisk.progress],
		cumulativeStateTime: [cumulativeStateTime.progress],
		cumulativeStateTimeSelection: [cumulativeStateTimeSelection.progress],
		cumulativeStateTimeScope: [cumulativeStateTimeScope.progress],
		arrivals: [arrivals.progress],
		blockedCountHistory: [blockedCountHistory.progress],
		pbcCore: [wipPbc.progress, totalWorkItemAgePbc.progress],
		featureSizeData: [sizePercentiles.progress, featuresForSizeChart.progress],
		featureSizePbc: [featureSizePbc.progress],
		featureSizeEstimation: [featureSizeEstimation.progress],
		featureSizePercentilesInfo: [featureSizePercentilesInfo.progress],
		estimationVsCycleTime: [estimationVsCycleTime.progress],
		featuresWorkedOnInfo: [featuresWorkedOnInfo.progress],
		pbcCharts: [cycleTimePbc.progress, arrivalsPbc.progress],
		throughputPbc: [throughputPbc.progress],
	};
	const fetchStates: FetchKeyStates = Object.fromEntries(
		Object.entries(queriesByFetchKey).map(([key, queries]) => {
			const state = fetchKeyStateOf(
				queries,
				applicable[key as MetricsFetchKey],
			);
			return [
				key,
				narrowsAChartAlreadyDrawn.has(key)
					? { ...state, hasData: true }
					: state,
			];
		}),
	);

	return {
		throughputData: throughput.answer,
		wipOverTimeData: wipOverTime.answer,
		inProgressItems: listOf(inProgressItems),
		blockedItems: listOf(blockedItems),
		cycleTimeData: listOf(cycleTimeData),
		sleRiskValues: listOf(sleRisk),
		cumulativeStateTime: cumulativeStateTime.answer,
		// A choice the reader has let go of must not keep showing what it last counted.
		cumulativeStateTimeForSelection: selectionChosen
			? cumulativeStateTimeSelection.answer
			: null,
		cumulativeStateTimeForScope: scopeChosen
			? cumulativeStateTimeScope.answer
			: null,
		sizePercentileValues: listOf(sizePercentiles),
		allFeaturesForSizeChart: featuresForSizeChart.answer?.items ?? [],
		hiddenFeaturesForSizeChart: featuresForSizeChart.answer?.hiddenCount ?? 0,
		throughputPbcData: throughputPbc.answer,
		wipPbcData: wipPbc.answer,
		totalWorkItemAgePbcData: totalWorkItemAgePbc.answer,
		cycleTimePbcData: cycleTimePbc.answer,
		featureSizePbcData: featureSizePbc.answer,
		estimationVsCycleTimeData: estimationVsCycleTime.answer,
		featureSizeEstimationData: featureSizeEstimation.answer,
		serviceLevelExpectation,
		featureSizeTarget,
		totalWorkItemAge: totalWorkItemAge.answer,
		arrivalsData: arrivals.answer,
		arrivalsPbcData: arrivalsPbc.answer,
		featureSizePercentilesInfo: featureSizePercentilesInfo.answer,
		featuresWorkedOnInfo: featuresWorkedOnInfo.answer,
		flowEfficiencyInfo: flowEfficiency.answer,
		blockedCountHistory: blockedCountHistory.answer,
		fetchStates,
		setThroughputPbcView,
	};
}
