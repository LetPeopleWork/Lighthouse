import { fireEvent, render, screen } from "@testing-library/react";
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

	it("says on the box itself which metrics the report never captured, and lets one it shows be unticked but not the other be ticked", async () => {
		const onChange = renderStep(
			offering("cycle-time", "throughput", "arrivals"),
			["cycle-time", "throughput"],
			["throughput"],
		);

		const neverCaptured = screen.getByRole("checkbox", { name: "Arrivals" });
		expect(neverCaptured).toBeDisabled();
		expect(neverCaptured).not.toBeChecked();
		expect(neverCaptured).toHaveAccessibleDescription(NOT_CAPTURED);
		expect(
			screen.getByRole("checkbox", { name: "throughput" }),
		).not.toHaveAccessibleDescription(NOT_CAPTURED);

		const shownAllTheSame = screen.getByRole("checkbox", { name: "Lead Time" });
		expect(shownAllTheSame).toHaveAccessibleDescription(NOT_CAPTURED);
		await userEvent.click(shownAllTheSame);

		expect(onChange).toHaveBeenCalledWith(
			expect.objectContaining({ shownMetricKeys: ["throughput"] }),
		);
	});

	it("takes a name of at most 200 characters", () => {
		const onChange = renderStep(offering("cycle-time"), null);
		const name = screen.getByRole("textbox", { name: "Name" });
		expect(name).toHaveAttribute("maxlength", "200");

		fireEvent.change(name, { target: { value: "Engagement start" } });

		expect(onChange).toHaveBeenCalledWith(
			expect.objectContaining({ name: "Engagement start" }),
		);
	});

	it("hands on the order after a move, and says where the section now is", () => {
		const onChange = renderStep(offering("cycle-time", "arrivals"), null);

		fireEvent.click(screen.getByRole("button", { name: "Move Arrivals up" }));

		expect(screen.getByRole("status")).toHaveTextContent(
			"Arrivals is now 1 of 2",
		);
		expect(onChange.mock.calls[0][0].sections?.map(({ id }) => id)).toEqual([
			"arrivals",
			"cycle-time",
		]);
	});
});
