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

it("A metrics report leaves out a chart only a later version can draw and shows the others", async () => {
	theServerAnswers(network, {
		report: aReportOf("a-chart-of-a-later-version", "throughput"),
	});

	openTheReport();

	expect(await screen.findByText("Total: 3 Work Items")).toBeVisible();
	expect(screen.queryByText(/can show none of the sections/)).toBeNull();
});
