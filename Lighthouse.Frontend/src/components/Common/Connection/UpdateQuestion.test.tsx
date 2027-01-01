import { fireEvent, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import UpdateQuestion, {
	type WhatChanges,
	type WhyUpdate,
} from "./UpdateQuestion";

const UntilNextUpdate =
	"Save only: they change at their next scheduled update.";

const askBecause = (why: WhyUpdate) => {
	const answers = {
		onUpdate: vi.fn(async () => {}),
		onSaveOnly: vi.fn(async () => {}),
		onCancel: vi.fn(),
	};
	renderWithQueryClient(<UpdateQuestion open why={why} {...answers} />);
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
