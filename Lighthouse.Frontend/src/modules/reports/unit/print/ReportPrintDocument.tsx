import { Box, Divider, Stack, Typography } from "@mui/material";
import { format } from "date-fns";
import type React from "react";
import { memo } from "react";
import type { LevelWords } from "../../../../models/Levels/LevelWords";
import type { IReport, IReportOwner } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import type { IReportWindow } from "../../models/thenAndNowReport";
import ReportPanels from "../panels/ReportPanels";
import { DASH } from "../panels/thenNowComparison";
import ThenAndNowSummary from "../ThenAndNowSummary";
import { LONG_MOMENT } from "../wizard/longDay";
import { windowDaysOf } from "../wizard/thenAndNow/thenAndNowDraft";
import { FOOTER_HEIGHT, GAP_TO_THE_FOOTER } from "./CreditFooter";
import ReportPrintNotes from "./ReportPrintNotes";

const NO_NOTES: readonly IReportNote[] = [];

/**
 * On paper the report is a table, with the line as its header group. The browser repeats a table's header and footer
 * groups at the top and bottom of every sheet the table runs over, and only those, so when several reports share one
 * document each sheet carries the line of its own report. The footer group stays empty: it keeps room at the foot of
 * each sheet for the credit, which the document prints once, fixed to the page.
 */
const LINE_HEIGHT = "10mm";
const GAP_TO_THE_REPORT = "4mm";

/** The summary is read as one piece, so a page break never lands inside it. */
const SUMMARY_KEPT_WHOLE = {
	"& [data-report-summary]": { breakInside: "avoid" },
};

const RUNNING_LINE = {
	"@media print": {
		boxSizing: "border-box",
		height: LINE_HEIGHT,
		marginBottom: GAP_TO_THE_REPORT,
		display: "flex",
		flexDirection: "column",
		justifyContent: "flex-end",
	},
};

const LINE_PARTS = { display: "flex", alignItems: "baseline", gap: 3 };

/** A name may be cut short so the line stays one line; the windows and the date never are. */
const NAME_PART = {
	whiteSpace: "nowrap",
	overflow: "hidden",
	textOverflow: "ellipsis",
	minWidth: 0,
	"@media print": { fontSize: "8pt" },
};
const DATE_PART = { ...NAME_PART, flexShrink: 0 };

const ROOM_FOR_THE_CREDIT = {
	"@media print": { height: FOOTER_HEIGHT, marginTop: GAP_TO_THE_FOOTER },
};

/** On the screen the line and the report simply stack, a little apart. */
const THE_REPORT = {
	...SUMMARY_KEPT_WHOLE,
	display: "flex",
	flexDirection: "column",
	gap: 2,
	"@media print": { display: "table", width: "100%", tableLayout: "fixed" },
};
const THE_REPORT_BODY = { "@media print": { display: "table-row-group" } };

// Chrome repeats a header or footer group on every sheet only when the group may not break; without that it keeps
// the group on the report's first sheet alone, so the next sheet's panels start at the very top or run under the credit.
const repeatedAs = (group: "table-header-group" | "table-footer-group") => ({
	"@media print": { display: group, breakInside: "avoid" },
});

const THE_LINES_GROUP = repeatedAs("table-header-group");
const THE_ROOM_FOR_THE_CREDIT = {
	display: "none",
	...repeatedAs("table-footer-group"),
};

/** The owner as the header names it, in the organization's own word for its level: "Team Lightspeed". */
export const ownerLineOf = (
	owner: IReportOwner,
	name: string,
	wordsOf: (level: number) => LevelWords,
): string => `${wordsOf(owner.level).unitSingular} ${name}`;

/** The browser offers the page's title as the PDF's file name. */
export const printTitleOf = (reportName: string, ownerLine: string): string =>
	`${reportName} — ${ownerLine}`;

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

/**
 * The report as it goes on paper: a line on every page saying whose report it is, which windows it compares and when
 * it was made; the report's name as the first page's title; the screen's summary and panels; its notes when it
 * prints them; and room at the foot of every page for the credit the document carries.
 */
const ReportPrintDocument: React.FC<ReportPrintDocumentProps> = ({
	report,
	notes = NO_NOTES,
	ownerLine,
	producedAt,
}) => {
	const { thenWindow, nowWindow } = report.thenAndNow;

	return (
		<Box sx={THE_REPORT}>
			<Box sx={THE_LINES_GROUP}>
				<Box component="header" sx={RUNNING_LINE}>
					<Box sx={LINE_PARTS}>
						<Typography variant="caption" component="p" sx={NAME_PART}>
							{ownerLine}
						</Typography>
						<Typography variant="caption" component="p" sx={NAME_PART}>
							{report.name}
						</Typography>
						<Typography variant="caption" component="p" sx={DATE_PART}>
							{`Then ${daysOf(thenWindow)} · Now ${daysOf(nowWindow)}`}
						</Typography>
						<Typography variant="caption" component="p" sx={DATE_PART}>
							{`Produced ${format(producedAt, LONG_MOMENT)}`}
						</Typography>
					</Box>
					<Divider sx={{ mt: 0.5 }} />
				</Box>
			</Box>
			<Stack spacing={2} sx={THE_REPORT_BODY}>
				<Typography variant="h4" component="h1">
					{report.name}
				</Typography>
				<ThenAndNowSummary report={report} />
				<ReportPanels report={report} />
				<ReportPrintNotes
					notes={notes}
					withNames={report.notesInPdf === "WITH_NAMES"}
				/>
			</Stack>
			<Box sx={THE_ROOM_FOR_THE_CREDIT}>
				<Box sx={ROOM_FOR_THE_CREDIT} />
			</Box>
		</Box>
	);
};

// Whatever holds the printed report draws again as the export moves on, such as when the dialog is asked for; the
// report itself has not changed, so its charts are not drawn again under the print dialog.
export default memo(ReportPrintDocument);
