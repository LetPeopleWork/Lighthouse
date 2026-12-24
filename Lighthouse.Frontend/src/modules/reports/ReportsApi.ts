import type { IReportList, IReportOwner } from "./models/Report";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
}

/** Placeholder: nothing is read yet, so every read fails. */
export class ReportsApi implements IReportsApi {
	getReports(_owner: IReportOwner): Promise<IReportList> {
		return Promise.reject(
			new Error("Lighthouse reads no reports over GraphQL yet."),
		);
	}
}
