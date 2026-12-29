import { act, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { deferred } from "../../../tests/HeldMetricsService";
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
	it("is to edit and delete it, but not yet to export it, also while it is read again", async () => {
		const secondAnswer = deferred<void>();
		let timesRead = 0;
		theServerAnswers(network, {
			report: aReportOf("throughput"),
			before: (asked) => {
				if (asked !== "Report") return;
				timesRead += 1;
				return timesRead > 1 ? secondAnswer.promise : undefined;
			},
		});

		openTheReport();
		await screen.findByText(/^Last 10 days/);

		await waitFor(() =>
			expect(screen.getByRole("button", { name: /delete/i })).toBeVisible(),
		);
		expect(screen.getByRole("button", { name: /edit/i })).toBeVisible();
		expect(screen.queryByRole("button", { name: /export/i })).toBeNull();

		// The reader comes back to the window.
		act(() => {
			window.dispatchEvent(new Event("visibilitychange"));
		});

		await waitFor(() => expect(timesRead).toBe(2));
		expect(
			document.querySelector("[data-report-status='loading']"),
		).toBeVisible();
		expect(screen.queryByRole("button", { name: /export/i })).toBeNull();
	});
});
