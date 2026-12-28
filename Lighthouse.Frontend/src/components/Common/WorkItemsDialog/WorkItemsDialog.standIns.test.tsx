import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { IWorkItem } from "../../../models/WorkItem";
import { rowOrder } from "../../../tests/WorkItemsDialogTestKit";
import WorkItemsDialog from "./WorkItemsDialog";

const standIn = (referenceId: string): IWorkItem => ({
	id: -1,
	referenceId,
	name: `${referenceId} (Item not tracked by Lighthouse)`,
	type: "Feature",
	state: "In Progress",
	stateCategory: "Doing",
	url: null,
	startedDate: new Date(2026, 8, 1),
	closedDate: new Date(2026, 8, 1),
	cycleTime: 0,
	workItemAge: 6,
	parentWorkItemReference: "",
	isBlocked: false,
});

describe("Items the tracker does not know", () => {
	it("each keep a row of their own although they share one id", () => {
		render(
			<QueryClientProvider client={new QueryClient()}>
				<WorkItemsDialog
					title="Goals being Worked On"
					items={[standIn("EP-404"), standIn("Unknown")]}
					open
					onClose={() => {}}
					context="inProgress"
					ownerKind="team"
				/>
			</QueryClientProvider>,
		);

		expect(rowOrder().sort((a, b) => a.localeCompare(b))).toEqual([
			"EP-404",
			"Unknown",
		]);
	});

	it("never take the row of a tracked item", () => {
		render(
			<QueryClientProvider client={new QueryClient()}>
				<WorkItemsDialog
					title="Goals being Worked On"
					items={[
						standIn("EP-404"),
						standIn("Unknown"),
						{ ...standIn("EP-1"), id: 1 },
					]}
					open
					onClose={() => {}}
					context="inProgress"
					ownerKind="team"
				/>
			</QueryClientProvider>,
		);

		expect(rowOrder().sort((a, b) => a.localeCompare(b))).toEqual([
			"EP-1",
			"EP-404",
			"Unknown",
		]);
	});
});
