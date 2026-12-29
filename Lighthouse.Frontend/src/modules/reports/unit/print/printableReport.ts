import { ApiError } from "../../../../services/Api/ApiError";
import type { OpenedReport } from "../../models/Report";
import { isExportable } from "../wizard/reportTypes";

/** The report, where its Type can be made into a PDF. */
export const printableReport = (report: OpenedReport): OpenedReport => {
	if (!isExportable(report.templateKey)) {
		throw new ApiError("INVALID_RESPONSE", "The report cannot be printed.");
	}
	return report;
};
