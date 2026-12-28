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
import type { IFeaturesWorkedOnInfo } from "../../../models/Metrics/InfoWidgetData";
import type { ISleRisk } from "../../../models/Metrics/SleRisk";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IWorkItem } from "../../../models/WorkItem";
import { getMetricsFetchKeys } from "../../../pages/Common/MetricsView/categoryMetadata";
import {
	type FetchKeyStates,
	fetchKeyStateOf,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type {
	IMetricsService,
	ITeamMetricsService,
} from "../../../services/Api/MetricsService";
import { formatLocalDate } from "../../../utils/date/localDate";
import { itemsInProgressRead } from "../reads/itemsInProgressRead";
import type { UnitAsked } from "../reads/metricRead";
import { useMetricRead } from "../reads/useMetricRead";

/**
 * Fetch-everything fallback for callers that do not scope their fetches (tests, and any view that
 * genuinely shows every widget at once). Frozen at module level so the default argument is one
 * stable identity rather than a fresh Set per render.
 */
const allMetricsFetchKeys: ReadonlySet<MetricsFetchKey> = new Set(
	getMetricsFetchKeys(),
);

export interface MetricsData {
	inProgressItems: IWorkItem[];
	/**
	 * Empty for a portfolio and for a team that published no target — the two cases the risk column
	 * is meant to be absent in, which is why they are not told apart here.
	 */
	sleRiskValues: ISleRisk[];
	/** Cumulative Time per State counted for the chosen stretch only; null while none is chosen. */
	serviceLevelExpectation: IPercentileValue | null;
	featuresWorkedOnInfo: IFeaturesWorkedOnInfo | null;
	/** How far each request for the selected window has got, by the fetch key that asks for it. */
	fetchStates: FetchKeyStates;
}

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

	const inProgressItems = useMetricRead(
		itemsInProgressRead,
		unit,
		selectedWindow,
		isAsked("inProgressItems"),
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
	}, [entity]);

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
		inProgressItems: [inProgressItems.progress],
		sleRisk: [sleRisk.progress],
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
		inProgressItems: listOf(inProgressItems),
		sleRiskValues: listOf(sleRisk),
		serviceLevelExpectation,
		featuresWorkedOnInfo: featuresWorkedOnInfo.answer,
		fetchStates,
	};
}
