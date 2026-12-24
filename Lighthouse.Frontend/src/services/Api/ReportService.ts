import { unitAddress } from "../../models/Units/unitAddress";
import {
	type INewReport,
	type IReport,
	type IReportEdit,
	type IReportList,
	type IReportOwner,
	type IReportTemplates,
	ReportListSchema,
	ReportSchema,
	ReportTemplatesSchema,
} from "../../modules/reports/models/Report";
import {
	type IReportNote,
	ReportNoteSchema,
	ReportNotesSchema,
} from "../../modules/reports/models/ReportNote";
import {
	type INewReportsForOwners,
	type IReportCreationOptions,
	type IReportCreationOutcome,
	type IReportRemovalOutcome,
	type IReportsAcrossOwners,
	ReportCreationOptionsSchema,
	ReportCreationOutcomesSchema,
	ReportRemovalOutcomesSchema,
	ReportsAcrossOwnersSchema,
} from "../../modules/reports/models/ReportsAcrossOwners";
import { BaseApiService } from "./BaseApiService";

/** The reports of one Team or one Portfolio. Refusals arrive as an ApiError carrying the reason's code. */
export interface IReportService {
	getTemplates(owner: IReportOwner): Promise<IReportTemplates>;
	getReports(owner: IReportOwner): Promise<IReportList>;
	getReport(owner: IReportOwner, reportId: number): Promise<IReport>;
	/** Answers the new report's id. */
	createReport(owner: IReportOwner, report: INewReport): Promise<number>;
	editReport(
		owner: IReportOwner,
		reportId: number,
		edit: IReportEdit,
	): Promise<IReport>;
	deleteReport(owner: IReportOwner, reportId: number): Promise<void>;
	/** Every report the caller can read, on every Team and Portfolio. */
	getAllReports(): Promise<IReportsAcrossOwners>;
	getCreationOptions(): Promise<IReportCreationOptions>;
	/** Answers one outcome per owner, in the order they were sent. */
	createReportsInBulk(
		request: INewReportsForOwners,
	): Promise<IReportCreationOutcome[]>;
	/** Answers one outcome per report, in the order they were sent. */
	removeReportsInBulk(reportIds: number[]): Promise<IReportRemovalOutcome[]>;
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
}

const reportsOf = (owner: IReportOwner): string =>
	unitAddress(owner.level, owner.id, "reports");

export class ReportService extends BaseApiService implements IReportService {
	public getTemplates(owner: IReportOwner): Promise<IReportTemplates> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`${reportsOf(owner)}/templates`,
			);
			return BaseApiService.parse(ReportTemplatesSchema, response.data);
		});
	}

	public getReports(owner: IReportOwner): Promise<IReportList> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(reportsOf(owner));
			return BaseApiService.parse(ReportListSchema, response.data);
		});
	}

	public getReport(owner: IReportOwner, reportId: number): Promise<IReport> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`${reportsOf(owner)}/${reportId}`,
			);
			return BaseApiService.parse(ReportSchema, response.data);
		});
	}

	public createReport(
		owner: IReportOwner,
		report: INewReport,
	): Promise<number> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<unknown>(
				reportsOf(owner),
				report,
			);
			return BaseApiService.parse(ReportSchema, response.data).id;
		});
	}

	public editReport(
		owner: IReportOwner,
		reportId: number,
		edit: IReportEdit,
	): Promise<IReport> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<unknown>(
				`${reportsOf(owner)}/${reportId}`,
				edit,
			);
			return BaseApiService.parse(ReportSchema, response.data);
		});
	}

	public deleteReport(owner: IReportOwner, reportId: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(`${reportsOf(owner)}/${reportId}`);
		});
	}

	public getAllReports(): Promise<IReportsAcrossOwners> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/reports");
			return BaseApiService.parse(ReportsAcrossOwnersSchema, response.data);
		});
	}

	public getCreationOptions(): Promise<IReportCreationOptions> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				"/reports/creation-options",
			);
			return BaseApiService.parse(ReportCreationOptionsSchema, response.data);
		});
	}

	public createReportsInBulk(
		request: INewReportsForOwners,
	): Promise<IReportCreationOutcome[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<unknown>("/reports/bulk", {
				...request,
				owners: request.owners.map(({ ownerLevel, ownerId }) => ({
					ownerLevel,
					ownerId,
				})),
			});
			return BaseApiService.parse(ReportCreationOutcomesSchema, response.data)
				.outcomes;
		});
	}

	public removeReportsInBulk(
		reportIds: number[],
	): Promise<IReportRemovalOutcome[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<unknown>(
				"/reports/bulk-removal",
				{ reportIds },
			);
			return BaseApiService.parse(ReportRemovalOutcomesSchema, response.data)
				.outcomes;
		});
	}

	public getNotes(
		owner: IReportOwner,
		reportId: number,
	): Promise<IReportNote[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`${reportsOf(owner)}/${reportId}/notes`,
			);
			return BaseApiService.parse(ReportNotesSchema, response.data);
		});
	}

	public addNote(
		owner: IReportOwner,
		reportId: number,
		text: string,
	): Promise<IReportNote> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<unknown>(
				`${reportsOf(owner)}/${reportId}/notes`,
				{ text },
			);
			return BaseApiService.parse(ReportNoteSchema, response.data);
		});
	}

	public updateNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
		text: string,
	): Promise<IReportNote> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<unknown>(
				`${reportsOf(owner)}/${reportId}/notes/${noteId}`,
				{ text },
			);
			return BaseApiService.parse(ReportNoteSchema, response.data);
		});
	}

	public deleteNote(
		owner: IReportOwner,
		reportId: number,
		noteId: number,
	): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(
				`${reportsOf(owner)}/${reportId}/notes/${noteId}`,
			);
		});
	}
}
