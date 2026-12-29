import type { ReportNotesInPdf } from "../../models/Report";

/** What including the notes or not chooses; including them brings the names, also when they were left out before. */
export const choiceWhenIncluded = (included: boolean): ReportNotesInPdf =>
	included ? "WITH_NAMES" : "NONE";

/** What printing the names of the notes' authors or not chooses. */
export const choiceWhenNamed = (named: boolean): ReportNotesInPdf =>
	named ? "WITH_NAMES" : "WITHOUT_NAMES";
