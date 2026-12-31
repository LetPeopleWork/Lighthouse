import { describe, expect, it } from "vitest";
import type { WorkTrackingSystemType } from "../../models/WorkTracking/WorkTrackingSystemConnection";
import BoardWizard from "./BoardWizard";
import CsvUploadWizard from "./CsvUploadWizard";
import dataRetrievalWizards, {
	getWizardsForSystem,
} from "./DataRetrievalWizardRegistry";

describe("DataRetrievalWizardRegistry", () => {
	describe("dataRetrievalWizards array", () => {
		it("should contain the CSV upload wizard, Jira, ADO, Linear team, and Linear states wizards", () => {
			expect(dataRetrievalWizards).toHaveLength(5);

			const csvWizard = dataRetrievalWizards.find((w) => w.id === "csv.upload");
			expect(csvWizard).toBeDefined();
			expect(csvWizard?.name).toBe("Select CSV File");
			expect(csvWizard?.applicableSystemTypes).toContain("Csv");
			expect(csvWizard?.applicableSettingsContexts).toEqual([
				"team",
				"portfolio",
			]);
			expect(csvWizard?.component).toBe(CsvUploadWizard);

			const jiraWizard = dataRetrievalWizards.find(
				(w) => w.id === "jira.board",
			);
			expect(jiraWizard).toBeDefined();
			expect(jiraWizard?.name).toBe("Select Jira Board");
			expect(jiraWizard?.applicableSystemTypes).toContain("Jira");
			expect(jiraWizard?.applicableSettingsContexts).toEqual([
				"team",
				"portfolio",
			]);
			expect(jiraWizard?.component).toBe(BoardWizard);

			const adoWizard = dataRetrievalWizards.find((w) => w.id === "ado.board");
			expect(adoWizard).toBeDefined();
			expect(adoWizard?.name).toBe("Select Azure DevOps Board");
			expect(adoWizard?.applicableSystemTypes).toContain("AzureDevOps");
			expect(adoWizard?.applicableSettingsContexts).toEqual([
				"team",
				"portfolio",
			]);
			expect(adoWizard?.component).toBe(BoardWizard);

			const linearTeamWizard = dataRetrievalWizards.find(
				(w) => w.id === "linear.team",
			);
			expect(linearTeamWizard).toBeDefined();
			expect(linearTeamWizard?.name).toBe("Select Linear Team");
			expect(linearTeamWizard?.applicableSystemTypes).toContain("Linear");
			expect(linearTeamWizard?.applicableSettingsContexts).toEqual(["team"]);
			expect(linearTeamWizard?.component).toBe(BoardWizard);
		});

		it("should have valid wizard structure", () => {
			for (const wizard of dataRetrievalWizards) {
				expect(wizard).toHaveProperty("id");
				expect(wizard).toHaveProperty("name");
				expect(wizard).toHaveProperty("applicableSystemTypes");
				expect(wizard).toHaveProperty("applicableSettingsContexts");
				expect(wizard).toHaveProperty("component");

				expect(typeof wizard.id).toBe("string");
				expect(typeof wizard.name).toBe("string");
				expect(Array.isArray(wizard.applicableSystemTypes)).toBe(true);
				expect(Array.isArray(wizard.applicableSettingsContexts)).toBe(true);
				expect(typeof wizard.component).toBe("function");
			}
		});
	});

	it.each([
		["csv.upload", "CSV File"],
		["jira.board", "Board"],
		["ado.board", "Board"],
		["linear.team", "Team"],
		["servicenow.board", "Board"],
	])("the picker %s calls what it picks a %s", (id, noun) => {
		expect(dataRetrievalWizards.find((wizard) => wizard.id === id)?.noun).toBe(
			noun,
		);
	});

	describe("getWizardsForSystem", () => {
		it("should return CSV wizard for Csv system type", () => {
			const wizards = getWizardsForSystem("Csv");

			expect(wizards).toHaveLength(1);
			expect(wizards[0].id).toBe("csv.upload");
			expect(wizards[0].name).toBe("Select CSV File");
		});

		it("should return Jira board wizard for Jira system type", () => {
			const wizards = getWizardsForSystem("Jira");

			expect(wizards).toHaveLength(1);
			expect(wizards[0].id).toBe("jira.board");
			expect(wizards[0].name).toBe("Select Jira Board");
		});

		it("should return Linear wizards for Linear system type", () => {
			const wizards = getWizardsForSystem("Linear");

			expect(wizards).toHaveLength(1);
			expect(wizards[0].id).toBe("linear.team");
			expect(wizards[0].name).toBe("Select Linear Team");
		});

		it("should return only team wizards for Linear when settingsContext is team", () => {
			const wizards = getWizardsForSystem("Linear", "team");

			expect(wizards).toHaveLength(1);
			expect(wizards[0].id).toBe("linear.team");
		});

		it("should filter wizards based on applicable system types", () => {
			const systemTypes: WorkTrackingSystemType[] = [
				"Csv",
				"Jira",
				"AzureDevOps",
				"Linear",
			];

			for (const systemType of systemTypes) {
				const wizards = getWizardsForSystem(systemType);

				for (const wizard of wizards) {
					expect(wizard.applicableSystemTypes).toContain(systemType);
				}
			}
		});

		it("should return wizards that match the system type in applicableSystemTypes", () => {
			const csvWizards = getWizardsForSystem("Csv");

			for (const wizard of csvWizards) {
				expect(wizard.applicableSystemTypes.includes("Csv")).toBe(true);
			}
		});

		it("should not return wizards that don't match the system type", () => {
			const jiraWizards = getWizardsForSystem("Jira");
			const adoWizards = getWizardsForSystem("AzureDevOps");

			// CSV wizard should not be returned for Jira or ADO
			for (const wizard of jiraWizards) {
				expect(wizard.id).not.toBe("csv.upload");
			}

			for (const wizard of adoWizards) {
				expect(wizard.id).not.toBe("csv.upload");
			}
		});

		it("should handle multiple applicable system types for a wizard", () => {
			// Test the logic works correctly even if a wizard has multiple system types
			const csvWizard = dataRetrievalWizards.find((w) => w.id === "csv.upload");

			expect(csvWizard).toBeDefined();
			expect(Array.isArray(csvWizard?.applicableSystemTypes)).toBe(true);
		});

		it("should return consistent results for the same system type", () => {
			const wizards1 = getWizardsForSystem("Csv");
			const wizards2 = getWizardsForSystem("Csv");

			expect(wizards1).toHaveLength(wizards2.length);
			expect(wizards1.map((w) => w.id)).toEqual(wizards2.map((w) => w.id));
		});

		it("should not mutate the original wizards array", () => {
			const originalLength = dataRetrievalWizards.length;
			const originalIds = dataRetrievalWizards.map((w) => w.id);

			getWizardsForSystem("Csv");
			getWizardsForSystem("Jira");
			getWizardsForSystem("AzureDevOps");

			expect(dataRetrievalWizards).toHaveLength(originalLength);
			expect(dataRetrievalWizards.map((w) => w.id)).toEqual(originalIds);
		});

		it("should handle edge case with empty applicableSystemTypes", () => {
			// This tests the filter logic handles wizards correctly
			const wizards = getWizardsForSystem("Csv");

			// All returned wizards should have Csv in their applicableSystemTypes
			for (const wizard of wizards) {
				expect(wizard.applicableSystemTypes.length).toBeGreaterThan(0);
				expect(wizard.applicableSystemTypes).toContain("Csv");
			}
		});
	});

	// Story #5610 slice 02, AC-B1 / DD-1 / ADR-125 decision 1. A ServiceNow shop's team boundary
	// already exists as a Visual Task Board, and the picker for it is one row here pointing at the
	// same dialog Jira, Azure DevOps and Linear already use.
	describe("picking a ServiceNow board", () => {
		it("is offered to a team", () => {
			const wizards = getWizardsForSystem("ServiceNow", "team");

			expect(wizards.map((wizard) => wizard.id)).toContain("servicenow.board");
			expect(
				wizards.find((wizard) => wizard.id === "servicenow.board")?.component,
			).toBe(BoardWizard);
		});

		// ServiceNow portfolios render no query field at all, so a picker there would fill in
		// something nobody can see.
		it("is not offered to a portfolio", () => {
			expect(getWizardsForSystem("ServiceNow", "portfolio")).toHaveLength(0);
		});
	});

	describe("Registry extensibility", () => {
		it("should allow for future wizard additions", () => {
			// The structure supports adding more wizards
			expect(Array.isArray(dataRetrievalWizards)).toBe(true);

			// Verify the getWizardsForSystem function can handle multiple wizards
			const wizardsForCsv = getWizardsForSystem("Csv");
			expect(Array.isArray(wizardsForCsv)).toBe(true);
		});

		it("should maintain wizard interface contract", () => {
			for (const wizard of dataRetrievalWizards) {
				// Each wizard must have these required properties
				expect(wizard.id).toBeTruthy();
				expect(wizard.name).toBeTruthy();
				expect(wizard.applicableSystemTypes.length).toBeGreaterThan(0);
				expect(wizard.applicableSettingsContexts.length).toBeGreaterThan(0);
				expect(wizard.component).toBeTruthy();
			}
		});
	});
});
