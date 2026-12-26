import { describe, expect, it } from "vitest";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { created, notCreated, ZENITH } from "../../../tests/BulkReportsTestKit";
import { createdReportEventsOf } from "./useBulkReportCreation";

describe("what the usage data hears of the reports a bulk creation made", () => {
	it("is one created report, with its Type, per report made and none for a refused one", () => {
		const event = {
			name: UsageDataEventName.ReportCreated,
			reportTemplate: "ThenAndNow",
		};

		expect(
			createdReportEventsOf(
				[
					created(ZENITH, 1),
					notCreated(ZENITH, "not-admin"),
					created(ZENITH, 2),
				],
				"then-and-now",
			),
		).toEqual([event, event]);
	});
});
