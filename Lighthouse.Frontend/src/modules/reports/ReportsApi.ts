import type { UnitReportsQuery } from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";
import { askGraphQl } from "../../services/Api/askGraphQl";
import type {
	IReportList,
	IReportListItem,
	IReportOwner,
} from "./models/Report";
import { unitReportsQuery } from "./unitReportsQuery";

export interface IReportsApi {
	getReports(owner: IReportOwner): Promise<IReportList>;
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

export class ReportsApi implements IReportsApi {
	async getReports(owner: IReportOwner): Promise<IReportList> {
		const { unit } = await askGraphQl(unitReportsQuery, {
			level: owner.level,
			number: owner.id,
		});
		if (unit === null) throw new ApiError(404, "No such unit.");
		const { reports, creationBlockedByCap, communityCap } = unit.reports;

		return {
			creationBlockedByCap,
			communityCap,
			reports: reports.map((report) => listItemOf(report, owner)),
		};
	}
}
