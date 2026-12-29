import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import RealityCheckPeriodGroup from "./RealityCheckPeriodGroup";
import type { RealityCheckResult } from "./RealityCheckResult";

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => key }),
}));

const resultWithoutChecks = {
	sampledWindowDays: [30],
	confidenceLevels: [85],
	soundWindow: { currentSettingDays: 30, currentSettingWasTested: false },
	scoredPeriods: [],
	cells: [],
	minimumActiveDays: 6,
} as unknown as RealityCheckResult;

describe("A period of the reality check", () => {
	it("says that no forecast came back for a window the server left out", () => {
		render(
			<table>
				<RealityCheckPeriodGroup
					result={resultWithoutChecks}
					horizonDays={14}
				/>
			</table>,
		);

		expect(
			screen.getByText("No forecast came back for this check."),
		).toBeInTheDocument();
	});
});
