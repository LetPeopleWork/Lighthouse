import { describe, expect, it } from "vitest";
import {
	DEPENDENCY_FIELD_DOCS,
	PORTFOLIO_PARENT_OVERRIDE_DOCS,
	TEAM_PARENT_OVERRIDE_DOCS,
} from "../../../tests/FieldTipsTestKit";
import { directionTip, parentSourcesTip } from "./fieldDirectionTips";

const TheProductsWords = { feature: "Feature", workItem: "Work Item" };

describe("the tip beside a setting whose field reads one end of a link", () => {
	it("gives Jira's example for the Teams' Parent sources and leads to the Team docs", () => {
		const tip = parentSourcesTip(
			"parentOverrideForTeams",
			"Jira",
			TheProductsWords,
		);

		expect(tip.text).toMatch(/is caused by/);
		expect(tip.learnMoreUrl).toBe(TEAM_PARENT_OVERRIDE_DOCS);
	});

	it.each(["parentOverrideForTeams", "parentOverrideForPortfolios"] as const)(
		"says which row of the %s list is Jira's own parent, because the list has no None",
		(setting) => {
			const tip = parentSourcesTip(setting, "Jira", TheProductsWords);

			expect(tip.text).toContain(
				"The first source that has a value gives the parent. Parent (default) is the parent Jira itself records.",
			);
			expect(tip.text).not.toMatch(/None/);
		},
	);

	it("leads the Portfolios' Parent sources tip to the Portfolio docs", () => {
		expect(
			parentSourcesTip("parentOverrideForPortfolios", "Jira", TheProductsWords)
				.learnMoreUrl,
		).toBe(PORTFOLIO_PARENT_OVERRIDE_DOCS);
	});

	it("asks a Jira admin for is blocked by in the Dependency tip, and leads to the Dependency Field docs", () => {
		const tip = directionTip(
			"dependencyFieldForPortfolios",
			"Jira",
			TheProductsWords,
		);

		expect(tip?.text).toMatch(/is blocked by/);
		expect(tip?.learnMoreUrl).toBe(DEPENDENCY_FIELD_DOCS);
	});

	it("names Predecessor and no Jira phrase in the Dependency tip of an Azure DevOps connection", () => {
		const tip = directionTip(
			"dependencyFieldForPortfolios",
			"AzureDevOps",
			TheProductsWords,
		);

		expect(tip?.text).toMatch(/Predecessor/);
		expect(tip?.text).not.toMatch(/is blocked by/);
	});

	it("speaks in the tenant's own words: a Bet, never a Feature", () => {
		const tip = directionTip("dependencyFieldForPortfolios", "Jira", {
			feature: "Bet",
			workItem: "Ticket",
		});

		expect(tip?.text).toMatch(/Bet/);
		expect(tip?.text).not.toMatch(/Feature/);
	});

	it.each([
		"estimationForTeams",
		"estimationForPortfolios",
		"sizeEstimateFieldForPortfolios",
		"featureOwnerFieldForPortfolios",
	] as const)("gives no tip for %s, whose field reads no link", (setting) => {
		expect(directionTip(setting, "Jira", TheProductsWords)).toBeUndefined();
	});
});
