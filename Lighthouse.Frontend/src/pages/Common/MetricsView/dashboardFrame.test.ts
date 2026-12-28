import type { ReactNode } from "react";
import { describe, expect, it } from "vitest";
import { bodyOf, columnsStatusOf, frameStateOf } from "./dashboardFrame";
import type { FetchKeyStates, WidgetStatus } from "./widgetStatus";

const workedOn = "featuresWorkedOnOverview";
const answered = (status: WidgetStatus, hasData = true): FetchKeyStates => ({
	featuresWorkedOnInfo: { status, hasData },
});
const chart = "a chart" as ReactNode;

describe("the dashboard frame rules", () => {
	describe("what the frame says about its data", () => {
		it("waits on the Doing states only for the aging chart", () => {
			expect(columnsStatusOf("aging", "loading")).toBe("loading");
			expect(columnsStatusOf("aging", "error")).toBe("error");
			expect(columnsStatusOf("throughput", "loading")).toBe("ready");
		});

		it("reports the worst of the data and the columns, and dims only a chart that has an older picture", () => {
			expect(frameStateOf(workedOn, answered("ready"), false, "ready")).toEqual(
				{ status: "ready", hasContentToDim: true },
			);
			expect(
				frameStateOf(workedOn, answered("error"), false, "ready").status,
			).toBe("error");
			expect(
				frameStateOf(workedOn, answered("ready"), false, "loading"),
			).toEqual({ status: "loading", hasContentToDim: false });
			expect(
				frameStateOf(workedOn, answered("ready"), true, "ready").status,
			).toBe("loading");
			expect(
				frameStateOf(workedOn, answered("error"), false, "loading").status,
			).toBe("error");
			expect(
				frameStateOf(workedOn, answered("loading", false), false, "error")
					.status,
			).toBe("error");
			expect(
				frameStateOf(workedOn, answered("loading", false), false, "ready"),
			).toEqual({ status: "loading", hasContentToDim: false });
		});

		it("shows the chart only once its data and columns have arrived", () => {
			expect(bodyOf(workedOn, chart, answered("ready"), "ready")).toBe(chart);
			expect(
				bodyOf(workedOn, chart, answered("loading", false), "ready"),
			).toBeNull();
			expect(bodyOf(workedOn, chart, answered("ready"), "loading")).toBeNull();
		});
	});
});
