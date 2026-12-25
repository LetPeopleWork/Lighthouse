import type { ReportQuery, UnitReportsQuery } from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";
import {
	absentReasonOf,
	type IReport,
	type IReportListItem,
	type IReportOwner,
	type IThenAndNow,
	type ReportMetricKey,
	type ReportMetricSide,
} from "./models/Report";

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
