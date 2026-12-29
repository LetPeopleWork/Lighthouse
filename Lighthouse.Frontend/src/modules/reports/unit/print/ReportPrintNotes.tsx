import { Box, Divider, Typography } from "@mui/material";
import type React from "react";
import type { IReportNote } from "../../models/ReportNote";
import { bylineOf } from "../reportNoteByline";

interface ReportPrintNotesProps {
	/** Newest first, as the server answers them. */
	readonly notes: readonly IReportNote[];
	readonly withNames: boolean;
	readonly startAPage: boolean;
}

/** The notes of a report on paper, each whole on one page where it fits; nothing at all when there are none. */
const ReportPrintNotes: React.FC<ReportPrintNotesProps> = ({
	notes,
	withNames,
	startAPage,
}) => {
	if (notes.length === 0) return null;

	return (
		<Box sx={startAPage ? { breakBefore: "page" } : undefined}>
			<Box sx={{ breakInside: "avoid", breakAfter: "avoid" }}>
				<Typography variant="h6" component="h2">
					Notes
				</Typography>
				<Divider />
			</Box>
			{notes.map((note) => (
				<Box key={note.id} sx={{ mt: 1.5, breakInside: "avoid" }}>
					<Typography
						variant="body2"
						sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}
					>
						{note.text}
					</Typography>
					<Typography variant="caption" component="p" color="text.secondary">
						{bylineOf(note, withNames)}
					</Typography>
				</Box>
			))}
		</Box>
	);
};

export default ReportPrintNotes;
