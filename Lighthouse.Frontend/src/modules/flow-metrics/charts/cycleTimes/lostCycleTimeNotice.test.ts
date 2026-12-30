import { describe, expect, it } from "vitest";
import type { ILicenseStatus } from "../../../../models/ILicenseStatus";
import { lostCycleTimeNotice } from "./lostCycleTimeNotice";

const licence = (canUsePremiumFeatures: boolean) =>
	({ canUsePremiumFeatures }) as ILicenseStatus;

describe("What a report says of a Cycle Time it cannot draw", () => {
	it.each([
		[
			licence(false),
			"The Flow Time chosen for this section needs a Premium licence.",
		],
		[null, "Could not load the license."],
		[licence(true), "The Flow Time chosen for this section no longer exists."],
	])("with the licence %j: %s", (license, sentence) => {
		expect(lostCycleTimeNotice("Flow Time", undefined, license)).toBe(sentence);
	});
});
