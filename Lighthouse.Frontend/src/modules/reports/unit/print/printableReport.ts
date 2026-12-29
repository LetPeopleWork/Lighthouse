import { ApiError } from "../../../../services/Api/ApiError";
import {
	type IReport,
	type OpenedReport,
	thenAndNowReportIn,
} from "../../models/Report";

/** Only a Then & Now report has a printed form so far. */
export const printableReport = (report: OpenedReport): IReport => {
	const printable = thenAndNowReportIn(report);
	if (printable === undefined) {
		throw new ApiError("INVALID_RESPONSE", "The report cannot be printed.");
	}
	return printable;
};
