import { describe, expect, it } from "vitest";
import { theTrackersOwn } from "./parentSources";

describe("whose parent a tracker's own entry reads", () => {
	it.each([
		["Jira", "Jira's own"],
		["AzureDevOps", "Azure DevOps' own"],
		["Csv", "CSV's own"],
	] as const)("names %s as %s", (tracker, words) => {
		expect(theTrackersOwn(tracker)).toBe(words);
	});
});
