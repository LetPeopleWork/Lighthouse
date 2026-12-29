import type { ReportNotesInPdf } from "../../models/Report";

/** What including the notes or not chooses; including them brings the names, also when they were left out before. */
export const choiceWhenIncluded = (included: boolean): ReportNotesInPdf =>
	included ? "WITH_NAMES" : "NONE";

/** What printing the names of the notes' authors or not chooses. */
export const choiceWhenNamed = (named: boolean): ReportNotesInPdf =>
	named ? "WITH_NAMES" : "WITHOUT_NAMES";

/** What a type of report answers for a request: all of it but the notes in the PDF, which every report has. */
export type WithoutNotesInPdf<TRequest> = Omit<TRequest, "notesInPdf"> & {
	notesInPdf?: never;
};

/** The request to send; it says nothing about the notes while nobody touched the choice, so the server keeps its own. */
export const requestWithNotes = <T extends { notesInPdf?: never }>(
	content: T,
	touched: ReportNotesInPdf | null,
): Omit<T, "notesInPdf"> & { notesInPdf?: ReportNotesInPdf } =>
	touched === null ? content : { ...content, notesInPdf: touched };
