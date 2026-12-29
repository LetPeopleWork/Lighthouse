import type React from "react";
import { useEffect, useMemo, useRef } from "react";
import { LIGHTHOUSE_MARK } from "../../../../components/App/LetPeopleWork/LighthouseLogo";
import { WidgetBody } from "../../../../pages/Common/MetricsView/WidgetShell";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
import { useAskAgain } from "../../../flow-metrics";
import type { IReportOwner, OpenedReport } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import { useReportRead } from "../useReportRead";
import { ownerLineOf, printTitleOf } from "./PrintedPages";
import { printableReport } from "./printableReport";
import type { PrintContentEffects } from "./printContentEffects";
import {
	askAgain,
	askAgainIfMissing,
	fetchedAtOf,
	freshAnswerOf,
} from "./printedRead";
import { printedReportOf } from "./printedReports";
import { failureLookOf } from "./printFailureLook";
import type { PrintPageLook } from "./printPageLook";
import {
	failedSectionsOf,
	type PrintPageState,
	printPageStateOf,
} from "./printPageState";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import { useLoadedOnceDrawn } from "./useLoadedOnceDrawn";
import { useNotesToPrint } from "./useNotesToPrint";
import { useOwnerName } from "./useOwnerName";
import { usePrintedSections } from "./usePrintedSections";

const PREPARING = "Preparing the PDF…";

/** The weights the printed report is set in: its text and its headings. */
const THE_PRINTED_FACES = [
	'400 1em "Quicksand Variable"',
	'700 1em "Quicksand Variable"',
];

interface ReportPrintContentProps {
	readonly owner: IReportOwner;
	readonly reportId: number;
	readonly reads: PrintReadPort;
	readonly terms: PrintTerms;
	readonly effects: PrintContentEffects;
	/** Whether the time the caller allows for printing has run out; only the hidden frame an export prints from has a limit. */
	readonly timedOut?: boolean;
	/** Whether nobody sees the report being drawn, as in the hidden frame an export prints from. */
	readonly unseen?: boolean;
	/** The sheet the report is drawn on, told where the report stands. */
	readonly renderSheet: (
		look: PrintPageLook,
		report: React.ReactNode,
	) => React.ReactNode;
}

interface Printable {
	readonly report: OpenedReport;
	readonly notes: readonly IReportNote[];
	readonly ownerLine: string;
}

/**
 * What there is to draw, once the report, the notes it prints and its owner's name are all in, or nothing before that.
 * Drawn is not yet printed: whether the page may print is decided from everything it has by printPageStateOf.
 */
const printableOf = (
	report: OpenedReport | undefined,
	notes: readonly IReportNote[] | undefined,
	owner: IReportOwner,
	ownerName: string | undefined,
	wordsOf: PrintTerms["wordsOf"],
): Printable | undefined => {
	if (report === undefined || notes === undefined || ownerName === undefined)
		return undefined;
	return { report, notes, ownerLine: ownerLineOf(owner, ownerName, wordsOf) };
};

/** Names the printed document while the report is drawn, and gives the old name back when it goes. */
const useTitle = (
	title: string | undefined,
	setTitle: PrintContentEffects["setTitle"],
) => {
	useEffect(() => {
		if (title === undefined) return;
		return setTitle(title);
	}, [title, setTitle]);
};

const widgetStatusOf = (state: PrintPageState): WidgetStatus => {
	if (state === "ready") return "ready";
	return state === "preparing" ? "loading" : "error";
};

/**
 * The report as it goes on paper, read afresh, with everything it shows loaded into the window it is drawn in. What it
 * is drawn on is the caller's: the print page opened by its address, or the hidden frame an export prints from.
 */
const ReportPrintContent: React.FC<ReportPrintContentProps> = ({
	owner,
	reportId,
	reads,
	terms,
	effects,
	timedOut = false,
	unseen = false,
	renderSheet,
}) => {
	const mountedAt = useRef(Date.now()).current;

	const report = useReportRead(
		owner,
		reportId,
		async () => printableReport(await reads.getReport(owner, reportId)),
		{ refetchOnMount: "always" },
	);
	const ownerName = useOwnerName(owner, reads);

	const freshReport = freshAnswerOf(report, mountedAt);
	const notes = useNotesToPrint(owner, reportId, freshReport, reads, mountedAt);
	const printable = printableOf(
		freshReport,
		notes.notes,
		owner,
		ownerName.data,
		terms.wordsOf,
	);
	const drawn = printable !== undefined;
	const fonts = useLoadedOnceDrawn(drawn, effects.loadFonts, THE_PRINTED_FACES);
	const mark = useLoadedOnceDrawn(drawn, effects.loadPicture, LIGHTHOUSE_MARK);
	// Kept out of sight until its typeface is in, so the reader never sees the report flash in a stand-in font. Where nobody
	// sees it, it is laid out from the start: a chart that takes no room has no size to draw itself in when the page is taken.
	const isLaidOut = drawn && (unseen || fonts.state === "loaded");
	const { sections, tellSection } = usePrintedSections(freshReport, terms);
	const failedSections = useMemo(
		() => failedSectionsOf({ sections, timedOut }),
		[sections, timedOut],
	);
	const askTheChartsAgain = useAskAgain({
		level: owner.level,
		number: owner.id,
	});
	useTitle(
		printable && printTitleOf(printable.report.name, printable.ownerLine),
		effects.setTitle,
	);

	const state = printPageStateOf({
		fetchedAt: fetchedAtOf(report),
		mountedAt,
		reportError: report.error,
		reportFetching: report.isFetching,
		notes: notes.read,
		ownerName: ownerName.data ?? null,
		ownerError: ownerName.error,
		termsLoading: terms.isLoading,
		termsError: terms.error,
		fonts: fonts.state,
		mark: mark.state,
		sections,
		timedOut,
	});
	const errors = { ofTheReport: report.error, ofTheNotes: notes.read.error };
	const failure = failureLookOf(
		state,
		errors,
		{
			forTheReport: () => {
				askAgainIfMissing(report, mountedAt);
				notes.askAgainIfMissing();
			},
			forTheFailedPart: () => {
				if (ownerName.isError) askAgain(ownerName);
				// biome-ignore lint/plugin/no-floating-refetch: this refetch is typed to return nothing, so there is no promise to handle
				if (terms.error !== null) terms.refetch();
				fonts.askAgainIfFailed();
				mark.askAgainIfFailed();
				if (failedSections.length > 0) askTheChartsAgain();
			},
		},
		failedSections,
	);
	const Document = printable && printedReportOf(printable.report).Document;

	return renderSheet(
		{
			state,
			failure: {
				message: failure.message,
				retry: failure.retry !== undefined,
				failedSections,
			},
			sectionCount: sections.length,
		},
		<WidgetBody
			widgetKey="report-print"
			status={widgetStatusOf(state)}
			hasContentToDim={isLaidOut}
			loadingMessage={PREPARING}
			failureMessage={failure.message}
			onRetry={failure.retry}
		>
			{printable !== undefined && Document !== undefined && (
				<Document
					report={printable.report}
					notes={printable.notes}
					ownerLine={printable.ownerLine}
					producedAt={report.dataUpdatedAt}
					tellSection={tellSection}
				/>
			)}
		</WidgetBody>,
	);
};

export default ReportPrintContent;
