import { format } from "date-fns";
import { useWords } from "../../../../hooks/useWords";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { ApiError } from "../../../../services/Api/ApiError";
import { useTerminology } from "../../../../services/TerminologyContext";
import { parseLocalDate } from "../../../../utils/date/localDate";
import type { IReportOwner } from "../../models/Report";
import { isAReadNotAllowed } from "../reportReadFailures";
import { LONG_DAY } from "./longDay";
import { WRONG_DAYS_BACK } from "./metricsReport/daysBack";
import type { NotCreatedWords } from "./notCreatedWords";
import type { RefusalWords } from "./refusalWords";
import type { ReportRefusalCode } from "./reportRefusalCode";
import type {
	ReportWindowBounds,
	ReportWindowRefusal,
} from "./reportWindowCheck";

/** The word of the owner's level, as the sentences about its Reports name it. */
export const useOwnerTerm = ({ level }: IReportOwner): string => {
	const { unit, rightAboveUnit } = useWords();
	return (unit(level) ?? rightAboveUnit).unitSingular;
};

/** The words a refusal names, from the bounds the server answered, the instance's own terms and the window entered. */
export const useRefusalWords = (
	owner: IReportOwner,
	ownerName?: string,
): ((
	bounds: ReportWindowBounds,
	thenLengthDays: number | null,
) => RefusalWords) => {
	const { getTerm } = useTerminology();
	const ownerTerm = useOwnerTerm(owner);
	return (bounds, thenLengthDays) => ({
		minimumLengthDays: bounds.minimumLengthDays,
		earliestStart: bounds.earliestStart,
		ownerTerm,
		workItemsTerm: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
		ownerName,
		thenLengthDays: thenLengthDays ?? undefined,
	});
};

/** Said by the wizard while the choice is missing, and for the server's refusal of the same. */
const NO_SECTION_SHOWN = "Choose at least one section";
export const NO_NUMBER_SHOWN = "Choose at least one number";

const COULD_NOT_CREATE = "The report couldn't be created. Try again.";
export const COULD_NOT_SAVE = "The report couldn't be saved. Try again.";
export const NO_LONGER_EXISTS = "This report no longer exists.";
export const NO_ACCESS_TO_REPORT = "You don't have access to this report.";
export const COULD_NOT_LOAD_REPORT =
	"This report couldn't be loaded. Reload to try again.";
const MADE_BY_A_NEWER_VERSION =
	"This report was made by a newer version of Lighthouse and can't be shown here.";

const isMadeByANewerVersion = (error: unknown): boolean =>
	error instanceof ApiError &&
	error.code === 422 &&
	error.problemCode === "template-not-supported";

/** What to say about a report read that asking again will not change; nothing for one that might. */
export const finalFailureOf = (error: unknown): string | undefined => {
	if (isAReadNotAllowed(error)) return NO_ACCESS_TO_REPORT;
	if (isMadeByANewerVersion(error)) return MADE_BY_A_NEWER_VERSION;
	if (error instanceof ApiError && error.code === 404) return NO_LONGER_EXISTS;
	return undefined;
};

/** Why a Community instance creates no further report of a type for this unit, or of any type when none is named. */
export const capSentenceFor = (
	ownerTerm: string,
	typeTitle?: string,
): string =>
	typeTitle === undefined
		? `Community includes 1 report of each type per ${ownerTerm}. Delete one, or use Premium for unlimited reports.`
		: `Community includes 1 ${typeTitle} report per ${ownerTerm}. Delete it, or use Premium for unlimited reports.`;

const oldestKeptDay = (earliestStart: string | null): string => {
	const day = earliestStart === null ? null : parseLocalDate(earliestStart);
	return day === null ? "the oldest kept day" : format(day, LONG_DAY);
};

const thenAndNowOf = (thenLengthDays: number | undefined): string =>
	thenLengthDays === undefined
		? "this Then and Now"
		: `a ${thenLengthDays}-day Then and Now`;

const ownerOf = (words: RefusalWords): string =>
	words.ownerName ?? `This ${words.ownerTerm}`;

const tooLittleHistory = (words: RefusalWords): string =>
	`${ownerOf(words)} keeps history from ${oldestKeptDay(words.earliestStart)}: too little for ${thenAndNowOf(words.thenLengthDays)}. Pick a shorter length or a later end date.`;

const REFUSAL_COPY: Record<ReportRefusalCode, (words: RefusalWords) => string> =
	{
		"then-too-short": (words) =>
			`Then needs at least ${words.minimumLengthDays} days.`,
		"then-too-long": () => "Then can't reach back that far.",
		"then-ends-in-the-future": () => "Then cannot end after today.",
		"then-before-cutoff": tooLittleHistory,
		"now-length-differs-from-then": () => "Now is always as long as Then.",
		"name-missing": () => "Give the report a name.",
		"name-too-long": () => "A report name can be at most 200 characters.",
		"no-metric-shown": () => NO_SECTION_SHOWN,
		"duplicate-metric": () => "A metric is listed twice.",
		"unknown-metric": () =>
			"One of the chosen metrics isn't known to this version of Lighthouse.",
		"metric-not-captured": () =>
			"One of the chosen metrics was not captured for this report.",
		"no-number-shown": () => NO_NUMBER_SHOWN,
		"unknown-number": () =>
			"One of the chosen numbers isn't known to this version of Lighthouse.",
		"unknown-section": () =>
			"One of the sections is no longer available, perhaps because someone else removed it. Reload the page and choose the sections again.",
		"duplicate-section": () =>
			"One of the sections was sent twice. Reload the page and choose the sections again.",
		"no-section": () => NO_SECTION_SHOWN,
		"unknown-chart": () =>
			"One of the charts isn't known to the server. Reload the page and choose the charts again.",
		"chart-not-on-this-level": (words) =>
			`One of the charts isn't available for this ${words.ownerTerm}. Reload the page and choose the charts again.`,
		"range-out-of-bounds": () => WRONG_DAYS_BACK,
		"setting-not-on-this-chart": () =>
			"One of the settings doesn't belong to its chart. Reload the page and set the sections again.",
		"unknown-selection": () =>
			"One of the chosen settings isn't known to the server. Reload the page and set the sections again.",
		"percentile-out-of-bounds": () =>
			"Only the 50%, 70%, 85% and 95% lines can be chosen.",
		"nothing-selected": () => "Choose at least one state.",
		"title-too-long": () => "A title can be at most 200 characters.",
		"template-not-supported": () =>
			"This Type of report can't be created by this version of Lighthouse.",
		"report-cap-reached": (words) =>
			capSentenceFor(words.ownerTerm, words.typeTitle),
		"owner-not-found": (words) => `This ${words.ownerTerm} no longer exists.`,
		"not-admin": (words) =>
			`You are no longer Admin of this ${words.ownerTerm}.`,
		"not-saved": () => COULD_NOT_SAVE,
	};

const noLongerAdminOf = (ownerName: string): string =>
	`you are no longer Admin of ${ownerName}.`;

const historyStartSentence = (words: NotCreatedWords): string =>
	`its kept history starts ${oldestKeptDay(words.earliestStart)}. Keep more history under Closed Items Cutoff in its settings.`;

/** Where a bulk line words a refusal for its owner rather than repeat the single wizard's sentence. */
const NOT_CREATED_REASON: Partial<
	Record<ReportRefusalCode, (words: NotCreatedWords) => string>
> = {
	"not-admin": (words) => noLongerAdminOf(words.ownerName),
	"owner-not-found": (words) => `${words.ownerName} no longer exists.`,
	"report-cap-reached": (words) =>
		`${words.ownerName} already has its one Then & Now report; Premium lifts this limit.`,
	"then-before-cutoff": historyStartSentence,
	"not-saved": () => "it couldn't be saved. Try again.",
};

const notCreatedReasonOf = (
	code: string | undefined,
	words: NotCreatedWords,
): string => {
	if (code === undefined || !isRefusalCode(code)) return COULD_NOT_CREATE;
	return (NOT_CREATED_REASON[code] ?? REFUSAL_COPY[code])(words);
};

/** The line for an owner a bulk run did not create a report on, saying why in plain words. */
export const notCreatedLineFor = (
	code: string | undefined,
	words: NotCreatedWords,
): string => `Not created: ${notCreatedReasonOf(code, words)}`;

export const COULD_NOT_DELETE = "This report couldn't be deleted. Try again.";

/** The line for a report a bulk removal left in place; anything but lost Admin reads as removing one report does. */
export const notRemovedLineFor = (
	code: string | undefined,
	words: Readonly<{ ownerName: string }>,
): string =>
	code === "not-admin"
		? `Not removed: ${noLongerAdminOf(words.ownerName)}`
		: `Not removed: ${COULD_NOT_DELETE}`;

/** The sentence for a window the wizard itself refuses, worded as the server's refusal would be. */
export const windowRefusalCopyFor = (
	refusal: ReportWindowRefusal,
	words: RefusalWords,
): string => REFUSAL_COPY[refusal](words);

const isRefusalCode = (code: string): code is ReportRefusalCode =>
	Object.keys(REFUSAL_COPY).includes(code);

/**
 * The sentence for a failed create or save: the refusal's own copy, or a plain retry for anything else. A day
 * the refusal names itself wins over the one the wizard was opened with, which may be a day old by now.
 */
export const refusalCopyFor = (
	error: unknown,
	words: RefusalWords,
	couldNot: string = COULD_NOT_CREATE,
): string => {
	if (!(error instanceof ApiError)) return couldNot;

	const code = error.problemCode;
	if (code === undefined || !isRefusalCode(code)) return couldNot;

	return REFUSAL_COPY[code]({
		...words,
		earliestStart:
			error.earliestStart === undefined
				? words.earliestStart
				: error.earliestStart,
	});
};
