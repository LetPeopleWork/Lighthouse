import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";
import { Feature, type IFeature } from "../../../models/Feature";
import FeatureProgressIndicator from "./FeatureProgressIndicator";

const anItem = (overrides: Partial<IFeature>): IFeature =>
	Object.assign(new Feature(), { remainingWork: {}, totalWork: {} }, overrides);

const renderIt = (feature: IFeature) =>
	render(
		<MemoryRouter>
			<FeatureProgressIndicator feature={feature} teams={[]} />
		</MemoryRouter>,
	);

describe("FeatureProgressIndicator for an item above the Teams", () => {
	it("shows how many of the items below it are done out of how many there are", () => {
		renderIt(anItem({ progressDone: 3, progressTotal: 4 }));

		expect(screen.getByText("3 of 4")).toBeInTheDocument();
	});

	it("fills the bar with the share of the items below that are done", async () => {
		renderIt(anItem({ progressDone: 3, progressTotal: 4 }));

		await waitFor(() =>
			expect(screen.getByRole("progressbar")).toHaveAttribute(
				"aria-valuenow",
				"75",
			),
		);
	});

	it("shows a dash when nothing is below it, whatever the no-children flag says", () => {
		renderIt(
			anItem({
				progressDone: 0,
				progressTotal: 0,
				hasNoChildWorkItemsYet: true,
			}),
		);

		expect(screen.getByText("-")).toBeInTheDocument();
		expect(screen.queryByText(/of 0/)).not.toBeInTheDocument();
	});

	it("keeps counting Work Items for an item that holds the work of a Team", () => {
		renderIt(
			anItem({
				progressDone: 0,
				progressTotal: 9,
				remainingWork: { 1: 2 },
				totalWork: { 1: 5 },
			}),
		);

		expect(screen.queryByText("0 of 9")).not.toBeInTheDocument();
	});
});
