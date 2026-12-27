import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ForecastPredictabilityScore } from "../../../../models/Forecasts/ForecastPredictabilityScore";
import PredictabilityBody from "./PredictabilityBody";

describe("The body of the predictability chart", () => {
	it("draws the score under its title, with the filter switch it is given", () => {
		render(
			<PredictabilityBody
				data={new ForecastPredictabilityScore([], 0.4, new Map([[1, 3]]))}
				filterToggle={<button type="button">Filter switch</button>}
			/>,
		);

		expect(screen.getByText("Predictability Score")).toBeInTheDocument();
		expect(
			screen.getByRole("button", { name: "Filter switch" }),
		).toBeInTheDocument();
	});
});
