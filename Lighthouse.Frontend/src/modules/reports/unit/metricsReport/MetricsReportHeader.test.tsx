import { screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import {
	aReportOf,
	openTheReport,
	theServerAnswers,
} from "../../../../tests/MetricsReportKit";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

it("A metrics report whose unit could not be loaded says so where the last update stands", async () => {
	theServerAnswers(network, {
		report: aReportOf("throughput"),
		before: (asked) => {
			if (asked === "unit") throw new Error("the server is gone");
		},
	});

	openTheReport();

	expect(
		await screen.findByText("Could not load when the data was updated"),
	).toBeVisible();
});
