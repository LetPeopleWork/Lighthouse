import {
	Alert,
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogContentText,
	DialogTitle,
} from "@mui/material";
import type React from "react";
import { useId } from "react";

interface DeleteConfirmationDialogProps {
	open: boolean;
	itemName: React.ReactNode;
	onConfirm: () => void;
	onCancel: () => void;
	errorMessage?: string;
	/** Something the deletion takes away for good, said before anybody confirms. */
	warning?: string;
	/** Holds Delete back while the question itself is still being worked out. */
	confirmDisabled?: boolean;
	/** The deletion is on its way: Delete shows a spinner and cannot be pressed again. */
	isDeleting?: boolean;
}

const DeleteConfirmationDialog: React.FC<DeleteConfirmationDialogProps> = ({
	open,
	itemName,
	onConfirm,
	onCancel,
	errorMessage,
	warning,
	confirmDisabled = false,
	isDeleting = false,
}) => {
	const alertDialogTitleId = useId();
	const alertDialogDescriptionId = useId();

	return (
		<Dialog
			open={open}
			onClose={onCancel}
			aria-labelledby={alertDialogTitleId}
			aria-describedby={alertDialogDescriptionId}
		>
			<DialogTitle id={alertDialogTitleId}>Confirm Delete</DialogTitle>
			<DialogContent>
				<DialogContentText id={alertDialogDescriptionId}>
					Do you really want to delete {itemName}?
				</DialogContentText>
				{warning && (
					<Alert severity="warning" sx={{ mt: 2 }}>
						{warning}
					</Alert>
				)}
				{errorMessage && (
					<Alert
						severity="error"
						sx={{ mt: 2 }}
						data-testid="delete-error-alert"
					>
						{errorMessage}
					</Alert>
				)}
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel} color="primary">
					Cancel
				</Button>
				<Button
					onClick={onConfirm}
					color="error"
					autoFocus
					disabled={confirmDisabled}
					loading={isDeleting}
				>
					Delete
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default DeleteConfirmationDialog;
