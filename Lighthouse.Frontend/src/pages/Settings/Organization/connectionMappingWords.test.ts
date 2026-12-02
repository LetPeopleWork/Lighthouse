import { describe, expect, it } from "vitest";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { alreadyOnThisLevelLine, subTabNameOf } from "./connectionMappingWords";

const aConnection = (url?: string) =>
	new WorkTrackingSystemConnection({
		id: 1,
		name: "Our tracker",
		workTrackingSystem: "Jira",
		options:
			url === undefined
				? [
						{
							key: "proxy",
							value: "https://proxy.example.com",
							isSecret: false,
							isOptional: false,
						},
					]
				: [{ key: "url", value: url, isSecret: false, isOptional: false }],
	});

describe("subTabNameOf", () => {
	it.each([
		[
			"the host of its address",
			"https://letpeoplework.atlassian.net/jira",
			"letpeoplework.atlassian.net",
		],
		["its name when it has no address", undefined, "Our tracker"],
		["its name when its address is empty", "", "Our tracker"],
		["its name when its address is not one", "not an address", "Our tracker"],
		[
			"its name when its address has no host",
			"mailto:someone@example.com",
			"Our tracker",
		],
	])("names a connection by %s", (_, url, expected) => {
		expect(subTabNameOf(aConnection(url))).toBe(expected);
	});
});

describe("alreadyOnThisLevelLine", () => {
	it("names the type as the level spells it", () => {
		expect(alreadyOnThisLevelLine("Story")).toBe(
			"Story is already on this level.",
		);
	});
});
