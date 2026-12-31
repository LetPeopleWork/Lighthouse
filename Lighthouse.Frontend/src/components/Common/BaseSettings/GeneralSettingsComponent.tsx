import {
	FormControl,
	InputLabel,
	MenuItem,
	Select,
	type SelectChangeEvent,
	TextField,
	Typography,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import { useEffect, useState } from "react";
import { useMappedTypesLoader } from "../../../hooks/useConnectionMapping";
import { useRbac } from "../../../hooks/useRbac";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import type { IBaseSettings } from "../../../models/Common/BaseSettings";
import type {
	IDataRetrievalWizard,
	SettingsContext,
} from "../../../models/DataRetrievalWizard/DataRetrievalWizard";
import {
	notMappedSentence,
	partitionBoardTypes,
} from "../../../models/Mapping/mappedTypes";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { isUpperLevel } from "../../../models/Units/unitAddress";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { useTerminology } from "../../../services/TerminologyContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import { getWizardsForSystem } from "../../DataRetrievalWizards";
import InputGroup from "../InputGroup/InputGroup";
import WizardPickerButton from "../WizardPickerButton/WizardPickerButton";
import QueryTextField from "./QueryTextField";

interface GeneralSettingsComponentProps<T extends IBaseSettings> {
	settings: T | null;
	onSettingsChange: <K extends keyof T>(key: K, value: T[K]) => void;
	title?: string;
	workTrackingSystems?: IWorkTrackingSystemConnection[];
	selectedWorkTrackingSystem?: IWorkTrackingSystemConnection | null;
	onWorkTrackingSystemChange?: (event: SelectChangeEvent<string>) => void;
	showWorkTrackingSystemSelection?: boolean;
	/** The level of the unit the form edits. */
	level: number;
}

const GeneralSettingsComponent = <T extends IBaseSettings>({
	settings,
	onSettingsChange,
	title = "General Configuration",
	workTrackingSystems = [],
	selectedWorkTrackingSystem = null,
	onWorkTrackingSystemChange = () => {},
	showWorkTrackingSystemSelection = false,
	level,
}: GeneralSettingsComponentProps<T>) => {
	const [activeWizard, setActiveWizard] = useState<IDataRetrievalWizard | null>(
		null,
	);
	const { getTerm } = useTerminology();
	const { isSystemAdmin } = useRbac();
	const mappedTypesOn = useMappedTypesLoader(level);
	const settingsContext: SettingsContext = isUpperLevel(level)
		? "portfolio"
		: "team";
	const [notMappedTypes, setNotMappedTypes] = useState<string[]>([]);
	const workTrackingSystemTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);

	// Every wizard reads through /wizards/*, which only a system administrator may call, so
	// offering the button to anyone else only buys them a 403.
	const availableWizards =
		selectedWorkTrackingSystem && isSystemAdmin
			? getWizardsForSystem(
					selectedWorkTrackingSystem.workTrackingSystem,
					settingsContext,
				)
			: [];

	// Load from board replaces the ticks with the board types the level lists; the others are named, never ticked.
	// When the mapping cannot be read the ticks stay as they are and the types field says it could not load.
	const tickTheMappedBoardTypes = async (
		boardTypes: string[],
		connectionId: number,
	) => {
		try {
			const { ticked, named } = partitionBoardTypes(
				boardTypes,
				await mappedTypesOn(connectionId),
			);
			onSettingsChange("workItemTypes" as keyof T, ticked as T[keyof T]);
			setNotMappedTypes(named);
		} catch (error) {
			console.error("Error reading the connection's mapping", error);
		}
	};

	const handleWizardComplete = (boardInfo: IBoardInformation) => {
		// Only update fields that have non-empty values to preserve existing data
		if (boardInfo.dataRetrievalValue.trim() !== "") {
			onSettingsChange(
				"dataRetrievalValue" as keyof T,
				boardInfo.dataRetrievalValue as T[keyof T],
			);
		}

		if (
			boardInfo.workItemTypes.length > 0 &&
			selectedWorkTrackingSystem?.id != null
		) {
			fireAndForget(
				tickTheMappedBoardTypes(
					boardInfo.workItemTypes,
					selectedWorkTrackingSystem.id,
				),
			);
		}

		if (boardInfo.toDoStates.length > 0) {
			onSettingsChange(
				"toDoStates" as keyof T,
				boardInfo.toDoStates as T[keyof T],
			);
		}

		if (boardInfo.doingStates.length > 0) {
			onSettingsChange(
				"doingStates" as keyof T,
				boardInfo.doingStates as T[keyof T],
			);
		}

		if (boardInfo.doneStates.length > 0) {
			onSettingsChange(
				"doneStates" as keyof T,
				boardInfo.doneStates as T[keyof T],
			);
		}

		setActiveWizard(null);
	};

	const handleWizardCancel = () => {
		setActiveWizard(null);
	};

	const handleWorkTrackingSystemChange = (event: SelectChangeEvent<string>) => {
		onWorkTrackingSystemChange(event);
	};

	const schema = settings?.dataRetrievalSchema;

	const getDataRetrievalDisplayName = (
		selectedWorkTrackingSystem: IWorkTrackingSystemConnection | null,
	) => {
		if (schema?.displayLabel) {
			return schema.displayLabel;
		}

		if (selectedWorkTrackingSystem === null) {
			return "Query";
		}

		return selectedWorkTrackingSystem.workTrackingSystemGetDataRetrievalDisplayName();
	};

	const showDataRetrievalField =
		selectedWorkTrackingSystem != null && schema?.inputKind !== "none";

	const isDataRetrievalReadOnly = schema?.inputKind !== "freetext";

	const committedQuery = settings?.dataRetrievalValue ?? "";
	const [queryDraft, setQueryDraft] = useState(committedQuery);

	// A value arriving from outside (wizard, reload) replaces what was being typed.
	useEffect(() => {
		setQueryDraft(committedQuery);
	}, [committedQuery]);

	const commitQuery = () => {
		if (isDataRetrievalReadOnly || queryDraft === committedQuery) {
			return;
		}
		onSettingsChange("dataRetrievalValue" as keyof T, queryDraft as T[keyof T]);
	};

	return (
		<InputGroup title={title}>
			<Grid size={{ xs: 12 }}>
				<TextField
					label="Name"
					fullWidth
					margin="normal"
					value={settings?.name ?? ""}
					onChange={(e) =>
						onSettingsChange("name" as keyof T, e.target.value as T[keyof T])
					}
				/>
			</Grid>
			{showWorkTrackingSystemSelection && workTrackingSystems.length > 1 && (
				<Grid size={{ xs: 12 }}>
					<FormControl fullWidth margin="normal">
						<InputLabel id="general-work-tracking-system-label">{`Select ${workTrackingSystemTerm}`}</InputLabel>
						<Select
							labelId="general-work-tracking-system-label"
							value={selectedWorkTrackingSystem?.name ?? ""}
							onChange={handleWorkTrackingSystemChange}
							label={`Select ${workTrackingSystemTerm}`}
						>
							{workTrackingSystems.map((system) => (
								<MenuItem key={system.id} value={system.name}>
									{system.name}
								</MenuItem>
							))}
						</Select>
					</FormControl>
				</Grid>
			)}

			{showDataRetrievalField && (
				<Grid size={{ xs: 12 }}>
					<QueryTextField
						label={getDataRetrievalDisplayName(selectedWorkTrackingSystem)}
						fullWidth
						margin="normal"
						placeholder={schema?.placeholder ?? undefined}
						helperText={schema?.helpText ?? undefined}
						value={queryDraft}
						onChange={(e) => setQueryDraft(e.target.value)}
						onBlur={commitQuery}
						readOnly={isDataRetrievalReadOnly}
					/>
				</Grid>
			)}

			{/* Render wizard buttons for the selected work tracking system */}
			{availableWizards.length > 0 && (
				<Grid size={{ xs: 12 }}>
					{availableWizards.map((wizard) => (
						<WizardPickerButton
							key={wizard.id}
							wizard={wizard}
							authenticationMethodKey={
								selectedWorkTrackingSystem?.authenticationMethodKey
							}
							variant="outlined"
							onClick={() => setActiveWizard(wizard)}
							sx={{ mr: 1, mt: 1 }}
						/>
					))}
				</Grid>
			)}
			{notMappedTypes.map((type) => (
				<Grid key={type} size={{ xs: 12 }}>
					<Typography variant="body2" color="warning">
						{notMappedSentence(type)}
					</Typography>
				</Grid>
			))}
			{/* Render the active wizard dialog */}
			{activeWizard && selectedWorkTrackingSystem?.id != null && (
				<activeWizard.component
					noun={activeWizard.noun}
					usesItemTypes={schema?.isWorkItemTypesRequired !== false}
					open={true}
					workTrackingSystemConnectionId={selectedWorkTrackingSystem.id}
					onComplete={handleWizardComplete}
					onCancel={handleWizardCancel}
				/>
			)}
		</InputGroup>
	);
};
export default GeneralSettingsComponent;
