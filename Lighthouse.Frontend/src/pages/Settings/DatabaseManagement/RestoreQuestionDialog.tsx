import LoadingButton from "@mui/lab/LoadingButton";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogTitle from "@mui/material/DialogTitle";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useId } from "react";
import type { RestoreQuestion } from "./restoreQuestion";

interface RestoreQuestionDialogProps {
	question: RestoreQuestion;
	loading: boolean;
	onConfirm: () => void;
	onCancel: () => void;
}

const RestoreQuestionDialog: React.FC<RestoreQuestionDialogProps> = ({
	question,
	loading,
	onConfirm,
	onCancel,
}) => {
	const titleId = useId();
	const reasonId = useId();

	// Closing while the restore runs would look like stopping a restore that goes on.
	return (
		<Dialog
			open
			onClose={loading ? undefined : onCancel}
			aria-labelledby={titleId}
			aria-describedby={reasonId}
		>
			<DialogTitle id={titleId}>{question.title}</DialogTitle>
			<DialogContent>
				<Typography id={reasonId} variant="body2" sx={{ mb: 2 }}>
					{question.reason}
				</Typography>
				<Typography variant="body2">{question.consequence}</Typography>
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel} disabled={loading}>
					Cancel
				</Button>
				<LoadingButton
					onClick={onConfirm}
					loading={loading}
					color="warning"
					variant="contained"
				>
					{question.confirmLabel}
				</LoadingButton>
			</DialogActions>
		</Dialog>
	);
};

export default RestoreQuestionDialog;
