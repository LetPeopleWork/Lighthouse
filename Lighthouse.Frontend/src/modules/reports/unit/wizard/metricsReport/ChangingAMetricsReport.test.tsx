import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, onTestFinished, vi } from "vitest";
import {
	enterDaysBack,
	enterName,
	openTheReport,
	openTheReportAtItsAddress,
	openTheReportsTab,
	theChangedReport,
	theDaysBack,
	theListedCharts,
	theMoveUpButtonAt,
	theName,
	theNamesOfWhatWasSent,
	theRemoveButtonAt,
	theSavesSent,
	theServerHolds,
	theStoredReport,
	theWizard,
} from "../../../../../tests/ChangedMetricsReportKit";
import { inSequence } from "../../../../../tests/inSequence";
import { STALE_SAVE } from "../../../../../tests/ReportsTestKit";
import {
	closeThePicker,
	INCLUDE_NOTES,
	openThePicker,
	press,
	WITH_NAMES,
} from "../../../../../tests/SectionsOfAMadeUpType";

/**
 * Changing a metrics report: the wizard opens on what is stored, from the page of the report or from the list. What it
 * sends is read off the request that leaves the browser.
 */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const SCATTERPLOT = "Cycle Time Scatterplot";
const AGING = "Work Item Aging";
const CHECKOUT = { level: 1, number: 7 };
const TOKEN_AS_READ = "11111111-1111-1111-1111-111111111111";

const pressEdit = async (name: string) => {
	const user = userEvent.setup();
	await user.click(await screen.findByRole("button", { name }));
	await waitFor(() => expect(theName()).toBeVisible());
	return user;
};

const editFromThePage = () => {
	openTheReport();
	return pressEdit("Edit report");
};

const theWizardIsClosed = () =>
	waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

/** Notes whether these words are ever on the page from now on, however shortly. */
const everSaid = (words: string) => {
	let isSaid = false;
	const watcher = new MutationObserver(() => {
		isSaid ||= (document.body.textContent ?? "").includes(words);
	});
	watcher.observe(document.body, {
		subtree: true,
		childList: true,
		characterData: true,
	});
	onTestFinished(() => watcher.disconnect());
	return () => isSaid;
};

beforeEach(() => {
	network.mockReset();
});

describe("Changing a metrics report", () => {
	it("opens on the stored charts, notes choice, days and name, keeps that name when the days change, and locks the type", async () => {
		theServerHolds(network, {
			report: {
				...theStoredReport,
				name: "Metrics, last 45 days",
				metrics: {
					...theStoredReport.metrics,
					daysBack: 45,
					from: "2026-08-19",
				},
			},
		});
		const user = await editFromThePage();

		expect(theListedCharts()).toEqual([SCATTERPLOT, AGING, `${SCATTERPLOT} 2`]);
		expect(theName()).toHaveValue("Metrics, last 45 days");
		expect(screen.getByRole("checkbox", { name: INCLUDE_NOTES })).toBeChecked();
		expect(screen.getByRole("checkbox", { name: WITH_NAMES })).toBeChecked();

		await press(user, "Back");
		expect(theDaysBack()).toHaveDisplayValue("45");
		enterDaysBack("30");
		await press(user, "Next");
		expect(theName()).toHaveValue("Metrics, last 45 days");

		await press(user, "Back");
		await press(user, "Back");
		for (const type of within(theWizard()).getAllByRole("radio")) {
			expect(type).toBeDisabled();
		}
		expect(
			within(theWizard()).getByRole("radio", { name: /^Metrics/ }),
		).toBeChecked();
	});

	it("sends the new days and the charts as they are listed, by their ids where they were stored, and shows the report as saved", async () => {
		theServerHolds(network, {
			report: theStoredReport,
			saves: [theChangedReport],
		});
		const user = await editFromThePage();

		await user.click(theMoveUpButtonAt(2));
		await user.click(theRemoveButtonAt(3));
		expect(theListedCharts()).toEqual([AGING, SCATTERPLOT]);
		await openThePicker(user);
		await press(user, `Add ${SCATTERPLOT}`);
		await closeThePicker(user);
		expect(theListedCharts()).toEqual([AGING, SCATTERPLOT, `${SCATTERPLOT} 2`]);
		enterName("How we did");
		await press(user, "Back");
		enterDaysBack("60");
		await press(user, "Next");
		await press(user, "Save");

		await theWizardIsClosed();
		expect(theSavesSent(network)).toEqual([
			{
				unit: CHECKOUT,
				id: 5,
				edit: {
					name: "How we did",
					shownMetricKeys: [],
					concurrencyToken: TOKEN_AS_READ,
					metrics: {
						daysBack: 60,
						sections: [
							{ id: "s2", chart: "work-item-aging" },
							{ id: "s1", chart: "cycle-time-scatterplot" },
							{ chart: "cycle-time-scatterplot" },
						],
					},
				},
			},
		]);
		expect(
			await screen.findByText("Last 60 days, 4 Aug to 2 Oct 2026"),
		).toBeVisible();
		expect(screen.getByText("How we did")).toBeVisible();
		expect(
			screen
				.getAllByText(new RegExp(`^(${SCATTERPLOT}|${AGING})( 2)?$`))
				.map(({ textContent }) => textContent),
		).toEqual([AGING, SCATTERPLOT, `${SCATTERPLOT} 2`]);
	});

	it("renames the report from the list, and says nothing about its days and charts", async () => {
		theServerHolds(network, {
			report: theStoredReport,
			saves: [{ ...theStoredReport, name: "Flow review" }],
		});
		openTheReportsTab();
		const user = await pressEdit("Edit How we are doing");

		expect(theListedCharts()).toEqual([SCATTERPLOT, AGING, `${SCATTERPLOT} 2`]);
		expect(theName()).toHaveValue("How we are doing");
		enterName("Flow review");
		await press(user, "Save");

		await theWizardIsClosed();
		expect(theSavesSent(network)).toEqual([
			{
				unit: CHECKOUT,
				id: 5,
				edit: {
					name: "Flow review",
					shownMetricKeys: [],
					concurrencyToken: TOKEN_AS_READ,
				},
			},
		]);
		expect(
			await screen.findByRole("link", { name: "Flow review" }),
		).toBeVisible();
	});

	it("says why a save was refused and keeps what was entered, also when somebody else changed the report meanwhile", async () => {
		const aSectionIsWrong = /^(?!.*couldn't be saved).*section/i;
		const refusals: [string, string | RegExp][] = [
			["UNKNOWN_SECTION", aSectionIsWrong],
			["DUPLICATE_SECTION", aSectionIsWrong],
			["CHANGED_MEANWHILE", STALE_SAVE],
		];
		theServerHolds(network, {
			report: theStoredReport,
			saves: refusals.map(([reason]) => reason),
		});
		const user = await editFromThePage();
		await user.click(theRemoveButtonAt(1));
		enterName("Flow review");

		const save = within(theWizard()).getByRole("button", { name: "Save" });
		await inSequence(refusals, async ([reason, words]) => {
			await user.click(save);
			await waitFor(() => expect(save).toBeEnabled());
			expect(screen.getByRole("alert"), reason).toHaveTextContent(words);
		});

		expect(theListedCharts()).toEqual([AGING, SCATTERPLOT]);
		expect(theName()).toHaveValue("Flow review");
		const [first, ...later] = theSavesSent(network);
		expect(first.edit).toMatchObject({
			name: "Flow review",
			metrics: { sections: [{ id: "s2" }, { id: "s3" }] },
		});
		expect(later).toEqual([first, first]);
	});
});

describe("Deleting a metrics report on its own page", () => {
	it("leads to the list without it, and neither asks for it again nor says that it no longer exists", async () => {
		theServerHolds(network, { report: theStoredReport });
		openTheReportAtItsAddress();
		const user = userEvent.setup();
		const isSaidToBeGone = everSaid("This report no longer exists.");
		await user.click(await screen.findByRole("button", { name: "Delete" }));

		await user.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: "Delete",
			}),
		);

		expect(
			await screen.findByRole("button", { name: "Create Report" }),
		).toBeVisible();
		await waitFor(() =>
			expect(screen.queryByText(theStoredReport.name)).toBeNull(),
		);
		const sent = theNamesOfWhatWasSent(network);
		const afterTheDelete = sent.slice(sent.indexOf("DeleteReport") + 1);
		expect(sent).toContain("DeleteReport");
		expect(afterTheDelete).not.toContain("Report");
		expect(isSaidToBeGone()).toBe(false);
	});
});
