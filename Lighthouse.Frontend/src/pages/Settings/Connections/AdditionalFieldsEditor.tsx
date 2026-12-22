import {
	Add as AddIcon,
	Delete as DeleteIcon,
	Edit as EditIcon,
} from "@mui/icons-material";
import {
	Alert,
	Box,
	Button,
	IconButton,
	List,
	ListItem,
	ListItemText,
	Typography,
} from "@mui/material";
import type React from "react";
import { useState } from "react";
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import FieldEditDialog from "./FieldEditDialog";

interface AdditionalFieldsEditorProps {
	workTrackingSystemType: WorkTrackingSystemType | null;
	fields: IAdditionalFieldDefinition[];
	onChange: (fields: IAdditionalFieldDefinition[]) => void;
}

const AdditionalFieldsEditor: React.FC<AdditionalFieldsEditorProps> = ({
	workTrackingSystemType,
	fields,
	onChange,
}) => {
	const [editDialogOpen, setEditDialogOpen] = useState(false);
	const [editingField, setEditingField] =
		useState<IAdditionalFieldDefinition | null>(null);
	const [tempIdCounter, setTempIdCounter] = useState(-1);
	const { licenseStatus } = useLicenseRestrictions();

	// ServiceNow ships no predefined additional fields and its connector cannot fill
	// custom ones yet, so offering to add one would promise a value that never arrives.
	const isSupportedSystem =
		workTrackingSystemType !== null &&
		workTrackingSystemType !== "Linear" &&
		workTrackingSystemType !== "Csv" &&
		workTrackingSystemType !== "ServiceNow";

	// Predefined (system-owned) fields are surfaced read-only: they are not
	// editable/deletable and do not consume a user field slot. Filter only at
	// this editable-list boundary — the rule field-key picker still receives the
	// full `fields` prop, predefined included.
	const editableFields = fields.filter((field) => !field.isPredefined);

	const canAddField =
		licenseStatus?.canUsePremiumFeatures || editableFields.length < 1;

	const handleAddField = () => {
		// Use negative IDs for new fields (will be assigned server-side)
		const newField: IAdditionalFieldDefinition = {
			id: tempIdCounter,
			displayName: "",
			reference: "",
		};
		setTempIdCounter(tempIdCounter - 1);
		setEditingField(newField);
		setEditDialogOpen(true);
	};

	const handleEditField = (field: IAdditionalFieldDefinition) => {
		setEditingField(field);
		setEditDialogOpen(true);
	};

	const handleDeleteField = (fieldToDelete: IAdditionalFieldDefinition) => {
		onChange(fields.filter((f) => f.id !== fieldToDelete.id));
	};

	const handleSaveField = (savedField: IAdditionalFieldDefinition) => {
		const existingIndex = fields.findIndex((f) => f.id === savedField.id);
		if (existingIndex >= 0) {
			const updatedFields = [...fields];
			updatedFields[existingIndex] = savedField;
			onChange(updatedFields);
		} else {
			onChange([...fields, savedField]);
		}
		setEditDialogOpen(false);
		setEditingField(null);
	};

	const handleCancelEdit = () => {
		setEditDialogOpen(false);
		setEditingField(null);
	};

	return (
		<Box sx={{ mt: 2 }}>
			<Box
				sx={{
					display: "flex",
					justifyContent: "space-between",
					alignItems: "center",
					mb: 1,
				}}
			>
				<Typography variant="subtitle2" color="text.secondary">
					Additional Fields
				</Typography>
				<LicenseTooltip
					canUseFeature={canAddField}
					defaultTooltip="Add a custom field"
					premiumExtraInfo="Free users can add 1 additional field."
				>
					<span>
						<Button
							startIcon={<AddIcon />}
							size="small"
							onClick={handleAddField}
							variant="outlined"
							disabled={!isSupportedSystem || !canAddField}
						>
							Add Field
						</Button>
					</span>
				</LicenseTooltip>
			</Box>

			{!licenseStatus?.canUsePremiumFeatures && editableFields.length >= 1 && (
				<Alert severity="info" sx={{ mt: 1, mb: 1 }}>
					You've reached the limit of 1 additional field on the free plan.
					Upgrade to premium to add more custom fields.
				</Alert>
			)}

			{editableFields.length === 0 ? (
				<Typography variant="body2" color="text.secondary" sx={{ py: 1 }}>
					No additional fields configured.
				</Typography>
			) : (
				<List dense>
					{editableFields.map((field) => (
						<ListItem
							key={field.id}
							divider
							secondaryAction={
								<Box>
									<IconButton
										edge="end"
										aria-label="edit"
										onClick={() => handleEditField(field)}
										size="small"
										disabled={!isSupportedSystem}
									>
										<EditIcon fontSize="small" />
									</IconButton>
									<IconButton
										edge="end"
										aria-label="delete"
										onClick={() => handleDeleteField(field)}
										size="small"
										sx={{ ml: 1 }}
										disabled={!isSupportedSystem}
									>
										<DeleteIcon fontSize="small" />
									</IconButton>
								</Box>
							}
						>
							<ListItemText
								primary={field.displayName}
								secondary={field.reference}
							/>
						</ListItem>
					))}
				</List>
			)}

			<FieldEditDialog
				open={editDialogOpen}
				field={editingField}
				onSave={handleSaveField}
				onCancel={handleCancelEdit}
				workTrackingSystemType={workTrackingSystemType}
			/>
		</Box>
	);
};

export default AdditionalFieldsEditor;
