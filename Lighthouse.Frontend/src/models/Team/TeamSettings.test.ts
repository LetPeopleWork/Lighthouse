import { describe, expect, it } from "vitest";
import {
	DEFAULT_FEATURE_WIP,
	FEATURE_WIP_LEAST_HINT,
	LEAST_FEATURE_WIP,
} from "./TeamSettings";

describe("Feature WIP limits", () => {
	it("starts a Team at the least Feature WIP, 1, and says so in its hint", () => {
		expect(LEAST_FEATURE_WIP).toBe(1);
		expect(DEFAULT_FEATURE_WIP).toBe(1);
		expect(FEATURE_WIP_LEAST_HINT).toBe("Must be at least 1");
	});
});
