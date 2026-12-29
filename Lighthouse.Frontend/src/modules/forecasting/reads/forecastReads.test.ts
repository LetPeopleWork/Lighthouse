import { beforeEach, describe, expect, it, vi } from "vitest";
import { askBacktest } from "./backtestRead";
import { askManualForecast } from "./manualForecastRead";
import { askNewItemForecast } from "./newItemForecastRead";
import { askRealityCheck } from "./realityCheckRead";

const askGraphQl = vi.hoisted(() => vi.fn<() => Promise<unknown>>());

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl }));

const unit = { level: 2, number: 7 };
const manualForecast = () =>
	askManualForecast(unit, {
		remainingItems: 12,
		targetDate: null,
		filter: "AS_CONFIGURED",
	});
const newItemForecast = () =>
	askNewItemForecast(unit, {
		historyFrom: "2026-09-01",
		historyTo: "2026-09-30",
		targetDate: "2026-10-16",
		itemTypes: ["Bug"],
	});

const backtest = () =>
	askBacktest(unit, {
		startDate: new Date(2026, 8, 1),
		endDate: new Date(2026, 8, 30),
		historicalStartDate: new Date(2026, 7, 1),
		historicalEndDate: new Date(2026, 7, 31),
		filter: "AS_CONFIGURED",
	});
const realityCheck = () => askRealityCheck(unit, "AS_CONFIGURED");

beforeEach(() => {
	askGraphQl.mockReset();
});

describe.each([
	["manual", manualForecast, { manualForecast: null }],
	["new item", newItemForecast, { newItemForecast: null }],
	["backtested", backtest, { backtest: null }],
	[
		"backtested, unanswered,",
		backtest,
		{ backtest: { backtest: null, refusal: null } },
	],
	["reality checked", realityCheck, { realityCheck: null }],
])("The %s forecast", (_forecast, ask, withoutForecast) => {
	it.each([
		["is not there", null],
		["has no such forecast", withoutForecast],
	])(
		"names the unit and its level when the unit %s",
		async (_why, answered) => {
			askGraphQl.mockResolvedValue({ unit: answered });

			await expect(ask()).rejects.toThrow(
				"There is no forecast for unit 7 on level 2.",
			);
		},
	);
});

it.each([
	["Excluded 3 work items", "Excluded 3 work items"],
	[null, undefined],
])(
	"The manual forecast hands on what the filter left out: %s",
	async (answered, handedOn) => {
		askGraphQl.mockResolvedValue({
			unit: {
				manualForecast: {
					dates: [],
					itemCounts: [],
					likelihood: null,
					filterApplied: answered !== null,
					excludedSummary: answered,
					hasSufficientData: true,
				},
			},
		});

		const { excludedSummary } = await manualForecast();

		expect(excludedSummary).toBe(handedOn);
	},
);

it.each([
	["Excluded 3 work items", "Excluded 3 work items"],
	[null, undefined],
])(
	"The backtest orders its percentiles and hands on what the filter left out: %s",
	async (answered, handedOn) => {
		askGraphQl.mockResolvedValue({
			unit: {
				backtest: {
					refusal: null,
					backtest: {
						startDate: "2026-09-01",
						endDate: "2026-09-30",
						historicalStartDate: "2026-08-01",
						historicalEndDate: "2026-08-31",
						percentiles: [
							{ percentile: 85, count: 24 },
							{ percentile: 50, count: 29 },
							{ percentile: 95, count: 20 },
							{ percentile: 70, count: 26 },
						],
						actualThroughput: 21,
						filterApplied: answered !== null,
						excludedSummary: answered,
					},
				},
			},
		});

		const { percentiles, excludedSummary } = await backtest();

		expect(percentiles.map((forecast) => forecast.probability)).toEqual([
			50, 70, 85, 95,
		]);
		expect(excludedSummary).toBe(handedOn);
	},
);

describe("The reality check", () => {
	const soundWindow = {
		determination: "NO_WINDOW_SOUND",
		currentSettingStanding: "INSIDE",
		currentSettingNotTestedReason: null,
	};
	const answeredWith = (parts: object) =>
		askGraphQl.mockResolvedValue({
			unit: {
				realityCheck: {
					excludedSummary: null,
					soundWindow,
					levelCoverage: [],
					cells: [],
					...parts,
				},
			},
		});

	it.each([
		["determination", "ALL_WINDOWS_ALIKE", "AllWindowsAlike"],
		["determination", "SOME_WINDOWS_SOUND", "SomeWindowsSound"],
		["determination", "NO_WINDOW_SOUND", "NoWindowSound"],
		["determination", "NOT_ENOUGH_EVIDENCE", "NotEnoughEvidence"],
		["currentSettingStanding", "INSIDE", "Inside"],
		["currentSettingStanding", "OUTSIDE", "Outside"],
		["currentSettingStanding", "NOT_DETERMINED", "NotDetermined"],
		["currentSettingStanding", "NOT_TESTED", "NotTested"],
		["currentSettingNotTestedReason", "USES_FIXED_DATES", "UsesFixedDates"],
		[
			"currentSettingNotTestedReason",
			"NOT_A_POSITIVE_LENGTH",
			"NotAPositiveLength",
		],
		["currentSettingNotTestedReason", null, null],
	])("reads the %s %s as %s", async (field, answered, read) => {
		answeredWith({ soundWindow: { ...soundWindow, [field]: answered } });

		const result = await realityCheck();

		expect(result.soundWindow).toHaveProperty(field, read);
	});

	it("reads how often each level held", async () => {
		answeredWith({
			levelCoverage: [
				{ reading: "SOMETIMES_HELD" },
				{ reading: "NEVER_HELD" },
				{ reading: "ALWAYS_HELD" },
				{ reading: "NOT_EVALUATED" },
			],
		});

		const { levelCoverage } = await realityCheck();

		expect(levelCoverage.map((line) => line.reading)).toEqual([
			"SometimesHeld",
			"NeverHeld",
			"AlwaysHeld",
			"NotEvaluated",
		]);
	});

	it("reads each check, keeping what came back and saying null for what did not", async () => {
		const forecast = [{ probability: 85, value: 12 }];
		const levelOutcomes = [
			{ confidenceLevel: 85, forecastValue: 12, held: true },
		];
		const checked = (reason: string, outcome: string) => ({
			sufficiency: { reason },
			forecast,
			actualCompleted: 0,
			outcome,
			levelOutcomes,
		});
		answeredWith({
			cells: [
				checked("SUFFICIENT", "OVER_FORECAST"),
				checked("SUFFICIENT", "WITHIN_BAND"),
				checked("SUFFICIENT", "UNDER_FORECAST"),
				{ sufficiency: { reason: "TOO_FEW_ACTIVE_DAYS" } },
				{ sufficiency: { reason: "DEGENERATE_FORECAST" } },
			],
		});

		const { cells } = await realityCheck();

		const kept = (outcome: string) => ({
			sufficiency: { reason: "Sufficient" },
			forecast,
			actualCompleted: 0,
			outcome,
			levelOutcomes,
		});
		const nothing = (reason: string) => ({
			sufficiency: { reason },
			forecast: null,
			actualCompleted: null,
			outcome: null,
			levelOutcomes: null,
		});
		expect(cells).toStrictEqual([
			kept("OverForecast"),
			kept("WithinBand"),
			kept("UnderForecast"),
			nothing("TooFewActiveDays"),
			nothing("DegenerateForecast"),
		]);
	});

	it.each([["Excluded 3 work items"], [null]])(
		"hands on what the filter left out: %s",
		async (excludedSummary) => {
			answeredWith({ excludedSummary });

			const result = await realityCheck();

			expect(result.excludedSummary).toBe(excludedSummary);
		},
	);
});
