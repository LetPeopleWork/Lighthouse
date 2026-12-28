import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IWithinSleInfo } from "../../../../models/Metrics/WithinSleInfo";
import WithinSleBody from "./WithinSleBody";

const theWordsOnThePage = vi.hoisted(() => ({
	terms: {} as Record<string, string>,
}));

vi.mock("../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => theWordsOnThePage.terms[key] ?? key,
	}),
}));

const productDefaults = {
	workItem: "Work Item",
	workItems: "Work Items",
	sle: "SLE",
	cycleTime: "Cycle Time",
};

const elevenClosedEightWithinTenDays: IWithinSleInfo = {
	verdict: "Measured",
	closedCount: 11,
	withinCount: 8,
	slePercentile: 70,
	sleDays: 10,
	sharePercent: 72.7,
	comparison: { direction: "none", metricLabel: "Within SLE", detailRows: [] },
};

const show = (info: IWithinSleInfo) => render(<WithinSleBody info={info} />);

describe("the share of Work Items within the SLE", () => {
	beforeEach(() => {
		theWordsOnThePage.terms = { ...productDefaults };
	});

	it("shows the share within the SLE with its counts, the sentence and the target", () => {
		show(elevenClosedEightWithinTenDays);

		expect(screen.getByText("72.7 % (8 / 11)")).toBeInTheDocument();
		expect(
			screen.getByText("of Work Items closed within 10 days or less"),
		).toBeInTheDocument();
		expect(screen.getByText("Target 70 %")).toBeInTheDocument();
	});

	it("names the Work Items in the words the reader configured", () => {
		theWordsOnThePage.terms = { ...productDefaults, workItems: "Tickets" };

		show(elevenClosedEightWithinTenDays);

		expect(
			screen.getByText("of Tickets closed within 10 days or less"),
		).toBeInTheDocument();
		expect(screen.queryByText(/Work Items/)).not.toBeInTheDocument();
	});

	it("shows the share the server answered and never counts again", () => {
		show({
			...elevenClosedEightWithinTenDays,
			sharePercent: 66.7,
			withinCount: 5,
			closedCount: 7,
			slePercentile: 85,
			sleDays: 6,
		});

		expect(screen.getByText("66.7 % (5 / 7)")).toBeInTheDocument();
		expect(
			screen.getByText("of Work Items closed within 6 days or less"),
		).toBeInTheDocument();
		expect(screen.getByText("Target 85 %")).toBeInTheDocument();
	});

	it.each([
		["at the target", 70, "green"],
		["just below the target", 69, "amber"],
		["more than 20 points below the target", 49, "red"],
	])("colours a share %s", (_name, sharePercent, expected) => {
		show({ ...elevenClosedEightWithinTenDays, sharePercent });

		expect(screen.getByTestId("within-sle-share")).toHaveAttribute(
			"data-rag",
			expected,
		);
	});

	const { comparison } = elevenClosedEightWithinTenDays;

	it.each<[string, RegExp, IWithinSleInfo]>([
		[
			"no SLE is set",
			/define one in settings/,
			{ verdict: "NoSle", closedCount: 11, withinCount: 0, comparison },
		],
		[
			"too few closed",
			/too few to judge \(needs at least 5\)/,
			{
				verdict: "TooFew",
				closedCount: 3,
				withinCount: 1,
				slePercentile: 70,
				sleDays: 10,
				comparison,
			},
		],
	])("says why there is no share when %s", (_name, reason, info) => {
		show(info);

		expect(screen.getByText(reason)).toBeInTheDocument();
		expect(screen.queryByTestId("within-sle-share")).not.toBeInTheDocument();
	});

	it("gives no reason beside a measured share", () => {
		show(elevenClosedEightWithinTenDays);

		expect(
			screen.queryByText(/define one in settings|too few to judge/),
		).not.toBeInTheDocument();
	});
});
