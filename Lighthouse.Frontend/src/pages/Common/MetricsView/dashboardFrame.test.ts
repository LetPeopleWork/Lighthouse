import { describe, expect, it } from "vitest";
import { frameStateOf } from "./dashboardFrame";

describe("the dashboard frame rules", () => {
	it("waits on the Doing states only for the aging chart", () => {
		expect(frameStateOf("aging", "loading").status).toBe("loading");
		expect(frameStateOf("aging", "error").status).toBe("error");
		expect(frameStateOf("throughput", "loading")).toEqual({
			status: "ready",
			hasContentToDim: true,
		});
	});

	it("dims only a chart whose columns have arrived", () => {
		expect(frameStateOf("aging", "ready").hasContentToDim).toBe(true);
		expect(frameStateOf("aging", "loading").hasContentToDim).toBe(false);
	});
});
