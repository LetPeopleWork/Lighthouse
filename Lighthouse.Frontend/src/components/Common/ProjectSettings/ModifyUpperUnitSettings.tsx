import {
	Alert,
	AlertTitle,
	Box,
	Container,
	type SelectChangeEvent,
	Typography,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import type React from "react";
import { useCallback, useContext, useMemo, useRef, useState } from "react";
import { useMappedTypesLoader } from "../../../hooks/useConnectionMapping";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useModifySettings } from "../../../hooks/useModifySettings";
import type { IBaseSettings } from "../../../models/Common/BaseSettings";
import { getDefaultPortfolioSchema } from "../../../models/Common/DataRetrievalSchemaDefaults";
import {
	isRightAboveTheLeafUnits,
	type UpperLevelOfList,
} from "../../../models/Mapping/UnitLevel";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import type { ITeam } from "../../../models/Team/Team";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import AdvancedInputsComponent from "../../../pages/Common/AdvancedInputs/AdvancedInputs";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";
import { fireAndForget } from "../../../utils/fireAndForget";
import {
	storedStateSettingsOf,
	validateStateMappings,
} from "../../../utils/stateMappingValidation";
import FlowMetricsConfigurationComponent from "../BaseSettings/FlowMetricsConfigurationComponent";
import GeneralSettingsComponent from "../BaseSettings/GeneralSettingsComponent";
import { followOrOwn } from "../ConnectionDefault/connectionDefaultEntry";
import { parentSourcesAreOffered } from "../ConnectionDefault/parentSources";
import { useParentSourcesSavedReporter } from "../ConnectionDefault/useParentSourcesSavedReporter";
import EstimationFieldComponent from "../EstimationField/EstimationFieldComponent";
import LoadingAnimation from "../LoadingAnimation/LoadingAnimation";
import CycleTimesEditor from "../StateMappings/CycleTimesEditor";
import StateMappingsEditor from "../StateMappings/StateMappingsEditor";
import WaitStatesEditor from "../StateMappings/WaitStatesEditor";
import StatesList from "../StatesList/StatesList";
import SaveStateIndicator from "../ValidationActions/SaveStateIndicator";
import WorkItemTypesComponent from "../WorkItemTypes/WorkItemTypesComponent";
import DependenciesComponent from "./Advanced/DependenciesComponent";
import FeatureSizeComponent from "./Advanced/FeatureSizeComponent";
import OwnershipComponent from "./Advanced/OwnershipComponent";
import PortfolioSizeNote from "./PortfolioSizeNote";
import { portfolioAutoSaveBlockers } from "./portfolioAutoSaveBlockers";
import { useDefaultFeatureSizingSavedReporter } from "./useDefaultFeatureSizingSavedReporter";

interface ModifyUpperUnitSettingsProps {
	/** The level of the unit whose settings these are. */
	level: UpperLevelOfList;
	title: string;
	getWorkTrackingSystems: () => Promise<IWorkTrackingSystemConnection[]>;
	getProjectSettings: () => Promise<IPortfolioSettings>;
	getAllTeams: () => Promise<ITeam[]>;
	saveProjectSettings: (
		settings: IPortfolioSettings,
	) => Promise<IPortfolioSettings>;
	validateProjectSettings: (settings: IPortfolioSettings) => Promise<boolean>;
	modifyDefaultSettings?: boolean;
	/** Settles whether saving is off, instead of the license answer for existing Portfolios; a new Portfolio is saved only when creating one is allowed. */
	disableSave?: boolean;
	/** The page creates the Portfolio (a clone included), so a refused save is shown in the form. */
	isNew?: boolean;
	/** Why saving is switched off, when the person editing should be told. */
	notSavedReason?: string;
}

const ModifyUpperUnitSettings: React.FC<ModifyUpperUnitSettingsProps> = ({
	level,
	title,
	getWorkTrackingSystems,
	getProjectSettings,
	getAllTeams,
	saveProjectSettings,
	validateProjectSettings,
	modifyDefaultSettings = false,
	disableSave,
	isNew = false,
	notSavedReason,
}) => {
	const showsSizeSections = isRightAboveTheLeafUnits(level);
	const [teams, setTeams] = useState<ITeam[]>([]);
	const { canUpdatePortfolioData } = useLicenseRestrictions();
	const canSave =
		disableSave === undefined ? canUpdatePortfolioData : !disableSave;
	const { unitService } = useContext(ApiServiceContext);
	const { getTerm } = useTerminology();
	const unitIdRef = useRef(0);
	const {
		settingsLoaded: parentSourcesLoaded,
		settingsSaved: parentSourcesSaved,
	} = useParentSourcesSavedReporter();
	const { settingsLoaded: sizingLoaded, settingsSaved: sizingSaved } =
		useDefaultFeatureSizingSavedReporter();

	const loadTeams = useCallback(async () => {
		setTeams(await getAllTeams());
	}, [getAllTeams]);

	const refreshDependentData = useCallback(async () => {
		await loadTeams();
		if (unitIdRef.current > 0) {
			await unitService.refreshUnit(level, unitIdRef.current);
		}
	}, [loadTeams, unitService, level]);

	const mappedTypesOn = useMappedTypesLoader(level);

	const {
		loading,
		loadFailed,
		settings: projectSettings,
		storedSettings,
		workTrackingSystems,
		selectedWorkTrackingSystem,
		formInvalidReasons,
		validationError,
		validationTechnicalDetails,
		saveState,
		refreshFailed,
		reloadDependentData,
		reloadAfterConflict,
		retry,
		updateSettings,
		handleWorkTrackingSystemChange,
		droppedWorkItemTypes,
		workItemTypeHandlers,
		toDoHandlers,
		doingHandlers,
		doneHandlers,
	} = useModifySettings<IPortfolioSettings>({
		getWorkTrackingSystems,
		mappedTypesOn,
		getSettings: async () =>
			sizingLoaded(parentSourcesLoaded(await getProjectSettings())),
		saveSettings: async (settings) => {
			const saved = await saveProjectSettings(settings);
			parentSourcesSaved(settings);
			sizingSaved(settings);
			return saved;
		},
		validateSettings: validateProjectSettings,
		modifyDefaultSettings,
		getSchemaForSystem: getDefaultPortfolioSchema,
		autoSave: {
			enabled: true,
			canSave,
			refreshOnSave: true,
		},
		showsRefusedSave: isNew,
		validateForm: (s, system, isDefault, stored) =>
			portfolioAutoSaveBlockers(
				s,
				system,
				isDefault,
				getTerm,
				storedStateSettingsOf(stored),
				level,
			),
		additionalFetch: refreshDependentData,
		initialFetch: loadTeams,
		readsParentSources: parentSourcesAreOffered,
	});

	unitIdRef.current = projectSettings?.id ?? 0;

	const stateMappingErrors = useMemo(() => {
		if (!projectSettings) return [];
		return validateStateMappings(
			projectSettings.stateMappings,
			projectSettings,
			storedStateSettingsOf(storedSettings),
		);
	}, [projectSettings, storedSettings]);

	const onWtsChange = (e: SelectChangeEvent<string>) =>
		handleWorkTrackingSystemChange(e.target.value);

	return (
		<LoadingAnimation isLoading={loading} hasError={loadFailed}>
			<Container maxWidth={false}>
				{projectSettings && (
					<Grid container spacing={3}>
						<Grid size={{ xs: 12 }}>
							<Typography variant="h4">{title}</Typography>
						</Grid>

						<PortfolioSizeNote portfolioId={projectSettings.id} />

						<GeneralSettingsComponent
							settings={projectSettings}
							onSettingsChange={updateSettings}
							workTrackingSystems={workTrackingSystems}
							selectedWorkTrackingSystem={selectedWorkTrackingSystem}
							onWorkTrackingSystemChange={onWtsChange}
							showWorkTrackingSystemSelection={!modifyDefaultSettings}
							level={level}
						/>

						<WorkItemTypesComponent
							workItemTypes={projectSettings.workItemTypes || []}
							onAddWorkItemType={workItemTypeHandlers.onAdd}
							onRemoveWorkItemType={workItemTypeHandlers.onRemove}
							level={level}
							connectionId={selectedWorkTrackingSystem?.id ?? undefined}
							usesItemTypes={
								projectSettings.dataRetrievalSchema?.isWorkItemTypesRequired !==
								false
							}
							trackerKind={selectedWorkTrackingSystem?.workTrackingSystem}
							droppedTypes={droppedWorkItemTypes}
						/>

						<StatesList
							toDoStates={projectSettings.toDoStates || []}
							onAddToDoState={toDoHandlers.onAdd}
							onRemoveToDoState={toDoHandlers.onRemove}
							onReorderToDoStates={toDoHandlers.onReorder}
							doingStates={projectSettings.doingStates || []}
							onAddDoingState={doingHandlers.onAdd}
							onRemoveDoingState={doingHandlers.onRemove}
							onReorderDoingStates={doingHandlers.onReorder}
							doneStates={projectSettings.doneStates || []}
							onAddDoneState={doneHandlers.onAdd}
							onRemoveDoneState={doneHandlers.onRemove}
							onReorderDoneStates={doneHandlers.onReorder}
							level={level}
							stateMappings={projectSettings.stateMappings || []}
						/>

						<StateMappingsEditor
							stateMappings={projectSettings.stateMappings || []}
							doingStates={projectSettings.doingStates || []}
							onChange={(nextMappings) =>
								updateSettings("stateMappings", nextMappings)
							}
							validationErrors={stateMappingErrors}
							refreshFailed={refreshFailed}
							onReloadDependentData={reloadDependentData}
						/>

						<WaitStatesEditor
							waitStates={projectSettings.waitStates || []}
							doingStates={projectSettings.doingStates || []}
							stateMappings={projectSettings.stateMappings || []}
							onChange={(nextWaitStates) =>
								updateSettings("waitStates", nextWaitStates)
							}
						/>

						<CycleTimesEditor
							cycleTimeDefinitions={projectSettings.cycleTimeDefinitions || []}
							toDoStates={projectSettings.toDoStates || []}
							doingStates={projectSettings.doingStates || []}
							doneStates={projectSettings.doneStates || []}
							stateMappings={projectSettings.stateMappings || []}
							onChange={(nextDefinitions) =>
								updateSettings("cycleTimeDefinitions", nextDefinitions)
							}
						/>

						{showsSizeSections && (
							<FeatureSizeComponent
								projectSettings={projectSettings}
								onProjectSettingsChange={updateSettings}
								additionalFieldDefinitions={
									selectedWorkTrackingSystem?.additionalFieldDefinitions ?? []
								}
								connection={selectedWorkTrackingSystem}
							/>
						)}

						{showsSizeSections && (
							<OwnershipComponent
								projectSettings={projectSettings}
								onProjectSettingsChange={updateSettings}
								availableTeams={teams}
								additionalFieldDefinitions={
									selectedWorkTrackingSystem?.additionalFieldDefinitions ?? []
								}
								connection={selectedWorkTrackingSystem}
							/>
						)}

						<FlowMetricsConfigurationComponent
							settings={projectSettings}
							onSettingsChange={updateSettings}
							stalenessSeedDefault={14}
							blockedStalenessSeedDefault={14}
						/>

						{showsSizeSections && (
							<EstimationFieldComponent
								estimationFieldDefinitionId={
									projectSettings.estimationAdditionalFieldDefinitionId ?? null
								}
								onEstimationFieldChange={(v) =>
									updateSettings("estimationAdditionalFieldDefinitionId", v)
								}
								estimationUnit={projectSettings.estimationUnit ?? null}
								onEstimationUnitChange={(v) =>
									updateSettings("estimationUnit", v || null)
								}
								useNonNumericEstimation={
									projectSettings.useNonNumericEstimation ?? false
								}
								onUseNonNumericEstimationChange={(v) =>
									updateSettings("useNonNumericEstimation", v)
								}
								estimationCategoryValues={
									projectSettings.estimationCategoryValues ?? []
								}
								onAddCategoryValue={(v) =>
									updateSettings("estimationCategoryValues", [
										...(projectSettings.estimationCategoryValues ?? []),
										v.trim(),
									])
								}
								onRemoveCategoryValue={(v) =>
									updateSettings(
										"estimationCategoryValues",
										(projectSettings.estimationCategoryValues ?? []).filter(
											(x) => x !== v,
										),
									)
								}
								onReorderCategoryValues={(v) =>
									updateSettings("estimationCategoryValues", v)
								}
								additionalFieldDefinitions={
									selectedWorkTrackingSystem?.additionalFieldDefinitions ?? []
								}
								followable={{
									settings: projectSettings,
									connection: selectedWorkTrackingSystem,
									theDefault: "estimationForPortfolios",
									...followOrOwn<IBaseSettings>(
										updateSettings,
										"estimationSource",
										"estimationAdditionalFieldDefinitionId",
									),
								}}
							/>
						)}

						{showsSizeSections && (
							<DependenciesComponent
								projectSettings={projectSettings}
								onProjectSettingsChange={updateSettings}
								additionalFieldDefinitions={
									selectedWorkTrackingSystem?.additionalFieldDefinitions ?? []
								}
								connection={selectedWorkTrackingSystem}
							/>
						)}

						<AdvancedInputsComponent
							settings={projectSettings}
							onSettingsChange={updateSettings}
							additionalFieldDefinitions={
								selectedWorkTrackingSystem?.additionalFieldDefinitions ?? []
							}
							connection={selectedWorkTrackingSystem}
							parentOverrideDefault="parentOverrideForPortfolios"
						/>

						{validationError && (
							<Grid size={{ xs: 12 }}>
								<Alert severity="error">
									<Typography variant="body2" sx={{ whiteSpace: "pre-line" }}>
										{validationError}
									</Typography>
									{validationTechnicalDetails && (
										<Typography
											variant="caption"
											sx={{ display: "block", mt: 1 }}
										>
											{validationTechnicalDetails}
										</Typography>
									)}
								</Alert>
							</Grid>
						)}

						{canSave && formInvalidReasons.length > 0 && (
							<Grid size={{ xs: 12 }}>
								<Alert
									severity="warning"
									data-testid="settings-blocking-warning"
								>
									<AlertTitle>Your changes are not being saved</AlertTitle>
									<Box component="ul" sx={{ m: 0, pl: 2 }}>
										{formInvalidReasons.map((reason) => (
											<li key={reason}>
												<Typography variant="body2">{reason}</Typography>
											</li>
										))}
									</Box>
								</Alert>
							</Grid>
						)}

						<Grid
							size={{ xs: 12 }}
							sx={{ display: "flex", gap: 2, justifyContent: "flex-end" }}
						>
							<SaveStateIndicator
								saveState={saveState}
								canSave={canSave}
								notSavedReason={notSavedReason}
								onRetry={retry}
								onReload={() => fireAndForget(reloadAfterConflict())}
							/>
						</Grid>
					</Grid>
				)}
			</Container>
		</LoadingAnimation>
	);
};

export default ModifyUpperUnitSettings;
