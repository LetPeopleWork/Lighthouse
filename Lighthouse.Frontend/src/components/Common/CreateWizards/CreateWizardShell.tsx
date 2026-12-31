import { Box, Button, TextField, Typography } from "@mui/material";
import type React from "react";
import {
	STEP_CHOOSE_CONNECTION,
	STEP_CONFIGURE,
	STEP_LOAD_DATA,
	STEP_NAME_CREATE,
	STEPS,
} from "../../../hooks/useCreateWizard";
import type { LicenseCheckStatus } from "../../../hooks/useLicenseRestrictions";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import type { IDataRetrievalWizard } from "../../../models/DataRetrievalWizard/DataRetrievalWizard";
import { CONNECTIONS_NOT_LOADED_MESSAGE } from "../../../models/WorkTracking/levelReach";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import QueryTextField from "../BaseSettings/QueryTextField";
import StatesList from "../StatesList/StatesList";
import WizardPickerButton from "../WizardPickerButton/WizardPickerButton";
import WorkItemTypesComponent from "../WorkItemTypes/WorkItemTypesComponent";
import ConnectionChoiceStep from "./ConnectionChoiceStep";
import WizardStepperFrame from "./WizardStepperFrame";

const errorShown = <TError,>(
	settingsError: TError | null,
	connectionsFailed: boolean | undefined,
) =>
	settingsError ??
	(connectionsFailed ? { message: CONNECTIONS_NOT_LOADED_MESSAGE } : null);

// An empty list says nothing until the connections have arrived, and nothing when they could not.
const emptyListText = (
	loading: boolean,
	failed: boolean | undefined,
	text: string | undefined,
): string | undefined => (loading || failed ? undefined : text);

const loadWithAWizard = (unitWord: string | undefined): string => {
	const data = unitWord ? `${unitWord} data` : "data";
	return `Use a wizard to quickly load your ${data}, or configure manually:`;
};

const showsSettingsError = (step: number) =>
	step === STEP_CONFIGURE || step === STEP_NAME_CREATE;

export interface CreateWizardShellProps {
	activeStep: number;
	loading: boolean;
	connections: IWorkTrackingSystemConnection[];
	onSelectConnection: (c: IWorkTrackingSystemConnection) => void;
	/** The connection list could not be read, so an empty list does not mean none can be used. */
	connectionsLoadFailed?: boolean;
	/** What to say when no configured connection can fill the level; leave out where every connection can. */
	noConnectionCanFillText?: string;
	/** The lower-case word of the unit being created, used in the step sentences. */
	/** None where the level's word is not read. */
	unitWord: string | undefined;
	// load data step
	availableWizards: IDataRetrievalWizard[];
	activeWizard: IDataRetrievalWizard | null;
	onSetActiveWizard: (w: IDataRetrievalWizard | null) => void;
	onWizardComplete: (info: IBoardInformation) => void;
	onWizardCancel: () => void;
	onSetActiveStep: (step: number) => void;
	selectedConnectionId: number | null;
	// configure step
	showDataRetrievalField: boolean;
	dataRetrievalLabel: string;
	dataRetrievalPlaceholder?: string;
	dataRetrievalHelpText?: string;
	dataRetrievalValue: string;
	onDataRetrievalChange: (v: string) => void;
	showWorkItemTypes: boolean;
	workItemTypes: string[];
	onAddWorkItemType: (t: string) => void;
	onRemoveWorkItemType: (t: string) => void;
	/** The level of the unit the wizard creates. */
	level: number;
	trackerKind?: WorkTrackingSystemType;
	/** Ticked types a connection change unticked because the new connection does not map them. */
	droppedWorkItemTypes?: readonly string[];
	/** Board types Load from board left unticked because the connection does not map them. */
	notMappedWorkItemTypes?: readonly string[];
	toDoStates: string[];
	doingStates: string[];
	doneStates: string[];
	onAddToDoState: (s: string) => void;
	onRemoveToDoState: (s: string) => void;
	onReorderToDoStates: (s: string[]) => void;
	onAddDoingState: (s: string) => void;
	onRemoveDoingState: (s: string) => void;
	onReorderDoingStates: (s: string[]) => void;
	onAddDoneState: (s: string) => void;
	onRemoveDoneState: (s: string) => void;
	onReorderDoneStates: (s: string[]) => void;
	validationError: string | null;
	validationTechnicalDetails?: string | null;
	configInputsValid: boolean;
	validating: boolean;
	// name & create step
	nameLabel: string;
	name: string;
	onNameChange: (v: string) => void;
	saving: boolean;
	// nav
	onCancel: () => void;
	onBack: () => void;
	onNext: () => void;
	onCreate: () => void;
	/** What the license check allows for the thing being created; leave out when creating it is not limited. */
	createLicenseGate?: {
		status: LicenseCheckStatus;
		allowed: boolean;
		premiumExtraInfo?: string;
	};
}

const CreateWizardShell: React.FC<CreateWizardShellProps> = ({
	activeStep,
	loading,
	connections,
	onSelectConnection,
	connectionsLoadFailed,
	noConnectionCanFillText,
	unitWord,
	availableWizards,
	activeWizard,
	onSetActiveWizard,
	onWizardComplete,
	onWizardCancel,
	onSetActiveStep,
	selectedConnectionId,
	showDataRetrievalField,
	dataRetrievalLabel,
	dataRetrievalPlaceholder,
	dataRetrievalHelpText,
	dataRetrievalValue,
	onDataRetrievalChange,
	showWorkItemTypes,
	workItemTypes,
	onAddWorkItemType,
	onRemoveWorkItemType,
	level,
	trackerKind,
	droppedWorkItemTypes,
	notMappedWorkItemTypes,
	toDoStates,
	doingStates,
	doneStates,
	onAddToDoState,
	onRemoveToDoState,
	onReorderToDoStates,
	onAddDoingState,
	onRemoveDoingState,
	onReorderDoingStates,
	onAddDoneState,
	onRemoveDoneState,
	onReorderDoneStates,
	validationError,
	validationTechnicalDetails,
	configInputsValid,
	validating,
	nameLabel,
	name,
	onNameChange,
	saving,
	onCancel,
	onBack,
	onNext,
	onCreate,
	createLicenseGate,
}) => {
	const renderWizardButtons = () =>
		availableWizards.map((wizard) => (
			<WizardPickerButton
				key={wizard.id}
				wizard={wizard}
				authenticationMethodKey={
					connections.find((c) => c.id === selectedConnectionId)
						?.authenticationMethodKey
				}
				variant="contained"
				onClick={() => onSetActiveWizard(wizard)}
				sx={{ mr: 1 }}
			/>
		));

	const renderActiveWizardDialog = () =>
		activeWizard &&
		selectedConnectionId != null && (
			<activeWizard.component
				noun={activeWizard.noun}
				usesItemTypes={showWorkItemTypes}
				open={true}
				workTrackingSystemConnectionId={selectedConnectionId}
				onComplete={onWizardComplete}
				onCancel={onWizardCancel}
			/>
		);

	const configureError =
		showsSettingsError(activeStep) && validationError
			? { message: validationError, details: validationTechnicalDetails }
			: null;

	return (
		<WizardStepperFrame
			steps={STEPS}
			activeStep={activeStep}
			busy={loading}
			onCancel={onCancel}
			onBack={activeStep > STEP_CHOOSE_CONNECTION ? onBack : undefined}
			next={
				activeStep === STEP_CONFIGURE
					? {
							label: "Next",
							onClick: onNext,
							disabled: !configInputsValid || validating,
						}
					: undefined
			}
			primaryAction={
				activeStep === STEP_NAME_CREATE
					? {
							label: "Create",
							onClick: onCreate,
							disabled:
								name.trim() === "" ||
								saving ||
								(createLicenseGate !== undefined && !createLicenseGate.allowed),
							licenseGate: createLicenseGate,
						}
					: undefined
			}
			error={errorShown(configureError, connectionsLoadFailed)}
		>
			{activeStep === STEP_CHOOSE_CONNECTION && (
				<ConnectionChoiceStep
					connections={connections}
					unitWord={unitWord}
					noConnectionCanFillText={emptyListText(
						loading,
						connectionsLoadFailed,
						noConnectionCanFillText,
					)}
					onSelectConnection={onSelectConnection}
				/>
			)}

			{activeStep === STEP_LOAD_DATA && (
				<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
					<Typography variant="body1">{loadWithAWizard(unitWord)}</Typography>
					<Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
						{renderWizardButtons()}
					</Box>
					<Button
						variant="outlined"
						onClick={() => onSetActiveStep(STEP_CONFIGURE)}
						sx={{ alignSelf: "flex-start" }}
					>
						Configure Manually
					</Button>
					{renderActiveWizardDialog()}
				</Box>
			)}

			{activeStep === STEP_CONFIGURE && (
				<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
					{availableWizards.length > 0 && (
						<Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", mt: 1 }}>
							{renderWizardButtons()}
						</Box>
					)}
					{showDataRetrievalField && (
						<QueryTextField
							label={dataRetrievalLabel}
							placeholder={dataRetrievalPlaceholder}
							helperText={dataRetrievalHelpText}
							fullWidth
							value={dataRetrievalValue}
							onChange={(e) => onDataRetrievalChange(e.target.value)}
						/>
					)}
					<WorkItemTypesComponent
						workItemTypes={workItemTypes}
						onAddWorkItemType={onAddWorkItemType}
						onRemoveWorkItemType={onRemoveWorkItemType}
						level={level}
						connectionId={selectedConnectionId ?? undefined}
						usesItemTypes={showWorkItemTypes}
						trackerKind={trackerKind}
						droppedTypes={droppedWorkItemTypes}
						notMappedTypes={notMappedWorkItemTypes}
					/>
					<StatesList
						toDoStates={toDoStates}
						onAddToDoState={onAddToDoState}
						onRemoveToDoState={onRemoveToDoState}
						onReorderToDoStates={onReorderToDoStates}
						doingStates={doingStates}
						onAddDoingState={onAddDoingState}
						onRemoveDoingState={onRemoveDoingState}
						onReorderDoingStates={onReorderDoingStates}
						doneStates={doneStates}
						onAddDoneState={onAddDoneState}
						onRemoveDoneState={onRemoveDoneState}
						onReorderDoneStates={onReorderDoneStates}
						level={level}
					/>
					{renderActiveWizardDialog()}
				</Box>
			)}

			{activeStep === STEP_NAME_CREATE && (
				<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
					<TextField
						label={nameLabel}
						fullWidth
						value={name}
						onChange={(e) => onNameChange(e.target.value)}
					/>
				</Box>
			)}
		</WizardStepperFrame>
	);
};

export default CreateWizardShell;
