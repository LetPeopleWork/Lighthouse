import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { aDash, shown } from "../../../../tests/ReportsTestKit";
import type { IReportMetric } from "../../models/thenAndNowReport";
import ArrivalsPanel, { ARRIVALS_CHANGE_LINES } from "./ArrivalsPanel";

const segment = (name: "then" | "now" | "change") =>
	document.querySelector(`[data-segment="${name}"]`) as HTMLElement;

const reading = (element: HTMLElement) =>
	(element.textContent ?? "").replaceAll(/\s+/g, " ").trim();

const NOT_REPORTED = { value: null, sampleSize: null, absentReason: null };

const renderPanel = (metric: IReportMetric) =>
	render(
		<ArrivalsPanel
			title="Arrivals"
			metric={metric}
			lines={ARRIVALS_CHANGE_LINES}
			chosen={["total", "perDay"]}
			workItem="Work Item"
			workItems="Work Items"
			directionOfGood="lower"
		/>,
	);

describe("the sides of the Arrivals panel when values are missing", () => {
	it("reads a dash for a missing total and for a missing gap, never the word null or a sentence for a gap of zero, and explains the dashes with the reason the server gave", () => {
		renderPanel({
			atThen: {
				total: NOT_REPORTED,
				perDay: shown(1.1, 90),
				throughputPerDay: shown(0.8, 90),
				gapPerDay: aDash("no-finished-items"),
			},
			atNow: {
				total: shown(81, 90),
				perDay: shown(0.9, 90),
				throughputPerDay: shown(1, 90),
				gapPerDay: shown(-0.1, 90),
			},
		});

		const then = reading(segment("then"));

		expect(then).toMatch(/^Then Total started — Arrivals 1\.10 per day/);
		expect(then).toMatch(/Throughput 0\.80 per day —/);
		expect(then).not.toMatch(/null|as many started/);
		expect(then).not.toContain("Not captured for this report");
		expect(then).toMatch(/finished/);
	});

	it("has nothing to open beside its title, because a PDF could not show what it says", () => {
		renderPanel({
			atThen: { gapPerDay: shown(0.3, 90) },
			atNow: { gapPerDay: shown(0.1, 90) },
		});

		expect(screen.queryByRole("button")).not.toBeInTheDocument();
	});

	it("writes the gap sentence in bold", () => {
		renderPanel({
			atThen: { gapPerDay: shown(0.3, 90) },
			atNow: { gapPerDay: shown(0.1, 90) },
		});

		expect(
			getComputedStyle(screen.getAllByText(/more started than finished/)[0])
				.fontWeight,
		).toBe("700");
	});
});
