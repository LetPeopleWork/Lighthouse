import { describe, expect, it, vi } from "vitest";
import type { IBlackoutPeriodService } from "../../../services/Api/BlackoutPeriodService";
import { january, leafUnit } from "../../../tests/flowMetricsHarness";
import { blackoutPeriodsRead } from "./blackoutPeriodsRead";

const service = (getAll: IBlackoutPeriodService["getAll"]) =>
	({ getAll }) as IBlackoutPeriodService;

describe("The read of the blackout periods", () => {
	// The older answer a chart dims is kept under the read itself.
	it("is the same one for the same service", () => {
		const blackoutPeriods = service(async () => []);

		const read = blackoutPeriodsRead(blackoutPeriods);

		expect(blackoutPeriodsRead(blackoutPeriods)).toBe(read);
		expect(blackoutPeriodsRead(service(async () => []))).not.toBe(read);
	});

	it("fails when they cannot be read, so whoever draws them knows, and says so in the log", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const gone = new Error("the server is gone");
		const read = blackoutPeriodsRead(service(() => Promise.reject(gone)));

		await expect(read.live(leafUnit, january).queryFn()).rejects.toBe(gone);

		expect(logged).toHaveBeenCalledExactlyOnceWith(expect.any(String), gone);
		logged.mockRestore();
	});
});
