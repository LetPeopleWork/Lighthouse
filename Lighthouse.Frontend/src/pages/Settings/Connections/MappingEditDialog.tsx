import {
	Alert,
	Autocomplete,
	Button,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	FormControl,
	InputLabel,
	MenuItem,
	Select,
	type SelectChangeEvent,
	TextField,
} from "@mui/material";
import type React from "react";
import { useEffect, useMemo, useState } from "react";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import {
	DATE_FORMAT_PRESETS,
	FORECAST_SOURCES,
	type IWriteBackMappingDefinition,
	PORTFOLIO_ONLY_SOURCES,
	TEAM_ONLY_SOURCES,
	VALUE_SOURCE_DISPLAY_NAMES,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";

interface MappingEditDialogProps {
	open: boolean;
	mapping: IWriteBackMappingDefinition | null;
	appliesTo: WriteBackAppliesTo;
	additionalFields: IAdditionalFieldDefinition[];
	busy: boolean;
	refusal?: string;
	onSave: (mapping: IWriteBackMappingDefinition) => void;
	onCancel: () => void;
}

/** The fields of one write-back mapping, for the Teams or the Portfolios its block belongs to. */
const MappingEditDialog: React.FC<MappingEditDialogProps> = ({
	open,
	mapping,
	appliesTo,
	additionalFields,
	busy,
	refusal,
	onSave,
	onCancel,
}) => {
	const [additionalFieldDefinitionId, setAdditionalFieldDefinitionId] =
		useState<number | null>(null);
	const [valueSource, setValueSource] = useState<WriteBackValueSource>(
		WriteBackValueSource.WorkItemAgeCycleTime,
	);
	const [targetValueType, setTargetValueType] =
		useState<WriteBackTargetValueType>(WriteBackTargetValueType.Date);
	const [dateFormat, setDateFormat] = useState<string>("");

	useEffect(() => {
		if (mapping) {
			setAdditionalFieldDefinitionId(mapping.additionalFieldDefinitionId);
			setValueSource(mapping.valueSource);
			setTargetValueType(mapping.targetValueType);
			setDateFormat(mapping.dateFormat ?? "");
		} else {
			setAdditionalFieldDefinitionId(null);
			setValueSource(WriteBackValueSource.WorkItemAgeCycleTime);
			setTargetValueType(WriteBackTargetValueType.Date);
			setDateFormat("");
		}
	}, [mapping]);

	const isForecastSource = FORECAST_SOURCES.has(valueSource);
	const showValueType = isForecastSource;
	const showDateFormat =
		isForecastSource &&
		targetValueType === WriteBackTargetValueType.FormattedText;

	const availableValueSources = useMemo(() => {
		return Object.values(WriteBackValueSource)
			.filter((v): v is WriteBackValueSource => typeof v === "number")
			.filter((source) =>
				appliesTo === WriteBackAppliesTo.Portfolio
					? !TEAM_ONLY_SOURCES.has(source)
					: !PORTFOLIO_ONLY_SOURCES.has(source),
			);
	}, [appliesTo]);

	const handleValueSourceChange = (event: SelectChangeEvent<number>) => {
		const newSource = event.target.value as WriteBackValueSource;
		setValueSource(newSource);

		if (!FORECAST_SOURCES.has(newSource)) {
			setTargetValueType(WriteBackTargetValueType.Date);
			setDateFormat("");
		}
	};

	const handleValueTypeChange = (event: SelectChangeEvent<number>) => {
		const newType = event.target.value as WriteBackTargetValueType;
		setTargetValueType(newType);

		if (newType === WriteBackTargetValueType.Date) {
			setDateFormat("");
		}
	};

	const isValid =
		additionalFieldDefinitionId !== null &&
		(!showDateFormat || dateFormat.trim() !== "");

	const handleSave = () => {
		if (mapping) {
			onSave({
				...mapping,
				additionalFieldDefinitionId,
				valueSource,
				appliesTo,
				targetValueType,
				dateFormat: showDateFormat ? dateFormat.trim() : null,
			});
		}
	};

	return (
		<Dialog open={open} onClose={onCancel} maxWidth="sm" fullWidth>
			<DialogTitle>
				{mapping && mapping.id > 0 ? "Edit Sync Mapping" : "Add Sync Mapping"}
			</DialogTitle>
			<DialogContent>
				{refusal && <Alert severity="error">{refusal}</Alert>}
				<FormControl fullWidth margin="normal">
					<InputLabel id="target-field-label">Target Field</InputLabel>
					<Select
						labelId="target-field-label"
						label="Target Field"
						value={additionalFieldDefinitionId ?? ""}
						onChange={(e) => setAdditionalFieldDefinitionId(e.target.value)}
					>
						{additionalFields.map((field) => (
							<MenuItem key={field.id} value={field.id}>
								{field.displayName}
							</MenuItem>
						))}
					</Select>
				</FormControl>

				<FormControl fullWidth margin="normal">
					<InputLabel id="value-source-label">Sync Value</InputLabel>
					<Select
						labelId="value-source-label"
						label="Sync Value"
						value={valueSource}
						onChange={handleValueSourceChange}
					>
						{availableValueSources.map((source) => (
							<MenuItem key={source} value={source}>
								{VALUE_SOURCE_DISPLAY_NAMES[source]}
							</MenuItem>
						))}
					</Select>
				</FormControl>

				{showValueType && (
					<FormControl fullWidth margin="normal">
						<InputLabel id="value-type-label">Value Type</InputLabel>
						<Select
							labelId="value-type-label"
							label="Value Type"
							value={targetValueType}
							onChange={handleValueTypeChange}
						>
							<MenuItem value={WriteBackTargetValueType.Date}>Date</MenuItem>
							<MenuItem value={WriteBackTargetValueType.FormattedText}>
								Text
							</MenuItem>
						</Select>
					</FormControl>
				)}

				{showDateFormat && (
					<Autocomplete
						freeSolo
						options={[...DATE_FORMAT_PRESETS]}
						value={dateFormat}
						onInputChange={(_event, newValue) => setDateFormat(newValue)}
						renderInput={(params) => (
							<TextField
								{...params}
								label="Date Format"
								margin="normal"
								fullWidth
								helperText="Select a preset or enter a custom date format"
							/>
						)}
					/>
				)}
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

export default MappingEditDialog;
