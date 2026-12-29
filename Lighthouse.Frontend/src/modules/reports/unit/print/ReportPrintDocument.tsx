import { Box } from "@mui/material";
import type React from "react";
import { memo } from "react";
import type { IReport } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import type { IReportWindow } from "../../models/thenAndNowReport";
import ReportPanels from "../panels/ReportPanels";
import { DASH } from "../panels/thenNowComparison";
import ThenAndNowSummary from "../ThenAndNowSummary";
import { windowDaysOf } from "../wizard/thenAndNow/thenAndNowDraft";
import PrintedPages from "./PrintedPages";

/** The summary is read as one piece, so a page break never lands inside it. */
const SUMMARY_KEPT_WHOLE = {
	"& [data-report-summary]": { breakInside: "avoid" },
};

const daysOf = (reportWindow: IReportWindow): string =>
	windowDaysOf(reportWindow.start, reportWindow.end) ?? DASH;

interface ReportPrintDocumentProps {
	readonly report: IReport;
	/** The notes to print after the panels; none when the report does not print them. */
	readonly notes?: readonly IReportNote[];
	readonly ownerLine: string;
	/** When the report was read, in the reader's local time. */
	readonly producedAt: number;
}

/** A Then & Now report as it goes on paper: the windows it compares in the line, and the screen's summary and panels. */
const ReportPrintDocument: React.FC<ReportPrintDocumentProps> = ({
	report,
	notes,
	ownerLine,
	producedAt,
}) => {
	const { thenWindow, nowWindow } = report.thenAndNow;

	return (
		<PrintedPages
			report={report}
			notes={notes}
			ownerLine={ownerLine}
			daysCovered={`Then ${daysOf(thenWindow)} · Now ${daysOf(nowWindow)}`}
			producedAt={producedAt}
		>
			<Box sx={SUMMARY_KEPT_WHOLE}>
				<ThenAndNowSummary report={report} />
			</Box>
			<ReportPanels report={report} />
		</PrintedPages>
	);
};

// Whatever holds the printed report draws again as the export moves on, such as when the dialog is asked for; the
// report itself has not changed, so its charts are not drawn again under the print dialog.
export default memo(ReportPrintDocument);
