import { describe, expect, it, vi } from "vitest";
import { january, leafUnit } from "../../../tests/flowMetricsHarness";
import type { IOrganisationApi } from "../../organisation";
import { blackoutDaysRead } from "./blackoutDaysRead";

const organisationApi = (daysBetween: IOrganisationApi["getBlackoutDays"]) =>
	({ getBlackoutDays: daysBetween }) as unknown as IOrganisationApi;

describe("The read of the blackout days", () => {
	// The older answer a chart dims is kept under the read itself.
	it("is the same one for the same API", () => {
		const api = organisationApi(async () => []);

		const read = blackoutDaysRead(api);

		expect(blackoutDaysRead(api)).toBe(read);
		expect(blackoutDaysRead(organisationApi(async () => []))).not.toBe(read);
	});

	it("fails when they cannot be read, so whoever draws them knows, and says so in the log", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const gone = new Error("the server is gone");
		const read = blackoutDaysRead(organisationApi(() => Promise.reject(gone)));

		await expect(read.live(leafUnit, january).queryFn()).rejects.toBe(gone);

		expect(logged).toHaveBeenCalledExactlyOnceWith(expect.any(String), gone);
		logged.mockRestore();
	});
});
