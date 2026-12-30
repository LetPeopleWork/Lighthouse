import { screen } from "@testing-library/react";
import type { ComponentProps, ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { renderWithLevelsFollowingTheTerms } from "../../../../tests/ReportSectionsTestKit";
import PrintedMetricsReport from "./PrintedMetricsReport";

const { useItemFields } = vi.hoisted(() => ({ useItemFields: vi.fn() }));

vi.mock("../../../flow-metrics", async (original) => {
	const { useEffect } = await import("react");
	return {
		...(await original<object>()),
		useItemFields,
		useChartUnit: () => ({ unit: null, status: "ready" }),
		PrintedCharts: ({ children }: { children: ReactNode }) => children,
		PrintedChart: ({
			tell,
			renderPrinted,
		}: {
			tell: (status: string) => void;
			renderPrinted: (parts: object) => ReactNode;
		}) => {
			useEffect(() => tell("ready"), [tell]);
			return renderPrinted({
				heading: <h2>Its name</h2>,
				chart: <figure>Its chart</figure>,
				behind: {},
			});
		},
	};
});

vi.mock("../metricsReport/ItemListTable", async (original) => ({
	...(await original<object>()),
	default: () => <table aria-label="Its list" />,
}));

vi.mock("./PrintedPages", () => ({
	default: ({ children }: { children: ReactNode }) => children,
}));

const LIST = { columns: ["field:12"], orderBy: "field:12", descending: true };

const theReportOf = (section: object) => {
	const tellSection = vi.fn();
	const report = {
		ownerLevel: 1,
		ownerId: 7,
		metrics: {
			daysBack: 45,
			from: "2026-08-19",
			to: "2026-10-02",
			sections: [{ id: "s1", chart: "throughput", ...section }],
		},
	};
	renderWithLevelsFollowingTheTerms(
		<PrintedMetricsReport
			{...({ report, tellSection } as unknown as ComponentProps<
				typeof PrintedMetricsReport
			>)}
		/>,
	);
	return tellSection;
};

const theFieldsAre = (state: object) =>
	useItemFields.mockReturnValue({
		fields: [],
		isPending: false,
		isFailed: false,
		...state,
	});

beforeEach(() => theFieldsAre({}));

describe("A printed section with a list", () => {
	it.each([
		["waits for the names of its fields", { isPending: true }, "pending"],
		["fails with them", { isFailed: true }, "failed"],
		["is done once they are there", {}, "loaded"],
	])("%s", (_what, state, told) => {
		theFieldsAre(state);

		const tellSection = theReportOf({ list: LIST });

		expect(tellSection).toHaveBeenLastCalledWith("s1", told);
	});

	it.each([
		["the list alone", { showChart: false, list: LIST }, false, true],
		["the chart with its list", { showChart: true, list: LIST }, true, true],
		["the chart alone", { showChart: true }, true, false],
		["the chart where no list stands in", { showChart: false }, true, false],
	])("prints %s", (_what, section, hasChart, hasList) => {
		theReportOf(section);

		expect(screen.queryByRole("figure") !== null).toBe(hasChart);
		expect(screen.queryByRole("heading", { name: "Its name" }) !== null).toBe(
			!hasChart,
		);
		expect(screen.queryByRole("table") !== null).toBe(hasList);
	});
});
