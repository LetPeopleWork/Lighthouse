import { beforeEach, describe, expect, it, vi } from "vitest";
import { askManualForecast } from "./manualForecastRead";
import { askNewItemForecast } from "./newItemForecastRead";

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

beforeEach(() => {
	askGraphQl.mockReset();
});

describe.each([
	["manual", manualForecast, { manualForecast: null }],
	["new item", newItemForecast, { newItemForecast: null }],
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
