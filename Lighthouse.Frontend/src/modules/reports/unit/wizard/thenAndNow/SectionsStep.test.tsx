import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { anOfferedMetric } from "../../../../../tests/ReportsTestKit";
import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import SectionsStep from "./SectionsStep";
import { newThenAndNowDraft, type ThenAndNowDraft } from "./thenAndNowDraft";

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) =>
			key === TERMINOLOGY_KEYS.CYCLE_TIME ? "Lead Time" : key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

const NO_SECTION = "Choose at least one section";

const offering = (...keys: ReportMetricKey[]): IReportTemplates => ({
	today: "2026-10-02",
	earliestStart: null,
	minimumLengthDays: 14,
	templates: [
		{
			templateKey: "then-and-now",
			metrics: keys.map(anOfferedMetric),
		},
	],
});

const NOT_CAPTURED = "Not captured for this report";

const renderStep = (
	templates: IReportTemplates,
	shownMetricKeys: ReportMetricKey[] | null,
	capturedMetricKeys?: ReportMetricKey[],
) => {
	const onChange = vi.fn<(draft: ThenAndNowDraft) => void>();
	const draft = {
		...newThenAndNowDraft(),
		shownMetricKeys,
		capturedMetricKeys,
	};
	render(
		<SectionsStep
			owner={{ level: 1, id: 7 }}
			templates={templates}
			draft={draft}
			onChange={onChange}
			disabled={false}
		/>,
	);
	return onChange;
};

describe("the Sections step", () => {
	it("ticks every offered metric, named in the instance's words or a fixed name, until one is unticked", () => {
		renderStep(offering("cycle-time", "arrivals"), null);

		expect(screen.getByRole("checkbox", { name: "Lead Time" })).toBeChecked();
		expect(screen.getByRole("checkbox", { name: "Arrivals" })).toBeChecked();
		expect(screen.queryByText(NO_SECTION)).not.toBeInTheDocument();
	});

	it("asks for a section while none is ticked, and adds the one ticked", async () => {
		const onChange = renderStep(offering("cycle-time"), []);

		expect(
			screen.getByRole("checkbox", { name: "Lead Time" }),
		).not.toBeChecked();
		expect(screen.getByText(NO_SECTION)).toBeInTheDocument();

		await userEvent.click(screen.getByRole("checkbox", { name: "Lead Time" }));

		expect(onChange).toHaveBeenCalledWith(
			expect.objectContaining({ shownMetricKeys: ["cycle-time"] }),
		);
	});

	it("says on the box itself why a metric the report never captured cannot be ticked", () => {
		renderStep(
			offering("cycle-time", "throughput"),
			["throughput"],
			["throughput"],
		);

		const neverCaptured = screen.getByRole("checkbox", { name: "Lead Time" });
		expect(neverCaptured).toBeDisabled();
		expect(neverCaptured).toHaveAccessibleDescription(NOT_CAPTURED);
		expect(
			screen.getByRole("checkbox", { name: "throughput" }),
		).not.toHaveAccessibleDescription(NOT_CAPTURED);
	});

	it('shows "Arrivals" disabled and unticked with "Not captured for this report" on a report made before Arrivals existed', () => {
		renderStep(
			offering("cycle-time", "arrivals"),
			["cycle-time"],
			["cycle-time"],
		);

		const arrivals = screen.getByRole("checkbox", { name: "Arrivals" });
		expect(arrivals).toBeDisabled();
		expect(arrivals).not.toBeChecked();
		expect(arrivals).toHaveAccessibleDescription(NOT_CAPTURED);
	});

	it("lets a metric the report shows but never captured be unticked", async () => {
		const onChange = renderStep(
			offering("cycle-time", "throughput"),
			["cycle-time", "throughput"],
			["throughput"],
		);

		await userEvent.click(screen.getByRole("checkbox", { name: "Lead Time" }));

		expect(onChange).toHaveBeenCalledWith(
			expect.objectContaining({ shownMetricKeys: ["throughput"] }),
		);
	});
});
