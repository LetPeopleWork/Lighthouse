import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import type {
	INewReport,
	IReport,
	IReportEdit,
	IReportList,
	IReportOwner,
	IReportTemplates,
} from "./models/Report";
import { listItemOf, reportOf } from "./reportAnswers";
import {
	createReportMutation,
	deleteReportMutation,
	editReportMutation,
	reportTemplatesQuery,
} from "./reportChangeDocuments";
import { reportQuery } from "./reportQuery";
import { failureOf } from "./reportRefusalFailure";
import { unitReportsQuery } from "./unitReportsQuery";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
	getReport(owner: IReportOwner, reportId: number): Promise<IReport>;
	getTemplates(owner: IReportOwner): Promise<IReportTemplates>;
	/** Answers the new report's id. */
	createReport(owner: IReportOwner, report: INewReport): Promise<number>;
	editReport(
		owner: IReportOwner,
		reportId: number,
		edit: IReportEdit,
	): Promise<IReport>;
	deleteReport(owner: IReportOwner, reportId: number): Promise<void>;
}

const unitKeyOf = ({ level, id }: IReportOwner) => ({ level, number: id });

const noSuchUnit = () =>
	new ApiError(404, "No such unit.", undefined, undefined, "not-found");

const unexpectedAnswer = () =>
	new ApiError(
		"INVALID_RESPONSE",
		"Received an unexpected response from the server.",
	);

export class ReportsApi implements IReportsApi {
	async getReports(owner: IReportOwner): Promise<IReportList> {
		const { unit } = await askGraphQl(unitReportsQuery, unitKeyOf(owner));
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
			...unitKeyOf(owner),
			id: reportId,
		});
		if (unit === null) throw noSuchUnit();
		const { report, refusal } = unit.report;
		if (refusal !== null) throw failureOf(refusal);
		if (report === null) throw unexpectedAnswer();
		return reportOf(report, owner);
	}

	async getTemplates(owner: IReportOwner): Promise<IReportTemplates> {
		const { unit } = await askGraphQl(reportTemplatesQuery, unitKeyOf(owner));
		if (unit === null) throw noSuchUnit();
		// The server names types and metrics as text; a later one is passed on so the wizard can say so.
		return unit.reportTemplates as IReportTemplates;
	}

	async createReport(owner: IReportOwner, report: INewReport): Promise<number> {
		const { createReport } = await askGraphQl(createReportMutation, {
			unit: unitKeyOf(owner),
			report,
		});
		if (createReport.refusal !== null) throw failureOf(createReport.refusal);
		if (createReport.report === null) throw unexpectedAnswer();
		return createReport.report.id;
	}

	async editReport(
		owner: IReportOwner,
		reportId: number,
		edit: IReportEdit,
	): Promise<IReport> {
		const { editReport } = await askGraphQl(editReportMutation, {
			unit: unitKeyOf(owner),
			id: reportId,
			edit,
		});
		if (editReport.refusal !== null) throw failureOf(editReport.refusal);
		if (editReport.report === null) throw unexpectedAnswer();
		return reportOf(editReport.report, owner);
	}

	async deleteReport(owner: IReportOwner, reportId: number): Promise<void> {
		const { deleteReport } = await askGraphQl(deleteReportMutation, {
			unit: unitKeyOf(owner),
			id: reportId,
		});
		if (deleteReport.refusal !== null) throw failureOf(deleteReport.refusal);
	}
}
