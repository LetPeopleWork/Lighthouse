import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import UpdateQuestion, {
	type WhatChanges,
	type WhyUpdate,
} from "./UpdateQuestion";

const { words } = vi.hoisted(() => ({
	words: { current: {} as Record<string, string> },
}));

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => words.current[key] ?? key,
	}),
}));

const TheDefaultWords = {
	team: "Team",
	teams: "Teams",
	portfolio: "Portfolio",
	portfolios: "Portfolios",
	features: "Features",
};

const SquadsAndPrograms = {
	team: "Squad",
	teams: "Squads",
	portfolio: "Program",
	portfolios: "Programs",
};

const UntilUpdated =
	"Their parents change only once they have been updated. Save only: they change at their next scheduled update.";

const UntilDependenciesUpdated =
	"Their dependencies change only once they have been updated. Save only: they change at their next scheduled update.";

const UntilSizesUpdated =
	"Their Features' sizes change only once they have been updated. Save only: they change at their next scheduled update.";

const UntilOwnersUpdated =
	"Their Features' owners change only once they have been updated. Save only: they change at their next scheduled update.";

const askBecause = (why: WhyUpdate) => {
	const answers = {
		onUpdate: vi.fn(async () => {}),
		onSaveOnly: vi.fn(async () => {}),
		onCancel: vi.fn(),
	};
	render(<UpdateQuestion open why={why} {...answers} />);
	return answers;
};

const theDefaultsChanged = (
	teams: number,
	portfolios: number,
	setting = "Parent sources",
	change: WhatChanges = "parents",
): WhyUpdate => ({ because: "defaults", teams, portfolios, setting, change });

describe("UpdateQuestion", () => {
	beforeEach(() => {
		words.current = TheDefaultWords;
	});

	describe("when a followed default changed", () => {
		it.each([
			{
				case: "one Team",
				terms: TheDefaultWords,
				why: theDefaultsChanged(1, 0),
				title: "Update 1 Team and 0 Portfolios?",
				says: `1 Team follows the Parent sources default. ${UntilUpdated}`,
			},
			{
				case: "one Portfolio",
				terms: TheDefaultWords,
				why: theDefaultsChanged(0, 1),
				title: "Update 0 Teams and 1 Portfolio?",
				says: `1 Portfolio follows the Parent sources default. ${UntilUpdated}`,
			},
			{
				case: "three Portfolios",
				terms: TheDefaultWords,
				why: theDefaultsChanged(0, 3),
				title: "Update 0 Teams and 3 Portfolios?",
				says: `3 Portfolios follow the Parent sources default. ${UntilUpdated}`,
			},
			{
				case: "the Dependency Field default",
				terms: TheDefaultWords,
				why: theDefaultsChanged(0, 2, "Dependency Field", "dependencies"),
				title: "Update 0 Teams and 2 Portfolios?",
				says: `2 Portfolios follow the Dependency Field default. ${UntilDependenciesUpdated}`,
			},
			{
				case: "the Size Estimate Field default",
				terms: TheDefaultWords,
				why: theDefaultsChanged(0, 2, "Size Estimate Field", "sizes"),
				title: "Update 0 Teams and 2 Portfolios?",
				says: `2 Portfolios follow the Size Estimate Field default. ${UntilSizesUpdated}`,
			},
			{
				case: "the Size Estimate Field default, with renamed Features",
				terms: { ...SquadsAndPrograms, features: "Epics" },
				why: theDefaultsChanged(0, 1, "Size Estimate Field", "sizes"),
				title: "Update 0 Squads and 1 Program?",
				says: `1 Program follows the Size Estimate Field default. Their Epics' sizes change only once they have been updated. Save only: they change at their next scheduled update.`,
			},
			{
				case: "the Feature Owner Field default",
				terms: TheDefaultWords,
				why: theDefaultsChanged(0, 2, "Feature Owner Field", "owners"),
				title: "Update 0 Teams and 2 Portfolios?",
				says: `2 Portfolios follow the Feature Owner Field default. ${UntilOwnersUpdated}`,
			},
			{
				case: "the Feature Owner Field default, with renamed Features",
				terms: { ...SquadsAndPrograms, features: "Epics" },
				why: theDefaultsChanged(0, 1, "Epic Owner Field", "owners"),
				title: "Update 0 Squads and 1 Program?",
				says: `1 Program follows the Epic Owner Field default. Their Epics' owners change only once they have been updated. Save only: they change at their next scheduled update.`,
			},
			{
				case: "renamed Teams",
				terms: SquadsAndPrograms,
				why: theDefaultsChanged(2, 0),
				title: "Update 2 Squads and 0 Programs?",
				says: `2 Squads follow the Parent sources default. ${UntilUpdated}`,
			},
			{
				case: "the Feature Owner Field default, with Features renamed to a plural without an s",
				terms: { ...TheDefaultWords, features: "Staff" },
				why: theDefaultsChanged(0, 1, "Staff Owner Field", "owners"),
				title: "Update 0 Teams and 1 Portfolio?",
				says: `1 Portfolio follows the Staff Owner Field default. Their Staff's owners change only once they have been updated. Save only: they change at their next scheduled update.`,
			},
			{
				case: "one Estimation default",
				terms: TheDefaultWords,
				why: { because: "estimation", teams: 2, portfolios: 0 },
				title: "Change the Estimation default?",
				says: "2 Teams follow it; they show the new estimation the next time their pages load.",
			},
		] as {
			case: string;
			terms: Record<string, string>;
			why: WhyUpdate;
			title: string;
			says: string;
		}[])("$case: asks $title", ({ terms, why, title, says }) => {
			words.current = terms;

			askBecause(why);

			expect(
				screen.getByRole("dialog", { name: title }),
			).toHaveAccessibleDescription(says);
		});
	});

	describe("when an Additional Field changed", () => {
		const UntilFieldsFilled = (team: string, portfolio: string) =>
			`You changed the Additional Fields. Their values only fill in once each ${team} and ${portfolio} on this connection has been updated. Save only: they fill in with the next scheduled update instead.`;

		it.each([
			{
				case: "one of each",
				terms: TheDefaultWords,
				teams: 1,
				portfolios: 1,
				title: "Update 1 Team and 1 Portfolio?",
			},
			{
				case: "Squads and Programs",
				terms: SquadsAndPrograms,
				teams: 4,
				portfolios: 2,
				title: "Update 4 Squads and 2 Programs?",
			},
			{
				case: "one Squad and one Program",
				terms: SquadsAndPrograms,
				teams: 1,
				portfolios: 1,
				title: "Update 1 Squad and 1 Program?",
			},
			{
				case: "no Portfolio",
				terms: TheDefaultWords,
				teams: 3,
				portfolios: 0,
				title: "Update 3 Teams and 0 Portfolios?",
			},
			{
				case: "no Team",
				terms: TheDefaultWords,
				teams: 0,
				portfolios: 2,
				title: "Update 0 Teams and 2 Portfolios?",
			},
		])(
			"with $case it asks $title and names the words this instance uses",
			({ terms, teams, portfolios, title }) => {
				words.current = terms;

				askBecause({ because: "fields", teams, portfolios });

				expect(
					screen.getByRole("dialog", { name: title }),
				).toHaveAccessibleDescription(
					UntilFieldsFilled(terms.team, terms.portfolio),
				);
			},
		);
	});

	describe("its answers", () => {
		it.each([
			{ answer: "Cancel", called: "onCancel" },
			{ answer: "Save only", called: "onSaveOnly" },
			{ answer: "Save and update", called: "onUpdate" },
		] as const)("$answer calls $called alone", async ({ answer, called }) => {
			const answers = askBecause(theDefaultsChanged(3, 0));

			fireEvent.click(
				screen.getByRole("button", { name: new RegExp(`^${answer}$`) }),
			);

			await waitFor(() => expect(answers[called]).toHaveBeenCalledTimes(1));
			for (const [name, callback] of Object.entries(answers)) {
				if (name !== called) {
					expect(callback).not.toHaveBeenCalled();
				}
			}
		});
	});

	it("names no follower for a level that holds no Team or Portfolio yet", () => {
		askBecause({ because: "estimation", teams: 0, portfolios: 0 });

		expect(screen.getByRole("dialog")).toHaveAccessibleDescription(
			/^follow it;/,
		);
	});
});
