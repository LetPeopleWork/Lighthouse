import { afterEach, beforeAll, beforeEach, expect, it, vi } from "vitest";
import {
	aServerWith,
	ITS_PRINT_PAGE,
	openTheAppAt,
} from "../../../../tests/PrintedMetricsReportKit";
import {
	forgetTheBrowser,
	theCodeOfThePrintPagesIsLoaded,
	thePrintPage,
	thePrintPageIsReady,
} from "../../../../tests/ReportPrintTestKit";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const NOTHING_KNOWN =
	"This version can show none of the sections of this report.";

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	vi.useFakeTimers({ toFake: ["Date"], now: new Date(2026, 9, 2, 9, 15) });
});

afterEach(() => {
	vi.useRealTimers();
	forgetTheBrowser();
});

it.each([
	["says so where it knows none of the charts", "a-later-chart", true],
	["says nothing of it beside a chart it knows", "throughput", false],
])("A printed metrics report %s", async (_what, chart, isSaid) => {
	aServerWith(network, { charts: [chart] });

	await openTheAppAt(ITS_PRINT_PAGE);

	await thePrintPageIsReady();
	expect(thePrintPage().textContent?.includes(NOTHING_KNOWN)).toBe(isSaid);
});
