import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import type {
	IReport,
	IReportEdit,
	IReportList,
	IReportOwner,
	IReportTemplates,
	NewReport,
	OpenedReport,
} from "./models/Report";
import type { IReportNote } from "./models/ReportNote";
import type {
	INewReportsForOwners,
	IReportCreationOptions,
	IReportCreationOutcome,
	IReportRemovalOutcome,
	IReportsAcrossOwners,
} from "./models/ReportsAcrossOwners";
import {
	creationOptionsOf,
	creationOutcomeOf,
	listItemAcrossOf,
	listItemOf,
	openedReportOf,
	removalOutcomeOf,
	reportOf,
	unexpectedAnswer,
} from "./reportAnswers";
import {
	createReportMutation,
	deleteReportMutation,
	editReportMutation,
	reportTemplatesQuery,
} from "./reportChangeDocuments";
import {
	addReportNoteMutation,
	deleteReportNoteMutation,
	editReportNoteMutation,
	reportNotesQuery,
} from "./reportNoteDocuments";
import { reportQuery } from "./reportQuery";
import { failureOf, type Refusal } from "./reportRefusalFailure";
import {
	allReportsQuery,
	createReportsMutation,
	deleteReportsMutation,
	reportCreationOptionsQuery,
} from "./reportsAcrossUnitsDocuments";
import { unitReportsQuery } from "./unitReportsQuery";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
	getReport(owner: IReportOwner, reportId: number): Promise<OpenedReport>;
	getTemplates(owner: IReportOwner): Promise<IReportTemplates>;
	/** Answers the new report's id. */
	createReport(owner: IReportOwner, report: NewReport): Promise<number>;
	editReport(
		owner: IReportOwner,
		reportId: number,
		edit: IReportEdit,
	): Promise<IReport>;
	deleteReport(owner: IReportOwner, reportId: number): Promise<void>;
	/** The notes of one report, newest first. */
	getNotes(owner: IReportOwner, reportId: number): Promise<IReportNote[]>;
	/** Answers the saved note. */
	addNote(
		owner: IReportOwner,
		reportId: number,
		text: string,
	): Promise<IReportNote>;
	/** Answers the changed note. */
	updateNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
		text: string,
	): Promise<IReportNote>;
	deleteNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
	): Promise<void>;
	/** Every report the caller can read, on every unit. */
	getAllReports(): Promise<IReportsAcrossOwners>;
	getCreationOptions(): Promise<IReportCreationOptions>;
	/** Answers one outcome per unit, in the order they were sent. */
	createReportsInBulk(
		request: INewReportsForOwners,
	): Promise<IReportCreationOutcome[]>;
	/** Answers one outcome per report, in the order they were sent. */
	removeReportsInBulk(reportIds: number[]): Promise<IReportRemovalOutcome[]>;
}

const unitKeyOf = ({ level, id }: IReportOwner) => ({ level, number: id });

const noSuchUnit = () =>
	new ApiError(404, "No such unit.", undefined, undefined, "not-found");

/** The report a payload carries; throws the refusal it carries instead. */
const reportIn = <TReport>(payload: {
	report: TReport | null;
	refusal: Refusal | null;
}): TReport => {
	if (payload.refusal !== null) throw failureOf(payload.refusal);
	if (payload.report === null) throw unexpectedAnswer();
	return payload.report;
};

/** The note a payload carries; throws the refusal it carries instead. */
const noteIn = (payload: {
	note: IReportNote | null;
	refusal: Refusal | null;
}): IReportNote => {
	if (payload.refusal !== null) throw failureOf(payload.refusal);
	if (payload.note === null) throw unexpectedAnswer();
	return payload.note;
};

export class ReportsApi implements IReportsApi {
	async getReports(owner: IReportOwner): Promise<IReportList> {
		const { unit } = await askGraphQl(unitReportsQuery, unitKeyOf(owner));
		if (unit === null) throw noSuchUnit();
		const { blockedByLimit, blockedTemplateKeys, freeLimit } =
			unit.reportCreation;

		return {
			creationBlockedByCap: blockedByLimit,
			fullTypes: blockedTemplateKeys,
			communityCap: freeLimit,
			reports: unit.reports.reports.map((report) => listItemOf(report, owner)),
		};
	}

	async getReport(
		owner: IReportOwner,
		reportId: number,
	): Promise<OpenedReport> {
		const { unit } = await askGraphQl(reportQuery, {
			...unitKeyOf(owner),
			id: reportId,
		});
		if (unit === null) throw noSuchUnit();
		return openedReportOf(reportIn(unit.report), owner);
	}

	async getTemplates(owner: IReportOwner): Promise<IReportTemplates> {
		const { unit } = await askGraphQl(reportTemplatesQuery, unitKeyOf(owner));
		if (unit === null) throw noSuchUnit();
		// The server names types and metrics as text; a later one is passed on so the wizard can say so.
		return unit.reportTemplates as IReportTemplates;
	}

	async createReport(owner: IReportOwner, report: NewReport): Promise<number> {
		const { createReport } = await askGraphQl(createReportMutation, {
			unit: unitKeyOf(owner),
			report,
		});
		return reportIn(createReport).id;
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
		return reportOf(reportIn(editReport), owner);
	}

	async deleteReport(owner: IReportOwner, reportId: number): Promise<void> {
		const { deleteReport } = await askGraphQl(deleteReportMutation, {
			unit: unitKeyOf(owner),
			id: reportId,
		});
		if (deleteReport.refusal !== null) throw failureOf(deleteReport.refusal);
	}

	async getNotes(
		owner: IReportOwner,
		reportId: number,
	): Promise<IReportNote[]> {
		const { unit } = await askGraphQl(reportNotesQuery, {
			...unitKeyOf(owner),
			id: reportId,
		});
		if (unit === null) throw noSuchUnit();
		return reportIn(unit.report).notes;
	}

	async addNote(
		owner: IReportOwner,
		reportId: number,
		text: string,
	): Promise<IReportNote> {
		const { addReportNote } = await askGraphQl(addReportNoteMutation, {
			unit: unitKeyOf(owner),
			reportId,
			text,
		});
		return noteIn(addReportNote);
	}

	async updateNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
		text: string,
	): Promise<IReportNote> {
		const { editReportNote } = await askGraphQl(editReportNoteMutation, {
			unit: unitKeyOf(owner),
			reportId,
			noteId,
			text,
		});
		return noteIn(editReportNote);
	}

	async deleteNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
	): Promise<void> {
		const { deleteReportNote } = await askGraphQl(deleteReportNoteMutation, {
			unit: unitKeyOf(owner),
			reportId,
			noteId,
		});
		if (deleteReportNote.refusal !== null) {
			throw failureOf(deleteReportNote.refusal);
		}
	}

	async getAllReports(): Promise<IReportsAcrossOwners> {
		const { reports } = await askGraphQl(allReportsQuery, {});
		return { reports: reports.map(listItemAcrossOf) };
	}

	async getCreationOptions(): Promise<IReportCreationOptions> {
		const { reportCreationOptions } = await askGraphQl(
			reportCreationOptionsQuery,
			{},
		);
		return creationOptionsOf(reportCreationOptions);
	}

	async createReportsInBulk({
		owners,
		...report
	}: INewReportsForOwners): Promise<IReportCreationOutcome[]> {
		const { createReports } = await askGraphQl(createReportsMutation, {
			units: owners.map(({ ownerLevel, ownerId }) => ({
				level: ownerLevel,
				number: ownerId,
			})),
			report,
		});
		if (createReports.refusal !== null) throw failureOf(createReports.refusal);
		return createReports.outcomes.map(creationOutcomeOf);
	}

	async removeReportsInBulk(
		reportIds: number[],
	): Promise<IReportRemovalOutcome[]> {
		const { deleteReports } = await askGraphQl(deleteReportsMutation, {
			ids: reportIds,
		});
		if (deleteReports.refusal !== null) throw failureOf(deleteReports.refusal);
		return deleteReports.outcomes.map(removalOutcomeOf);
	}
}
