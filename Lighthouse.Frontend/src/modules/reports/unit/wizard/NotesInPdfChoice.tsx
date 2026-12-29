import { Box, Checkbox, FormControlLabel } from "@mui/material";
import type React from "react";
import type { ReportNotesInPdf } from "../../models/Report";
import { choiceWhenIncluded, choiceWhenNamed } from "./notesInPdf";

interface NotesInPdfChoiceProps {
	choice: ReportNotesInPdf;
	disabled: boolean;
	onChoose: (choice: ReportNotesInPdf) => void;
}

/** Whether the PDF prints the report's notes, and while it does, whether it names their authors. */
const NotesInPdfChoice: React.FC<Readonly<NotesInPdfChoiceProps>> = ({
	choice,
	disabled,
	onChoose,
}) => {
	const isIncluded = choice !== "NONE";

	return (
		<Box>
			<FormControlLabel
				label="Include notes in the PDF"
				control={
					<Checkbox
						checked={isIncluded}
						disabled={disabled}
						onChange={(event) =>
							onChoose(choiceWhenIncluded(event.target.checked))
						}
					/>
				}
			/>
			{isIncluded && (
				<Box sx={{ ml: 4 }}>
					<FormControlLabel
						label="With author names"
						control={
							<Checkbox
								size="small"
								checked={choice === "WITH_NAMES"}
								disabled={disabled}
								onChange={(event) =>
									onChoose(choiceWhenNamed(event.target.checked))
								}
							/>
						}
					/>
				</Box>
			)}
		</Box>
	);
};

export default NotesInPdfChoice;
