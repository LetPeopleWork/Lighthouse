import { renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import {
	featuresHeldOnPage,
	useFeaturesHeldForUsageData,
} from "./usageDataFeaturesHeld";

describe("the band an upper unit's page hands in", () => {
	it.each([
		"/levels/2/units/7/features",
		"/levels/3/units/7/features",
		"/portfolios/7/features",
	])("is found for %s, whatever level the unit sits on", (address) => {
		const { unmount } = renderHook(() =>
			useFeaturesHeldForUsageData("Portfolio", 7, false, {
				id: 7,
				featuresCount: 450,
			}),
		);

		expect(featuresHeldOnPage(address)).toBe("From400");
		unmount();
	});

	it("is not found on a leaf unit's page with the same id", () => {
		const { unmount } = renderHook(() =>
			useFeaturesHeldForUsageData("Portfolio", 7, false, {
				id: 7,
				featuresCount: 450,
			}),
		);

		expect(featuresHeldOnPage("/levels/1/units/7/features")).toBeUndefined();
		unmount();
	});
});
