import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import TotalArrivalsBody from "./totalArrivals/TotalArrivalsBody";
import TotalThroughputBody from "./totalThroughput/TotalThroughputBody";

const comparison = { direction: "none", metricLabel: "" } as const;

describe("The body of a tile with one total", () => {
	it.each([
		["Total Arrivals", TotalArrivalsBody, "arrivals-info", 38, 3.84, "3.8"],
		["Total Throughput", TotalThroughputBody, "throughput-info", 0, 0, "0.0"],
	])(
		"%s names itself, its total and its average per day",
		(title, Body, testId, total, dailyAverage, average) => {
			render(<Body data={{ total, dailyAverage, comparison }} />);

			expect(screen.getByText(title)).toBeInTheDocument();
			expect(screen.getByTestId(`${testId}-total`)).toHaveTextContent(
				new RegExp(`^${total}$`),
			);
			expect(screen.getByTestId(`${testId}-average`)).toHaveTextContent(
				`${average} / day`,
			);
		},
	);
});
