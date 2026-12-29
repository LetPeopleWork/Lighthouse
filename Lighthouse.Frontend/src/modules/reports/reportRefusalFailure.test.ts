import { describe, expect, it } from "vitest";
import type { ReportRefusalReason } from "../../generated/graphql";
import { failureOf } from "./reportRefusalFailure";
import { finalFailureOf } from "./unit/wizard/reportRefusalCopy";

const FORBIDDEN: ReportRefusalReason[] = [
	"REPORT_CAP_REACHED",
	"NOT_ADMIN",
	"NOTE_AUTHOR_UNKNOWN",
	"NOTE_NOT_YOURS",
	"NEEDS_PREMIUM",
];

const BAD_REQUEST: ReportRefusalReason[] = [
	"NAME_MISSING",
	"NAME_TOO_LONG",
	"THEN_TOO_SHORT",
	"THEN_TOO_LONG",
	"THEN_ENDS_IN_THE_FUTURE",
	"THEN_BEFORE_CUTOFF",
	"NOW_TOO_SHORT",
	"NOW_TOO_LONG",
	"NOW_BEFORE_CUTOFF",
	"NOW_LENGTH_DIFFERS_FROM_THEN",
	"NO_METRIC_SHOWN",
	"UNKNOWN_METRIC",
	"DUPLICATE_METRIC",
	"METRIC_NOT_CAPTURED",
	"NO_NUMBER_SHOWN",
	"UNKNOWN_NUMBER",
	"UNKNOWN_SECTION",
	"DUPLICATE_SECTION",
	"NO_SECTION",
	"UNKNOWN_CHART",
	"CHART_NOT_ON_THIS_LEVEL",
	"RANGE_OUT_OF_BOUNDS",
	"OWNER_NOT_FOUND",
	"NOT_SAVED",
	"NOTE_TEXT_MISSING",
	"NOTE_TEXT_TOO_LONG",
	"ALREADY_GONE",
	"TOO_MANY",
];

const refused = (reason: ReportRefusalReason, earliestStart?: string) =>
	failureOf({ reason, earliestStart: earliestStart ?? null });

describe("What a refused report request reads as", () => {
	it.each([
		...FORBIDDEN.map((reason) => [reason, 403] as const),
		...BAD_REQUEST.map((reason) => [reason, 400] as const),
		["NOT_FOUND", 404] as const,
		["TEMPLATE_NOT_SUPPORTED", 422] as const,
	])("%s keeps its code, which the screens word it by", (reason, status) => {
		expect(refused(reason)).toMatchObject({
			code: status,
			problemCode: reason.toLowerCase().replaceAll("_", "-"),
		});
	});

	it("reads a report changed by someone else as a conflict", () => {
		expect(refused("CHANGED_MEANWHILE")).toMatchObject({
			code: 409,
			problemCode: "concurrency-conflict",
		});
	});

	it("passes on the earliest day a window may start", () => {
		expect(refused("THEN_BEFORE_CUTOFF", "2026-01-31").earliestStart).toBe(
			"2026-01-31",
		);
		// Null says that nothing is cut off any more; undefined would bring back the day the wizard opened with.
		expect(refused("THEN_BEFORE_CUTOFF").earliestStart).toBeNull();
	});

	it("reads a reason of a later server as a failure that may pass", () => {
		const failure = refused("PAUSED" as ReportRefusalReason);

		expect(failure).toMatchObject({ code: "GRAPHQL_ERROR" });
		expect(finalFailureOf(failure)).toBeUndefined();
	});
});
