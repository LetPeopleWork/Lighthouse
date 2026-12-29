import type { OpenedReport } from "../models/Report";
import { isExportable } from "./wizard/reportTypes";

interface ReadOfTheReport {
	readonly report: Pick<OpenedReport, "templateKey"> | undefined;
	readonly isFetching: boolean;
	readonly isError: boolean;
}

/**
 * Whether a report on screen offers its PDF: not yet while it is on its way, and not at all when it could not be read
 * or its Type cannot be made into one.
 */
export const exportOfferOf = ({
	report,
	isFetching,
	isError,
}: ReadOfTheReport): "none" | "waiting" | "ready" => {
	if (report === undefined) return isFetching ? "waiting" : "none";
	return !isError && isExportable(report.templateKey) ? "ready" : "none";
};
