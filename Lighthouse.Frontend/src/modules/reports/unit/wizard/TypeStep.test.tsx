import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	aReportsApi,
	aTemplateList,
	LIGHTSPEED,
	renderWithReports,
} from "../../../../tests/ReportsTestKit";
import ReportWizard from "./ReportWizard";
import TypeStep from "./TypeStep";

describe("The type of a new report", () => {
	it("is open to choose unless the wizard says that it is frozen", () => {
		render(
			<TypeStep
				status="ready"
				chosen="then-and-now"
				offered={["then-and-now"]}
				onRetry={vi.fn()}
			/>,
		);

		expect(screen.getByRole("radio")).toBeEnabled();
		expect(screen.queryByText(/can't be changed/)).toBeNull();
	});

	it("holds the wizard back once the unit has its one free report of every type", async () => {
		renderWithReports(
			<ReportWizard
				owner={LIGHTSPEED}
				onClose={vi.fn()}
				fullTypes={["then-and-now", "metrics"]}
			/>,
			{
				reportsApi: aReportsApi({
					getTemplates: vi.fn().mockResolvedValue(aTemplateList()),
				}),
			},
		);

		expect(await screen.findAllByRole("radio")).toHaveLength(2);
		expect(screen.getByRole("button", { name: "Next" })).toBeDisabled();
	});
});
