import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import type { IReport, IReportList, IReportOwner } from "./models/Report";
import { listItemOf, reportOf } from "./reportAnswers";
import { reportQuery } from "./reportQuery";
import { failureOf } from "./reportRefusalFailure";
import { unitReportsQuery } from "./unitReportsQuery";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
	getReport(owner: IReportOwner, reportId: number): Promise<IReport>;
}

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
