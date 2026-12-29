import type { ReportWindowRefusal } from "./reportWindowCheck";

/** Every reason the server gives for refusing a report it was asked to create or change. */
export type ReportRefusalCode =
	| ReportWindowRefusal
	| "now-length-differs-from-then"
	| "name-missing"
	| "name-too-long"
	| "no-metric-shown"
	| "duplicate-metric"
	| "unknown-metric"
	| "metric-not-captured"
	| "no-number-shown"
	| "unknown-number"
	| "unknown-section"
	| "duplicate-section"
	| "no-section"
	| "unknown-chart"
	| "chart-not-on-this-level"
	| "range-out-of-bounds"
	| "setting-not-on-this-chart"
	| "unknown-selection"
	| "percentile-out-of-bounds"
	| "nothing-selected"
	| "title-too-long"
	| "template-not-supported"
	| "report-cap-reached"
	| "owner-not-found"
	| "not-admin"
	| "not-saved";
