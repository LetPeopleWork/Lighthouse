import InfoIcon from "@mui/icons-material/Info";
import {
	Alert,
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	IconButton,
	TextField,
} from "@mui/material";
import type React from "react";
import { useEffect, useId, useState } from "react";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

interface FieldEditDialogProps {
	open: boolean;
	field: IAdditionalFieldDefinition | null;
	onSave: (field: IAdditionalFieldDefinition) => void;
	onCancel: () => void;
	/** Why the last attempt to save what is typed here was not stored. */
	refusal?: string;
	/** A save is on its way, so what is typed cannot be sent a second time. */
	busy?: boolean;
	workTrackingSystemType: WorkTrackingSystemType | null;
}

const FieldEditDialog: React.FC<FieldEditDialogProps> = ({
	open,
	field,
	onSave,
	onCancel,
	refusal,
	busy = false,
	workTrackingSystemType,
}) => {
	const [displayName, setDisplayName] = useState("");
	const [reference, setReference] = useState("");
	const titleId = useId();

	const getFieldReferenceHelperText = (): string => {
		switch (workTrackingSystemType) {
			case "AzureDevOps":
				return "Azure DevOps field reference (e.g., 'System.IterationPath', 'Custom.MyField') or name (e.g. 'Iteration Path' or 'My Field')";
			case "Jira":
				return "'Name' or 'Key' of Jira Field. Can be a custom field or a built-in field (e.g., 'Flagged', 'Our Custom Field', 'customfield_10011')";
			default:
				return "Provider-specific field reference";
		}
	};

	const getInfoLink = (): string => {
		switch (workTrackingSystemType) {
			case "AzureDevOps":
				return "https://learn.microsoft.com/en-us/azure/devops/boards/work-items/guidance/work-item-field?view=azure-devops";
			case "Jira":
				return "https://confluence.atlassian.com/jirakb/find-my-custom-field-id-number-in-jira-744522503.html";
			default:
				return "";
		}
	};

	useEffect(() => {
		if (field) {
			setDisplayName(field.displayName);
			setReference(field.reference);
		} else {
			setDisplayName("");
			setReference("");
		}
	}, [field]);

	const handleSave = () => {
		if (field) {
			onSave({
				...field,
				displayName: displayName.trim(),
				reference: reference.trim(),
			});
		}
	};

	const isValid = displayName.trim() !== "" && reference.trim() !== "";

	return (
		<Dialog
			open={open}
			onClose={onCancel}
			maxWidth="sm"
			fullWidth
			// The documentation link sits in the title bar but is no part of the dialog's name.
			aria-labelledby={titleId}
		>
			<DialogTitle
				id={`${titleId}-bar`}
				sx={{
					display: "flex",
					justifyContent: "space-between",
					alignItems: "center",
				}}
			>
				<span id={titleId}>
					{field && field.id > 0 ? "Edit Field" : "Add Field"}
				</span>
				{getInfoLink() !== "" && (
					<IconButton
						size="small"
						href={getInfoLink()}
						target="_blank"
						rel="noopener noreferrer"
						aria-label="View documentation"
					>
						<InfoIcon fontSize="small" />
					</IconButton>
				)}{" "}
			</DialogTitle>
			<DialogContent>
				{refusal && <Alert severity="error">{refusal}</Alert>}
				<TextField
					label="Display Name"
					fullWidth
					margin="normal"
					value={displayName}
					onChange={(e) => setDisplayName(e.target.value)}
					autoFocus
					helperText="A user-friendly name for this field"
				/>
				<TextField
					label="Field Reference"
					fullWidth
					margin="normal"
					value={reference}
					onChange={(e) => setReference(e.target.value)}
					helperText={getFieldReferenceHelperText()}
				/>
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel}>Cancel</Button>
				<Button
					onClick={handleSave}
					variant="contained"
					disabled={!isValid || busy}
				>
					Save
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default FieldEditDialog;
