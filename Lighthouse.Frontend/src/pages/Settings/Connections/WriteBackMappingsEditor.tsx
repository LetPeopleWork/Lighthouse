import AddIcon from "@mui/icons-material/Add";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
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
import {
	FORECAST_SOURCES,
	type IWriteBackMappingDefinition,
	VALUE_SOURCE_DISPLAY_NAMES,
	type WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import MappingEditDialog from "./MappingEditDialog";

interface WriteBackMappingsEditorProps {
	additionalFields: IAdditionalFieldDefinition[];
	mappings: IWriteBackMappingDefinition[];
	appliesTo: WriteBackAppliesTo;
	/** Stores the wanted list; false leaves the dialog open with what was typed. */
	onChange: (mappings: IWriteBackMappingDefinition[]) => Promise<boolean>;
	workTrackingSystemType: WorkTrackingSystemType | null;
	busy?: boolean;
	refusal?: string;
	onDialogCancelled?: () => void;
}

/** What one level writes back. Each add, edit and delete is handed to the owner of the list at once. */
const WriteBackMappingsEditor: React.FC<WriteBackMappingsEditorProps> = ({
	additionalFields,
	mappings,
	appliesTo,
	onChange,
	workTrackingSystemType,
	busy = false,
	refusal,
	onDialogCancelled,
}) => {
	const [editDialogOpen, setEditDialogOpen] = useState(false);
	const [editingMapping, setEditingMapping] =
		useState<IWriteBackMappingDefinition | null>(null);
	const [tempIdCounter, setTempIdCounter] = useState(-1);
	const { licenseStatus } = useLicenseRestrictions();

	// Write-back to ServiceNow is permanently out of scope (#5574, D8).
	const isSupportedSystem =
		workTrackingSystemType !== null &&
		workTrackingSystemType !== "Linear" &&
		workTrackingSystemType !== "Csv" &&
		workTrackingSystemType !== "ServiceNow";

	const canSetUpWriteBack =
		licenseStatus?.canUsePremiumFeatures === true && isSupportedSystem;

	const hasAdditionalFields = additionalFields.length > 0;

	const getFieldDisplayName = (fieldId: number | null): string => {
		const field = additionalFields.find((f) => f.id === fieldId);
		return field?.displayName ?? String(fieldId ?? "");
	};

	const handleAddMapping = () => {
		const newMapping: IWriteBackMappingDefinition = {
			id: tempIdCounter,
			valueSource: WriteBackValueSource.WorkItemAgeCycleTime,
			appliesTo,
			additionalFieldDefinitionId: null,
			targetValueType: WriteBackTargetValueType.Date,
			dateFormat: null,
		};
		setTempIdCounter(tempIdCounter - 1);
		setEditingMapping(newMapping);
		setEditDialogOpen(true);
	};

	const handleEditMapping = (mapping: IWriteBackMappingDefinition) => {
		setEditingMapping(mapping);
		setEditDialogOpen(true);
	};

	const handleDeleteMapping = (
		mappingToDelete: IWriteBackMappingDefinition,
	) => {
		// The owner of the list says itself why a save failed.
		onChange(mappings.filter((m) => m.id !== mappingToDelete.id)).catch(
			() => undefined,
		);
	};

	const closeDialog = () => {
		setEditDialogOpen(false);
		setEditingMapping(null);
	};

	// The dialog keeps what was typed until the change is stored.
	const handleSaveMapping = async (
		savedMapping: IWriteBackMappingDefinition,
	) => {
		const isListed = mappings.some((m) => m.id === savedMapping.id);
		const accepted = await onChange(
			isListed
				? mappings.map((m) => (m.id === savedMapping.id ? savedMapping : m))
				: [...mappings, savedMapping],
		);
		if (accepted) {
			closeDialog();
		}
	};

	const handleCancelEdit = () => {
		closeDialog();
		onDialogCancelled?.();
	};

	const getMappingSecondary = (
		mapping: IWriteBackMappingDefinition,
	): React.ReactNode => {
		const showFormat =
			FORECAST_SOURCES.has(mapping.valueSource) &&
			mapping.targetValueType === WriteBackTargetValueType.FormattedText &&
			mapping.dateFormat;

		return (
			<>
				<span>{VALUE_SOURCE_DISPLAY_NAMES[mapping.valueSource]}</span>
				{showFormat && (
					<>
						{" · "}
						<span>Format: {mapping.dateFormat}</span>
					</>
				)}
			</>
		);
	};

	return (
		<Box>
			{refusal && !editDialogOpen && <Alert severity="error">{refusal}</Alert>}

			{!hasAdditionalFields && (
				<Alert severity="info" sx={{ mt: 1 }}>
					Define additional fields first to configure write-back.
				</Alert>
			)}

			{hasAdditionalFields && mappings.length === 0 && (
				<Typography variant="body2" color="text.secondary" sx={{ py: 1 }}>
					No write-back configured.
				</Typography>
			)}

			{hasAdditionalFields && mappings.length > 0 && (
				<List dense>
					{mappings.map((mapping) => (
						<ListItem
							key={mapping.id}
							divider
							secondaryAction={
								<Box>
									<IconButton
										edge="end"
										aria-label="edit"
										onClick={() => handleEditMapping(mapping)}
										size="small"
										disabled={busy || !canSetUpWriteBack}
									>
										<EditIcon fontSize="small" />
									</IconButton>
									<IconButton
										edge="end"
										aria-label="delete"
										onClick={() => handleDeleteMapping(mapping)}
										size="small"
										sx={{ ml: 1 }}
										disabled={busy || !isSupportedSystem}
									>
										<DeleteIcon fontSize="small" />
									</IconButton>
								</Box>
							}
						>
							<ListItemText
								primary={getFieldDisplayName(
									mapping.additionalFieldDefinitionId,
								)}
								secondary={getMappingSecondary(mapping)}
							/>
						</ListItem>
					))}
				</List>
			)}

			{hasAdditionalFields && (
				<LicenseTooltip
					canUseFeature={canSetUpWriteBack}
					defaultTooltip="Add write-back"
					premiumExtraInfo="Write-back requires a premium license."
				>
					<span>
						<Button
							startIcon={<AddIcon />}
							size="small"
							onClick={handleAddMapping}
							disabled={busy || !canSetUpWriteBack}
						>
							Add write-back
						</Button>
					</span>
				</LicenseTooltip>
			)}

			<MappingEditDialog
				open={editDialogOpen}
				mapping={editingMapping}
				appliesTo={appliesTo}
				additionalFields={additionalFields}
				busy={busy}
				refusal={refusal}
				onSave={(mapping) => {
					handleSaveMapping(mapping).catch(() => undefined);
				}}
				onCancel={handleCancelEdit}
			/>
		</Box>
	);
};

export default WriteBackMappingsEditor;
