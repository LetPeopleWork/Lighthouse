import type React from "react";
import { useEffect, useRef } from "react";
import { LIGHTHOUSE_MARK } from "../../../../components/App/LetPeopleWork/LighthouseLogo";
import type { LevelWords } from "../../../../models/Levels/LevelWords";
import { WidgetBody } from "../../../../pages/Common/MetricsView/WidgetShell";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
import { ApiError } from "../../../../services/Api/ApiError";
import {
	type IReport,
	type IReportOwner,
	type OpenedReport,
	thenAndNowReportIn,
} from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import { useReportRead } from "../useReportRead";
import {
	askAgain,
	askAgainIfMissing,
	fetchedAtOf,
	freshAnswerOf,
} from "./printedRead";
import { failureLookOf } from "./printFailureLook";
import { type PrintPageState, printPageStateOf } from "./printPageState";
import type { PrintReadPort } from "./printReadPort";
import ReportPrintDocument, {
	ownerLineOf,
	printTitleOf,
} from "./ReportPrintDocument";
import { useLoadedOnceDrawn } from "./useLoadedOnceDrawn";
import { useNotesToPrint } from "./useNotesToPrint";
import { useOwnerName } from "./useOwnerName";
import type { PrintEffectPort, PrintFailureLook } from "./usePrintOnce";

const PREPARING = "Preparing the PDF…";

/** The weights the printed report is set in: its text and its headings. */
const THE_PRINTED_FACES = [
	'400 1em "Quicksand Variable"',
	'700 1em "Quicksand Variable"',
];

/** What the printed report needs of the instance's terms: reading them, and asking for them again, but never changing them. */
export interface PrintTerms {
	readonly getTerm: (key: string) => string;
	/** The organization's words for the units of each level. */
	readonly wordsOf: (level: number) => LevelWords;
	readonly isLoading: boolean;
	readonly error: string | null;
	readonly refetch: () => void;
}

/** What the printed report asks of the browser of the window it is drawn in: its fonts, its pictures and its title. */
export type PrintContentEffects = Pick<
	PrintEffectPort,
	"loadFonts" | "loadPicture" | "setTitle"
>;

/** Where the printed report stands, for whatever it is drawn on. */
export interface PrintPageLook {
	readonly state: PrintPageState;
	readonly failure: PrintFailureLook;
}

interface ReportPrintContentProps {
	readonly owner: IReportOwner;
	readonly reportId: number;
	readonly reads: PrintReadPort;
	readonly terms: PrintTerms;
	readonly effects: PrintContentEffects;
	/** Whether the time the caller allows for printing has run out; only the hidden frame an export prints from has a limit. */
	readonly timedOut?: boolean;
	/** The sheet the report is drawn on, told where the report stands. */
	readonly renderSheet: (
		look: PrintPageLook,
		report: React.ReactNode,
	) => React.ReactNode;
}

interface Printable {
	readonly report: IReport;
	readonly notes: readonly IReportNote[];
	readonly ownerLine: string;
}

/**
 * What there is to draw, once the report, the notes it prints and its owner's name are all in, or nothing before that.
 * Drawn is not yet printed: whether the page may print is decided from everything it has by printPageStateOf.
 */
const printableOf = (
	report: IReport | undefined,
	notes: readonly IReportNote[] | undefined,
	owner: IReportOwner,
	ownerName: string | undefined,
	wordsOf: PrintTerms["wordsOf"],
): Printable | undefined => {
	if (report === undefined || notes === undefined || ownerName === undefined)
		return undefined;
	return { report, notes, ownerLine: ownerLineOf(owner, ownerName, wordsOf) };
};

/** Only a Then & Now report has a printed form so far. */
const printableReport = (report: OpenedReport): IReport => {
	const printable = thenAndNowReportIn(report);
	if (printable === undefined) {
		throw new ApiError("INVALID_RESPONSE", "The report cannot be printed.");
	}
	return printable;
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
	// Kept out of sight until its typeface is in, so the reader never sees the report flash in a stand-in font.
	const drawnInItsOwnFaces = drawn && fonts.state === "loaded";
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
		timedOut,
	});
	const errors = { ofTheReport: report.error, ofTheNotes: notes.read.error };
	const failure = failureLookOf(state, errors, {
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
		},
	});

	return renderSheet(
		{
			state,
			failure: { message: failure.message, retry: failure.retry !== undefined },
		},
		<WidgetBody
			widgetKey="report-print"
			status={widgetStatusOf(state)}
			hasContentToDim={drawnInItsOwnFaces}
			loadingMessage={PREPARING}
			failureMessage={failure.message}
			onRetry={failure.retry}
		>
			{printable !== undefined && (
				<ReportPrintDocument
					report={printable.report}
					notes={printable.notes}
					ownerLine={printable.ownerLine}
					producedAt={report.dataUpdatedAt}
				/>
			)}
		</WidgetBody>,
	);
};

export default ReportPrintContent;
