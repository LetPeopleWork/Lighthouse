import type {
	FlowItemFieldsFragment,
	ItemsPerDayFieldsFragment,
	MetricTotalFieldsFragment,
	StateCategory,
	TrendDirection,
} from "../generated/graphql";
import { dayOf } from "../hooks/useMetricsQuery";
import type { IFeature } from "../models/Feature";
import type { IRunChartData } from "../models/Metrics/RunChartData";
import type { IWorkItem } from "../models/WorkItem";
import type { MetricTotal } from "../modules/flow-metrics/reads/metricTotal";

/**
 * Stands in for `askGraphQl` in a test that has a metrics service of its own: what the service answers to the
 * matching call comes back the way the server would have said it.
 *
 *     vi.mock("…/services/Api/askGraphQl", async () => import("…/tests/flowMetricsFromService"));
 */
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
};

type Asked = {
	readonly number: number;
	readonly from: string;
	readonly to: string;
	readonly view?: string;
};

let answering: FlowMetricsService | undefined;

/** The service that answers from now on. */
export function flowMetricsComeFrom(service: unknown): void {
	answering = service as FlowMetricsService;
}

export async function askGraphQl(
	question: { toString(): string },
	asked: Asked,
): Promise<unknown> {
	const [metric] =
		/\b(throughputComparison|throughput|arrivalsComparison|arrivals)\b/.exec(
			question.toString(),
		) ?? [];
	if (!answering || !metric) {
		throw new Error(`No service answers ${metric ?? question.toString()}.`);
	}
	const flowMetrics = { [metric]: await answerOf(answering, metric, asked) };
	return { unit: { flowMetrics } };
}

async function answerOf(
	service: FlowMetricsService,
	metric: string,
	{ number, from, to, view }: Asked,
): Promise<unknown> {
	const window = [number, dayOf(from), dayOf(to)] as const;
	switch (metric) {
		case "throughput":
			return itemsPerDayFrom(
				await (view === "FILTERED"
					? service.getThroughput(...window, "filtered")
					: service.getThroughput(...window)),
			);
		case "arrivals":
			return itemsPerDayFrom(await service.getArrivals(...window));
		case "throughputComparison":
			return metricTotalFrom(await service.getThroughputInfo(...window));
		default:
			return metricTotalFrom(await service.getArrivalsInfo(...window));
	}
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

function flowItemFrom(
	item: IWorkItem & Partial<Pick<IFeature, "size" | "owningTeam">>,
): FlowItemFieldsFragment {
	return {
		id: item.id,
		referenceId: item.referenceId,
		name: item.name,
		type: item.type,
		state: item.state,
		stateCategory: (
			item.stateCategory ?? "Unknown"
		).toUpperCase() as StateCategory,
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
	return {
		total,
		dailyAverage,
		comparison: {
			metricLabel: comparison.metricLabel,
			direction: comparison.direction.toUpperCase() as TrendDirection,
			currentLabel: comparison.currentLabel ?? null,
			currentValue: comparison.currentValue ?? null,
			previousLabel: comparison.previousLabel ?? null,
			previousValue: comparison.previousValue ?? null,
			percentageDelta: comparison.percentageDelta ?? null,
			detailRows: comparison.detailRows?.map((row) => ({ ...row })) ?? null,
		},
	};
}
