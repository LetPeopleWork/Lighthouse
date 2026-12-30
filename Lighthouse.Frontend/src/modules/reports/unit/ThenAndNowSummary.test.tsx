import { screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { renderWithLevelsFollowingTheTerms } from "../../../tests/ReportSectionsTestKit";
import { theEngagementStartReport } from "../../../tests/ReportsTestKit";
import ThenAndNowSummary from "./ThenAndNowSummary";

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => key }),
}));

it("shows both windows and a dash for a report that captured nothing, without a trace of the warning", () => {
	const report = theEngagementStartReport();
	const { container } = renderWithLevelsFollowingTheTerms(
		<ThenAndNowSummary
			report={{ ...report, thenAndNow: { ...report.thenAndNow, metrics: {} } }}
		/>,
	);

	const columns = Array.from(
		container.querySelectorAll("[data-summary-side]"),
		(column) => column.textContent?.trim(),
	);
	expect(columns).toEqual([
		"Then 3 May – 31 Jul 2026 · 90 days",
		"Now 5 Jul – 2 Oct 2026 · 90 days",
		"Change —",
	]);
	expect(screen.queryByRole("separator")).not.toBeInTheDocument();
	expect(container.querySelector("svg")).toBeNull();
});
