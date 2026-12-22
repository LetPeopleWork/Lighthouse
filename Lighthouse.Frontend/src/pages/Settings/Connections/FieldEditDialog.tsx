import { Info as InfoIcon } from "@mui/icons-material";
import {
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	IconButton,
	TextField,
} from "@mui/material";
import type React from "react";
import { useEffect, useState } from "react";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

interface FieldEditDialogProps {
	open: boolean;
	field: IAdditionalFieldDefinition | null;
	onSave: (field: IAdditionalFieldDefinition) => void;
	onCancel: () => void;
	workTrackingSystemType: WorkTrackingSystemType | null;
}

const FieldEditDialog: React.FC<FieldEditDialogProps> = ({
	open,
	field,
	onSave,
	onCancel,
	workTrackingSystemType,
}) => {
	const [displayName, setDisplayName] = useState("");
	const [reference, setReference] = useState("");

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
		<Dialog open={open} onClose={onCancel} maxWidth="sm" fullWidth>
			<DialogTitle
				sx={{
					display: "flex",
					justifyContent: "space-between",
					alignItems: "center",
				}}
			>
				{field && field.id > 0 ? "Edit Field" : "Add Field"}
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
				<Button onClick={handleSave} variant="contained" disabled={!isValid}>
					Save
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default FieldEditDialog;
