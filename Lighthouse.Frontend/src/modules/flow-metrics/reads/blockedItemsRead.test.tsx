import { describe, expect, it, vi } from "vitest";
import type { IWorkItem } from "../../../models/WorkItem";
import {
	columnsShown,
	openTheDialog,
} from "../../../tests/WorkItemsDialogTestKit";
import { blockedItemsRead } from "./blockedRead";

const askGraphQl = vi.hoisted(() => vi.fn());
vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl }));

const aBlockedFeatureOfAnUpperUnit = {
	id: 7,
	referenceId: "FTR-7",
	name: "Pay by card",
	type: "Feature",
	state: "Doing",
	stateCategory: "DOING",
	url: "",
	parentReferenceId: "",
	isFeature: true,
	size: 5,
	owningUnitName: "Web Shop",
	startedDate: "2026-09-01T00:00:00.000Z",
	closedDate: null,
	currentStateEnteredAt: null,
	blockedSince: "2026-09-20T00:00:00.000Z",
	cycleTime: 1,
	workItemAge: 12,
	isBlocked: true,
	staleness: { isStale: false, reasons: [] },
};

describe("The blocked items of an upper unit", () => {
	it("are listed with since when they are blocked, and without a size", async () => {
		askGraphQl.mockResolvedValue({
			unit: {
				flowMetricsOn: { blockedItems: [aBlockedFeatureOfAnUpperUnit] },
			},
		});
		const items: IWorkItem[] = await blockedItemsRead
			.live(
				{ level: 2, number: 1, updatedAt: 1 },
				{ from: "2026-09-01", to: "2026-10-01" },
			)
			.queryFn();

		openTheDialog({ items, context: "blocked", ownerKind: "portfolio" });

		expect(
			columnsShown(),
			"WHAT: the list of blocked items of an upper unit lacks Blocked since. WHY: the reader cannot tell how long an item has been blocked. HOW: list them as Work Items, on every level.",
		).toContain("blockedSince");
		expect(columnsShown()).not.toContain("size");
	});
});
