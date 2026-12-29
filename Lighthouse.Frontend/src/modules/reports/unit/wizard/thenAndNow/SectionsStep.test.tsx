import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { anOfferedMetric } from "../../../../../tests/ReportsTestKit";
import type { IReportTemplates, ReportMetricKey } from "../../../models/Report";
import SectionsStep from "./ThenAndNowSectionsStep";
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
			notesInPdf="NONE"
			onNotesInPdfChange={vi.fn()}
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

	it("locks the choice for the notes while the wizard is busy", () => {
		render(
			<SectionsStep
				owner={{ level: 1, id: 7 }}
				templates={offering("cycle-time")}
				draft={newThenAndNowDraft()}
				onChange={vi.fn()}
				notesInPdf="WITH_NAMES"
				onNotesInPdfChange={vi.fn()}
				disabled={true}
			/>,
		);

		for (const name of ["Include notes in the PDF", "With author names"]) {
			expect(screen.getByRole("checkbox", { name })).toBeDisabled();
		}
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
});
