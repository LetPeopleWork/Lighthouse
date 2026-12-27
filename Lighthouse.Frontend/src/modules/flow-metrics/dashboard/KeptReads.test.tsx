import { QueryClient } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import type { CategoryKey } from "../../../pages/Common/MetricsView/categoryMetadata";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import type { DayRange } from "../reads/metricRead";
import { throughputRead } from "../reads/throughputRead";
import { KeptReads } from "./KeptReads";
import { MovedWidget } from "./MovedWidget";

vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus: null }),
}));

const getThroughput = vi.fn();
let queryClient: QueryClient;

const tab = (open: CategoryKey, range: DayRange) => (
	<KeptReads
		unit={leafUnit}
		range={range}
		categories={open === "flow-metrics" ? [open] : ["flow-metrics", open]}
	>
		{open === "flow-metrics" && (
			<MovedWidget
				widgetKey="throughput"
				unit={leafUnit}
				range={range}
				isCommitPending={false}
				showTips
				info={undefined}
			/>
		)}
	</KeptReads>
);

const status = () =>
	screen.getByTestId("widget-shell-throughput").dataset.widgetStatus;
const itReads = (expected: string) =>
	waitFor(() => expect(status()).toBe(expected));

/** When the query library drops an answer nobody observes, and tells the screen about a new one. */
const theNextTimerTick = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

function openTheTab() {
	const { rerender } = render(tab("flow-metrics", january), {
		wrapper: surroundings(queryClient),
	});
	return (open: CategoryKey, range = january) => rerender(tab(open, range));
}

beforeEach(() => {
	queryClient = new QueryClient({
		defaultOptions: { queries: { retryDelay: 0 } },
	});
	getThroughput.mockReset();
	getThroughput.mockImplementation(
		async (_unit: number, start: Date) =>
			new RunChartData({ 0: [] }, 1, start.getMonth() + 1),
	);
	const none = async () => null;
	flowMetricsComeFrom({
		getThroughput,
		getArrivals: none,
		getThroughputInfo: none,
		getArrivalsInfo: none,
	});
});

describe("The answers of the categories a reader has opened", () => {
	it("are there when the reader comes back, without asking again", async () => {
		const show = openTheTab();
		await itReads("ready");

		show("portfolio");
		await theNextTimerTick();
		show("flow-metrics");

		expect(status()).toBe("ready");
		expect(getThroughput).toHaveBeenCalledTimes(1);
	});

	it("stay failed when the reader comes back, and are never asked twice", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		getThroughput.mockRejectedValue(new Error("the server is gone"));
		const show = openTheTab();
		await itReads("error");

		show("portfolio");
		await theNextTimerTick();
		show("flow-metrics");

		expect(status()).toBe("error");
		expect(getThroughput).toHaveBeenCalledTimes(1);
		logged.mockRestore();
	});

	it("are asked again for another range, and for an earlier range the reader returns to", async () => {
		const show = openTheTab();
		await itReads("ready");

		show("flow-metrics", february);
		await screen.findByText("Total: 2 Work Items");
		show("flow-metrics", january);
		await itReads("ready");

		expect(
			getThroughput.mock.calls.map(([, start]) => start.getMonth() + 1),
		).toEqual([1, 2, 1]);
	});

	it("that arrive while their charts are off screen are what those charts dim next", async () => {
		const show = openTheTab();
		await itReads("ready");
		show("portfolio", february);
		await waitFor(() => expect(getThroughput).toHaveBeenCalledTimes(2));
		await waitFor(() => expect(queryClient.isFetching()).toBe(0));
		getThroughput.mockReturnValue(new Promise(() => {}));

		show("flow-metrics", { from: "2026-03-01", to: "2026-03-10" });

		expect(status()).toBe("loading");
		expect(screen.getByText("Total: 2 Work Items")).toBeInTheDocument();
	});

	it("are not used for a printed page, which always asks the server and leaves the screen as it is", async () => {
		openTheTab();
		await itReads("ready");
		const print = () =>
			act(() => queryClient.query(throughputRead.print(leafUnit, january)));
		getThroughput.mockResolvedValue(new RunChartData({ 0: [] }, 1, 5));

		expect((await print()).total).toBe(5);
		await print();
		await theNextTimerTick();

		expect(getThroughput).toHaveBeenCalledTimes(3);
		expect(screen.getByText("Total: 1 Work Items")).toBeInTheDocument();
	});
});
