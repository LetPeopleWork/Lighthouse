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
};

const SquadsAndPrograms = {
	team: "Squad",
	teams: "Squads",
	portfolio: "Program",
	portfolios: "Programs",
};

const UntilNextUpdate =
	"Save only: they change at their next scheduled update.";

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
	units: string,
	setting = "Parent sources",
	change: WhatChanges = "parents",
	items = "Features",
): WhyUpdate => ({
	because: "defaults",
	units,
	items,
	setting: `${units} level's ${setting}`,
	change,
});

describe("UpdateQuestion", () => {
	beforeEach(() => {
		words.current = TheDefaultWords;
	});

	describe("when a followed default changed", () => {
		it.each([
			{
				why: theDefaultsChanged("Teams"),
				title: "Update the Teams that follow this default?",
				says: `This updates the Teams that follow the Teams level's Parent sources default. Their parents change only once they have been updated. ${UntilNextUpdate}`,
			},
			{
				why: theDefaultsChanged("Portfolios", "Dependency", "dependencies"),
				title: "Update the Portfolios that follow this default?",
				says: `This updates the Portfolios that follow the Portfolios level's Dependency default. Their dependencies change only once they have been updated. ${UntilNextUpdate}`,
			},
			{
				why: theDefaultsChanged("Teams", "Size Estimate", "sizes"),
				title: "Update the Teams that follow this default?",
				says: `This updates the Teams that follow the Teams level's Size Estimate default. Their Features' sizes change only once they have been updated. ${UntilNextUpdate}`,
			},
			{
				why: theDefaultsChanged(
					"Strategies",
					"Size Estimate",
					"sizes",
					"Initiatives",
				),
				title: "Update the Strategies that follow this default?",
				says: `This updates the Strategies that follow the Strategies level's Size Estimate default. Their Initiatives' sizes change only once they have been updated. ${UntilNextUpdate}`,
			},
			{
				why: theDefaultsChanged("Programs", "Epic Owner", "owners", "Staff"),
				title: "Update the Programs that follow this default?",
				says: `This updates the Programs that follow the Programs level's Epic Owner default. Their Staff's owners change only once they have been updated. ${UntilNextUpdate}`,
			},
			{
				why: {
					because: "estimation",
					units: "Squads",
				} satisfies WhyUpdate,
				title: "Change the Estimation default?",
				says: "The Squads that follow it show the new estimation the next time their pages load.",
			},
		] as { why: WhyUpdate; title: string; says: string }[])(
			"asks $title and says $says",
			({ why, title, says }) => {
				askBecause(why);

				expect(
					screen.getByRole("dialog", { name: title }),
				).toHaveAccessibleDescription(says);
			},
		);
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
			const answers = askBecause(theDefaultsChanged("Teams"));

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
});
