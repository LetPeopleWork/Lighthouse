import { expect, it } from "vitest";
import { failWhenRefused } from "./refusedChange";

it.each([
	["NOT_PREMIUM", 403],
	["NOT_FOUND", 404],
	["NOT_ACCEPTED", 400],
] as const)("fails a change refused as %s with status %i", (reason, code) => {
	expect(() => failWhenRefused({ reason, message: "Why." })).toThrow(
		expect.objectContaining({ code, message: "Why.", problemCode: reason }),
	);
});
