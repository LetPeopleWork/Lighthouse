import { describe, expect, it } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { retriesUnlessFinal } from "./reportReadFailures";

const NOT_ALLOWED = new ApiError(
	403,
	"No access",
	undefined,
	undefined,
	"not-allowed",
);
const REFUSED_WITHOUT_A_LICENSE = new ApiError(403, "No license");
const GONE = new ApiError(404, "Gone");
const MADE_BY_A_NEWER_VERSION = new ApiError(422, "Cannot be read");
const SERVER_DOWN = new ApiError(503, "Down");
const NOT_FROM_THE_SERVER = Object.assign(new Error("Unknown"), { code: 404 });

/** How often a read is repeated before the failure is shown. */
const retriesOf = (usualRetry: unknown, error: Error) => {
	const retries = retriesUnlessFinal(usualRetry);
	let failures = 0;
	while (failures < 5 && retries(failures, error)) failures++;
	return failures;
};

describe("Asking again after a report could not be read", () => {
	it.each([
		["the reader may not read it", NOT_ALLOWED],
		["it no longer exists", GONE],
		["a newer version made it", MADE_BY_A_NEWER_VERSION],
	])("never asks again when %s", (_, error) => {
		expect(retriesOf(2, error)).toBe(0);
	});

	it.each([
		["the server is down", SERVER_DOWN],
		["the server has no valid license", REFUSED_WITHOUT_A_LICENSE],
		["the failure did not come from the server", NOT_FROM_THE_SERVER],
	])("asks again as often as the app usually does when %s", (_, error) => {
		expect(retriesOf(2, error)).toBe(2);
	});

	it("follows an app that always or never asks again", () => {
		expect(retriesOf(true, SERVER_DOWN)).toBe(5);
		expect(retriesOf(false, SERVER_DOWN)).toBe(0);
	});
});
