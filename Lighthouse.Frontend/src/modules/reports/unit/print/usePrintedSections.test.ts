import { act, renderHook } from "@testing-library/react";
import { expect, it } from "vitest";
import type { IMetricsReport, OpenedReport } from "../../models/Report";
import type { PrintTerms } from "./printTerms";
import { usePrintedSections } from "./usePrintedSections";

const terms = {
	getTerm: (key: string) => key,
	itemWordsOf: () => ({
		itemSingular: "Task",
		itemPlural: "Tasks",
		childItemPlural: "Work Items",
		hasDefaultSize: false,
		sizedBy: null,
	}),
} as unknown as PrintTerms;

const report: IMetricsReport = {
	id: 5,
	name: "Are we predictable?",
	templateKey: "metrics",
	ownerLevel: 1,
	ownerId: 7,
	createdOn: "2026-10-02",
	concurrencyToken: "1",
	notesInPdf: "NONE",
	metrics: {
		daysBack: 1,
		from: "2026-10-02",
		to: "2026-10-02",
		sections: [
			{ id: "s1", chart: "throughput" },
			{ id: "s2", chart: "throughput" },
		],
	},
};

it("The sections of a printed report are on their way from the moment it is read, until each says otherwise", () => {
	const { result, rerender } = renderHook(
		(read: OpenedReport | undefined) => usePrintedSections(read, terms),
		{ initialProps: undefined as OpenedReport | undefined },
	);
	expect(result.current.sections).toEqual([]);

	rerender(report);
	expect(result.current.sections).toEqual([
		{ title: "Tasks Completed", state: "pending" },
		{ title: "Tasks Completed", state: "pending" },
	]);

	act(() => result.current.tellSection("s2", "loaded"));
	expect(result.current.sections.map(({ state }) => state)).toEqual([
		"pending",
		"loaded",
	]);
});
