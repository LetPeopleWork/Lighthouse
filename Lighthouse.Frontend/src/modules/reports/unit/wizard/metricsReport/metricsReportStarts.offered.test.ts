import { describe, expect, it } from "vitest";
import { metricsReportStarts } from "./metricsReportStarts";

const filledBy = (
	key: string,
	charts: { key: string; settings: string[]; columns?: string[] }[],
) =>
	metricsReportStarts
		.find((start) => start.key === key)
		?.draft({
			getTerm: (term: string) => term,
			templates: {
				today: "2026-10-02",
				earliestStart: null,
				minimumLengthDays: 1,
				templates: [{ templateKey: "metrics", metrics: [], charts }],
			},
		}).sections;

describe("a ready-made start on a level that offers less, or more, than it plans", () => {
	it("leaves out a setting the level does not offer", () => {
		const [aging] =
			filledBy("daily", [
				{ key: "work-item-aging", settings: ["percentileLines"] },
			]) ?? [];

		expect(aging.settings).toEqual({ percentileLines: [50, 85] });
	});

	it("adds no list to a chart that is planned without one", () => {
		const [throughput] =
			filledBy("doing", [
				{ key: "throughput", settings: [], columns: ["name"] },
			]) ?? [];

		expect(throughput).toMatchObject({ chart: "throughput" });
		expect(throughput.list ?? null).toBeNull();
	});

	it("has a key of its own, because no key means an empty report", () => {
		expect(metricsReportStarts.every(({ key }) => key !== "")).toBe(true);
	});
});
