import type { ReportMetricKey } from "./Report";

/** Why a value cannot be shown; the value then reads as a dash. A reason this version has no words for reads as unknown. */
export type ReportAbsentReason = "no-finished-items" | "unknown";

export interface IReportValue {
	value: number | null;
	sampleSize: number | null;
	absentReason: ReportAbsentReason | null;
}

/** One side of a metric: only the members that metric has are present, and one never captured is missing or null. */
export type ReportMetricSide = Partial<
	Record<
		| "p95"
		| "p85"
		| "p70"
		| "p50"
		| "total"
		| "perDay"
		| "throughputPerDay"
		| "gapPerDay"
		| "average"
		| "median"
		| "min"
		| "max",
		IReportValue | null
	>
>;

/**
 * The two sides of a metric, named as the server names them. Neither side is called `then`: an object
 * carrying a `then` member looks like a promise to anything that awaits it.
 */
export interface IReportMetric {
	atThen: ReportMetricSide;
	atNow: ReportMetricSide;
}

export interface IReportWindow {
	start: string;
	end: string;
	lengthDays: number;
}

export interface IThenAndNow {
	thenWindow: IReportWindow;
	nowWindow: IReportWindow;
	thenRebuildable: boolean;
	/** A metric the report never captured is missing here. */
	metrics: Partial<Record<ReportMetricKey, IReportMetric | null>>;
}

const KNOWN_ABSENT_REASONS: readonly ReportAbsentReason[] = [
	"no-finished-items",
];

/** A report frozen by a later version may give a reason this one does not know; refusing it would lose the whole report. */
export const absentReasonOf = (
	reason: string | null,
): ReportAbsentReason | null =>
	reason === null
		? null
		: (KNOWN_ABSENT_REASONS.find((known) => known === reason) ?? "unknown");
