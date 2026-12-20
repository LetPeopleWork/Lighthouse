import type React from "react";
import { useMappedTypesLoader } from "../../../hooks/useConnectionMapping";
import { useCreateWizard } from "../../../hooks/useCreateWizard";
import { useLevelWords } from "../../../hooks/useLevelWords";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { getDefaultTeamSchema } from "../../../models/Common/DataRetrievalSchemaDefaults";
import { freeLimitSentence } from "../../../models/Levels/freeLimitSentence";
import { LEAF_UNITS_PLACE } from "../../../models/Levels/Level";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import {
	DEFAULT_FEATURE_WIP,
	DEFAULT_THROUGHPUT_HISTORY_DAYS,
	type ITeamSettings,
} from "../../../models/Team/TeamSettings";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import CreateWizardShell from "./CreateWizardShell";

interface CreateLeafUnitWizardProps {
	getConnections: () => Promise<IWorkTrackingSystemConnection[]>;
	validateUnitSettings: (settings: ITeamSettings) => Promise<boolean>;
	saveUnitSettings: (settings: ITeamSettings) => Promise<void>;
	onCancel: () => void;
}

const CreateLeafUnitWizard: React.FC<CreateLeafUnitWizardProps> = ({
	getConnections,
	validateUnitSettings,
	saveUnitSettings,
	onCancel,
}) => {
	const mappedTypesOn = useMappedTypesLoader(TEAM_LEVEL);
	const words = useLevelWords()(TEAM_LEVEL);
	const { unitSingular } = words;
	const unitWord = unitSingular.toLowerCase();
	const wizard = useCreateWizard<ITeamSettings>({
		level: TEAM_LEVEL,
		place: LEAF_UNITS_PLACE,
		defaultName: `New ${unitSingular}`,
		getConnections,
		getSchema: getDefaultTeamSchema,
		buildDto: (base, name) => ({
			id: 0,
			name,
			workTrackingSystemConnectionId: base.workTrackingSystemConnectionId,
			dataRetrievalValue: base.dataRetrievalValue,
			workItemTypes: base.workItemTypes,
			toDoStates: base.toDoStates,
			doingStates: base.doingStates,
			doneStates: base.doneStates,
			throughputHistory: DEFAULT_THROUGHPUT_HISTORY_DAYS,
			useFixedDatesForThroughput: false,
			throughputHistoryStartDate: new Date(),
			throughputHistoryEndDate: new Date(),
			featureWIP: DEFAULT_FEATURE_WIP,
			serviceLevelExpectationProbability: 0,
			serviceLevelExpectationRange: 0,
			systemWIPLimit: 0,
			parentOverrideAdditionalFieldDefinitionId: null,
			stateMappings: [],
			doneItemsCutoffDays: 365,
			processBehaviourChartBaselineStartDate: null,
			processBehaviourChartBaselineEndDate: null,
			estimationAdditionalFieldDefinitionId: null,
			estimationUnit: null,
			useNonNumericEstimation: false,
			estimationCategoryValues: [],
			stalenessThresholdDays: 0,
			blockedStalenessThresholdDays: 0,
		}),
		validateSettings: validateUnitSettings,
		saveSettings: saveUnitSettings,
		mappedTypesOn,
	});

	const { status, canCreateTeam, maxTeamsWithoutPremium } =
		useLicenseRestrictions();

	return (
		<CreateWizardShell
			{...wizard}
			createLicenseGate={{
				status,
				allowed: canCreateTeam,
				premiumExtraInfo: freeLimitSentence(maxTeamsWithoutPremium, words),
			}}
			unitWord={unitWord}
			nameLabel={`${unitSingular} Name`}
			level={TEAM_LEVEL}
			onSelectConnection={wizard.selectConnection}
			trackerKind={wizard.selectedConnection?.workTrackingSystem}
			onSetActiveWizard={wizard.setActiveWizard}
			onWizardComplete={wizard.handleWizardComplete}
			onWizardCancel={wizard.handleWizardCancel}
			onSetActiveStep={wizard.setActiveStep}
			selectedConnectionId={wizard.selectedConnection?.id ?? null}
			dataRetrievalLabel={wizard.getDataRetrievalLabel()}
			dataRetrievalPlaceholder={wizard.schema?.placeholder ?? undefined}
			dataRetrievalHelpText={wizard.schema?.helpText ?? undefined}
			onDataRetrievalChange={wizard.setDataRetrievalValue}
			showWorkItemTypes={wizard.schema?.isWorkItemTypesRequired !== false}
			onAddWorkItemType={(t) =>
				wizard.setWorkItemTypes((prev) => [...prev, t.trim()])
			}
			onRemoveWorkItemType={(t) =>
				wizard.setWorkItemTypes((prev) => prev.filter((x) => x !== t))
			}
			onAddToDoState={(s) => wizard.setToDoStates((prev) => [...prev, s])}
			onRemoveToDoState={(s) =>
				wizard.setToDoStates((prev) => prev.filter((x) => x !== s))
			}
			onReorderToDoStates={wizard.setToDoStates}
			onAddDoingState={(s) => wizard.setDoingStates((prev) => [...prev, s])}
			onRemoveDoingState={(s) =>
				wizard.setDoingStates((prev) => prev.filter((x) => x !== s))
			}
			onReorderDoingStates={wizard.setDoingStates}
			onAddDoneState={(s) => wizard.setDoneStates((prev) => [...prev, s])}
			onRemoveDoneState={(s) =>
				wizard.setDoneStates((prev) => prev.filter((x) => x !== s))
			}
			onReorderDoneStates={wizard.setDoneStates}
			onCancel={onCancel}
			onBack={wizard.handleBack}
			onNext={wizard.handleNext}
			onCreate={wizard.handleCreate}
			onNameChange={wizard.setName}
		/>
	);
};

export default CreateLeafUnitWizard;
