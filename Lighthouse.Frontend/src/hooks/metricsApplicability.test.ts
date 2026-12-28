import { describe, expect, it } from "vitest";
import { applicabilityFor } from "./metricsApplicability";

const sizeMethods = [
	"getAllFeaturesForSizeChart",
	"getSizePercentiles",
	"getFeatureSizePercentilesInfo",
];
const configuredSizeMethods = ["getFeatureSizePbc", "getFeatureSizeEstimation"];
const everySizeMethod = [...sizeMethods, ...configuredSizeMethods];

const asksOf = (...methods: string[]) =>
	applicabilityFor(
		Object.fromEntries(methods.map((name) => [name, () => {}])),
		{
			selection: false,
			scope: false,
		},
	);
const sizeQuestionsOf = (...methods: string[]) => {
	const asks = asksOf(...methods);
	return {
		sizes: [asks.featureSizeData, asks.featureSizePercentilesInfo],
		configured: [asks.featureSizePbc, asks.featureSizeEstimation],
	};
};
const bothAsked = [true, true];
const neitherAsked = [false, false];

describe("What a service of metrics is asked", () => {
	it("is everything about sizes when it has all of it", () => {
		expect(sizeQuestionsOf(...everySizeMethod)).toEqual({
			sizes: bothAsked,
			configured: bothAsked,
		});
	});

	it.each(sizeMethods)("is nothing about sizes without %s", (missing) => {
		expect(
			sizeQuestionsOf(...everySizeMethod.filter((name) => name !== missing)),
		).toEqual({ sizes: neitherAsked, configured: neitherAsked });
	});

	it.each(configuredSizeMethods)(
		"is only the sizes themselves without %s",
		(missing) => {
			expect(
				sizeQuestionsOf(...everySizeMethod.filter((name) => name !== missing)),
			).toEqual({ sizes: bothAsked, configured: neitherAsked });
		},
	);

	it("is only the sizes themselves when it also knows the Features a unit works on", () => {
		expect(
			sizeQuestionsOf(...everySizeMethod, "getFeaturesInProgress"),
		).toEqual({ sizes: bothAsked, configured: neitherAsked });
	});

	it.each([
		["getFeaturesWorkedOnInfo", "featuresWorkedOnInfo"],
		["getSleRisk", "sleRisk"],
	] as const)("%s decides whether it is asked for it", (method, key) => {
		expect(asksOf(method)[key]).toBe(true);
		expect(asksOf()[key]).toBe(false);
	});
});
