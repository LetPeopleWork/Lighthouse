import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { flushSync } from "react-dom";
import { getWizardsForSystem } from "../components/DataRetrievalWizards";
import type { IBoardInformation } from "../models/Boards/BoardInformation";
import type { IDataRetrievalSchema } from "../models/Common/DataRetrievalSchema";
import {
	type IDataRetrievalWizard,
	isWizardUsable,
} from "../models/DataRetrievalWizard/DataRetrievalWizard";
import { partitionBoardTypes } from "../models/Mapping/mappedTypes";
import { isUpperLevel } from "../models/Units/unitAddress";
import type { WizardDtoBase } from "../models/Wizard/WizardDtoBase";
import { fillsLevel } from "../models/WorkTracking/levelReach";
import type { IWorkTrackingSystemConnection } from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../services/Api/ApiError";
import { useMappedTypesOnConnectionChange } from "./useMappedTypesOnConnectionChange";
export const STEPS = [
	"Choose Connection",
	"Load Data",
	"Configure",
	"Name & Create",
];
export const STEP_CHOOSE_CONNECTION = 0;
export const STEP_LOAD_DATA = 1;
export const STEP_CONFIGURE = 2;
export const STEP_NAME_CREATE = 3;

const offersAnyWizard = (
	wizards: IDataRetrievalWizard[],
	connection: IWorkTrackingSystemConnection,
) =>
	wizards.some((wizard) =>
		isWizardUsable(wizard, connection.authenticationMethodKey),
	);

interface UseCreateWizardOptions<TDto> {
	/** The level of the unit being created; it decides which wizards and which connections are offered. */
	level: number;
	/**
	 * The place of that level, which decides the connections offered. Null while the caller does not know it yet,
	 * and then none is offered. Left out, the level stands in for it.
	 */
	place?: number | null;
	/** What the name is until the person types one; it may change between renders as the level's words arrive. */
	defaultName: string;
	getConnections: () => Promise<IWorkTrackingSystemConnection[]>;
	getSchema: (
		connection: IWorkTrackingSystemConnection,
	) => IDataRetrievalSchema | null;
	buildDto: (base: WizardDtoBase, name: string) => TDto;
	validateSettings: (settings: TDto) => Promise<boolean>;
	saveSettings: (settings: TDto) => Promise<void>;
	/** The type names a connection maps to the level of the unit being created. */
	mappedTypesOn: (connectionId: number) => Promise<string[]>;
}

// The one definition of "Configure has everything it needs". It takes the values rather than reading
// state so the post-wizard jump can ask it about what the wizard just merged, which the state has not
// caught up with yet (#5610).
const hasEveryConfigInput = (
	base: WizardDtoBase,
	schema: IDataRetrievalSchema | null,
): boolean => {
	if (!schema) return false;
	const hasValidDataRetrieval =
		schema.isRequired === false || base.dataRetrievalValue.trim() !== "";
	const hasValidWorkItemTypes =
		schema.isWorkItemTypesRequired === false || base.workItemTypes.length > 0;
	const hasAllStates =
		base.toDoStates.length > 0 &&
		base.doingStates.length > 0 &&
		base.doneStates.length > 0;
	return hasValidDataRetrieval && hasValidWorkItemTypes && hasAllStates;
};

// A wizard fills in what it could work out and leaves the rest to whatever the user already typed. Its types
// arrive already narrowed to the ones the level lists, or as null when they could not be.
const mergedWith = (
	boardInfo: IBoardInformation,
	current: WizardDtoBase,
	mappedBoardTypes: string[] | null,
): WizardDtoBase => ({
	...current,
	dataRetrievalValue:
		boardInfo.dataRetrievalValue.trim() === ""
			? current.dataRetrievalValue
			: boardInfo.dataRetrievalValue,
	workItemTypes:
		boardInfo.workItemTypes.length > 0 && mappedBoardTypes !== null
			? mappedBoardTypes
			: current.workItemTypes,
	toDoStates:
		boardInfo.toDoStates.length > 0 ? boardInfo.toDoStates : current.toDoStates,
	doingStates:
		boardInfo.doingStates.length > 0
			? boardInfo.doingStates
			: current.doingStates,
	doneStates:
		boardInfo.doneStates.length > 0 ? boardInfo.doneStates : current.doneStates,
});

export function useCreateWizard<TDto>({
	level,
	place = level,
	defaultName,
	getConnections,
	getSchema,
	buildDto,
	validateSettings,
	saveSettings,
	mappedTypesOn,
}: UseCreateWizardOptions<TDto>) {
	const [activeStep, setActiveStep] = useState(STEP_CHOOSE_CONNECTION);
	const [loading, setLoading] = useState(true);
	const [configuredConnections, setConfiguredConnections] = useState<
		IWorkTrackingSystemConnection[]
	>([]);
	const [connectionsLoadFailed, setConnectionsLoadFailed] = useState(false);
	const connections = useMemo(
		() =>
			place === null
				? []
				: configuredConnections.filter((connection) =>
						fillsLevel(connection, place),
					),
		[configuredConnections, place],
	);
	const [selectedConnection, setSelectedConnection] =
		useState<IWorkTrackingSystemConnection | null>(null);

	const [dataRetrievalValue, setDataRetrievalValue] = useState("");
	const [workItemTypes, setWorkItemTypes] = useState<string[]>([]);
	const [notMappedWorkItemTypes, setNotMappedWorkItemTypes] = useState<
		string[]
	>([]);
	const workItemTypesRef = useRef(workItemTypes);
	workItemTypesRef.current = workItemTypes;
	const mappedTypesOnChange = useMappedTypesOnConnectionChange({
		mappedTypesOn,
		tickedTypes: () => workItemTypesRef.current,
		keepOnly: setWorkItemTypes,
	});
	const [toDoStates, setToDoStates] = useState<string[]>([]);
	const [doingStates, setDoingStates] = useState<string[]>([]);
	const [doneStates, setDoneStates] = useState<string[]>([]);
	const [typedName, setTypedName] = useState<string | null>(null);
	const name = typedName ?? defaultName;

	const [validating, setValidating] = useState(false);
	const [validationError, setValidationError] = useState<string | null>(null);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);
	const [saving, setSaving] = useState(false);

	const [availableWizards, setAvailableWizards] = useState<
		IDataRetrievalWizard[]
	>([]);
	const [activeWizard, setActiveWizard] = useState<IDataRetrievalWizard | null>(
		null,
	);

	const schema = useMemo(
		() => (selectedConnection ? getSchema(selectedConnection) : null),
		[selectedConnection, getSchema],
	);

	useEffect(() => {
		const fetchConnections = async () => {
			setLoading(true);
			setConnectionsLoadFailed(false);
			try {
				const conns = await getConnections();
				setConfiguredConnections(conns);
			} catch (error) {
				setConnectionsLoadFailed(true);
				throw error;
			} finally {
				setLoading(false);
			}
		};
		fetchConnections().catch((error) => {
			console.error("Error fetching connections:", error);
		});
	}, [getConnections]);

	const selectConnection = (connection: IWorkTrackingSystemConnection) => {
		setSelectedConnection(connection);
		setDataRetrievalValue("");
		setNotMappedWorkItemTypes([]);
		const askedForMapping = mappedTypesOnChange.changeConnection(
			connection.id,
			getSchema(connection)?.isWorkItemTypesRequired !== false,
		);
		if (!askedForMapping) {
			setWorkItemTypes([]);
		}
		setToDoStates([]);
		setDoingStates([]);
		setDoneStates([]);
		setValidationError(null);
		setValidationTechnicalDetails(null);

		const wizards = getWizardsForSystem(
			connection.workTrackingSystem,
			isUpperLevel(level) ? "portfolio" : "team",
		);
		setAvailableWizards(wizards);
		setActiveStep(
			offersAnyWizard(wizards, connection) ? STEP_LOAD_DATA : STEP_CONFIGURE,
		);
	};

	// With one connection there is nothing to choose, so the wizard picks it once, as soon as it is known.
	const pickedTheOnlyConnectionRef = useRef(false);
	useEffect(() => {
		if (pickedTheOnlyConnectionRef.current || connections.length !== 1) return;
		pickedTheOnlyConnectionRef.current = true;
		selectConnection(connections[0]);
	});

	const currentBase = useCallback(
		(): WizardDtoBase => ({
			dataRetrievalValue,
			workItemTypes,
			toDoStates,
			doingStates,
			doneStates,
			workTrackingSystemConnectionId: selectedConnection?.id ?? 0,
		}),
		[
			dataRetrievalValue,
			workItemTypes,
			toDoStates,
			doingStates,
			doneStates,
			selectedConnection,
		],
	);

	const configInputsValid = useMemo(
		() =>
			// Stryker disable next-line ConditionalExpression: schema is null exactly when there is no
			// connection, and hasEveryConfigInput already answers false for a null schema.
			selectedConnection != null && hasEveryConfigInput(currentBase(), schema),
		[selectedConnection, schema, currentBase],
	);

	const runValidation = async (): Promise<boolean> => {
		setValidating(true);
		setValidationError(null);
		setValidationTechnicalDetails(null);
		try {
			const dto = buildDto(currentBase(), name);
			const isValid = await validateSettings(dto);
			if (!isValid) {
				setValidationError(
					"Validation failed. Check your configuration and try again.",
				);
				setValidationTechnicalDetails(null);
			}
			return isValid;
		} catch (error) {
			if (error instanceof ApiError) {
				setValidationError(error.message);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			} else {
				setValidationError(
					"Validation failed. Check your configuration and try again.",
				);
				setValidationTechnicalDetails(null);
			}
			return false;
		} finally {
			setValidating(false);
		}
	};

	const mappedBoardTypes = async (
		boardTypes: string[],
	): Promise<string[] | null> => {
		const connectionId = selectedConnection?.id;
		if (boardTypes.length === 0 || connectionId == null) return null;
		try {
			const { ticked, named } = partitionBoardTypes(
				boardTypes,
				await mappedTypesOn(connectionId),
			);
			setNotMappedWorkItemTypes(named);
			return ticked;
		} catch (error) {
			console.error("Error reading the connection's mapping", error);
			return null;
		}
	};

	const handleWizardComplete = async (boardInfo: IBoardInformation) => {
		setValidating(true);
		const merged = mergedWith(
			boardInfo,
			currentBase(),
			await mappedBoardTypes(boardInfo.workItemTypes),
		);

		setDataRetrievalValue(merged.dataRetrievalValue);
		setWorkItemTypes(merged.workItemTypes);
		setToDoStates(merged.toDoStates);
		setDoingStates(merged.doingStates);
		setDoneStates(merged.doneStates);
		setActiveWizard(null);

		setValidating(true);
		setValidationError(null);
		setValidationTechnicalDetails(null);
		try {
			const isValid = await validateSettings(buildDto(merged, name));

			// #5610. The Next button on Configure is gated on the config inputs and this path was not,
			// so a wizard that could not fill everything in landed the user on Name & Create with the
			// gap intact — ValidateTeamSettings does not look at state mappings, so it says valid.
			const complete = hasEveryConfigInput(merged, schema);
			setActiveStep(isValid && complete ? STEP_NAME_CREATE : STEP_CONFIGURE);
		} catch (error) {
			if (error instanceof ApiError) {
				setValidationError(error.message);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			}
			setActiveStep(STEP_CONFIGURE);
		} finally {
			setValidating(false);
		}
	};

	const handleNext = async () => {
		if (activeStep === STEP_CONFIGURE) {
			const isValid = await runValidation();
			if (isValid) setActiveStep(STEP_NAME_CREATE);
		}
	};

	const handleBack = () => {
		setValidationError(null);
		if (
			activeStep === STEP_CONFIGURE &&
			!(
				selectedConnection &&
				offersAnyWizard(availableWizards, selectedConnection)
			)
		) {
			setActiveStep(STEP_CHOOSE_CONNECTION);
		} else {
			setActiveStep((prev) => prev - 1);
		}
	};

	const handleCreate = async () => {
		const dto = buildDto(currentBase(), name);
		flushSync(() => setSaving(true));
		setValidationError(null);
		setValidationTechnicalDetails(null);
		try {
			await saveSettings(dto);
		} catch (error) {
			if (!(error instanceof ApiError)) throw error;
			setValidationError(error.message);
			setValidationTechnicalDetails(error.technicalDetails ?? null);
		} finally {
			setSaving(false);
		}
	};

	const showDataRetrievalField = schema != null && schema.inputKind !== "none";

	const getDataRetrievalLabel = () => {
		if (schema?.displayLabel) return schema.displayLabel;
		return (
			selectedConnection?.workTrackingSystemGetDataRetrievalDisplayName() ??
			"Query"
		);
	};

	return {
		// state
		activeStep,
		loading: loading || place === null,
		connections,
		configuredConnections,
		connectionsLoadFailed,
		selectedConnection,
		dataRetrievalValue,
		setDataRetrievalValue,
		workItemTypes,
		setWorkItemTypes,
		droppedWorkItemTypes: mappedTypesOnChange.droppedTypes,
		notMappedWorkItemTypes,
		toDoStates,
		setToDoStates,
		doingStates,
		setDoingStates,
		doneStates,
		setDoneStates,
		name,
		setName: setTypedName,
		validating,
		validationError,
		validationTechnicalDetails,
		saving,
		availableWizards,
		activeWizard,
		setActiveWizard,
		schema,
		configInputsValid,
		showDataRetrievalField,
		// actions
		selectConnection,
		handleWizardComplete,
		handleWizardCancel: () => setActiveWizard(null),
		handleNext,
		handleBack,
		handleCreate,
		getDataRetrievalLabel,
		setActiveStep,
	};
}
