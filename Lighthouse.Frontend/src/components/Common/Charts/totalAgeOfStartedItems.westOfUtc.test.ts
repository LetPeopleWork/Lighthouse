import { formatLocalDate } from "../../../utils/date/localDate";
import { dayOfRun } from "./totalAgeOfStartedItems";

describe("dayOfRun west of UTC", () => {
	// New York puts its clocks back on 1 November 2026, so that day lasts 25 hours.
	it("names each calendar day once across the end of daylight saving", () => {
		const start = new Date(2026, 9, 31);

		expect(
			[0, 1, 2].map((offset) => formatLocalDate(dayOfRun(start, offset))),
		).toEqual(["2026-10-31", "2026-11-01", "2026-11-02"]);
	});
});
