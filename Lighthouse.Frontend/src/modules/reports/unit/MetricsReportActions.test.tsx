import { screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
	aReportOf,
	openTheReport,
	theServerAnswers,
} from "../../../tests/MetricsReportKit";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

beforeEach(() => {
	network.mockReset();
});

describe("What a reader can do with an open metrics report", () => {
	it("is to delete it, but not yet to edit or export it", async () => {
		theServerAnswers(network, { report: aReportOf("throughput") });

		openTheReport();
		await screen.findByText(/^Last 10 days/);

		await waitFor(() =>
			expect(screen.getByRole("button", { name: /delete/i })).toBeVisible(),
		);
		expect(screen.queryByRole("button", { name: /edit/i })).toBeNull();
		expect(screen.queryByRole("button", { name: /export/i })).toBeNull();
	});
});
