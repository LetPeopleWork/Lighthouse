import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { DeliveryItemWordsNotRead } from "./DeliveryItemWordsNotRead";

describe("what a Delivery shows while its level's words are not read", () => {
	it("shows a spinner and no message while the words are on their way", () => {
		render(
			<DeliveryItemWordsNotRead status="loading" deliveryTerm="Release" />,
		);

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(/Could not load/)).not.toBeInTheDocument();
	});

	it("names the Delivery in the message, with no spinner, when the words could not be read", () => {
		render(<DeliveryItemWordsNotRead status="failed" deliveryTerm="Release" />);

		expect(
			screen.getByText(
				"Could not load this Release. Reload the page to try again.",
			),
		).toBeInTheDocument();
		expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
	});
});
