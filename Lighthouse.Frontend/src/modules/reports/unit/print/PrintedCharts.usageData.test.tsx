import { afterEach, beforeAll, beforeEach, expect, it, vi } from "vitest";
import {
	aServerWith,
	everythingElseHasArrived,
	ITS_PRINT_PAGE,
	openTheAppAt,
	theUsageNoted,
} from "../../../../tests/PrintedMetricsReportKit";
import {
	forgetTheBrowser,
	theCodeOfThePrintPagesIsLoaded,
	thePrintPageIsReady,
} from "../../../../tests/ReportPrintTestKit";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

/** One day of the share within the SLE, which the answers of the print tests do not hold. */
const alsoAnswersTheSharesOverTime = () => {
	const answersTheRest = network.getMockImplementation();
	network.mockImplementation((config) => {
		if (!String(config.data).includes("query WithinSleOverTime"))
			return answersTheRest?.(config);
		const day = {
			recordedAt: "2026-09-30",
			horizon: 30,
			closedCount: 20,
			withinCount: 15,
			slePercentile: 85,
			sleDays: 10,
			origin: "RECORDED",
			verdict: "MEASURED",
			sharePercent: 75,
		};
		const withinSleOverTime = {
			currentSlePercentile: 85,
			currentSleDays: 10,
			minimumClosed: 10,
			days: [day],
		};
		return Promise.resolve({
			data: { data: { unit: { flowMetrics: { withinSleOverTime } } } },
			status: 200,
			statusText: "",
			headers: {},
			config,
		});
	});
};

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	vi.useFakeTimers({ toFake: ["Date"], now: new Date(2026, 9, 2, 9, 15) });
	theUsageNoted();
});

afterEach(() => {
	vi.useRealTimers();
	forgetTheBrowser();
});

it("The charts that note a reader's click note nothing when they are printed", async () => {
	aServerWith(network, {
		charts: ["cycle-time-scatterplot", "within-sle-over-time"],
	});
	alsoAnswersTheSharesOverTime();

	await openTheAppAt(ITS_PRINT_PAGE);

	await thePrintPageIsReady();
	await everythingElseHasArrived();
	expect(theUsageNoted()).toEqual([]);
});
