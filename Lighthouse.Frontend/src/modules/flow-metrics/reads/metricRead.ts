import { metricsQueryOptions } from "../../../hooks/useMetricsQuery";
import {
	askGraphQl,
	type GraphQlOperation,
} from "../../../services/Api/askGraphQl";

/** The unit a metric is read for; an update of the unit makes every answer from before it a different one. */
export type UnitAsked = {
	readonly level: number;
	readonly number: number;
	readonly updatedAt: number;
};

/** The first and the last day, both included, as yyyy-MM-dd. */
export type DayRange = { readonly from: string; readonly to: string };

type UnitAndRange = DayRange & {
	readonly level: number;
	readonly number: number;
};

type LiveQuestion<V> = Omit<typeof metricsQueryOptions, "staleTime"> & {
	readonly staleTime: number;
	readonly queryKey: readonly unknown[];
	readonly queryFn: () => Promise<V>;
	readonly refetchOnMount: false;
	readonly retryOnMount: false;
	readonly enabled: (query: {
		readonly state: { readonly status: string };
	}) => boolean;
};

type PrintQuestion<V> = Omit<
	LiveQuestion<V>,
	"refetchOnMount" | "retryOnMount" | "enabled" | "staleTime"
> & { readonly staleTime: 0; readonly refetchOnMount: "always" };

/** One question to the server about a unit and a range, and how long its answer is kept. */
export type MetricRead<V> = {
	readonly name: string;
	/** For the screen: every chart that needs the answer shares one request. */
	readonly live: (unit: UnitAsked, range: DayRange) => LiveQuestion<V>;
	/** For a printed page: always asks the server, and never takes an answer the screen keeps. */
	readonly print: (unit: UnitAsked, range: DayRange) => PrintQuestion<V>;
};

type MetricQuestion<TMetrics, TChoices extends object, V> = {
	readonly name: string;
	readonly document: GraphQlOperation<
		{ readonly unit?: { readonly flowMetrics: TMetrics } | null },
		UnitAndRange & TChoices
	>;
	readonly choices: TChoices;
	readonly answerOf: (metrics: TMetrics) => V;
	readonly failureMessage: string;
};

export function metricRead<TMetrics, TChoices extends object, V>({
	name,
	document,
	choices,
	answerOf,
	failureMessage,
}: MetricQuestion<TMetrics, TChoices, V>): MetricRead<V> {
	const ask = async (
		{ level, number }: UnitAsked,
		{ from, to }: DayRange,
	): Promise<V> => {
		try {
			const { unit } = await askGraphQl(document, {
				level,
				number,
				from,
				to,
				...choices,
			});
			if (!unit)
				throw new Error(`There is no unit ${number} on level ${level}.`);
			return answerOf(unit.flowMetrics);
		} catch (error) {
			console.error(failureMessage, error);
			throw error;
		}
	};
	const keyOf = (
		{ level, number, updatedAt }: UnitAsked,
		{ from, to }: DayRange,
	) => ({ level, number, unitUpdatedAt: updatedAt, from, to, ...choices });

	return {
		name,
		live: (unit, range) => ({
			...metricsQueryOptions,
			// A chart that joins later, or a reader who comes back, takes the answer that is there, a
			// failure included; only another unit or range asks again.
			staleTime: Number.POSITIVE_INFINITY,
			refetchOnMount: false,
			retryOnMount: false,
			enabled: (query) => query.state.status !== "error",
			queryKey: ["flowMetrics", name, keyOf(unit, range)],
			queryFn: () => ask(unit, range),
		}),
		print: (unit, range) => ({
			...metricsQueryOptions,
			refetchOnMount: "always",
			queryKey: ["flowMetrics", name, keyOf(unit, range), "print"],
			queryFn: () => ask(unit, range),
		}),
	};
}
