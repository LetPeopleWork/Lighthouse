import { useCallback, useEffect, useRef, useState } from "react";
import { keepMappedTypes } from "../components/Common/WorkItemTypes/mappedTypes";
import type { IStateMapping } from "../models/Common/StateMapping";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../services/Api/ApiError";
import { fireAndForget } from "../utils/fireAndForget";
import { withoutIncompleteMappings } from "../utils/stateMappingValidation";

export interface ModifySettingsBase {
	name: string;
	concurrencyToken?: string;
	workTrackingSystemConnectionId: number;
	dataRetrievalValue?: string;
	dataRetrievalSchema?: {
		isRequired?: boolean;
		isWorkItemTypesRequired?: boolean;
	} | null;
	workItemTypes: string[];
	toDoStates: string[];
	doingStates: string[];
	doneStates: string[];
	stateMappings: unknown[];
	workTrackingSystem?: WorkTrackingSystemType;
	parentSources?: readonly unknown[] | null;
	parentOverrideAdditionalFieldDefinitionId?: number | null;
}

export type SaveState = "idle" | "saving" | "saved" | "error" | "conflict";

export interface AutoSaveOptions {
	enabled: boolean;
	canSave: boolean;
	debounceMs?: number;
	refreshOnSave?: boolean;
}

interface UseModifySettingsOptions<TSettings extends ModifySettingsBase> {
	getWorkTrackingSystems: () => Promise<IWorkTrackingSystemConnection[]>;
	getSettings: () => Promise<TSettings>;
	saveSettings: (settings: TSettings) => Promise<TSettings | undefined>;
	validateSettings: (settings: TSettings) => Promise<boolean>;
	modifyDefaultSettings: boolean;
	// Returns one human-readable reason per field blocking the save; empty means valid.
	// `stored` is the settings as last loaded or saved, for rules that only judge what this edit changes.
	validateForm: (
		settings: TSettings,
		selectedSystem: IWorkTrackingSystemConnection | null,
		modifyDefaultSettings: boolean,
		stored: TSettings | null,
	) => string[];
	getSchemaForSystem: (
		connection: IWorkTrackingSystemConnection,
	) => TSettings["dataRetrievalSchema"];
	additionalFetch?: () => Promise<void>;
	initialFetch?: () => Promise<void>;
	autoSave?: AutoSaveOptions;
	/** Whether the page edits the parent sources as a list on this tracker, rather than as the old single field. */
	readsParentSources?: (tracker: WorkTrackingSystemType) => boolean;
	/**
	 * The type names a connection maps to the unit's level, which a connection change keeps from the ticked types.
	 * Without it a connection change leaves the ticks as they are.
	 */
	mappedTypesOn?: (connectionId: number) => Promise<string[]>;
}

export const DEBOUNCE_MS = 300;

const CONCURRENCY_CONFLICT_STATUS = 409;

function isConcurrencyConflict(error: unknown): boolean {
	return (
		error instanceof ApiError && error.code === CONCURRENCY_CONFLICT_STATUS
	);
}

export const NULLABLE_FIELDS: ReadonlySet<string> = new Set([
	"sizeEstimateAdditionalFieldDefinitionId",
	"featureOwnerAdditionalFieldDefinitionId",
	"parentOverrideAdditionalFieldDefinitionId",
	"dependencyOverrideAdditionalFieldDefinitionId",
	"estimationAdditionalFieldDefinitionId",
	"estimationUnit",
	"owningTeam",
	"forecastFilterRuleSetJson",
	"blockedRuleSetJson",
	"processBehaviourChartBaselineStartDate",
	"processBehaviourChartBaselineEndDate",
]);

function withToken<T extends ModifySettingsBase>(
	payload: T,
	token: string | undefined,
): T {
	if (token === undefined) return payload;
	return { ...payload, concurrencyToken: token };
}

// The editor keeps a freshly added mapping in the settings while it is being filled in;
// the server rejects the whole save if that row goes along.
function withoutDraftMappings<T extends ModifySettingsBase>(settings: T): T {
	return {
		...settings,
		stateMappings: withoutIncompleteMappings(
			settings.stateMappings as IStateMapping[],
		),
	};
}

// A save names the parents one way only, the way the page edits them. The other value is the one read when the
// page opened, and after the first save it is stale: the server would take it as the newer word and undo the edit.
function withOneParentSetting<T extends ModifySettingsBase>(
	settings: T,
	editsTheList: boolean,
): T {
	const {
		parentSources,
		parentOverrideAdditionalFieldDefinitionId,
		...theOtherSettings
	} = settings;
	return (
		editsTheList
			? { ...theOtherSettings, parentSources }
			: { ...theOtherSettings, parentOverrideAdditionalFieldDefinitionId }
	) as T;
}

/** The settings as a save sends them; a chosen connection tells the tracker before the settings do. */
function formToSave<T extends ModifySettingsBase>(
	settings: T,
	chosenTracker: WorkTrackingSystemType | undefined,
	readsParentSources: UseModifySettingsOptions<T>["readsParentSources"],
): T {
	const tracker = chosenTracker ?? settings.workTrackingSystem;
	return withOneParentSetting(
		withoutDraftMappings(settings),
		!!tracker && !!readsParentSources?.(tracker),
	);
}

// What autosave compares: the payload as it would be saved, minus the token, which changes on every save.
function savedForm(payload: ModifySettingsBase): string {
	return JSON.stringify({ ...payload, concurrencyToken: undefined });
}

function updateListField<T extends ModifySettingsBase>(
	prev: T | null,
	key: keyof T,
	action: "add" | "remove" | "reorder",
	payload: string | string[],
): T | null {
	if (!prev) return prev;

	const currentList = (prev[key] as string[]) || [];

	switch (action) {
		case "add":
			return { ...prev, [key]: [...currentList, (payload as string).trim()] };
		case "remove":
			return { ...prev, [key]: currentList.filter((v) => v !== payload) };
		case "reorder":
			return { ...prev, [key]: payload as string[] };
		default:
			return prev;
	}
}

// The only three inputs connector validation actually reads.
function connectorFingerprint(payload: ModifySettingsBase): string {
	return JSON.stringify({
		workTrackingSystemConnectionId: payload.workTrackingSystemConnectionId,
		dataRetrievalValue: payload.dataRetrievalValue,
		workItemTypes: payload.workItemTypes,
	});
}

const POST_SAVE_VALIDATION_FAILED =
	"Your settings were saved, but they did not validate against the work tracking system. Lighthouse may not find any work items with this configuration.";

export function useModifySettings<TSettings extends ModifySettingsBase>({
	getWorkTrackingSystems,
	getSettings,
	saveSettings,
	validateSettings,
	modifyDefaultSettings,
	validateForm,
	getSchemaForSystem,
	additionalFetch,
	initialFetch,
	autoSave,
	readsParentSources,
	mappedTypesOn,
}: UseModifySettingsOptions<TSettings>) {
	const [saveState, setSaveState] = useState<SaveState>("idle");
	const [refreshFailed, setRefreshFailed] = useState(false);
	const [loading, setLoading] = useState(false);
	const [loadFailed, setLoadFailed] = useState(false);
	const lastSavePayloadRef = useRef<TSettings | null>(null);
	const requestSeqRef = useRef(0);
	const hasInteractedRef = useRef(false);
	const hasConflictRef = useRef(false);
	const isSavingRef = useRef(false);
	const pendingPayloadRef = useRef<TSettings | null>(null);
	const lastValidatedFingerprintRef = useRef<string | null>(null);
	const persistedFormRef = useRef<string | null>(null);
	const [storedSettings, setStoredSettings] = useState<TSettings | null>(null);
	const [settings, setSettings] = useState<TSettings | null>(null);
	const [workTrackingSystems, setWorkTrackingSystems] = useState<
		IWorkTrackingSystemConnection[]
	>([]);
	const [selectedWorkTrackingSystem, setSelectedWorkTrackingSystem] =
		useState<IWorkTrackingSystemConnection | null>(null);
	const [validationError, setValidationError] = useState<string | null>(null);
	const [droppedWorkItemTypes, setDroppedWorkItemTypes] = useState<string[]>(
		[],
	);
	const settingsRef = useRef<TSettings | null>(null);
	settingsRef.current = settings;
	const selectedConnectionIdRef = useRef<number | null | undefined>(undefined);
	// A save while the new connection's mapping loads would carry the old ticks onto a connection that may not map them.
	const [awaitingMapping, setAwaitingMapping] = useState(false);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);

	const getSettingsRef = useRef(getSettings);
	const getWorkTrackingSystemsRef = useRef(getWorkTrackingSystems);
	const additionalFetchRef = useRef(additionalFetch);
	const initialFetchRef = useRef(initialFetch);
	const saveSettingsRef = useRef(saveSettings);
	const validateSettingsRef = useRef(validateSettings);
	const readsParentSourcesRef = useRef(readsParentSources);
	const tokenRef = useRef<string | undefined>(undefined);
	getSettingsRef.current = getSettings;
	getWorkTrackingSystemsRef.current = getWorkTrackingSystems;
	additionalFetchRef.current = additionalFetch;
	initialFetchRef.current = initialFetch;
	saveSettingsRef.current = saveSettings;
	validateSettingsRef.current = validateSettings;
	readsParentSourcesRef.current = readsParentSources;
	tokenRef.current = settings?.concurrencyToken;

	const formInvalidReasons = settings
		? validateForm(
				settings,
				selectedWorkTrackingSystem,
				modifyDefaultSettings,
				storedSettings,
			)
		: [];
	const formValid = settings !== null && formInvalidReasons.length === 0;

	const autoSaveEnabled = autoSave?.enabled ?? false;
	const autoSaveCanSave = autoSave?.canSave ?? false;
	const autoSaveDebounceMs = autoSave?.debounceMs ?? DEBOUNCE_MS;
	const autoRefreshOnSave = autoSave?.refreshOnSave ?? false;
	const selectedConnectionId = selectedWorkTrackingSystem?.id ?? 0;
	const selectedTracker = selectedWorkTrackingSystem?.workTrackingSystem;

	const dispatchSaveRef = useRef<(payload: TSettings) => void>(() => {});

	// Auto-save never blocks the write, so validation reports on what was persisted.
	const maybeValidateAfterSave = useCallback(
		(payload: TSettings, isLatest: () => boolean) => {
			if (modifyDefaultSettings || !isLatest()) return;
			// A queued payload means a newer save is coming — validate that one instead.
			if (pendingPayloadRef.current) return;

			const fingerprint = connectorFingerprint(payload);
			if (fingerprint === lastValidatedFingerprintRef.current) return;
			lastValidatedFingerprintRef.current = fingerprint;

			validateSettingsRef
				.current(payload)
				.then(
					(isValid) => {
						if (!isLatest()) return;
						setValidationError(isValid ? null : POST_SAVE_VALIDATION_FAILED);
						setValidationTechnicalDetails(null);
					},
					(error: unknown) => {
						if (!(error instanceof ApiError)) {
							console.error("Error validating settings after save", error);
							return;
						}
						if (!isLatest()) return;
						setValidationError(error.message);
						setValidationTechnicalDetails(error.technicalDetails ?? null);
					},
				)
				.catch(() => undefined);
		},
		[modifyDefaultSettings],
	);

	const dispatchSave = useCallback(
		(payload: TSettings) => {
			if (isSavingRef.current) {
				pendingPayloadRef.current = payload;
				return;
			}
			isSavingRef.current = true;
			lastSavePayloadRef.current = payload;
			requestSeqRef.current += 1;
			const seq = requestSeqRef.current;
			const isLatest = () => seq === requestSeqRef.current;
			const applyIfLatest = (next: SaveState) => {
				if (isLatest()) setSaveState(next);
			};
			const applyRefreshedToken = (result: TSettings | undefined) => {
				const newToken = result?.concurrencyToken;
				if (newToken === undefined) return;
				tokenRef.current = newToken;
				setSettings((prev) =>
					prev ? { ...prev, concurrencyToken: newToken } : prev,
				);
			};
			const flushPending = () => {
				isSavingRef.current = false;
				const pending = pendingPayloadRef.current;
				if (!pending || hasConflictRef.current) return;
				pendingPayloadRef.current = null;
				dispatchSaveRef.current(withToken(pending, tokenRef.current));
			};
			const refreshDependentData = () => {
				Promise.resolve(additionalFetchRef.current?.()).catch(() => {
					if (isLatest()) setRefreshFailed(true);
				});
			};
			setSaveState("saving");
			if (isLatest()) setRefreshFailed(false);
			saveSettingsRef
				.current(payload)
				.then(
					(result) => {
						hasInteractedRef.current = false;
						persistedFormRef.current = savedForm(payload);
						setStoredSettings(result ?? payload);
						applyRefreshedToken(result);
						applyIfLatest("saved");
						if (autoRefreshOnSave && isLatest()) {
							refreshDependentData();
						}
						maybeValidateAfterSave(payload, isLatest);
						flushPending();
					},
					(error: unknown) => {
						pendingPayloadRef.current = null;
						isSavingRef.current = false;
						if (isConcurrencyConflict(error)) {
							hasConflictRef.current = true;
							applyIfLatest("conflict");
							return;
						}
						applyIfLatest("error");
					},
				)
				.catch(() => undefined);
		},
		[autoRefreshOnSave, maybeValidateAfterSave],
	);

	dispatchSaveRef.current = dispatchSave;

	const reloadDependentData = useCallback(() => {
		setRefreshFailed(false);
		Promise.resolve(additionalFetchRef.current?.()).catch(() => {
			setRefreshFailed(true);
		});
	}, []);

	const reloadAfterConflict = useCallback(async () => {
		requestSeqRef.current += 1;
		const freshSettings = await getSettingsRef.current();
		setStoredSettings(freshSettings);
		hasConflictRef.current = false;
		hasInteractedRef.current = false;
		const system =
			workTrackingSystems.find(
				(s) => s.id === freshSettings.workTrackingSystemConnectionId,
			) ?? null;
		persistedFormRef.current = savedForm(
			formToSave(
				{
					...freshSettings,
					workTrackingSystemConnectionId: system?.id ?? 0,
				},
				system?.workTrackingSystem,
				readsParentSourcesRef.current,
			),
		);
		setSettings(freshSettings);
		setSelectedWorkTrackingSystem(system);
		selectedConnectionIdRef.current = system?.id;
		setSaveState("idle");
	}, [workTrackingSystems]);

	const retry = useCallback(() => {
		const payload = lastSavePayloadRef.current;
		if (!payload) return;
		dispatchSave(payload);
	}, [dispatchSave]);

	// The save the debounce timer is about to send, kept so that leaving the page sends it
	// instead of dropping it. Empty whenever the autosave conditions do not hold.
	const unsentAutoSaveRef = useRef<TSettings | null>(null);

	useEffect(
		() => () => {
			const unsent = unsentAutoSaveRef.current;
			if (!unsent || hasConflictRef.current) return;
			unsentAutoSaveRef.current = null;
			if (isSavingRef.current) {
				pendingPayloadRef.current = unsent;
				return;
			}
			// The page is gone, so no save state or refresh is shown for this write.
			saveSettingsRef
				.current(withToken(unsent, tokenRef.current))
				.catch(() => undefined);
		},
		[],
	);

	useEffect(() => {
		unsentAutoSaveRef.current = null;
		if (!autoSaveEnabled || !autoSaveCanSave || !formValid || awaitingMapping) {
			return;
		}
		if (!hasInteractedRef.current || !settings || hasConflictRef.current) {
			return;
		}

		const settingsToSave = formToSave(
			{
				...settings,
				workTrackingSystemConnectionId: selectedConnectionId,
			} as TSettings,
			selectedTracker,
			readsParentSourcesRef.current,
		);

		// While a save is in flight the persisted form is about to change, so it is no yardstick yet.
		if (
			!isSavingRef.current &&
			savedForm(settingsToSave) === persistedFormRef.current
		) {
			return;
		}

		unsentAutoSaveRef.current = settingsToSave;
		const timer = setTimeout(() => {
			unsentAutoSaveRef.current = null;
			dispatchSave(settingsToSave);
		}, autoSaveDebounceMs);

		return () => clearTimeout(timer);
	}, [
		autoSaveEnabled,
		autoSaveCanSave,
		autoSaveDebounceMs,
		formValid,
		awaitingMapping,
		settings,
		selectedConnectionId,
		selectedTracker,
		dispatchSave,
	]);

	useEffect(() => {
		const fetchData = async () => {
			setLoading(true);
			try {
				const [fetchedSettings, systems] = await Promise.all([
					getSettingsRef.current().then((loaded) => {
						setStoredSettings(loaded);
						return loaded;
					}),
					getWorkTrackingSystemsRef.current(),
				]).catch((error: unknown) => {
					setLoadFailed(true);
					throw error;
				});
				const system =
					systems.find(
						(s) => s.id === fetchedSettings.workTrackingSystemConnectionId,
					) ?? null;
				persistedFormRef.current = savedForm(
					formToSave(
						{
							...fetchedSettings,
							workTrackingSystemConnectionId: system?.id ?? 0,
						},
						system?.workTrackingSystem,
						readsParentSourcesRef.current,
					),
				);
				setSettings(fetchedSettings);
				setWorkTrackingSystems(systems);
				setSelectedWorkTrackingSystem(system);
				selectedConnectionIdRef.current = system?.id;
				// On mount, only load display-dependent data (e.g. the teams dropdown). Triggering a
				// backend re-sync just because the edit view opened is bad UX; the sync runs on save
				// (refreshOnSave) and on relevant changes (reloadDependentData), via additionalFetch.
				await (initialFetchRef.current ?? additionalFetchRef.current)?.();
			} catch (error) {
				console.error("Error fetching data", error);
			} finally {
				setLoading(false);
			}
		};
		fetchData().catch((error) => {
			console.error("Error fetching data", error);
		});
		// Load once on mount; callbacks stay current via refs, so identity changes must not re-fetch.
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, []);

	const updateSettings = <K extends keyof TSettings>(
		key: K,
		value: TSettings[K] | null,
	) => {
		if (value === null && !NULLABLE_FIELDS.has(key as string)) return;
		hasInteractedRef.current = true;
		setValidationError(null);
		setValidationTechnicalDetails(null);
		setSettings((prev) => (prev ? { ...prev, [key]: value } : prev));
	};

	// The answer for a connection applies only while it is still the one chosen, so a late answer for an earlier
	// choice never changes the ticks; a failed read leaves them as they are and the types field says so.
	const keepTheMappedTypes = async (
		connectionId: number,
		levelTypesOn: (connectionId: number) => Promise<string[]>,
	) => {
		try {
			const levelTypes = await levelTypesOn(connectionId);
			if (selectedConnectionIdRef.current !== connectionId) return;
			const ticked = settingsRef.current?.workItemTypes ?? [];
			const { kept, dropped } = keepMappedTypes(ticked, levelTypes);
			setDroppedWorkItemTypes(dropped);
			setSettings((prev) => (prev ? { ...prev, workItemTypes: kept } : prev));
			setAwaitingMapping(false);
		} catch (error) {
			console.error("Error reading the connection's mapping", error);
			if (selectedConnectionIdRef.current === connectionId) {
				setAwaitingMapping(false);
			}
		}
	};

	const handleWorkTrackingSystemChange = (name: string) => {
		setValidationError(null);
		setValidationTechnicalDetails(null);
		const system = workTrackingSystems.find((s) => s.name === name) ?? null;
		setSelectedWorkTrackingSystem(system);
		selectedConnectionIdRef.current = system?.id;
		setDroppedWorkItemTypes([]);
		setAwaitingMapping(false);
		if (system) {
			hasInteractedRef.current = true;
			const schema = getSchemaForSystem(system);
			setSettings((prev) =>
				prev
					? {
							...prev,
							dataRetrievalSchema: schema,
						}
					: prev,
			);
			const connectionId = system.id;
			if (
				mappedTypesOn &&
				connectionId != null &&
				schema?.isWorkItemTypesRequired !== false
			) {
				setAwaitingMapping(true);
				fireAndForget(keepTheMappedTypes(connectionId, mappedTypesOn));
			}
		}
	};

	const handleSave = async () => {
		if (!settings) return;
		setValidationError(null);
		setValidationTechnicalDetails(null);
		const updated = formToSave(
			{
				...settings,
				workTrackingSystemConnectionId: selectedWorkTrackingSystem?.id ?? 0,
			},
			selectedTracker,
			readsParentSourcesRef.current,
		);

		if (!modifyDefaultSettings) {
			try {
				const isValid = await validateSettings(updated as TSettings);
				if (!isValid) {
					setValidationError(
						"Validation failed. Check your configuration and try again.",
					);
					setValidationTechnicalDetails(null);
					return;
				}
			} catch (error) {
				if (error instanceof ApiError) {
					setValidationError(error.message);
					setValidationTechnicalDetails(error.technicalDetails ?? null);
					return;
				}

				throw error;
			}
		}

		const saved = await saveSettings(updated as TSettings);
		setStoredSettings(saved ?? (updated as TSettings));
	};

	const getListHandlers = (
		key: "workItemTypes" | "toDoStates" | "doingStates" | "doneStates",
	) => ({
		onAdd: (val: string) => {
			if (!val.trim()) return;
			hasInteractedRef.current = true;
			setSettings((prev) => updateListField(prev, key, "add", val));
		},
		onRemove: (val: string) => {
			hasInteractedRef.current = true;
			setSettings((prev) => updateListField(prev, key, "remove", val));
		},
		onReorder: (vals: string[]) => {
			hasInteractedRef.current = true;
			setSettings((prev) => updateListField(prev, key, "reorder", vals));
		},
	});

	return {
		loading,
		loadFailed,
		settings,
		storedSettings,
		workTrackingSystems,
		selectedWorkTrackingSystem,
		formValid,
		formInvalidReasons,
		validationError,
		validationTechnicalDetails,
		updateSettings,
		handleWorkTrackingSystemChange,
		droppedWorkItemTypes,
		handleSave,
		saveState,
		refreshFailed,
		reloadDependentData,
		reloadAfterConflict,
		retry,
		workItemTypeHandlers: getListHandlers("workItemTypes"),
		toDoHandlers: getListHandlers("toDoStates"),
		doingHandlers: getListHandlers("doingStates"),
		doneHandlers: getListHandlers("doneStates"),
	};
}
