import { afterEach, describe, expect, it, vi } from "vitest";
import { localeDateFormat } from "./localeDateFormat";

const RealFormat = Intl.DateTimeFormat;

describe("the format of the calendar fields", () => {
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it.each([
		["en-US", "MM/DD/YYYY"],
		["de-CH", "DD.MM.YYYY"],
		["sv-SE", "YYYY-MM-DD"],
		["hu-HU", "YYYY. MM. DD."],
	])(
		"follows the order and the separators of a reader in %s",
		(reader, format) => {
			vi.spyOn(Intl, "DateTimeFormat").mockImplementation(
				function readersOwn() {
					return new RealFormat(reader);
				},
			);

			expect(localeDateFormat()).toBe(format);
		},
	);
});
