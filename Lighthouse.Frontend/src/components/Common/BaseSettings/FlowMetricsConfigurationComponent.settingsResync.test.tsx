import { render, screen } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import { createMockProjectSettings } from "../../../tests/TestDataProvider";
import FlowMetricsConfigurationComponent from "./FlowMetricsConfigurationComponent";

vi.mock("../../../hooks/useRbac", () => ({
	useRbac: () => ({
		isLoading: false,
		isRbacEnabled: false,
		isSystemAdmin: true,
		canCreateTeam: true,
		canCreatePortfolio: true,
		isTeamAdmin: () => true,
		isPortfolioAdmin: () => true,
		summary: {},
	}),
}));

// The real group starts collapsed, which hides its fields from role queries.
vi.mock("../InputGroup/InputGroup", () => ({
	default: ({ children }: { children: React.ReactNode }) => (
		<div>{children}</div>
	),
}));

vi.mock("../../../services/Api/ApiServiceContext", async () => {
	const { createContext } =
		await vi.importActual<typeof import("react")>("react");
	const noRules = { fields: [], operators: [] };
	return {
		ApiServiceContext: createContext({
			teamService: {
				getForecastFilterSchema: vi.fn().mockResolvedValue(noRules),
			},
			deliveryService: { getRuleSchema: vi.fn().mockResolvedValue(noRules) },
		}),
	};
});

describe("FlowMetricsConfigurationComponent when its settings arrive again", () => {
	it("shows the WIP limit the newer settings hold", () => {
		const settings = createMockProjectSettings();
		const { rerender } = render(
			<FlowMetricsConfigurationComponent
				settings={{ ...settings, systemWIPLimit: 0 }}
				onSettingsChange={vi.fn()}
				stalenessSeedDefault={5}
			/>,
		);
		const wipLimit = () =>
			screen.getByRole("checkbox", { name: "Set System WIP Limit" });
		expect(wipLimit()).not.toBeChecked();

		rerender(
			<FlowMetricsConfigurationComponent
				settings={{ ...settings, systemWIPLimit: 5 }}
				onSettingsChange={vi.fn()}
				stalenessSeedDefault={5}
			/>,
		);

		expect(wipLimit()).toBeChecked();
	});
});
