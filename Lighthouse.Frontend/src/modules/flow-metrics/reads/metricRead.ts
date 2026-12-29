import { metricsQueryOptions } from "../../../hooks/metricsQuery";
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

type UnitKey = { readonly level: number; readonly number: number };

/** Names what is on screen, so that what a reader opened or chose for it can be told from another unit or range. */
export const questionOf = (
	{ level, number }: UnitKey,
	{ from, to }: DayRange,
): string => `${level}:${number}:${from}:${to}`;

type UnitAndRange = DayRange & UnitKey;

type LiveQuestion<V> = Omit<typeof metricsQueryOptions, "staleTime"> & {
	readonly staleTime: number;
	readonly queryKey: readonly unknown[];
	readonly queryFn: () => Promise<V>;
	readonly refetchOnMount: false;
	readonly enabled: (query: {
		readonly state: { readonly status: string };
	}) => boolean;
};

type PrintQuestion<V> = Omit<
	LiveQuestion<V>,
	"refetchOnMount" | "enabled" | "staleTime" | "queryFn"
> & {
	readonly staleTime: 0;
	readonly refetchOnMount: "always";
	readonly queryFn: (asked: { readonly signal: AbortSignal }) => Promise<V>;
};

/**
 * Asks for a page that may go before it is answered. Because the signal is used, the question goes with the last page that
 * waits for it, so a new page never waits for an answer that already failed to come once.
 */
export const askWhileWanted =
	<V>(ask: () => Promise<V>): PrintQuestion<V>["queryFn"] =>
	async ({ signal }) => {
		const answered = await ask();
		signal.throwIfAborted();
		return answered;
	};

/** One question to the server about a unit and a range, and how long its answer is kept. */
export type MetricRead<V> = {
	readonly name: string;
	/** For the screen: every chart that needs the answer shares one request. */
	readonly live: (unit: UnitAsked, range: DayRange) => LiveQuestion<V>;
	/** For a printed page: always asks the server, and never takes an answer the screen keeps. */
	readonly print: (unit: UnitAsked, range: DayRange) => PrintQuestion<V>;
};

export type RangeQuestion<TMetrics, TChoices extends object, V> = {
	readonly name: string;
	readonly document: GraphQlOperation<
		{ readonly unit?: { readonly flowMetrics: TMetrics } | null },
		UnitAndRange & TChoices
	>;
	readonly choices: TChoices;
	readonly answerOf: (metrics: TMetrics) => V;
	readonly failureMessage: string;
};

/** For an answer that comes another way than one of the two kinds of questions below. */
export function readOf<V, TAsked extends object>({
	name,
	askedOf,
	answer,
	failureMessage,
}: {
	readonly name: string;
	/** What the question is about, which is also what its answer is kept under. */
	readonly askedOf: (range: DayRange) => TAsked;
	readonly answer: (unit: UnitKey, asked: TAsked) => Promise<V | undefined>;
	readonly failureMessage: string;
}): MetricRead<V> {
	const ask = async (
		{ level, number }: UnitAsked,
		range: DayRange,
	): Promise<V> => {
		try {
			const answered = await answer({ level, number }, askedOf(range));
			if (answered === undefined)
				throw new Error(`There is no unit ${number} on level ${level}.`);
			return answered;
		} catch (error) {
			console.error(failureMessage, error);
			throw error;
		}
	};
	const keyOf = ({ level, number, updatedAt }: UnitAsked, range: DayRange) => ({
		level,
		number,
		unitUpdatedAt: updatedAt,
		...askedOf(range),
	});

	return {
		name,
		live: (unit, range) => ({
			...metricsQueryOptions,
			// A chart that joins later, or a reader who comes back, takes the answer that is there; only
			// another unit or range asks again.
			staleTime: Number.POSITIVE_INFINITY,
			refetchOnMount: false,
			// A failure is an answer too, and is not asked again either.
			enabled: (query) => query.state.status !== "error",
			queryKey: ["flowMetrics", name, keyOf(unit, range)],
			queryFn: () => ask(unit, range),
		}),
		print: (unit, range) => ({
			...metricsQueryOptions,
			refetchOnMount: "always",
			queryKey: ["flowMetrics", name, keyOf(unit, range), "print"],
			queryFn: askWhileWanted(() => ask(unit, range)),
		}),
	};
}

export function metricRead<TMetrics, TChoices extends object, V>({
	name,
	document,
	choices,
	answerOf,
	failureMessage,
}: RangeQuestion<TMetrics, TChoices, V>): MetricRead<V> {
	return readOf({
		name,
		askedOf: ({ from, to }) => ({ from, to, ...choices }),
		answer: async (unitKey, asked) => {
			const { unit } = await askGraphQl(document, { ...unitKey, ...asked });
			return unit ? answerOf(unit.flowMetrics) : undefined;
		},
		failureMessage,
	});
}

type DayQuestion<TMetrics, V> = {
	readonly name: string;
	readonly document: GraphQlOperation<
		{ readonly unit?: { readonly flowMetricsOn: TMetrics } | null },
		UnitKey & { readonly day: string }
	>;
	readonly dayAsked?: (range: DayRange) => string;
	readonly answerOf: (metrics: TMetrics) => V;
	readonly failureMessage: string;
};

/** A question about one day, the last one of the range unless told otherwise, so another range that ends on it asks nothing again. */
export function dayRead<TMetrics, V>({
	name,
	document,
	dayAsked = ({ to }) => to,
	answerOf,
	failureMessage,
}: DayQuestion<TMetrics, V>): MetricRead<V> {
	return readOf({
		name,
		askedOf: (range) => ({ day: dayAsked(range) }),
		answer: async (unitKey, asked) => {
			const { unit } = await askGraphQl(document, { ...unitKey, ...asked });
			return unit ? answerOf(unit.flowMetricsOn) : undefined;
		},
		failureMessage,
	});
}
