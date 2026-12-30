import type {
	FlowItemClosedFieldsFragment,
	FlowItemFieldsFragment,
	FlowItemListedFieldsFragment,
	FlowItemProgressFieldsFragment,
	ItemForecastFieldsFragment,
	ItemsPerDayFieldsFragment,
	MetricComparisonFieldsFragment,
	MetricTotalFieldsFragment,
	StaleReasonKind,
	StateCategory,
	TrendDirection,
	WithinSleVerdict,
} from "../generated/graphql";
import { dayOf } from "../hooks/metricsQuery";
import type { BlockedCountSnapshot } from "../models/BlockedCountSnapshot";
import type { IFeature } from "../models/Feature";
import type { IForecastPredictabilityScore } from "../models/Forecasts/ForecastPredictabilityScore";
import { TEAM_LEVEL } from "../models/Mapping/UnitLevel";
import type { ICumulativeStateTimeResponse } from "../models/Metrics/CumulativeStateTime";
import type { ICumulativeStateTimeCandidateRow } from "../models/Metrics/CumulativeStateTimeCandidates";
import type { ICycleTimeOutliers } from "../models/Metrics/CycleTimeOutliers";
import type { IEstimationVsCycleTimeResponse } from "../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../models/Metrics/FeatureSizeEstimationData";
import type { IFeatureSizePercentilesInfo } from "../models/Metrics/InfoWidgetData";
import type { IRunChartData } from "../models/Metrics/RunChartData";
import type { IWithinSleInfo } from "../models/Metrics/WithinSleInfo";
import type { IWithinSleOverTime } from "../models/Metrics/WithinSleOverTime";
import type { IWorkItem } from "../models/WorkItem";
import { outlookReasonKinds } from "../modules/flow-metrics/reads/flowItemFields";
import type { MetricTotal } from "../modules/flow-metrics/reads/metricTotal";
import { formatLocalDate } from "../utils/date/localDate";

/**
 * Stands in for `askGraphQl` in a test that has a metrics service of its own: what the service answers to the
 * matching call comes back the way the server would have said it.
 *
 *     vi.mock("…/services/Api/askGraphQl", async () => import("…/tests/flowMetricsFromService"));
 */
type TimeInStateRows = {
	readonly items: readonly {
		readonly workItemId: number;
		readonly referenceId: string;
		readonly title: string;
		readonly type: string;
		readonly state: string;
		readonly stateCategory: IWorkItem["stateCategory"];
		readonly url: string | null;
		readonly daysContributed: number;
	}[];
};

type FlowMetricsService = {
	getThroughput(
		unit: number,
		start: Date,
		end: Date,
		view?: "filtered",
	): unknown;
	getArrivals(unit: number, start: Date, end: Date): unknown;
	getThroughputInfo(unit: number, start: Date, end: Date): unknown;
	getArrivalsInfo(unit: number, start: Date, end: Date): unknown;
	getWorkInProgressOverTime(unit: number, start: Date, end: Date): unknown;
	getInProgressItems(unit: number, day: Date): unknown;
	getSleRisk?(unit: number): unknown;
	getForecastInputCandidates?(unit: number): unknown;
	getFeaturesInProgress?(unit: number, asOf: Date): unknown;
	getFeaturesWorkedOnInfo?(unit: number, start: Date, end: Date): unknown;
	getTotalWorkItemAge(unit: number, day: Date): unknown;
	getWipOverviewInfo(unit: number, start: Date, end: Date): unknown;
	getTotalWorkItemAgeInfo(unit: number, start: Date, end: Date): unknown;
	getMultiItemForecastPredictabilityScore(
		unit: number,
		start: Date,
		end: Date,
		view?: "filtered",
	): unknown;
	getPredictabilityScoreInfo(unit: number, start: Date, end: Date): unknown;
	getCycleTimeData(...asked: OfOneCycleTime): unknown;
	getCycleTimePercentiles(...asked: OfOneCycleTime): unknown;
	getCycleTimePercentilesInfo(...asked: OfOneCycleTime): unknown;
	/** A service without it has no limits to judge by. */
	getCycleTimeOutliers?(
		unit: number,
		start: Date,
		end: Date,
		definitionId: number | null,
	): unknown;
	/** The chart as the server words it; a service without it has none to show. */
	getProcessBehaviour?(
		unit: number,
		start: Date,
		end: Date,
		metric: string,
		view: "filtered" | undefined,
		part: "points" | "items",
	): unknown;
	getWithinSleInfo(unit: number, start: Date, end: Date): unknown;
	getPercentilesOverTime(
		unit: number,
		selection: number | "age",
		start: Date,
		end: Date,
	): unknown;
	getProcessBehaviorOverTime(
		unit: number,
		metricType: string,
		start: Date,
		end: Date,
	): unknown;
	getWithinSleOverTime(
		unit: number,
		horizon: number,
		start: Date,
		end: Date,
	): unknown;
	getAgeInStatePercentiles(unit: number, start: Date, end: Date): unknown;
	getWorkItemAgePercentiles(unit: number, start: Date, end: Date): unknown;
	getCumulativeStateTimeForTeam(
		unit: number,
		start: Date,
		end: Date,
		itemIds?: number[],
		definitionId?: number,
	): unknown;
	getCumulativeStateTimeItemsForTeam: TimeInStateOfUnit;
	getCumulativeStateTimeItemsForPortfolio: TimeInStateOfUnit;
	getCumulativeStateTimeCandidatesForTeam: OfOneRange;
	getCumulativeStateTimeCandidatesForPortfolio: OfOneRange;
	getFlowEfficiencyInfoForTeam: OfOneRange;
	getFlowEfficiencyInfoForPortfolio: OfOneRange;
	getBlockedCountHistory: OfOneRange;
	getBlockedItemsAtDate(unit: number, day: Date): unknown;
	getAllFeaturesForSizeChart: OfOneRange;
	getFeatureSizePercentilesInfo: OfOneRange;
	/** Only the service of an upper unit has it. */
	getFeatureSizeEstimation?: OfOneRange;
	getEstimationVsCycleTimeData: OfOneRange;
};

type OfOneRange = (unit: number, start: Date, end: Date) => unknown;

type TimeInStateOfUnit = (
	unit: number,
	state: string,
	start: Date,
	end: Date,
	itemIds?: number[],
) => unknown;

/** A service is asked for the default Cycle Time by leaving the last one out. */
type OfOneCycleTime = [
	unit: number,
	start: Date,
	end: Date,
	definitionId?: number,
];

type Asked = {
	readonly level: number;
	readonly number: number;
	readonly from: string;
	readonly to: string;
	readonly day: string;
	readonly view?: string;
	/** Which process behaviour chart is asked about. */
	readonly metric?: string;
	/** Whether the items behind its points are asked for, or the points. */
	readonly part?: "points" | "items";
	readonly definitionId?: number;
	/** Which state the time of each item is asked for. */
	readonly state?: string;
	/** The chosen items; none or empty asks about all of them. */
	readonly itemIds?: readonly number[] | null;
	readonly horizon?: number | null;
};

let answering: FlowMetricsService | undefined;

/** The service that answers from now on. */
export function flowMetricsComeFrom(service: unknown): void {
	answering = service as FlowMetricsService;
}

const METRICS: ReadonlySet<string> = new Set([
	"cycleTimes",
	"withinSle",
	"ageInStatePercentiles",
	"workItemAgePercentiles",
	"throughputComparison",
	"throughput",
	"arrivalsComparison",
	"arrivals",
	"workInProgress",
	"wipComparison",
	"totalWorkItemAgeComparison",
	"totalWorkItemAge",
	"itemsInProgress",
	"processBehaviour",
	"predictabilityComparison",
	"predictability",
	"percentilesOverTime",
	"processBehaviourOverTime",
	"withinSleOverTime",
	"timePerState",
	"timeInState",
	"timePerStateCandidates",
	"flowEfficiency",
	"blockedCounts",
	"blockedItems",
	"featureSizes",
	"sizeAgainstEstimate",
	"estimateAgainstCycleTime",
	"featuresInProgress",
	"featuresWorkedOnComparison",
]);

/** What a unit is asked for without a range. A service that says nothing has nothing to show. */
const unitAnswers: Readonly<
	Record<
		string,
		(service: FlowMetricsService, asked: Asked) => Promise<unknown>
	>
> = {
	sleRisk: async (service, { number }) =>
		(await service.getSleRisk?.(number)) ?? [],
	forecastInputCandidates: async (service, { number }) =>
		await service.getForecastInputCandidates?.(number),
};

/** These words also stand for other things in a question; only with arguments do they name the metric. */
const METRICS_WITH_ARGUMENTS: ReadonlySet<string> = new Set([
	"processBehaviour",
	"predictability",
]);

function metricAskedBy(question: string): string | undefined {
	for (const [, word, argumentsStart] of question.matchAll(/(\w+)\s*(\(?)/g)) {
		if (
			METRICS.has(word) &&
			(argumentsStart || !METRICS_WITH_ARGUMENTS.has(word))
		) {
			return word;
		}
	}
	return undefined;
}

export async function askGraphQl(
	question: { toString(): string },
	asked: Asked,
): Promise<unknown> {
	const ofTheUnit = Object.keys(unitAnswers).find((name) =>
		new RegExp(String.raw`\b${name}\b`).test(question.toString()),
	);
	if (answering && ofTheUnit) {
		return {
			unit: {
				[ofTheUnit]: await unitAnswers[ofTheUnit](answering, asked),
			},
		};
	}
	const sizeOrEstimates = Object.keys(sizeAndEstimateAnswers).filter((name) =>
		new RegExp(String.raw`\b${name}\b`).test(question.toString()),
	);
	if (answering && sizeOrEstimates.length > 0) {
		const service = answering;
		const answers = await Promise.all(
			sizeOrEstimates.map(async (name) => [
				name,
				await sizeAndEstimateAnswers[name](service, asked),
			]),
		);
		return { unit: { flowMetrics: Object.fromEntries(answers) } };
	}
	const metric = metricAskedBy(question.toString());
	if (!answering || !metric) {
		throw new Error(`No service answers ${metric ?? question.toString()}.`);
	}
	const timeOrBlocked = timeAndBlockedAnswers[metric];
	let answer: unknown;
	if (timeOrBlocked) {
		answer = await timeOrBlocked(answering, asked);
	} else if (metric === "cycleTimes") {
		answer = await cycleTimesFrom(answering, question.toString(), asked);
	} else {
		answer = await answerOf(answering, metric, {
			...asked,
			part: /\bitems(?=\s*\{)/.test(question.toString()) ? "items" : "points",
		});
	}
	const answered = { [metric]: answer };
	return {
		unit: asked.day ? { flowMetricsOn: answered } : { flowMetrics: answered },
	};
}

const rangeOf = ({ number, from, to }: Asked) =>
	[number, dayOf(from), dayOf(to)] as const;

const estimationStatusFrom = (status: string | undefined) =>
	(status ?? "NotConfigured")
		.replace(/(?<=[a-z])(?=[A-Z])/g, "_")
		.toUpperCase();

/** Feature sizes and both estimate answers. A question may ask for several of them at once. */
const sizeAndEstimateAnswers: Record<
	string,
	(service: FlowMetricsService, asked: Asked) => Promise<unknown>
> = {
	featureSizes: async (service, asked) => {
		const range = rangeOf(asked);
		const [sized, percentiles] = (await Promise.all([
			service.getAllFeaturesForSizeChart(...range),
			service.getFeatureSizePercentilesInfo(...range),
		])) as [
			{ items?: Row[]; hiddenCount?: number } | undefined,
			Partial<IFeatureSizePercentilesInfo> | undefined,
		];
		return {
			items: (sized?.items ?? []).map(flowItemFrom),
			hiddenCount: sized?.hiddenCount ?? 0,
			percentiles: percentiles?.percentiles ?? [],
			comparison: {
				percentiles: percentiles?.percentiles ?? [],
				...comparisonFrom(percentiles),
			},
		};
	},
	sizeAgainstEstimate: async (service, asked) => {
		const answer = (await service.getFeatureSizeEstimation?.(
			...rangeOf(asked),
		)) as IFeatureSizeEstimationResponse | undefined;
		return answer
			? { ...answer, status: estimationStatusFrom(answer.status) }
			: null;
	},
	estimateAgainstCycleTime: async (service, asked) => {
		const range = rangeOf(asked);
		const answer = (await service.getEstimationVsCycleTimeData(...range)) as
			| IEstimationVsCycleTimeResponse
			| undefined;
		const named = new Set(
			answer?.dataPoints?.flatMap(({ workItemIds }) => workItemIds),
		);
		const closed = named.size
			? (((await service.getCycleTimeData(...range)) ?? []) as Row[])
			: [];
		return {
			diagnostics: {
				totalCount: 0,
				mappedCount: 0,
				unmappedCount: 0,
				invalidCount: 0,
			},
			estimationUnit: null,
			useNonNumericEstimation: false,
			categoryValues: [],
			...answer,
			status: estimationStatusFrom(answer?.status),
			dataPoints: answer?.dataPoints ?? [],
			items: closed.filter(({ id }) => named.has(id)).map(flowItemFrom),
		};
	},
};

/** Where time goes and what is blocked. A service that says nothing has nothing to show, which is no failure. */
const timeAndBlockedAnswers: Partial<
	Record<
		string,
		(service: FlowMetricsService, asked: Asked) => Promise<unknown>
	>
> = {
	featuresInProgress: async (service, { number, day }) => {
		const inProgress = (await service.getFeaturesInProgress?.(
			number,
			day ? new Date(day) : new Date(),
		)) as { items: Row[]; hiddenCount: number } | undefined;
		return {
			items: (inProgress?.items ?? []).map((row) => ({
				...flowItemInProgressFrom(row),
				owningUnitName: row.owningTeam ?? "",
				forecasts: forecastsFrom(row),
			})),
			hiddenCount: inProgress?.hiddenCount ?? 0,
		};
	},
	featuresWorkedOnComparison: async (service, asked) => {
		const info = await service.getFeaturesWorkedOnInfo?.(...rangeOf(asked));
		return info ? metricTotalFrom(info) : null;
	},
	timePerState: async (service, asked) => {
		const range = rangeOf(asked);
		const itemIds = asked.itemIds?.length ? [...asked.itemIds] : undefined;
		const definitionId = asked.definitionId ?? undefined;
		// Older tests check the call, so a choice nobody made is left out of it altogether.
		let answer: unknown;
		if (definitionId !== undefined) {
			answer = await service.getCumulativeStateTimeForTeam(
				...range,
				itemIds,
				definitionId,
			);
		} else if (itemIds) {
			answer = await service.getCumulativeStateTimeForTeam(...range, itemIds);
		} else {
			answer = await service.getCumulativeStateTimeForTeam(...range);
		}
		return { states: (answer as ICumulativeStateTimeResponse)?.states ?? [] };
	},
	timeInState: async (service, asked) => {
		const { number, from, to, state = "" } = asked;
		const itemIds = asked.itemIds?.length ? [...asked.itemIds] : undefined;
		const query = [number, state, dayOf(from), dayOf(to), itemIds] as const;
		const answer = (await (asked.level === TEAM_LEVEL
			? service.getCumulativeStateTimeItemsForTeam(...query)
			: service.getCumulativeStateTimeItemsForPortfolio(...query))) as
			| TimeInStateRows
			| undefined;
		return {
			state,
			items: (answer?.items ?? []).map((row) => ({
				item: {
					id: row.workItemId,
					referenceId: row.referenceId,
					name: row.title,
					type: row.type,
					state: row.state,
					stateCategory: stateCategoryFrom(row.stateCategory),
					url: row.url,
				},
				days: row.daysContributed,
			})),
		};
	},
	timePerStateCandidates: async (service, asked) => {
		const range = rangeOf(asked);
		const answer = (await (asked.level === TEAM_LEVEL
			? service.getCumulativeStateTimeCandidatesForTeam(...range)
			: service.getCumulativeStateTimeCandidatesForPortfolio(...range))) as
			| { items: ICumulativeStateTimeCandidateRow[] }
			| undefined;
		return answer?.items ?? [];
	},
	flowEfficiency: async (service, asked) => {
		const range = rangeOf(asked);
		const answer = await (asked.level === TEAM_LEVEL
			? service.getFlowEfficiencyInfoForTeam(...range)
			: service.getFlowEfficiencyInfoForPortfolio(...range));
		// The server always says something; for a unit with nothing set up it says this.
		return (
			answer ?? {
				isConfigured: false,
				hasDataInScope: false,
				efficiencyPercent: 0,
				totalDoingDays: 0,
				waitDays: 0,
			}
		);
	},
	// The question itself starts a day before the range on screen, so its days are passed on as they are.
	blockedCounts: async (service, asked) =>
		((await service.getBlockedCountHistory(...rangeOf(asked))) as
			| BlockedCountSnapshot[]
			| undefined) ?? [],
	blockedItems: async (service, { number, day }) =>
		(
			((await service.getBlockedItemsAtDate(number, dayOf(day))) ?? []) as Row[]
		).map((item) => ({
			...flowItemFrom(item),
			blockedSince: item.blockedSince ?? null,
			forecasts: forecastsFrom(item),
		})),
};

async function answerOf(
	service: FlowMetricsService,
	metric: string,
	{
		number,
		from,
		to,
		day,
		view,
		metric: charted = "",
		part = "points",
		horizon,
	}: Asked,
): Promise<unknown> {
	if (day) {
		const onThatDay = [number, dayOf(day)] as const;
		if (metric === "workItemAgePercentiles") {
			// Only the last day of the range says which day is meant.
			return (
				(await service.getWorkItemAgePercentiles(
					number,
					dayOf(day),
					dayOf(day),
				)) ?? []
			);
		}
		return metric === "totalWorkItemAge"
			? ((await service.getTotalWorkItemAge(...onThatDay)) ?? 0)
			: (((await service.getInProgressItems(...onThatDay)) ?? []) as Row[]).map(
					flowItemInProgressFrom,
				);
	}
	const window = [number, dayOf(from), dayOf(to)] as const;
	const filtered =
		view === "FILTERED" ? (["filtered"] as const) : ([] as const);
	const [start, end] = [window[1], window[2]];
	switch (metric) {
		case "percentilesOverTime":
			return service.getPercentilesOverTime(
				number,
				horizon ?? "age",
				start,
				end,
			);
		case "processBehaviourOverTime":
			return service.getProcessBehaviorOverTime(
				number,
				metricTypes[charted],
				start,
				end,
			);
		case "withinSleOverTime":
			return recordedSharesFrom(
				await service.getWithinSleOverTime(number, horizon ?? 0, start, end),
			);
		case "processBehaviour":
			return (
				(await service.getProcessBehaviour?.(
					...window,
					charted,
					filtered[0],
					part,
				)) ?? null
			);
		case "throughput":
			return itemsPerDayFrom(
				await service.getThroughput(...window, ...filtered),
			);
		case "arrivals":
			return itemsPerDayFrom(await service.getArrivals(...window));
		case "workInProgress":
			return itemsPerDayFrom(
				await service.getWorkInProgressOverTime(...window),
			);
		case "throughputComparison":
			return metricTotalFrom(await service.getThroughputInfo(...window));
		case "arrivalsComparison":
			return metricTotalFrom(await service.getArrivalsInfo(...window));
		case "wipComparison":
			return comparisonFrom(await service.getWipOverviewInfo(...window));
		case "totalWorkItemAgeComparison":
			return comparisonFrom(await service.getTotalWorkItemAgeInfo(...window));
		case "withinSle":
			return shareFrom(await service.getWithinSleInfo(...window));
		case "ageInStatePercentiles":
			return (await service.getAgeInStatePercentiles(...window)) ?? [];
		case "predictability":
			return scoreFrom(
				await service.getMultiItemForecastPredictabilityScore(
					...window,
					...filtered,
				),
			);
		default:
			return comparisonFrom(
				await service.getPredictabilityScoreInfo(...window),
			);
	}
}

const metricTypes: Record<string, string> = {
	THROUGHPUT: "Throughput",
	TOTAL_WORK_ITEM_AGE: "WorkItemAge",
	WORK_IN_PROGRESS: "Wip",
	CYCLE_TIME: "CycleTime",
	ARRIVALS: "Arrivals",
	FEATURE_SIZE: "FeatureSize",
};

function recordedSharesFrom(answer: unknown) {
	const shares = answer as IWithinSleOverTime;
	return {
		minimumClosed: 5,
		...shares,
		days: shares.days.map((day) => ({
			...day,
			origin: day.origin === "FilledIn" ? "FILLED_IN" : "RECORDED",
			verdict: day.verdict === "Measured" ? "MEASURED" : "TOO_FEW",
		})),
	};
}

async function cycleTimesFrom(
	service: FlowMetricsService,
	question: string,
	{ number, from, to, definitionId }: Asked,
): Promise<unknown> {
	const range = [number, dayOf(from), dayOf(to)] as const;
	const asked: OfOneCycleTime =
		definitionId === undefined ? [...range] : [...range, definitionId];
	const [part] =
		/\b(outliers|comparison|percentiles|items)(?=\s*\{)/.exec(question) ?? [];
	switch (part) {
		case "items":
			return {
				items: (
					((await service.getCycleTimeData(...asked)) ?? []) as Row[]
				).map(closedItemFrom),
			};
		case "percentiles":
			return {
				percentiles: (await service.getCycleTimePercentiles(...asked)) ?? [],
			};
		case "comparison":
			return {
				comparison: comparisonFrom(
					await service.getCycleTimePercentilesInfo(...asked),
				),
			};
		default:
			return {
				outliers: outliersFrom(
					await service.getCycleTimeOutliers?.(...range, definitionId ?? null),
				),
			};
	}
}

function outliersFrom(answer: unknown) {
	const { upperNaturalProcessLimit = null, outlierWorkItemIds = [] } =
		(answer ?? {}) as Partial<ICycleTimeOutliers>;
	return { limit: upperNaturalProcessLimit, itemIds: outlierWorkItemIds };
}

const answeredVerdicts = {
	NoSle: "NO_SLE",
	TooFew: "TOO_FEW",
	Measured: "MEASURED",
} satisfies Record<string, WithinSleVerdict>;

function shareFrom(answer: unknown) {
	const share = answer as IWithinSleInfo | undefined;
	// The server always has a verdict, so a service without one cannot answer.
	if (!share) throw new Error("No share within the target.");
	return {
		slePercentile: null,
		sleDays: null,
		sharePercent: null,
		...share,
		verdict: answeredVerdicts[share.verdict],
		comparison: trendFrom(share.comparison),
	};
}

function scoreFrom(answer: unknown) {
	const score = answer as IForecastPredictabilityScore | null;
	// Nothing to score is an answer too; the server has no way to say it, so the question fails.
	if (!score) throw new Error("No score.");
	return {
		score: score.predictabilityScore,
		percentiles: score.percentiles,
		results: [...score.forecastResults].map(([value, count]) => ({
			value,
			count,
		})),
	};
}

type Row = IWorkItem &
	Partial<
		Pick<
			IFeature,
			| "size"
			| "owningTeam"
			| "forecasts"
			| "teamsWithoutForecast"
			| "outlookReasons"
		>
	>;

const staleKinds = {
	TimeInState: "TIME_IN_STATE",
	BlockedDuration: "BLOCKED_DURATION",
	TimeInStateWhileBlocked: "TIME_IN_STATE_WHILE_BLOCKED",
} satisfies Record<string, StaleReasonKind>;

const answeredReasonKind = (word: string) =>
	Object.entries(outlookReasonKinds).find(([, known]) => known === word)?.[0];

const forecastsFrom = (item: Row): ItemForecastFieldsFragment | null =>
	item.forecasts
		? {
				dates: item.forecasts.map((forecast) => ({
					percentile: forecast.probability,
					expectedDate: formatLocalDate(new Date(forecast.expectedDate)),
					beyondHorizon: forecast.beyondHorizon ?? false,
					horizonYears: forecast.horizonYears ?? 0,
					filterApplied: forecast.filterApplied ?? false,
					excludedSummary: forecast.excludedSummary ?? null,
				})),
				unitsWithoutForecast: item.teamsWithoutForecast ?? [],
				outlookReasons: (item.outlookReasons ?? []).map((reason) => ({
					kind: answeredReasonKind(reason.kind) as never,
					count: reason.count,
					names: reason.names,
					level: reason.level ?? null,
				})),
			}
		: null;

function flowItemInProgressFrom(item: Row): FlowItemProgressFieldsFragment {
	return {
		...flowItemFrom(item),
		blockedSince: item.blockedSince ?? null,
		staleness: {
			isStale: item.isStale === true,
			reasons: (item.staleReasons ?? []).map(({ kind, days, stateName }) => ({
				kind: staleKinds[kind],
				days,
				stateName: stateName ?? null,
			})),
		},
		forecasts: forecastsFrom(item),
	};
}

function closedItemFrom(item: Row): FlowItemClosedFieldsFragment {
	return {
		...flowItemFrom(item),
		namedCycleTimes: (item.namedCycleTimes ?? []).map(
			({ endDate, ...measured }) => ({
				...measured,
				endDate: new Date(endDate).toISOString(),
			}),
		),
		forecasts: forecastsFrom(item),
	};
}

function itemsPerDayFrom(answer: unknown): ItemsPerDayFieldsFragment {
	const chart = (answer ?? {}) as Partial<IRunChartData>;
	const itemsPerDay = Array.from(
		{ length: chart.history ?? 0 },
		(_, day) => chart.workItemsPerUnitOfTime?.[day] ?? [],
	);
	const items = new Map(
		itemsPerDay.flat().map((item) => [item.id, flowItemFrom(item)]),
	);
	return {
		total: chart.total ?? 0,
		days: itemsPerDay.map((onDay) => ({ itemIds: onDay.map(({ id }) => id) })),
		items: [...items.values()],
		blackoutDays: [...(chart.blackoutDayIndices ?? [])],
	};
}

const momentFrom = (moment: Date | string | null | undefined) =>
	moment ? new Date(moment).toISOString() : null;

const stateCategoryFrom = (category: IWorkItem["stateCategory"] | undefined) =>
	(category ?? "Unknown").toUpperCase() as StateCategory;

function flowItemFrom(
	item: IWorkItem & Partial<Pick<IFeature, "size" | "owningTeam">>,
): FlowItemFieldsFragment & FlowItemListedFieldsFragment {
	return {
		id: item.id,
		tags: [],
		additionalFieldValues: [],
		referenceId: item.referenceId,
		name: item.name,
		type: item.type,
		state: item.state,
		stateCategory: stateCategoryFrom(item.stateCategory),
		url: item.url,
		parentReferenceId: item.parentWorkItemReference,
		isFeature: "owningTeam" in item,
		isBlocked: item.isBlocked,
		startedDate: momentFrom(item.startedDate),
		closedDate: momentFrom(item.closedDate),
		currentStateEnteredAt: momentFrom(item.currentStateEnteredAt),
		startedDay: item.startedDay ?? null,
		closedDay: item.closedDay ?? null,
		currentStateEnteredDay: item.currentStateEnteredDay ?? null,
		cycleTime: item.cycleTime,
		workItemAge: item.workItemAge,
		estimate: item.estimate ?? null,
		size: item.size ?? null,
		owningUnitName: item.owningTeam ?? null,
	};
}

function metricTotalFrom(answer: unknown): MetricTotalFieldsFragment {
	const {
		total = 0,
		dailyAverage = 0,
		comparison = { direction: "none", metricLabel: "" },
	} = (answer ?? {}) as Partial<MetricTotal>;
	return { total, dailyAverage, comparison: trendFrom(comparison) };
}

function comparisonFrom(answer: unknown) {
	const { comparison = { direction: "none" as const, metricLabel: "" } } =
		(answer ?? {}) as { comparison?: MetricTotal["comparison"] };
	return { count: 0, comparison: trendFrom(comparison) };
}

function trendFrom(
	comparison: MetricTotal["comparison"],
): MetricComparisonFieldsFragment {
	return {
		metricLabel: comparison.metricLabel,
		direction: comparison.direction.toUpperCase() as TrendDirection,
		currentLabel: comparison.currentLabel ?? null,
		currentValue: comparison.currentValue ?? null,
		previousLabel: comparison.previousLabel ?? null,
		previousValue: comparison.previousValue ?? null,
		percentageDelta: comparison.percentageDelta ?? null,
		detailRows: comparison.detailRows?.map((row) => ({ ...row })) ?? null,
	};
}
