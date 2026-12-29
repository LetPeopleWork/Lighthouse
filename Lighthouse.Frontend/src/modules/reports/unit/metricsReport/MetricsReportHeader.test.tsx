import { screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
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

beforeEach(() => {
	network.mockReset();
});

const openWhileTheUnit = (answers: () => Promise<void>) => {
	theServerAnswers(network, {
		report: aReportOf("throughput"),
		before: (asked) => (asked === "unit" ? answers() : undefined),
	});
	openTheReport();
};

describe("How current a metrics report says its data is", () => {
	it("leaves the moment open while it is on its way", async () => {
		openWhileTheUnit(() => new Promise(() => undefined));

		expect(await screen.findByText("Data updated …")).toBeVisible();
	});

	it("says so when it could not be loaded", async () => {
		openWhileTheUnit(() => Promise.reject(new Error("Network Error")));

		expect(
			await screen.findByText("Could not load when the data was updated"),
		).toBeVisible();
	});
});
