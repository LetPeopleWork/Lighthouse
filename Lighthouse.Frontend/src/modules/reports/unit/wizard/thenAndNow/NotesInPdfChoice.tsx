import { Box, Checkbox, FormControlLabel } from "@mui/material";
import type React from "react";
import type { ReportNotesInPdf } from "../../../models/Report";

interface NotesInPdfChoiceProps {
	choice: ReportNotesInPdf;
	disabled: boolean;
	onInclude: (included: boolean) => void;
	onNames: (named: boolean) => void;
}

/** Whether the PDF prints the report's notes, and while it does, whether it names their authors. */
const NotesInPdfChoice: React.FC<Readonly<NotesInPdfChoiceProps>> = ({
	choice,
	disabled,
	onInclude,
	onNames,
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
						onChange={(event) => onInclude(event.target.checked)}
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
								onChange={(event) => onNames(event.target.checked)}
							/>
						}
					/>
				</Box>
			)}
		</Box>
	);
};

export default NotesInPdfChoice;
