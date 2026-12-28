import { createTheme, ThemeProvider } from "@mui/material/styles";
import { render, screen } from "@testing-library/react";
import type React from "react";
import { describe, expect, it } from "vitest";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import FlowEfficiencyOverviewWidget from "./FlowEfficiencyOverviewWidget";

const theme = createTheme();

const TestWrapper: React.FC<{ children: React.ReactNode }> = ({ children }) => (
	<ThemeProvider theme={theme}>{children}</ThemeProvider>
);

function getMockFlowEfficiencyInfo(
	overrides?: Partial<IFlowEfficiencyInfo>,
): IFlowEfficiencyInfo {
	return {
		isConfigured: true,
		hasDataInScope: true,
		efficiencyPercent: 72,
		totalDoingDays: 40,
		waitDays: 11,
		...overrides,
	};
}

function renderWidget(info: IFlowEfficiencyInfo) {
	render(
		<TestWrapper>
			<FlowEfficiencyOverviewWidget info={info} />
		</TestWrapper>,
	);
}

describe("FlowEfficiencyOverviewWidget", () => {
	// Superseded by user decision on 2026-07-19 during manual verification: the number used to
	// carry the RAG colour itself. Now that the widget renders a RAG chip through WidgetShell, a
	// coloured number states the same status a second time in a second convention. The chip is the
	// single status carrier; the number is plain text.
	it("renders a high efficiency percentage without tinting it green", () => {
		renderWidget(getMockFlowEfficiencyInfo({ efficiencyPercent: 72 }));

		const value = screen.getByTestId("flow-efficiency-percent");
		expect(value).toHaveTextContent("72%");
		expect(value).not.toHaveStyle({ color: "#2e7d32" });
	});

	it("renders a low efficiency percentage without tinting it red", () => {
		renderWidget(getMockFlowEfficiencyInfo({ efficiencyPercent: 25 }));

		const value = screen.getByTestId("flow-efficiency-percent");
		expect(value).toHaveTextContent("25%");
		expect(value).not.toHaveStyle({ color: "#d32f2f" });
	});

	it("shows a distinct not-configured read that never reports 100%", () => {
		renderWidget(
			getMockFlowEfficiencyInfo({
				isConfigured: false,
				hasDataInScope: false,
				efficiencyPercent: 0,
			}),
		);

		expect(
			screen.getByTestId("flow-efficiency-not-configured"),
		).toBeInTheDocument();
		expect(screen.queryByTestId("flow-efficiency-percent")).toBeNull();
		expect(screen.queryByText("100%")).toBeNull();
	});

	it("shows a distinct no-data-in-scope read when configured but nothing is in scope", () => {
		renderWidget(
			getMockFlowEfficiencyInfo({
				isConfigured: true,
				hasDataInScope: false,
				efficiencyPercent: 0,
			}),
		);

		expect(screen.getByTestId("flow-efficiency-no-data")).toBeInTheDocument();
		expect(screen.queryByTestId("flow-efficiency-not-configured")).toBeNull();
		expect(screen.queryByTestId("flow-efficiency-percent")).toBeNull();
	});
});
