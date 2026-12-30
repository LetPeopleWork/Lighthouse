import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import shared from "../../samples/report-chart-settings.json";
import {
	chartSettingsOf,
	type StoredChartSettings,
	settingsOfEachChart,
	storedSettingsOf,
} from "./reportChartSettings";

const inOrder = (names: readonly unknown[]) =>
	names.map(String).sort((one, other) => one.localeCompare(other));

const eachInOrder = (table: Readonly<Record<string, readonly string[]>>) =>
	Object.fromEntries(
		Object.entries(table).map(([chart, members]) => [chart, inOrder(members)]),
	);

/** A list as the choice it names, whatever its order; a record of switches as the ones that are on. */
const asChoices = (settings: object) =>
	Object.fromEntries(
		Object.entries(settings).map(([member, value]) => {
			if (Array.isArray(value)) return [member, inOrder(value)];
			if (typeof value !== "object" || value === null) return [member, value];
			const on = Object.entries(value).filter(([, isOn]) => isOn);
			return [member, inOrder(on.map(([name]) => name))];
		}),
	);

describe("The table of settings per chart that server and browser share", () => {
	it("gives each of the three charts exactly its settings", () => {
		expect(eachInOrder(settingsOfEachChart)).toEqual(eachInOrder(shared));
	});
});

describe("The stored settings of a section, as a chart holds them", () => {
	it.each<[StoredChartSettings, object]>([
		[{ sleLine: false }, { sleLine: false }],
		[{ hideOutliers: false }, { hideOutliers: false }],
		[{ namedCycleTime: 7 }, { namedCycleTime: 7 }],
		[{ ageLinesFrom: "cycle-time" }, { ageLinesFrom: "cycleTime" }],
		[{ ageLinesFrom: "work-item-age" }, { ageLinesFrom: "workItemAge" }],
		[{ background: "pace-percentiles" }, { background: "pace" }],
		[{ background: "off" }, { background: "off" }],
		[{ sizeAgainst: "estimate" }, { sizeAgainst: "estimation" }],
		[{ sizeAgainst: "cycle-time" }, { sizeAgainst: "cycleTime" }],
		[{ sizeAgainst: "closed-date" }, { sizeAgainst: "closedDate" }],
		[{ percentileLines: [50, 95] }, { percentileLines: ["50", "95"] }],
		[{ percentileLines: [] }, { percentileLines: [] }],
		[{ states: ["to-do", "done"] }, { states: ["Done", "ToDo"] }],
		[{ states: ["doing"] }, { states: ["Doing"] }],
		[
			{ sleLine: null, percentileLines: null, hideOutliers: true },
			{ hideOutliers: true },
		],
	])("reads %j as %j", (stored, held) => {
		expect(asChoices(chartSettingsOf(stored))).toEqual(held);
	});

	it("are stored again as they were read, with nothing that was not set", async () => {
		const anyStored = fc.record(
			{
				sleLine: fc.boolean(),
				percentileLines: fc.subarray([50, 70, 85, 95]),
				hideOutliers: fc.boolean(),
				namedCycleTime: fc.integer({ min: 1, max: 1000 }),
				ageLinesFrom: fc.constantFrom("cycle-time", "work-item-age"),
				background: fc.constantFrom("off", "pace-percentiles"),
				sizeAgainst: fc.constantFrom("estimate", "cycle-time", "closed-date"),
				states: fc.subarray(["to-do", "doing", "done"], { minLength: 1 }),
			},
			{ requiredKeys: [] },
		);

		await fc.assert(
			fc.property(anyStored, (stored) => {
				const again = storedSettingsOf(chartSettingsOf(stored));
				expect(asChoices(again)).toEqual(asChoices(stored));
			}),
		);
	});
});
