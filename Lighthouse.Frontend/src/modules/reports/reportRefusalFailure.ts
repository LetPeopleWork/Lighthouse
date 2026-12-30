import type { ReportQuery, ReportRefusalReason } from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";

const badRequest = (problemCode: string) => ({ status: 400, problemCode });
const forbidden = (problemCode: string) => ({ status: 403, problemCode });

/** The status and the code the screens know each refusal by. */
const REFUSAL_OF_REASON: Record<
	ReportRefusalReason,
	{ status: number; problemCode: string }
> = {
	NAME_MISSING: badRequest("name-missing"),
	NAME_TOO_LONG: badRequest("name-too-long"),
	TEMPLATE_NOT_SUPPORTED: {
		status: 422,
		problemCode: "template-not-supported",
	},
	THEN_TOO_SHORT: badRequest("then-too-short"),
	THEN_TOO_LONG: badRequest("then-too-long"),
	THEN_ENDS_IN_THE_FUTURE: badRequest("then-ends-in-the-future"),
	THEN_BEFORE_CUTOFF: badRequest("then-before-cutoff"),
	NOW_TOO_SHORT: badRequest("now-too-short"),
	NOW_TOO_LONG: badRequest("now-too-long"),
	NOW_BEFORE_CUTOFF: badRequest("now-before-cutoff"),
	NOW_LENGTH_DIFFERS_FROM_THEN: badRequest("now-length-differs-from-then"),
	NO_METRIC_SHOWN: badRequest("no-metric-shown"),
	UNKNOWN_METRIC: badRequest("unknown-metric"),
	DUPLICATE_METRIC: badRequest("duplicate-metric"),
	METRIC_NOT_CAPTURED: badRequest("metric-not-captured"),
	NO_NUMBER_SHOWN: badRequest("no-number-shown"),
	UNKNOWN_NUMBER: badRequest("unknown-number"),
	UNKNOWN_SECTION: badRequest("unknown-section"),
	DUPLICATE_SECTION: badRequest("duplicate-section"),
	NO_SECTION: badRequest("no-section"),
	UNKNOWN_CHART: badRequest("unknown-chart"),
	CHART_NOT_ON_THIS_LEVEL: badRequest("chart-not-on-this-level"),
	RANGE_OUT_OF_BOUNDS: badRequest("range-out-of-bounds"),
	SETTING_NOT_ON_THIS_CHART: badRequest("setting-not-on-this-chart"),
	UNKNOWN_SELECTION: badRequest("unknown-selection"),
	PERCENTILE_OUT_OF_BOUNDS: badRequest("percentile-out-of-bounds"),
	NOTHING_SELECTED: badRequest("nothing-selected"),
	SECTION_SHOWS_NOTHING: badRequest("section-shows-nothing"),
	CHART_HAS_NO_LIST: badRequest("chart-has-no-list"),
	UNKNOWN_COLUMN: badRequest("unknown-column"),
	ORDER_BY_COLUMN_NOT_SHOWN: badRequest("order-by-column-not-shown"),
	COUNT_OUT_OF_BOUNDS: badRequest("count-out-of-bounds"),
	TITLE_TOO_LONG: badRequest("title-too-long"),
	REPORT_CAP_REACHED: forbidden("report-cap-reached"),
	NOT_ADMIN: forbidden("not-admin"),
	OWNER_NOT_FOUND: badRequest("owner-not-found"),
	NOT_SAVED: badRequest("not-saved"),
	NOTE_TEXT_MISSING: badRequest("note-text-missing"),
	NOTE_TEXT_TOO_LONG: badRequest("note-text-too-long"),
	NOTE_AUTHOR_UNKNOWN: forbidden("note-author-unknown"),
	NOTE_NOT_YOURS: forbidden("note-not-yours"),
	ALREADY_GONE: badRequest("already-gone"),
	NOT_FOUND: { status: 404, problemCode: "not-found" },
	CHANGED_MEANWHILE: { status: 409, problemCode: "concurrency-conflict" },
	NEEDS_PREMIUM: forbidden("needs-premium"),
	TOO_MANY: badRequest("too-many"),
};

export type Refusal = NonNullable<
	NonNullable<ReportQuery["unit"]>["report"]["refusal"]
>;

/** The error the screens expect for a refusal. */
export const failureOf = ({ reason, earliestStart }: Refusal): ApiError => {
	// A reason a later server adds has no entry, and then reads as any other failure.
	const refusal = REFUSAL_OF_REASON[reason] as
		| (typeof REFUSAL_OF_REASON)[ReportRefusalReason]
		| undefined;
	return new ApiError(
		refusal?.status ?? "GRAPHQL_ERROR",
		"The report request was refused.",
		undefined,
		undefined,
		refusal?.problemCode,
		earliestStart,
	);
};
