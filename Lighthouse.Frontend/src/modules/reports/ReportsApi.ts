import type {
	ReportQuery,
	ReportRefusalReason,
	UnitReportsQuery,
} from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import {
	absentReasonOf,
	type IReport,
	type IReportList,
	type IReportListItem,
	type IReportOwner,
	type IThenAndNow,
	type ReportMetricKey,
	type ReportMetricSide,
} from "./models/Report";
import { reportQuery } from "./reportQuery";
import { unitReportsQuery } from "./unitReportsQuery";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
	getReport(owner: IReportOwner, reportId: number): Promise<IReport>;
}

type ListedReport = NonNullable<
	UnitReportsQuery["unit"]
>["reports"]["reports"][number];

const listItemOf = (
	{ thenRebuildable, ...report }: ListedReport,
	owner: IReportOwner,
): IReportListItem => ({
	...report,
	ownerLevel: owner.level,
	ownerId: owner.id,
	...(thenRebuildable !== null && { thenAndNow: { thenRebuildable } }),
});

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

type ReportAnswer = NonNullable<ReportQuery["unit"]>["report"];
type AnsweredReport = NonNullable<ReportAnswer["report"]>;
type AnsweredMetric = NonNullable<
	AnsweredReport["thenAndNow"]
>["metrics"][number];

const failureOf = ({
	reason,
	earliestStart,
}: NonNullable<ReportAnswer["refusal"]>): ApiError => {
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
		earliestStart ?? undefined,
	);
};

const sideOf = (numbers: AnsweredMetric["atThen"]): ReportMetricSide =>
	Object.fromEntries(
		numbers.map(({ number, value, sampleSize, absentReason }) => [
			number,
			{ value, sampleSize, absentReason: absentReasonOf(absentReason) },
		]),
	);

const thenAndNowOf = ({
	metrics,
	...windows
}: NonNullable<AnsweredReport["thenAndNow"]>): IThenAndNow => ({
	...windows,
	metrics: Object.fromEntries(
		metrics.map(({ key, atThen, atNow }) => [
			key,
			{ atThen: sideOf(atThen), atNow: sideOf(atNow) },
		]),
	),
});

const reportOf = (
	{ thenAndNow, shownMetricKeys, ...report }: AnsweredReport,
	owner: IReportOwner,
): IReport => {
	if (thenAndNow === null) {
		throw new ApiError("INVALID_RESPONSE", "The report holds nothing to show.");
	}

	return {
		...report,
		ownerLevel: owner.level,
		ownerId: owner.id,
		// A later version may show a metric this one has no name for; the view says that it cannot show it.
		shownMetricKeys: shownMetricKeys as ReportMetricKey[],
		thenAndNow: thenAndNowOf(thenAndNow),
	};
};

export class ReportsApi implements IReportsApi {
	async getReports(owner: IReportOwner): Promise<IReportList> {
		const { unit } = await askGraphQl(unitReportsQuery, {
			level: owner.level,
			number: owner.id,
		});
		if (unit === null) throw new ApiError(404, "No such unit.");
		const { blockedByLimit, freeLimit } = unit.reportCreation;

		return {
			creationBlockedByCap: blockedByLimit,
			communityCap: freeLimit,
			reports: unit.reports.reports.map((report) => listItemOf(report, owner)),
		};
	}

	async getReport(owner: IReportOwner, reportId: number): Promise<IReport> {
		const { unit } = await askGraphQl(reportQuery, {
			level: owner.level,
			number: owner.id,
			id: reportId,
		});
		if (unit === null) {
			throw new ApiError(
				404,
				"No such unit.",
				undefined,
				undefined,
				"not-found",
			);
		}
		const { report, refusal } = unit.report;
		if (refusal !== null) throw failureOf(refusal);
		if (report === null) {
			throw new ApiError(
				"INVALID_RESPONSE",
				"Received an unexpected response from the server.",
			);
		}
		return reportOf(report, owner);
	}
}
