import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import {
	aFeatureServiceAnswering,
	aList,
	aRow,
	NorthwindPlatform,
	renderAFeatureList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

describe("The count of items without a parent on an upper unit's page", () => {
	it("shows the count the list came with, in the tenant's word for the items", async () => {
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{
				featureService: aFeatureServiceAnswering(
					Promise.resolve({
						...aList([aRow(1, "NW-1", "Checkout")]),
						withoutParent: 2,
					}),
				),
			},
		);

		expect(
			await screen.findByText(/2 Features have no parent on the next level/),
		).toBeInTheDocument();
	});

	it("loads the list again when its Retry is pressed after the list could not be loaded", async () => {
		const featureService = aFeatureServiceAnswering(
			Promise.reject(new Error("down")),
			Promise.resolve({
				...aList([aRow(1, "NW-1", "Checkout")]),
				withoutParent: 1,
			}),
		);
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{ featureService },
		);

		await userEvent.click(
			await screen.findByRole("button", {
				name: "Retry the note about items without a parent",
			}),
		);

		await waitFor(() =>
			expect(featureService.getFeatureList).toHaveBeenCalledTimes(2),
		);
		expect(
			await screen.findByText(/1 Features have no parent on the next level/),
		).toBeInTheDocument();
	});
});
