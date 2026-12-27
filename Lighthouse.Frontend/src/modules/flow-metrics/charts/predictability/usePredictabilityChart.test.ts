import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ForecastPredictabilityScore } from "../../../../models/Forecasts/ForecastPredictabilityScore";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { deferred } from "../../../../tests/HeldMetricsService";
import { usePredictabilityChart } from "./usePredictabilityChart";
import { usePredictabilityTile } from "./usePredictabilityTile";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);
const licence = { canUsePremiumFeatures: true };
let isLicenceKnown = true;
vi.mock("../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: isLicenceKnown ? licence : null,
	}),
}));

const scoreOf = (score: number) =>
	new ForecastPredictabilityScore(
		[{ percentile: 85, value: 2 }],
		score,
		new Map([[1, 3]]),
	);

let filtered: ReturnType<typeof deferred<unknown>>;
/** Each time the filtered score was asked for, with the way to answer it. */
let filteredAsked: ReturnType<typeof deferred<unknown>>[];

const open = async <T>(chart: () => T) => {
	const { result } = renderHook(chart, { wrapper: surroundings() });
	await actAndSettle(() => {});
	return result;
};

/** What the filter switch of the chart does when the reader presses it. */
const filterOf = (body: unknown) =>
	(
		body as {
			props: {
				filterToggle: { props: { onChange: (on: boolean) => void } };
			};
		}
	).props.filterToggle.props.onChange;

const scoreShownBy = (body: unknown) =>
	(body as { props: { data: ForecastPredictabilityScore } }).props.data
		.predictabilityScore;

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	licence.canUsePremiumFeatures = true;
	isLicenceKnown = true;
	filtered = deferred();
	filteredAsked = [];
	flowMetricsComeFrom({
		getMultiItemForecastPredictabilityScore: (
			_unit: number,
			_from: Date,
			_to: Date,
			view?: "filtered",
		) => {
			if (!view) return Promise.resolve(scoreOf(0.4));
			const asked = filteredAsked.length === 0 ? filtered : deferred<unknown>();
			filteredAsked.push(asked);
			return asked.promise;
		},
		getPredictabilityScoreInfo: async () => ({
			comparison: { direction: "up", metricLabel: "Predictability" },
		}),
	});
});

describe("The predictability charts", () => {
	it("keeps the score of everything on screen until the filtered one is there", async () => {
		const result = await open(() => usePredictabilityChart(leafUnit, january));
		expect(scoreShownBy(result.current.body)).toBe(0.4);
		expect(result.current.status).toBe("ready");
		expect(result.current.body).toMatchObject({
			props: { data: scoreOf(0.4) },
		});

		await actAndSettle(() => filterOf(result.current.body)(true));
		expect(result.current).toMatchObject({
			status: "loading",
			hasContentToDim: true,
		});
		expect(scoreShownBy(result.current.body)).toBe(0.4);

		await actAndSettle(() => filtered.resolve(scoreOf(0.9)));
		expect(result.current.status).toBe("ready");
		expect(scoreShownBy(result.current.body)).toBe(0.9);
	});

	it("says that the filtered score could not be loaded", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		const result = await open(() => usePredictabilityChart(leafUnit, january));

		await actAndSettle(() => filterOf(result.current.body)(true));
		await actAndSettle(() => filtered.reject(new Error("gone")));

		expect(result.current.status).toBe("error");
		vi.restoreAllMocks();
	});

	it.each([
		[true, true],
		[false, false],
	])(
		"offers the switch knowing whether there is Premium (%s) and a forecast filter (%s)",
		async (isPremium, hasFilter) => {
			licence.canUsePremiumFeatures = isPremium;

			const result = await open(() =>
				usePredictabilityChart(
					{ ...leafUnit, hasThroughputFilter: hasFilter },
					january,
				),
			);

			expect(result.current.body).toMatchObject({
				props: { filterToggle: { props: { isPremium, hasFilter } } },
			});
		},
	);

	it("offers no Premium switch while the licence is not known", async () => {
		isLicenceKnown = false;

		const result = await open(() => usePredictabilityChart(leafUnit, january));

		expect(result.current.body).toMatchObject({
			props: { filterToggle: { props: { isPremium: false } } },
		});
	});

	it("never asks for the filtered score while the filter is off", async () => {
		await open(() => usePredictabilityChart(leafUnit, january));

		expect(filteredAsked).toEqual([]);
	});

	it("asks for the filtered score once, however often the filter is switched", async () => {
		const result = await open(() => usePredictabilityChart(leafUnit, january));

		await actAndSettle(() => filterOf(result.current.body)(true));
		await actAndSettle(() => filtered.resolve(scoreOf(0.9)));
		await actAndSettle(() => filterOf(result.current.body)(false));
		expect(scoreShownBy(result.current.body)).toBe(0.4);
		await actAndSettle(() => filterOf(result.current.body)(true));

		expect(filteredAsked).toHaveLength(1);
		expect(scoreShownBy(result.current.body)).toBe(0.9);
	});

	it("waits for the filtered score of the new range and never shows a late one of the range before", async () => {
		const { result, rerender } = renderHook(
			(range) => usePredictabilityChart(leafUnit, range),
			{ wrapper: surroundings(), initialProps: january },
		);
		await actAndSettle(() => {});
		await actAndSettle(() => filterOf(result.current.body)(true));
		await actAndSettle(() => rerender(february));
		await actAndSettle(() => filtered.resolve(scoreOf(0.9)));

		expect(result.current.status).toBe("loading");
		expect(scoreShownBy(result.current.body)).toBe(0.4);

		await actAndSettle(() => filteredAsked[1].resolve(scoreOf(0.7)));
		expect(result.current.status).toBe("ready");
		expect(scoreShownBy(result.current.body)).toBe(0.7);
	});

	it("says on the tile that the score could not be loaded, and logs why", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		flowMetricsComeFrom({
			getMultiItemForecastPredictabilityScore: () =>
				Promise.reject(new Error("gone")),
			getPredictabilityScoreInfo: async () => null,
		});

		const result = await open(() => usePredictabilityTile(leafUnit, january));

		expect(result.current.status).toBe("error");
		expect(logged).toHaveBeenCalledWith(
			"Error fetching predictability data:",
			expect.any(Error),
		);
		logged.mockRestore();
	});

	it("shows the tile its score and how it compares", async () => {
		const result = await open(() => usePredictabilityTile(leafUnit, january));

		expect(result.current.body).toMatchObject({ props: { score: 0.4 } });
		expect(result.current.trend).toMatchObject({
			direction: "up",
			metricLabel: "Predictability",
		});
	});
});
