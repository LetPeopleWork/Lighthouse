import { describe, expect, it } from "vitest";
import { nameOfTracker } from "./nameOfTracker";

describe("nameOfTracker", () => {
	it.each([
		["Jira", "Jira"],
		["AzureDevOps", "Azure DevOps"],
		["Csv", "CSV"],
		["Linear", "Linear"],
		["ServiceNow", "ServiceNow"],
		["KanbanAsCode", "Kanban as Code (git Repo)"],
	] as const)("writes %s as %s", (tracker, written) => {
		expect(nameOfTracker(tracker)).toBe(written);
	});
});
