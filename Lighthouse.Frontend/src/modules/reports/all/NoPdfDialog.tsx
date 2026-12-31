import {
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	List,
	ListItem,
	Typography,
} from "@mui/material";
import type React from "react";
import { useWords } from "../../../hooks/useWords";
import type { IReportAcrossOwners } from "../models/ReportsAcrossOwners";

const TITLE_ID = "no-pdf-was-made-title";
const DESCRIPTION_ID = "no-pdf-was-made-description";

interface NoPdfDialogProps {
	/** The reports that could not be read, in print order; none when a part of the page failed. */
	readonly failedReports: readonly IReportAcrossOwners[];
	/** Said when no report is named, such as which charts could not be loaded. */
	readonly message: string;
	/** Offered only when leaving the failed reports out still leaves something to print. */
	readonly onLeaveItOut: (() => void) | undefined;
	readonly onRetry: () => void;
	readonly onCancel: () => void;
}

/** Says why no PDF of the picked reports was made, naming each report that could not be read. */
const NoPdfDialog: React.FC<NoPdfDialogProps> = ({
	failedReports,
	message,
	onLeaveItOut,
	onRetry,
	onCancel,
}) => {
	const { unit } = useWords();
	const lineOf = (report: IReportAcrossOwners) => {
		const word = unit(report.ownerLevel)?.unitSingular;
		const owner = word ? `${word} ${report.ownerName}` : report.ownerName;
		return `${owner}'s report "${report.name}" couldn't be loaded.`;
	};
	return (
		<Dialog
			open
			onClose={onCancel}
			aria-labelledby={TITLE_ID}
			aria-describedby={DESCRIPTION_ID}
			maxWidth="sm"
			fullWidth
		>
			<DialogTitle id={TITLE_ID}>No PDF was made</DialogTitle>
			<DialogContent id={DESCRIPTION_ID}>
				{failedReports.length === 0 ? (
					<Typography>{message}</Typography>
				) : (
					<List dense>
						{failedReports.map((report) => (
							<ListItem
								key={`${report.ownerLevel}-${report.ownerId}-${report.id}`}
								disableGutters
							>
								{lineOf(report)}
							</ListItem>
						))}
					</List>
				)}
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel}>Cancel</Button>
				{onLeaveItOut !== undefined && (
					<Button onClick={onLeaveItOut}>Leave it out</Button>
				)}
				<Button variant="contained" onClick={onRetry}>
					Retry
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default NoPdfDialog;
