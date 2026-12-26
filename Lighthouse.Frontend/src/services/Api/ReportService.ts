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

/**
 * What the page of all reports asks the server: list, create and remove reports across units.
 * A refused request is thrown as an ApiError that carries the reason's code.
 */
export interface IReportService {
	/** Every report the caller can read, on every unit. */
	getAllReports(): Promise<IReportsAcrossOwners>;
	getCreationOptions(): Promise<IReportCreationOptions>;
	/** Answers one outcome per owner, in the order they were sent. */
	createReportsInBulk(
		request: INewReportsForOwners,
	): Promise<IReportCreationOutcome[]>;
	/** Answers one outcome per report, in the order they were sent. */
	removeReportsInBulk(reportIds: number[]): Promise<IReportRemovalOutcome[]>;
}

export class ReportService extends BaseApiService implements IReportService {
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
}
