import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { Delivery } from "../../../../../models/Delivery";
import {
	DeliveryForecastChip,
	howManyItemsTheDeliveryHolds,
} from "./deliveryHeaderCopy";

function aDelivery(remainingWork: number): Delivery {
	const delivery = new Delivery();
	delivery.id = 7;
	delivery.name = "Release 3.0";
	delivery.date = "2026-12-19T00:00:00.000Z";
	delivery.features = [1, 2];
	delivery.likelihoodPercentage = 99;
	delivery.teamsWithoutForecast = [];
	delivery.remainingWork = remainingWork;
	delivery.totalWork = 10;
	delivery.hasSufficientData = true;
	delivery.completionDates = [];
	delivery.featureLikelihoods = [];
	return delivery;
}

describe("the header chip of a Delivery", () => {
	it("caps a near-certain likelihood while the Delivery still has work", () => {
		render(
			<DeliveryForecastChip delivery={aDelivery(4)} featuresTerm="Features" />,
		);

		expect(screen.getByText(/>95%/)).toBeInTheDocument();
	});

	it("gives the rounded likelihood once no work remains", () => {
		render(
			<DeliveryForecastChip delivery={aDelivery(0)} featuresTerm="Features" />,
		);

		expect(screen.getByText(/: 99%/)).toBeInTheDocument();
	});
});

describe("how many items the Delivery holds", () => {
	it("counts the items in the level's word, with the child items in brackets", () => {
		expect(
			howManyItemsTheDeliveryHolds(aDelivery(4), {
				status: "ready",
				itemSingular: "Initiative",
				itemPlural: "Initiatives",
				childItemsPlural: "Epics",
			}),
		).toBe("2 Initiatives (10 Epics)");
	});

	it("says nothing while the words are not read", () => {
		expect(
			howManyItemsTheDeliveryHolds(aDelivery(4), { status: "loading" }),
		).toBe("");
		expect(
			howManyItemsTheDeliveryHolds(aDelivery(4), { status: "failed" }),
		).toBe("");
	});
});
