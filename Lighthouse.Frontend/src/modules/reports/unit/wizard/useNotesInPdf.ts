import { useState } from "react";
import type { ReportNotesInPdf } from "../../models/Report";

/** The choice for the notes in the PDF, starting from that of the report being edited; a new report prints none. */
export const useNotesInPdf = (ofTheReport: ReportNotesInPdf = "NONE") => {
	// Kept as it was read, like the rest of the draft, also when the report is read again meanwhile.
	const [asRead] = useState(ofTheReport);
	const [touched, setTouched] = useState<ReportNotesInPdf | null>(null);
	return {
		notesInPdf: touched ?? asRead,
		/** The choice made in the wizard, or null while nobody touched it. */
		touched,
		onNotesInPdfChange: setTouched,
	};
};
