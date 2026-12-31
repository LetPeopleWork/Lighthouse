import type React from "react";
import { useMappedTypesLoader } from "../../../hooks/useConnectionMapping";
import { useCreateWizard } from "../../../hooks/useCreateWizard";
import { useLevels } from "../../../hooks/useLevels";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useTrackersFillingEveryLevel } from "../../../hooks/useTrackersFillingEveryLevel";
import { useWords } from "../../../hooks/useWords";
import { getDefaultPortfolioSchema } from "../../../models/Common/DataRetrievalSchemaDefaults";
import { freeLimitSentence } from "../../../models/Levels/freeLimitSentence";
import { placeOfLevel } from "../../../models/Levels/Level";
import { UNNAMED_UNIT_WORDS } from "../../../models/Levels/wordsOfLevel";
import type { UpperLevelOfList } from "../../../models/Mapping/UnitLevel";
import {
	DEFAULT_PERCENTILE_HISTORY_DAYS,
	type IPortfolioSettings,
} from "../../../models/Portfolio/PortfolioSettings";
import { noConnectionCanFillSentence } from "../../../models/WorkTracking/levelReach";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import CreateWizardShell from "./CreateWizardShell";

interface CreateUpperUnitWizardProps {
	/** The level of the unit the wizard creates. */
	level: UpperLevelOfList;
	getConnections: () => Promise<IWorkTrackingSystemConnection[]>;
	validateUnitSettings: (settings: IPortfolioSettings) => Promise<boolean>;
	saveUnitSettings: (settings: IPortfolioSettings) => Promise<void>;
	onCancel: () => void;
}

const CreateUpperUnitWizard: React.FC<CreateUpperUnitWizardProps> = ({
	level,
	getConnections,
	validateUnitSettings,
	saveUnitSettings,
	onCancel,
}) => {
	const mappedTypesOn = useMappedTypesLoader(level);
	const { unit } = useWords();
	const words = unit(level);
	const { unitSingular } = words ?? UNNAMED_UNIT_WORDS;
	const unitWord = words?.unitSingular.toLowerCase();
	const levelsRead = useLevels();
	const levels = levelsRead.answer;
	const place =
		levels === undefined ? null : (placeOfLevel(levels, level) ?? null);
	// Without the level's place no list of connections can be right, so a levels read that failed, or that
	// does not hold this level, looks like the connections that could not be loaded.
	const placeUnreadable =
		levelsRead.isFailed || (levels !== undefined && place === null);
	const addable = useTrackersFillingEveryLevel();
	const wizard = useCreateWizard<IPortfolioSettings>({
		level,
		place,
		defaultName: `New ${unitSingular}`,
		getConnections,
		getSchema: getDefaultPortfolioSchema,
		buildDto: (base, name) => ({
			id: 0,
			name,
			workTrackingSystemConnectionId: base.workTrackingSystemConnectionId,
			dataRetrievalValue: base.dataRetrievalValue,
			workItemTypes: base.workItemTypes,
			toDoStates: base.toDoStates,
			doingStates: base.doingStates,
			doneStates: base.doneStates,
			overrideRealChildCountStates: [],
			usePercentileToCalculateDefaultAmountOfWorkItems: false,
			defaultAmountOfWorkItemsPerFeature: 10,
			defaultWorkItemPercentile: 0,
			percentileHistoryInDays: DEFAULT_PERCENTILE_HISTORY_DAYS,
			sizeEstimateAdditionalFieldDefinitionId: null,
			dependencyOverrideAdditionalFieldDefinitionId: null,
			ignoreDependencies: false,
			featureOwnerAdditionalFieldDefinitionId: null,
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

	const { status, canCreatePortfolio, maxPortfoliosWithoutPremium } =
		useLicenseRestrictions();

	return (
		<CreateWizardShell
			{...wizard}
			loading={(wizard.loading && !placeUnreadable) || !addable.settled}
			connectionsLoadFailed={wizard.connectionsLoadFailed || placeUnreadable}
			createLicenseGate={{
				status,
				allowed: canCreatePortfolio,
				premiumExtraInfo: words
					? freeLimitSentence(maxPortfoliosWithoutPremium, words)
					: "Free users cannot create at this level",
			}}
			noConnectionCanFillText={noConnectionCanFillSentence(
				wizard.configuredConnections,
				unitSingular,
				(ordinal) =>
					levels?.find((each) => each.ordinal === ordinal)?.unitSingular ??
					`level ${ordinal}`,
				addable.trackers,
			)}
			unitWord={unitWord}
			nameLabel={`${unitSingular} Name`}
			level={level}
			onSelectConnection={wizard.selectConnection}
			trackerKind={wizard.selectedConnection?.workTrackingSystem}
			onSetActiveWizard={wizard.setActiveWizard}
			onWizardComplete={wizard.handleWizardComplete}
			onWizardCancel={wizard.handleWizardCancel}
			onSetActiveStep={wizard.setActiveStep}
			selectedConnectionId={wizard.selectedConnection?.id ?? null}
			dataRetrievalLabel={wizard.getDataRetrievalLabel()}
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

export default CreateUpperUnitWizard;
