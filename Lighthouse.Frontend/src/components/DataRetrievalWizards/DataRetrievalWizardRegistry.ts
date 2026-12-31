import type {
	IDataRetrievalWizard,
	SettingsContext,
} from "../../models/DataRetrievalWizard/DataRetrievalWizard";
import {
	AuthenticationMethodKeys,
	type WorkTrackingSystemType,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import BoardWizard from "./BoardWizard";
import CsvUploadWizard from "./CsvUploadWizard";

const dataRetrievalWizards: IDataRetrievalWizard[] = [
	{
		id: "csv.upload",
		name: "Select CSV File",
		noun: "CSV File",
		applicableSystemTypes: ["Csv"],
		applicableSettingsContexts: ["team", "portfolio"],
		component: CsvUploadWizard,
	},
	{
		id: "jira.board",
		name: "Select Jira Board",
		noun: "Board",
		applicableSystemTypes: ["Jira"],
		applicableSettingsContexts: ["team", "portfolio"],
		component: BoardWizard,
		unservedSignIns: {
			authenticationMethodKeys: [
				AuthenticationMethodKeys.JiraScopedToken,
				AuthenticationMethodKeys.JiraOAuth,
			],
			reason:
				"Jira does not offer boards to scoped API tokens or Jira Cloud (OAuth). Enter the query by hand.",
		},
	},
	{
		id: "ado.board",
		name: "Select Azure DevOps Board",
		noun: "Board",
		applicableSystemTypes: ["AzureDevOps"],
		applicableSettingsContexts: ["team", "portfolio"],
		component: BoardWizard,
	},
	{
		id: "linear.team",
		name: "Select Linear Team",
		noun: "Team",
		applicableSystemTypes: ["Linear"],
		applicableSettingsContexts: ["team"],
		component: BoardWizard,
	},
	{
		id: "servicenow.board",
		name: "Select Visual Task Board",
		noun: "Board",
		applicableSystemTypes: ["ServiceNow"],
		// Team only: a ServiceNow portfolio renders no query field for a board to fill in (ADR-125).
		applicableSettingsContexts: ["team"],
		component: BoardWizard,
	},
	{
		id: "kanbanascode.workflow",
		name: "Select Workflow",
		noun: "Workflow",
		applicableSystemTypes: ["KanbanAsCode"],
		// So far only a unit on the lowest level can read cards.
		applicableSettingsContexts: ["team"],
		component: BoardWizard,
	},
];

export function getWizardsForSystem(
	systemType: WorkTrackingSystemType,
	settingsContext?: SettingsContext,
): IDataRetrievalWizard[] {
	return dataRetrievalWizards.filter((wizard) => {
		if (!wizard.applicableSystemTypes.includes(systemType)) {
			return false;
		}

		if (
			settingsContext &&
			!wizard.applicableSettingsContexts.includes(settingsContext)
		) {
			return false;
		}

		return true;
	});
}

export default dataRetrievalWizards;
