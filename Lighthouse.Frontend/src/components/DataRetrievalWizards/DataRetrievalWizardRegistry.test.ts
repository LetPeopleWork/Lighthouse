import { expect, it } from "vitest";
import BoardWizard from "./BoardWizard";
import CsvUploadWizard from "./CsvUploadWizard";
import { getWizardsForSystem } from "./DataRetrievalWizardRegistry";

const everyLevel = ["team", "portfolio"];

// A tracker whose units above the lowest level have no query field gets no picker there.
const onlyTheLowestLevel = ["team"];

it.each([
	["Csv", "Select CSV File", "CSV File", everyLevel, CsvUploadWizard],
	["Jira", "Select Jira Board", "Board", everyLevel, BoardWizard],
	[
		"AzureDevOps",
		"Select Azure DevOps Board",
		"Board",
		everyLevel,
		BoardWizard,
	],
	["Linear", "Select Linear Team", "Team", onlyTheLowestLevel, BoardWizard],
	[
		"ServiceNow",
		"Select Visual Task Board",
		"Board",
		onlyTheLowestLevel,
		BoardWizard,
	],
	[
		"KanbanAsCode",
		"Select Workflow",
		"Workflow",
		onlyTheLowestLevel,
		BoardWizard,
	],
] as const)(
	"%s has one picker, %s, that picks a %s on %j",
	(tracker, name, noun, contexts, component) => {
		expect(getWizardsForSystem(tracker)).toEqual([
			expect.objectContaining({ name, noun, component }),
		]);
		expect(
			(["team", "portfolio"] as const).filter(
				(context) => getWizardsForSystem(tracker, context).length > 0,
			),
		).toEqual(contexts);
	},
);
