import { screen, waitFor, within } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import {
	aReportOf,
	CHECKOUT,
	openTheReport,
	openTheReportsTab,
	theReportsAskedFor,
	theServerAnswers,
} from "../../../../tests/MetricsReportKit";
import {
	NO_SECTIONS_YET,
	press,
} from "../../../../tests/SectionsOfAMadeUpType";
import { definitionOf } from "./reportTypes";
import { newThenAndNowDraft } from "./thenAndNow/thenAndNowDraft";

/** "Start from" in the wizard: a choice fills the report in, and only a type that hands in starts offers it. */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const theWizard = () => screen.getByRole("dialog");

const theStarts = () =>
	within(theWizard()).queryByRole("radiogroup", { name: "Start from" });

const startFrom = (user: UserEvent, name: string) =>
	user.click(within(theWizard()).getByRole("radio", { name }));

const theDaysBack = () =>
	within(theWizard()).getByRole("spinbutton", { name: /days back/i });

const theName = () =>
	within(theWizard()).getByRole("textbox", { name: "Name" });

const theFirstStepAfterTheType = async (type: string) => {
	const user = userEvent.setup();
	theServerAnswers(network, {});
	openTheReportsTab(CHECKOUT);
	const create = await screen.findByRole("button", { name: "Create Report" });
	await waitFor(() => expect(create).toBeEnabled());
	await user.click(create);
	await user.click(
		await within(theWizard()).findByRole("radio", {
			name: (name) => name.startsWith(type),
		}),
	);
	await press(user, "Next");
	return user;
};

describe("starting a report from a ready-made template", () => {
	afterEach(() => {
		delete definitionOf("then-and-now").starts;
	});

	it("fills in days, sections and name, replaces them on another choice, and leaves all of it to the user", async () => {
		const user = await theFirstStepAfterTheType("Metrics");
		expect(theStarts()).toBeInTheDocument();
		for (const name of ["Daily", "How are we doing?", "Empty"]) {
			expect(
				within(theWizard()).getByRole("radio", { name }),
			).toBeInTheDocument();
		}

		await startFrom(user, "How are we doing?");
		await startFrom(user, "Are we predictable?");

		expect(screen.getAllByRole("dialog")).toHaveLength(1);
		expect(theDaysBack()).toHaveValue(90);
		await user.clear(theDaysBack());
		await user.type(theDaysBack(), "45");
		await press(user, "Next");
		expect(theName()).toHaveValue("Are we predictable?");
		await user.clear(theName());
		await user.type(theName(), "Ours");
		await press(user, "Create");
		await waitFor(() => expect(theReportsAskedFor(network)).toHaveLength(1));

		const asked = theReportsAskedFor(network)[0].report as {
			name: string;
			metrics: { daysBack: number; sections: { chart: string }[] };
		};
		expect(asked.name).toBe("Ours");
		expect(asked.metrics.daysBack).toBe(45);
		expect(asked.metrics.sections.map(({ chart }) => chart)).toEqual([
			"cycle-time-scatterplot",
			"within-sle-over-time",
			"throughput-process-behaviour",
			"cycle-time-process-behaviour",
			"predictability-score",
		]);
		expect(JSON.stringify(asked)).not.toMatch(/"start/i);
	});

	it("leaves a report without sections when Empty is chosen after a template", async () => {
		const user = await theFirstStepAfterTheType("Metrics");

		await startFrom(user, "How are we doing?");
		await startFrom(user, "Empty");
		await press(user, "Next");

		expect(within(theWizard()).getByText(NO_SECTIONS_YET)).toBeVisible();
	});

	it("is offered for whichever type hands in starts, and for no type without", async () => {
		const without = await theFirstStepAfterTheType("Then & Now");
		expect(theStarts()).not.toBeInTheDocument();
		await press(without, "Cancel");
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

		definitionOf("then-and-now").starts = [
			{
				key: "made-up",
				name: "A made-up start",
				draft: () => ({ ...newThenAndNowDraft(), name: "Made up" }),
			},
		];
		await without.click(screen.getByRole("button", { name: "Create Report" }));
		await without.click(
			await within(theWizard()).findByRole("radio", {
				name: (name) => name.startsWith("Then & Now"),
			}),
		);
		await press(without, "Next");
		await startFrom(without, "A made-up start");
		await press(without, "Next");

		expect(theName()).toHaveValue("Made up");
	});

	it("is not offered when an existing report is edited", async () => {
		const user = userEvent.setup();
		theServerAnswers(network, { report: aReportOf("throughput") });
		openTheReport();

		await user.click(
			await screen.findByRole("button", { name: "Edit report" }),
		);
		await within(theWizard()).findByRole("textbox", { name: "Name" });
		await press(user, "Back");
		expect(theDaysBack()).toBeVisible();

		expect(theStarts()).not.toBeInTheDocument();
	});
});
