import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { deferred } from "../../../tests/HeldMetricsService";
import {
	aReportOf,
	aScreenWith,
	openTheReport,
	PAYMENTS,
	theFlowQuestions,
	theReportOfALaterVersion,
	theSampleReport,
	theSection,
	theServerAnswers,
	theTitlesAmong,
} from "../../../tests/MetricsReportKit";

/**
 * An open metrics report: the charts its creator picked, one below the other, each asked for on its own with the same
 * questions as on the Metrics tab. The report says which days and which charts; it holds no number.
 */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const COMPLETED = "Work Items Completed";
const IN_PROGRESS = "Work Items In Progress Over Time";
const SCATTERPLOT = "Cycle Time Scatterplot";
const PREDICTABILITY = "Predictability Score";
const TITLES = [COMPLETED, IN_PROGRESS, SCATTERPLOT, PREDICTABILITY];

const sectionOf = (title: string) =>
	theSection(
		title,
		TITLES.filter((other) => other !== title),
	);
const inSection = (title: string) => within(sectionOf(title));

const theThroughputIsShown = () =>
	waitFor(() =>
		expect(inSection(COMPLETED).getByText("Total: 3 Work Items")).toBeVisible(),
	);
const theWorkInProgressIsShown = () =>
	waitFor(() =>
		expect(inSection(IN_PROGRESS).getByText("System WIP Limit")).toBeVisible(),
	);
const couldNotLoad = (title: string) =>
	inSection(title).queryByText(/^Could not load\b/);

const nothingFailed = () =>
	expect(screen.queryByText(/^Could not load\b/)).toBeNull();

const questionNames = () => theFlowQuestions(network).map(({ name }) => name);

const thePageReads = () =>
	(document.body.textContent ?? "").replaceAll(/\s+/g, " ");

beforeEach(() => {
	network.mockReset();
	// The browser's own day is months after the report's, as on a machine whose clock is wrong.
	vi.useFakeTimers({ toFake: ["Date"], now: new Date(2027, 2, 1, 12) });
});

afterEach(() => {
	vi.useRealTimers();
	vi.unstubAllGlobals();
});

describe("An open metrics report", () => {
	it("shows its charts in the chosen order, one of them twice, each once under its name in the organisation's words, for the days the server names", async () => {
		theServerAnswers(network, {
			report: theSampleReport,
			renamed: {
				[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
				[TERMINOLOGY_KEYS.WORK_ITEM]: "Ticket",
			},
		});

		openTheReport();
		await screen.findAllByText("Lead Time Scatterplot");
		await waitFor(() => expect(screen.queryByRole("progressbar")).toBeNull());
		nothingFailed();

		expect(
			theTitlesAmong(
				"Lead Time Scatterplot",
				"Lead Time Scatterplot 2",
				"Lead Time",
				"Cycle Time Scatterplot",
				"Cycle Time",
				"Ticket Aging",
				"Work Item Aging",
			),
		).toEqual([
			"Lead Time Scatterplot",
			"Ticket Aging",
			"Lead Time Scatterplot 2",
		]);
		expect(thePageReads()).toContain("Last 90 days, 5 Jul to 2 Oct 2026");
		expect(thePageReads()).toContain("Data updated 2 Oct 2026, 09:00");
		const overARange = theFlowQuestions(network).filter(
			({ variables }) => "from" in variables,
		);
		expect(overARange).not.toHaveLength(0);
		for (const { variables } of overARange) {
			expect(variables).toMatchObject({ from: "2026-07-05", to: "2026-10-02" });
		}
	});

	it("names the charts of a unit on an upper level after that level's own items, and counts them by that word", async () => {
		const unit = deferred<void>();
		theServerAnswers(network, {
			report: aReportOf("throughput", "arrivals", "feature-size"),
			before: (asked) => (asked === "unit" ? unit.promise : undefined),
		});

		openTheReport(PAYMENTS);
		await screen.findByText("Initiatives Completed");
		expect(screen.getByText("Initiatives Size")).toBeVisible();
		expect(screen.getAllByRole("progressbar")).toHaveLength(3);
		unit.resolve();
		await waitFor(() => expect(screen.queryByRole("progressbar")).toBeNull());
		nothingFailed();

		expect(
			theTitlesAmong(
				"Initiatives Completed",
				"Features Completed",
				"Work Items Completed",
				"Initiatives Started",
				"Features Started",
				"Work Items Started",
				"Initiatives Size",
				"Features Size",
			),
		).toEqual([
			"Initiatives Completed",
			"Initiatives Started",
			"Initiatives Size",
		]);
		expect(
			screen.getAllByText(/^Total: /).map(({ textContent }) => textContent),
		).toEqual(["Total: 3 Initiatives", "Total: 3 Initiatives"]);
	});

	it("explains a chart, and has none of the Metrics tab's list, trend and rating", async () => {
		theServerAnswers(network, { report: aReportOf("throughput") });

		openTheReport();
		await screen.findByText(COMPLETED);
		await theThroughputIsShown();

		expect(screen.queryByLabelText("View Data")).toBeNull();
		expect(screen.queryByText(/^(Act|Observe|Sustain)$/)).toBeNull();
		expect(document.querySelector("[data-testid^='widget-trend-']")).toBeNull();
		const info = sectionOf(COMPLETED).querySelector<HTMLElement>(
			"button[aria-haspopup='dialog']",
		);
		expect(info, "the section has no (i)").not.toBeNull();
		fireEvent.click(info as HTMLElement);
		expect(await screen.findByRole("dialog")).toHaveTextContent(
			/closed|completed/i,
		);
	});

	it("shows each section's title and a spinner until its own answer arrives", async () => {
		const unit = deferred<void>();
		const workInProgress = deferred<void>();
		theServerAnswers(network, {
			report: aReportOf("throughput", "work-in-progress-over-time"),
			before: (asked) => {
				if (asked === "unit") return unit.promise;
				if (asked === "WorkInProgress") return workInProgress.promise;
			},
		});

		openTheReport();
		await screen.findByText(COMPLETED);

		for (const title of [COMPLETED, IN_PROGRESS]) {
			expect(inSection(title).getByRole("progressbar")).toBeInTheDocument();
		}
		unit.resolve();
		await theThroughputIsShown();
		expect(inSection(COMPLETED).queryByRole("progressbar")).toBeNull();
		expect(inSection(IN_PROGRESS).getByRole("progressbar")).toBeInTheDocument();
		expect(inSection(IN_PROGRESS).queryByText("System WIP Limit")).toBeNull();
		workInProgress.resolve();
		await theWorkInProgressIsShown();
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(theTitlesAmong(...TITLES)).toEqual([COMPLETED, IN_PROGRESS]);
	});

	it("says which sections could not be loaded while the others show, and Retry asks again only what failed", async () => {
		const failing = new Set(["WorkInProgress", "CycleTimePercentiles"]);
		theServerAnswers(network, {
			report: aReportOf(
				"throughput",
				"work-in-progress-over-time",
				"cycle-time-scatterplot",
			),
			before: (asked) => {
				if (failing.has(asked)) throw new Error("the server is gone");
			},
		});

		openTheReport();
		await screen.findByText(COMPLETED);
		await theThroughputIsShown();
		await waitFor(() => {
			expect(couldNotLoad(IN_PROGRESS)).toBeVisible();
			expect(couldNotLoad(SCATTERPLOT)).toBeVisible();
		});
		expect(couldNotLoad(COMPLETED)).toBeNull();
		expect(
			inSection(COMPLETED).queryByRole("button", { name: "Retry" }),
		).toBeNull();
		expect(theTitlesAmong(...TITLES, "Cycle Time")).toEqual([
			COMPLETED,
			IN_PROGRESS,
			SCATTERPLOT,
		]);
		const askedBefore = questionNames().length;
		failing.clear();
		fireEvent.click(
			inSection(IN_PROGRESS).getByRole("button", { name: "Retry" }),
		);

		await theWorkInProgressIsShown();
		await waitFor(() => expect(couldNotLoad(SCATTERPLOT)).toBeNull());
		expect(
			questionNames()
				.slice(askedBefore)
				.sort((one, other) => one.localeCompare(other)),
		).toEqual(["CycleTimePercentiles", "WorkInProgress"]);
	});

	it("says that every section could not be loaded when the unit cannot be read, until Retry reads it", async () => {
		let isGone = true;
		theServerAnswers(network, {
			report: aReportOf("throughput", "work-in-progress-over-time"),
			before: (asked) => {
				if (asked === "unit" && isGone) throw new Error("the server is gone");
			},
		});

		openTheReport();
		await screen.findByText(COMPLETED);
		await waitFor(() => {
			expect(couldNotLoad(COMPLETED)).toBeVisible();
			expect(couldNotLoad(IN_PROGRESS)).toBeVisible();
		});
		isGone = false;
		fireEvent.click(
			inSection(COMPLETED).getByRole("button", { name: "Retry" }),
		);

		await theThroughputIsShown();
		await theWorkInProgressIsShown();
	});

	it("asks for a section only once it comes within one screen of what is in view", async () => {
		const reader = aScreenWith({
			[COMPLETED]: 0,
			[IN_PROGRESS]: 0.9,
			[PREDICTABILITY]: 3,
		});
		theServerAnswers(network, {
			report: aReportOf(
				"throughput",
				"work-in-progress-over-time",
				"predictability-score",
			),
		});

		openTheReport();
		await screen.findByText(COMPLETED);
		await theThroughputIsShown();
		await theWorkInProgressIsShown();

		expect([...new Set(questionNames())]).toEqual([
			"Throughput",
			"WorkInProgress",
		]);
		expect(
			inSection(PREDICTABILITY).getByRole("progressbar"),
		).toBeInTheDocument();
		await reader.scrollTo(PREDICTABILITY);
		await waitFor(() =>
			expect(inSection(PREDICTABILITY).queryByRole("progressbar")).toBeNull(),
		);
		expect(questionNames().slice(2)).toEqual(["Predictability"]);
		expect(couldNotLoad(PREDICTABILITY)).toBeNull();
	});

	it("says so when this version knows none of its sections", async () => {
		theServerAnswers(network, { report: theReportOfALaterVersion });

		openTheReport();

		expect(
			await screen.findByText(
				"This version can show none of the sections of this report.",
			),
		).toBeVisible();
	});
});
