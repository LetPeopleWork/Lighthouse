import { createTheme, ThemeProvider } from "@mui/material";
import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { CompletionLegendButton } from "./CumulativeStateTimeChart";
import LegendChip from "./LegendChip";
import PercentileLegend from "./PercentileLegend";

const theme = {
	...createTheme(),
	opacity: { subtle: 0.04, medium: 0.08, high: 0.12, opaque: 1 },
};

describe("a legend that accepts no toggle", () => {
	it("names the lines that are drawn as plain labels and leaves the hidden ones out", () => {
		render(
			<ThemeProvider theme={theme}>
				<PercentileLegend
					percentiles={[
						{ percentile: 50, value: 3 },
						{ percentile: 85, value: 8 },
					]}
					visiblePercentiles={{ 50: false, 85: true }}
					serviceLevelExpectation={{ percentile: 70, value: 5 }}
					sleVisible={true}
				/>
			</ThemeProvider>,
		);

		expect(screen.getByText("85%")).toBeInTheDocument();
		expect(screen.getByText("SLE")).toBeInTheDocument();
		expect(screen.queryByText("50%")).not.toBeInTheDocument();
		expect(screen.queryByRole("button")).not.toBeInTheDocument();
	});

	it("keys a shown completion class in plain text and leaves a hidden one out", () => {
		render(
			<>
				<CompletionLegendButton label="Completed" color="#000000" visible />
				<CompletionLegendButton
					label="Ongoing"
					color="#000000"
					visible={false}
				/>
			</>,
		);

		expect(screen.getByText("Completed")).toBeInTheDocument();
		expect(screen.queryByText("Ongoing")).not.toBeInTheDocument();
		expect(screen.queryByRole("button")).not.toBeInTheDocument();
	});

	it("keys a shown entry in a plain chip and leaves a hidden one out", () => {
		render(
			<>
				<LegendChip label="Bug" color="#000000" />
				<LegendChip label="Story" color="#000000" visible={false} />
			</>,
		);

		expect(screen.getByText("Bug")).toBeInTheDocument();
		expect(screen.queryByText("Story")).not.toBeInTheDocument();
		expect(screen.queryByRole("button")).not.toBeInTheDocument();
	});
});
