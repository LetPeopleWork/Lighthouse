import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { ILicenseStatus } from "../../../../../models/ILicenseStatus";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import type { StoredChartSettings } from "../../metricsReport/reportChartSettings";
import type { SectionsContext } from "../sections/reportTypeSections";
import ChartSettingsPanel from "./ChartSettingsPanel";
import type { MetricsReportDraft } from "./metricsReportDraft";

const LICENSED = () =>
	Promise.resolve({ canUsePremiumFeatures: true } as ILicenseStatus);
const NEVER = () => new Promise<never>(() => {});

const aPanel = ({
	chart = "cycle-time-scatterplot",
	offered = ["namedCycleTime"],
	settings = {} as StoredChartSettings,
	level = 1,
	estimationField = null as number | null,
	definitions = [{ id: 4, name: "Lead Time" }],
	license = LICENSED as () => Promise<ILicenseStatus>,
	disabled = false,
} = {}) => {
	const all = createMockApiServiceContext({});
	const onChange = vi.fn<(draft: MetricsReportDraft) => void>();
	const draft = {
		sections: [{ id: "s1", chart, settings }],
	} as unknown as MetricsReportDraft;
	const context = {
		getTerm: (key: string) => key,
		unit: { id: 7, level },
		templates: {
			templates: [
				{ templateKey: "metrics", charts: [{ key: chart, settings: offered }] },
			],
		},
	} as unknown as SectionsContext;
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={{
				...all,
				unitService: {
					...all.unitService,
					getUnit: vi.fn().mockResolvedValue({ id: 7, systemWIPLimit: 0 }),
					getUnitSettings: vi.fn().mockResolvedValue({
						cycleTimeDefinitions: definitions,
						estimationAdditionalFieldDefinitionId: estimationField,
					}),
				},
				licensingService: {
					...all.licensingService,
					getLicenseStatus: vi.fn(license),
				},
			}}
		>
			<ChartSettingsPanel
				sectionId="s1"
				draft={draft}
				onChange={onChange}
				context={context}
				disabled={disabled}
			/>
		</ApiServiceContext.Provider>,
	);
	return () => onChange.mock.lastCall?.[0].sections[0].settings;
};

const opened = async () => {
	await userEvent.click(await screen.findByRole("combobox"));
	return screen.getAllByRole("option").map((option) => option.textContent);
};

const pick = (name: string) =>
	userEvent.click(screen.getByRole("option", { name }));

describe("Which Cycle Time a scatterplot shows", () => {
	it.each([
		[{}, "Lead Time", 4],
		[{ namedCycleTime: 4 }, "Default", null],
	])("from %j picking %s stores %j", async (settings, name, stored) => {
		const sent = aPanel({ settings });

		expect(await opened()).toEqual(["Default", "Lead Time"]);
		await pick(name);

		expect(sent()).toEqual({ namedCycleTime: stored });
	});

	it("is not asked where the unit has none of its own", async () => {
		aPanel({ definitions: [] });

		await waitFor(() => expect(screen.queryByRole("progressbar")).toBeNull());

		expect(screen.queryByRole("combobox")).toBeNull();
	});

	it("waits for the license before it calls a stored one missing", async () => {
		aPanel({
			offered: ["sizeAgainst", "namedCycleTime"],
			settings: { namedCycleTime: 99 },
			license: NEVER,
		});

		// The other choice stands once the unit is read, so what still turns is the wait for the license.
		expect(await screen.findByRole("combobox")).toHaveTextContent("cycleTime");

		expect(screen.getByRole("progressbar", { name: "Loading" })).toBeVisible();
		expect(screen.getAllByRole("combobox")).toHaveLength(1);
	});

	it("says so when the license could not be read for a stored one that is missing", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		aPanel({
			settings: { namedCycleTime: 99 },
			license: () => Promise.reject(new Error("no")),
		});

		expect(await screen.findByRole("combobox")).toHaveTextContent(
			"Could not load the license",
		);
	});
});

describe("What the sizes are drawn against", () => {
	it.each([
		[2, 3, {}, "Estimate", ["Estimate", "cycleTime", "Closed Date"]],
		[2, null, {}, "cycleTime", ["cycleTime", "Closed Date"]],
		[1, 3, {}, "cycleTime", ["cycleTime", "Closed Date"]],
		[
			1,
			null,
			{ sizeAgainst: "estimate" },
			"Estimate",
			["Estimate", "cycleTime", "Closed Date"],
		],
	])(
		"on level %i with estimation field %j and %j reads %s",
		async (level, estimationField, settings, shown, offers) => {
			const sent = aPanel({
				chart: "feature-size",
				offered: ["sizeAgainst"],
				level,
				estimationField,
				settings,
			});

			expect(await screen.findByRole("combobox")).toHaveTextContent(shown);
			expect(await opened()).toEqual(offers);
			await pick("Closed Date");

			expect(sent()).toEqual({ ...settings, sizeAgainst: "closed-date" });
		},
	);
});

describe("The settings a chart has by itself", () => {
	const boxes = () =>
		screen
			.getAllByRole<HTMLInputElement>("checkbox")
			.filter((box) => box.checked)
			.map((box) => box.closest("label")?.textContent);

	it.each([
		[
			"cycle-time-scatterplot",
			"percentileLines",
			{},
			["50%", "70%", "85%", "95%"],
			"70%",
			{ percentileLines: [50, 85, 95] },
		],
		[
			"cycle-time-scatterplot",
			"percentileLines",
			{ percentileLines: [85] },
			["85%"],
			"50%",
			{ percentileLines: [50, 85] },
		],
		[
			"cycle-time-scatterplot",
			"hideOutliers",
			{},
			["Hide outliers"],
			"Hide outliers",
			{ hideOutliers: false },
		],
		[
			"work-item-aging",
			"background",
			{},
			[],
			"Pace percentiles",
			{ background: "pace-percentiles" },
		],
		[
			"work-item-aging",
			"background",
			{ background: "pace-percentiles" },
			["Pace percentiles"],
			"Pace percentiles",
			{ background: "off" },
		],
		[
			"feature-size",
			"states",
			{},
			["Done"],
			"In Progress",
			{ states: ["doing", "done"] },
		],
		[
			"feature-size",
			"states",
			{ states: ["to-do", "done"] },
			["To Do", "Done"],
			"Done",
			{ states: ["to-do"] },
		],
		[
			"cycle-time-scatterplot",
			"sleLine",
			{},
			["sle line"],
			"sle line",
			{ sleLine: false },
		],
		["work-item-aging", "sleLine", {}, [], "sle line", { sleLine: true }],
	] as const)(
		"%s, %s from %j",
		async (chart, setting, settings, ticked, click, stored) => {
			const sent = aPanel({
				chart,
				offered: [setting],
				settings: settings as StoredChartSettings,
			});

			expect(boxes()).toEqual(ticked);
			await userEvent.click(screen.getByRole("checkbox", { name: click }));

			expect(sent()).toEqual(stored);
		},
	);

	it("keeps the last state ticked", () => {
		aPanel({
			chart: "feature-size",
			offered: ["states"],
			settings: { states: ["doing"] },
		});

		expect(
			screen.getByRole("checkbox", { name: "In Progress" }),
		).toBeDisabled();
		expect(screen.getByRole("checkbox", { name: "Done" })).toBeEnabled();
	});

	it("draws the age lines from Cycle Time until Work Item Age is picked", async () => {
		const sent = aPanel({
			chart: "work-item-aging",
			offered: ["ageLinesFrom"],
		});

		expect(screen.getByRole("combobox")).toHaveTextContent("cycleTime");
		expect(await opened()).toEqual(["cycleTime", "workItemAge"]);
		await pick("workItemAge");

		expect(sent()).toEqual({ ageLinesFrom: "work-item-age" });
	});

	it("cannot be changed while the report is being saved", () => {
		aPanel({
			chart: "feature-size",
			offered: ["percentileLines", "states"],
			disabled: true,
		});

		for (const box of screen.getAllByRole("checkbox")) {
			expect(box).toBeDisabled();
		}
	});
});
