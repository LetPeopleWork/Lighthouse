import { describe, expect, it } from "vitest";
import type { WorkItemsDialogContextId } from "../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import type { IWorkItem, StateCategory } from "../../../models/WorkItem";
import { buildViewData } from "./widgetViewData";

// The risk column is attached per payload, and a payload added without one is invisible: nothing
// fails, the list simply renders without the column. Two of the four lists of in-flight work went
// a release that way. So every payload the builder returns has to be classified here, and a new
// one that is in neither list fails until somebody decides which it is.
describe("which lists carry the risk column", () => {
	const LISTS_WHAT_IS_IN_FLIGHT_TODAY = ["sleRisk"];

	const DOES_NOT_LIST_WHAT_IS_IN_FLIGHT_TODAY = ["featuresWorkedOnOverview"];

	const inFlightItem = (id: number, referenceId: string): IWorkItem => ({
		id,
		name: `Item ${id}`,
		referenceId,
		url: null,
		state: "In Progress",
		stateCategory: "Doing" as StateCategory,
		type: "User Story",
		startedDate: new Date("2026-09-01"),
		closedDate: new Date("2026-09-01"),
		cycleTime: 0,
		workItemAge: 6,
		parentWorkItemReference: "",
		isBlocked: false,
	});

	const viewDataWith = (
		sleRiskValues: {
			referenceId: string;
			risk: number;
			finishedItemsStillOpenAtThisAge: number;
			finishedItemsThatWentOnToMiss: number | null;
		}[],
		ownerKind: "team" | "portfolio" = "team",
		overrides: Partial<Parameters<typeof buildViewData>[0]> = {},
	) =>
		buildViewData({
			title: "Work Items",
			ownerKind,
			inProgressItems: [inFlightItem(1, "ZEN-1"), inFlightItem(2, "ZEN-2")],
			featuresInProgress: undefined,
			// A published target, because the risk column needs one to name. A team without one has
			// no promise for anything to be at risk of breaking, and gets no column at all.
			//
			// The range is passed separately from the percentile on purpose: a team can set a range
			// without a probability, and the endpoint answers on the range alone.
			sleRangeInDays: 10,
			sleRiskValues,
			terms: {
				workItem: "Work Item",
				workItems: "Work Items",
				features: "Features",
				sle: "SLE",
			},
			...overrides,
		});

	const builtWithRisk = () =>
		viewDataWith([
			{
				referenceId: "ZEN-1",
				risk: 86,
				finishedItemsStillOpenAtThisAge: 7,
				finishedItemsThatWentOnToMiss: 6,
			},
			{
				referenceId: "ZEN-2",
				risk: 12,
				finishedItemsStillOpenAtThisAge: 7,
				finishedItemsThatWentOnToMiss: 1,
			},
		]);

	it.each(LISTS_WHAT_IS_IN_FLIGHT_TODAY)(
		"every list of what is in flight today carries the risk: %s",
		(key) => {
			expect(builtWithRisk()[key]?.sleRiskColumn).toBeDefined();
		},
	);

	it.each(DOES_NOT_LIST_WHAT_IS_IN_FLIGHT_TODAY)(
		"no other list carries it: %s",
		(key) => {
			expect(builtWithRisk()[key]?.sleRiskColumn).toBeUndefined();
		},
	);

	it("every list is in one of the two lists above", () => {
		const unaccountedFor = Object.keys(builtWithRisk()).filter(
			(key) =>
				!LISTS_WHAT_IS_IN_FLIGHT_TODAY.includes(key) &&
				!DOES_NOT_LIST_WHAT_IS_IN_FLIGHT_TODAY.includes(key),
		);

		expect(
			unaccountedFor,
			"Put each of these in exactly one of the two lists at the top of this block: the first is for lists of what the team has in flight today, which carry the risk column; the second is for every other list, which deliberately does not. Whichever you choose, write the reason in the call-site table in the feature's DESIGN record.",
		).toEqual([]);
	});

	it("no list is claimed that no longer exists", () => {
		const built = builtWithRisk();
		const named = [
			...LISTS_WHAT_IS_IN_FLIGHT_TODAY,
			...DOES_NOT_LIST_WHAT_IS_IN_FLIGHT_TODAY,
		].filter((key) => !(key in built));

		expect(
			named,
			"These payloads were renamed or removed. Update the list that still names them.",
		).toEqual([]);
	});

	const CONTEXT_OF_EVERY_LIST: Record<string, WorkItemsDialogContextId> = {
		featuresWorkedOnOverview: "inProgress",
		sleRisk: "inProgress",
	};

	it.each(["team", "portfolio"] as const)(
		"every View Data payload names a context for a %s",
		(ownerKind) => {
			const built = viewDataWith([], ownerKind, {
				featuresInProgress: {
					items: [inFlightItem(3, "ZEN-3")],
					hiddenCount: 0,
				},
			});

			const opensWith = Object.fromEntries(
				Object.entries(built).map(([key, payload]) => [
					key,
					{
						context: payload?.context,
						ownerKind: payload?.ownerKind,
					},
				]),
			);

			expect(opensWith).toEqual(
				Object.fromEntries(
					Object.entries(CONTEXT_OF_EVERY_LIST).map(([key, context]) => [
						key,
						{ context, ownerKind },
					]),
				),
			);
		},
	);

	// Without this, the first assertion would be satisfied by a descriptor that is always built,
	// and a team that has published no target would get a column of blanks on four lists.
	it("a team with no published target gets the column nowhere", () => {
		const built = viewDataWith([]);

		for (const key of Object.keys(built)) {
			expect(built[key]?.sleRiskColumn).toBeUndefined();
		}
	});

	const aWorkItem = (id: number, overrides: Partial<IWorkItem> = {}) => ({
		...inFlightItem(id, `ZEN-${id}`),
		...overrides,
	});

	const idsOfEvery = (built: ReturnType<typeof viewDataWith>) =>
		Object.fromEntries(
			Object.entries(built).map(([key, payload]) => [
				key,
				payload?.items.map((item) => item.id),
			]),
		);

	it("each list is titled with the team's own words", () => {
		const built = viewDataWith([], "team", {
			title: "Zen Items",
			featuresInProgress: { items: [aWorkItem(3)], hiddenCount: 0 },
			terms: {
				workItem: "Task",
				workItems: "Tasks",
				features: "Goals",
				sle: "Promise",
			},
		});

		const titles = Object.fromEntries(
			Object.entries(built).map(([key, payload]) => [key, payload?.title]),
		);

		expect(titles).toEqual({
			featuresWorkedOnOverview: "Goals being Worked On",
			sleRisk: "Zen Items in Progress",
		});
	});

	it("each list is fed from its own source", () => {
		const built = viewDataWith([], "team", {
			inProgressItems: [aWorkItem(1), aWorkItem(2)],
			featuresInProgress: { items: [aWorkItem(6)], hiddenCount: 0 },
		});

		expect(idsOfEvery(built)).toEqual({
			featuresWorkedOnOverview: [6],
			sleRisk: [1, 2],
		});
	});
});
