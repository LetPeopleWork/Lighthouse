import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	anOwnerToCreateOn,
	createCount,
	creationOptionsFor,
	OCEAN_EXPLORER,
	pickOwner,
	pressCreateReports,
	renderTheReportsPage,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import { aReportsApi } from "../../../tests/ReportsTestKit";
import { INCLUDE_NOTES, press } from "../../../tests/SectionsOfAMadeUpType";
import type { IReportCreationOptions } from "../models/ReportsAcrossOwners";

/** A metrics report configured once from a start and created for several units. */
const chartsOf = (role: "leaf" | "upper") => [
	{
		key: "work-item-aging",
		settings: ["sleLine", "percentileLines"],
		columns: [
			"name",
			"state",
			"workItemAge",
			...(role === "leaf" ? ["sleRisk"] : []),
			"blockedSince",
		],
	},
	{
		key: "blocked-over-time",
		settings: [],
		columns: ["name", "blockedSince"],
	},
	{ key: "work-in-progress-over-time", settings: ["wipLimitLine"] },
	{ key: "throughput", settings: ["filtered"] },
];

const options = (): IReportCreationOptions => {
	const offered = creationOptionsFor(
		anOwnerToCreateOn(ZENITH),
		anOwnerToCreateOn(OCEAN_EXPLORER),
	);
	return {
		...offered,
		templates: [
			...offered.templates,
			{
				templateKey: "metrics",
				metricKeysByRole: { leaf: [], upper: [] },
				metrics: [],
				chartsByRole: { leaf: chartsOf("leaf"), upper: chartsOf("upper") },
			},
		],
	};
};

describe("a metrics report for several units", () => {
	it("is sent with the days, sections, settings, lists and notes choice of the start and the picked unit", async () => {
		const createReportsInBulk = vi.fn().mockResolvedValue([]);
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApi({
				getCreationOptions: vi.fn().mockResolvedValue(options()),
				createReportsInBulk,
			}),
		});

		await pressCreateReports(user);
		await user.click(
			await screen.findByRole("radio", {
				name: (name) => name.startsWith("Metrics"),
			}),
		);
		await press(user, "Next");
		await user.click(screen.getByRole("radio", { name: "Daily" }));
		await press(user, "Next");
		await press(user, "Settings of Work Item Aging");
		expect(screen.getByRole("combobox", { name: "Columns" })).toBeVisible();
		expect(screen.queryByText(/additional fields/i)).not.toBeInTheDocument();
		await user.click(screen.getByRole("checkbox", { name: INCLUDE_NOTES }));
		await press(user, "Next");
		await pickOwner(user, ZENITH);
		await press(user, createCount(1));

		await waitFor(() => expect(createReportsInBulk).toHaveBeenCalledTimes(1));
		expect(createReportsInBulk.mock.calls[0][0]).toEqual({
			templateKey: "metrics",
			name: "Daily",
			shownMetricKeys: [],
			notesInPdf: "WITH_NAMES",
			owners: [{ ownerLevel: ZENITH.level, ownerId: ZENITH.id }],
			metrics: {
				daysBack: 30,
				sections: [
					{
						chart: "work-item-aging",
						settings: { sleLine: true, percentileLines: [50, 85] },
						list: {
							columns: ["name", "state", "workItemAge"],
							orderBy: "workItemAge",
							descending: true,
							first: 5,
						},
					},
					{
						chart: "blocked-over-time",
						showChart: false,
						list: {
							columns: ["name", "blockedSince"],
							orderBy: "blockedSince",
							descending: false,
						},
					},
					{
						chart: "work-in-progress-over-time",
						settings: { wipLimitLine: true },
					},
					{ chart: "throughput" },
				],
			},
		});
	});
});
