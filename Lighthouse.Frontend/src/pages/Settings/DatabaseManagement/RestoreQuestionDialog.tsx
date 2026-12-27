import LoadingButton from "@mui/lab/LoadingButton";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogTitle from "@mui/material/DialogTitle";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useId } from "react";

interface RestoreQuestionDialogProps {
	open: boolean;
	title: string;
	reason: string | null;
	consequence: string;
	confirmLabel: string;
	loading: boolean;
	onConfirm: () => void;
	onCancel: () => void;
}

const RestoreQuestionDialog: React.FC<RestoreQuestionDialogProps> = ({
	open,
	title,
	reason,
	consequence,
	confirmLabel,
	loading,
	onConfirm,
	onCancel,
}) => {
	const titleId = useId();
	const reasonId = useId();

	return (
		<Dialog
			open={open}
			onClose={onCancel}
			aria-labelledby={titleId}
			aria-describedby={reasonId}
		>
			<DialogTitle id={titleId}>{title}</DialogTitle>
			<DialogContent>
				<Typography id={reasonId} variant="body2" sx={{ mb: 2 }}>
					{reason}
				</Typography>
				<Typography variant="body2">{consequence}</Typography>
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel}>Cancel</Button>
				<LoadingButton
					onClick={onConfirm}
					loading={loading}
					color="warning"
					variant="contained"
				>
					{confirmLabel}
				</LoadingButton>
			</DialogActions>
		</Dialog>
	);
};

export default RestoreQuestionDialog;
