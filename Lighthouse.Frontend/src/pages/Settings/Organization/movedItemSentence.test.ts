import { describe, expect, it } from "vitest";
import { movedItemSentence } from "./movedItemSentence";

const words = {
	portfolio: "Portfolio",
	delivery: "Delivery",
	deliveries: "Deliveries",
};

const checkout = {
	referenceId: "CHK-1",
	itemName: "One-click checkout",
	lostByName: "Growth",
	holderName: "Payments",
};

describe("The upgrade-note line about an item that moved", () => {
	it("names the one Delivery it left in the singular", () => {
		expect(
			movedItemSentence(
				{ ...checkout, leftDeliveries: ["Spring release"] },
				words,
			),
		).toBe(
			"CHK-1 One-click checkout now belongs to Payments only. Growth read it too and no longer lists it (the Portfolio with the lower number keeps it). Removed from Growth's Delivery: Spring release.",
		);
	});

	it("says nothing about Deliveries when it left none", () => {
		expect(movedItemSentence({ ...checkout, leftDeliveries: [] }, words)).toBe(
			"CHK-1 One-click checkout now belongs to Payments only. Growth read it too and no longer lists it (the Portfolio with the lower number keeps it).",
		);
	});
});
