import type React from "react";
import { useMappedTypesLoader } from "../../../hooks/useConnectionMapping";
import { useCreateWizard } from "../../../hooks/useCreateWizard";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { getDefaultPortfolioSchema } from "../../../models/Common/DataRetrievalSchemaDefaults";
import type { UpperLevelOfList } from "../../../models/Mapping/UnitLevel";
import {
	DEFAULT_PERCENTILE_HISTORY_DAYS,
	type IPortfolioSettings,
} from "../../../models/Portfolio/PortfolioSettings";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import CreateWizardShell from "./CreateWizardShell";

interface CreateUpperUnitWizardProps {
	/** The level of the unit the wizard creates. */
	level: UpperLevelOfList;
	getConnections: () => Promise<IWorkTrackingSystemConnection[]>;
	validatePortfolioSettings: (settings: IPortfolioSettings) => Promise<boolean>;
	savePortfolioSettings: (settings: IPortfolioSettings) => Promise<void>;
	onCancel: () => void;
}

const CreateUpperUnitWizard: React.FC<CreateUpperUnitWizardProps> = ({
	level,
	getConnections,
	validatePortfolioSettings,
	savePortfolioSettings,
	onCancel,
}) => {
	const mappedTypesOn = useMappedTypesLoader(level);
	const wizard = useCreateWizard<IPortfolioSettings>({
		entityType: "portfolio",
		defaultName: "New Portfolio",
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
		validateSettings: validatePortfolioSettings,
		saveSettings: savePortfolioSettings,
		mappedTypesOn,
	});

	const { status, canCreatePortfolio, maxPortfoliosWithoutPremium } =
		useLicenseRestrictions();

	return (
		<CreateWizardShell
			{...wizard}
			createLicenseGate={{
				status,
				allowed: canCreatePortfolio,
				premiumExtraInfo: `Free users can only create up to ${maxPortfoliosWithoutPremium} portfolio`,
			}}
			entityLabel="portfolio"
			nameLabel="Portfolio Name"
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
