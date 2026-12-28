import { describe, expect, it } from "vitest";
import { columnsStatusOf, frameStateOf } from "./dashboardFrame";

describe("the dashboard frame rules", () => {
	describe("what the frame says about its data", () => {
		it("waits on the Doing states only for the aging chart", () => {
			expect(columnsStatusOf("aging", "loading")).toBe("loading");
			expect(columnsStatusOf("aging", "error")).toBe("error");
			expect(columnsStatusOf("throughput", "loading")).toBe("ready");
		});

		it("waits for the columns, dims only a chart whose columns have arrived, and waits out a pending step", () => {
			expect(frameStateOf("aging", {}, false, "ready")).toEqual({
				status: "ready",
				hasContentToDim: true,
			});
			expect(frameStateOf("aging", {}, false, "error").status).toBe("error");
			expect(frameStateOf("aging", {}, false, "loading")).toEqual({
				status: "loading",
				hasContentToDim: false,
			});
			expect(frameStateOf("aging", {}, true, "ready").status).toBe("loading");
		});
	});
});
