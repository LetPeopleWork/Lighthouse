import { act, screen, waitFor } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import {
	aDash,
	readingOf,
	shown,
	theEngagementStartReport,
} from "../../../tests/ReportsTestKit";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import type { IReport } from "../models/Report";
import { useShownSections } from "./metricsReport/useShownSections";
import ReportPrintDocument from "./print/ReportPrintDocument";
import { usePrintPagePorts } from "./print/reportPrintRoutes";
import ThenAndNowReport from "./ThenAndNowReport";
import ChartSettingsPanel from "./wizard/metricsReport/ChartSettingsPanel";
import { metricsReportSections } from "./wizard/metricsReport/metricsReportSections";

const aLevel = (level: number, unit: string, item: string): ILevel => ({
	level,
	ordinal: level,
	unitSingular: unit,
	unitPlural: `${unit}s`,
	itemSingular: item,
	itemPlural: `${item}s`,
	unitCount: 1,
});

// Neither level's words are the seeded Work Item or Feature terms, so those terms can never satisfy a check.
const LEVELS = [aLevel(1, "Squad", "Ticket"), aLevel(2, "Tribe", "Initiative")];

const renderWithLevels = (
	ui: React.ReactElement,
	getLevels: () => Promise<ILevel[]> = () => Promise.resolve(LEVELS),
) =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ levelService: { getLevels } })}
		>
			{ui}
		</ApiServiceContext.Provider>,
	);

const probe = <T,>(
	hook: () => T,
	getLevels?: () => Promise<ILevel[]>,
): { current: T } => {
	const result = {} as { current: T };
	const Probe = () => {
		result.current = hook();
		return null;
	};
	renderWithLevels(<Probe />, getLevels);
	return result;
};

const aReportOfTheLevel = (level: number): IReport => {
	const nothingFinished = aDash("no-finished-items");
	return theEngagementStartReport({
		ownerLevel: level,
		ownerId: 3,
		shownMetricKeys: ["cycle-time", "throughput", "arrivals"],
		thenAndNow: {
			...theEngagementStartReport().thenAndNow,
			metrics: {
				"cycle-time": {
					atThen: {
						p95: nothingFinished,
						p85: nothingFinished,
						p70: nothingFinished,
						p50: nothingFinished,
					},
					atNow: {},
				},
				throughput: {
					atThen: { total: shown(1, 90) },
					atNow: { total: shown(65, 90) },
				},
				arrivals: {
					atThen: { total: shown(1, 90) },
					atNow: { total: shown(2, 90) },
				},
			},
		},
	});
};

const onThePage = (report: IReport) => <ThenAndNowReport report={report} />;
const inThePdf = (report: IReport) => (
	<ReportPrintDocument
		report={report}
		ownerLine="Tribe Apollo"
		producedAt={new Date(2026, 9, 2, 9, 0).getTime()}
	/>
);

describe("A Then & Now report", () => {
	it.each([
		["on the page", onThePage, 2, "Initiative"],
		["in the PDF", inThePdf, 2, "Initiative"],
		["on the page of the lowest level", onThePage, 1, "Ticket"],
	])(
		"names its items with the words of the unit's level, %s",
		async (_where, drawn, level, item) => {
			const { container } = renderWithLevels(drawn(aReportOfTheLevel(level)));
			const phrases = [
				`1 ${item} closed`,
				`65 ${item}s closed`,
				`Total 1 ${item}(?!s)`,
				`Total 65 ${item}s`,
				`Total started 1 ${item}(?!s)`,
				`Total started 2 ${item}s`,
				`No finished ${item}s in Then`,
			];

			await waitFor(() =>
				expect(
					phrases.filter(
						(phrase) => !new RegExp(phrase).test(readingOf(container)),
					),
				).toEqual([]),
			);
			expect(readingOf(container)).not.toMatch(/Work Item|Feature/);
		},
	);
});

const PROCESS_BEHAVIOUR = "process-behaviour-over-time";
const copiesToldApartByMeasure = [
	{ id: "s1", chart: PROCESS_BEHAVIOUR, settings: { metric: "arrivals" } },
	{ id: "s2", chart: PROCESS_BEHAVIOUR, settings: { metric: "feature-size" } },
];
const UPPER_UNIT = { level: 2, id: 3 };
const ITS_WORDS = { items: "Initiatives", sizedItems: "Initiatives" };
const theSeededTerms = (key: string): string =>
	({
		[TERMINOLOGY_KEYS.FEATURE]: "Feature",
		[TERMINOLOGY_KEYS.FEATURES]: "Features",
	})[key] ?? key;

describe("The size measure of a metrics report", () => {
	it("is named with the unit's item word where the wizard lists the sections", () => {
		const rows = metricsReportSections.inReport(
			{ daysBack: "30", name: "", sections: copiesToldApartByMeasure },
			{
				getTerm: theSeededTerms,
				unit: UPPER_UNIT,
				itemWords: ITS_WORDS,
			} as never,
		);

		expect(rows[1].name).toMatch(/\(Initiatives Size\)$/);
	});

	it("is named with the unit's item word in the heading of the section", async () => {
		const shownAs = probe(() =>
			useShownSections({ level: 2, number: 3 }, copiesToldApartByMeasure),
		);

		await waitFor(() =>
			expect(
				shownAs.current(copiesToldApartByMeasure[1]).headingOf("Chart"),
			).toBe("Chart (Initiatives Size)"),
		);
	});

	it("is named with the unit's item word in the choice of the measure", async () => {
		renderWithLevels(
			<ChartSettingsPanel
				sectionId="s2"
				draft={{
					daysBack: "30",
					name: "",
					sections: copiesToldApartByMeasure,
				}}
				onChange={vi.fn()}
				context={{
					getTerm: theSeededTerms,
					unit: UPPER_UNIT,
					itemWords: ITS_WORDS,
					templates: {
						today: "2026-10-02",
						earliestStart: null,
						minimumLengthDays: 14,
						templates: [
							{
								templateKey: "metrics",
								metrics: [],
								charts: [
									{
										key: PROCESS_BEHAVIOUR,
										settings: ["metric"],
										columns: [],
									},
								],
							},
						],
					},
				}}
				disabled={false}
			/>,
		);

		await waitFor(() =>
			expect(
				screen.getByRole("combobox", { name: /Measure/ }),
			).toHaveTextContent("Initiatives Size"),
		);
	});
});

describe("The PDF of a report", () => {
	it("waits for the levels before it prints their words", async () => {
		let answer: (levels: ILevel[]) => void = () => {};
		const ports = probe(
			usePrintPagePorts,
			() =>
				new Promise<ILevel[]>((resolve) => {
					answer = resolve;
				}),
		);

		expect(ports.current.terms.isLoading).toBe(true);
		act(() => answer(LEVELS));

		await waitFor(() => expect(ports.current.terms.isLoading).toBe(false));
		expect(ports.current.terms.itemWordsOf(2).itemPlural).toBe("Initiatives");
		expect(ports.current.terms.error).toBeNull();
	});

	it("says that the levels could not be read and asks for them again on request", async () => {
		const getLevels = vi
			.fn<() => Promise<ILevel[]>>()
			.mockRejectedValueOnce(new Error("offline"))
			.mockResolvedValue(LEVELS);
		const ports = probe(usePrintPagePorts, getLevels);

		await waitFor(() => expect(ports.current.terms.error).not.toBeNull());
		act(() => ports.current.terms.refetch());

		await waitFor(() =>
			expect(ports.current.terms.itemWordsOf(2).itemPlural).toBe("Initiatives"),
		);
		expect(getLevels).toHaveBeenCalledTimes(2);
		expect(ports.current.terms.error).toBeNull();
	});
});
