import type {
	AllReportsQuery,
	CreateReportsMutation,
	DeleteReportsMutation,
	ReportCreationOptionsQuery,
	ReportQuery,
	UnitReportsQuery,
} from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";
import type {
	IReport,
	IReportListItem,
	IReportOwner,
	IReportTemplateMetric,
	OpenedReport,
	ReportMetricKey,
	ReportOwnerRole,
} from "./models/Report";
import type {
	IReportAcrossOwners,
	IReportCreationOptions,
	IReportCreationOutcome,
	IReportRemovalOutcome,
} from "./models/ReportsAcrossOwners";
import {
	absentReasonOf,
	type IThenAndNow,
	type ReportMetricSide,
} from "./models/thenAndNowReport";
import { failureOf } from "./reportRefusalFailure";

export const unexpectedAnswer = () =>
	new ApiError(
		"INVALID_RESPONSE",
		"Received an unexpected response from the server.",
	);

type ListedReport = NonNullable<
	UnitReportsQuery["unit"]
>["reports"]["reports"][number];

export const listItemOf = (
	{ thenRebuildable, ...report }: ListedReport,
	owner: IReportOwner,
): IReportListItem => ({
	...report,
	ownerLevel: owner.level,
	ownerId: owner.id,
	...(thenRebuildable !== null && { thenAndNow: { thenRebuildable } }),
});

type ReportOfSomeUnit = AllReportsQuery["reports"][number];

export const listItemAcrossOf = ({
	level,
	number,
	unitName,
	...report
}: ReportOfSomeUnit): IReportAcrossOwners => {
	// Only a list across units names them, so the schema allows a report without a name; this list needs it.
	if (unitName === null) {
		throw unexpectedAnswer();
	}
	return {
		...listItemOf(report, { level, id: number }),
		ownerName: unitName,
	};
};

export const creationOptionsOf = ({
	templates,
	units,
	...bounds
}: ReportCreationOptionsQuery["reportCreationOptions"]): IReportCreationOptions => ({
	...bounds,
	templates: templates.map(({ templateKey, metricKeys, metrics, charts }) => {
		// The wizard has steps for these types only; a later one cannot be offered.
		if (templateKey !== "then-and-now" && templateKey !== "metrics") {
			throw unexpectedAnswer();
		}
		return {
			templateKey,
			metricKeysByRole: metricKeys as Record<
				ReportOwnerRole,
				ReportMetricKey[]
			>,
			metrics: metrics as IReportTemplateMetric[],
			chartsByRole: charts,
		};
	}),
	owners: units.map(({ level, number, name, earliestStart }) => ({
		ownerLevel: level,
		ownerId: number,
		ownerName: name,
		earliestStart,
	})),
});

type AnsweredCreation =
	CreateReportsMutation["createReports"]["outcomes"][number];

export const creationOutcomeOf = ({
	level,
	number,
	unitName,
	reportId,
	refusal,
}: AnsweredCreation): IReportCreationOutcome => ({
	ownerLevel: level,
	ownerId: number,
	...(unitName !== null && { ownerName: unitName }),
	status: refusal === null ? "created" : "notCreated",
	...(reportId !== null && { reportId }),
	...(refusal !== null && {
		code: failureOf(refusal).problemCode,
		earliestStart: refusal.earliestStart,
	}),
});

type AnsweredRemoval =
	DeleteReportsMutation["deleteReports"]["outcomes"][number];

export const removalOutcomeOf = ({
	reportId,
	removed,
	reason,
}: AnsweredRemoval): IReportRemovalOutcome => ({
	reportId,
	status: removed ? "removed" : "notRemoved",
	...(reason !== null && {
		code: failureOf({ reason, earliestStart: null }).problemCode,
	}),
});

type AnsweredReport = NonNullable<
	NonNullable<ReportQuery["unit"]>["report"]["report"]
>;
type AnsweredMetric = NonNullable<
	AnsweredReport["thenAndNow"]
>["metrics"][number];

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

export const reportOf = (
	{ thenAndNow, metrics: _metrics, shownMetricKeys, ...report }: AnsweredReport,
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

/** A report of any type this version can open, told apart by what it holds. */
export const openedReportOf = (
	answer: AnsweredReport,
	owner: IReportOwner,
): OpenedReport => {
	const { id, name, createdOn, concurrencyToken, notesInPdf, metrics } = answer;
	if (!metrics) return reportOf(answer, owner);
	return {
		templateKey: "metrics",
		id,
		name,
		ownerLevel: owner.level,
		ownerId: owner.id,
		createdOn,
		concurrencyToken,
		notesInPdf,
		metrics,
	};
};
