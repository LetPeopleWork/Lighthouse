import { describe, expect, it } from "vitest";
import { applicabilityFor } from "./metricsApplicability";

const asksOf = (...methods: string[]) =>
	applicabilityFor(Object.fromEntries(methods.map((name) => [name, () => {}])));

describe("What a service of metrics is asked", () => {
	it.each([
		["getFeaturesWorkedOnInfo", "featuresWorkedOnInfo"],
		["getSleRisk", "sleRisk"],
	] as const)("%s decides whether it is asked for it", (method, key) => {
		expect(asksOf(method)[key]).toBe(true);
		expect(asksOf()[key]).toBe(false);
	});
});
