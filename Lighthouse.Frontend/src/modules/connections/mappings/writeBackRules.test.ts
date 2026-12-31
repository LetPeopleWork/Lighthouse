import { describe, expect, it } from "vitest";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import {
	mappingsOfLevel,
	showsWriteBack,
	targetFields,
} from "./writeBackRules";

const mappingOn = (
	id: number,
	appliesTo: WriteBackAppliesTo,
): IWriteBackMappingDefinition => ({
	id,
	appliesTo,
	valueSource: WriteBackValueSource.WorkItemAgeCycleTime,
	additionalFieldDefinitionId: 1,
	targetValueType: WriteBackTargetValueType.Date,
});

const leaf = mappingOn(21, WriteBackAppliesTo.Team);
const above = mappingOn(22, WriteBackAppliesTo.Portfolio);

it("lists for a level only its own mappings", () => {
	expect(mappingsOfLevel([leaf, above], WriteBackAppliesTo.Portfolio)).toEqual([
		above,
	]);
});

it("offers no field the tracker supplies itself as a target", () => {
	const own = { id: 1, displayName: "Caused by", reference: "a" };
	const supplied = {
		id: 2,
		displayName: "Flagged",
		reference: "b",
		isPredefined: true,
	};

	expect(targetFields([own, supplied])).toEqual([own]);
});

describe("whether a level shows write-back", () => {
	it.each<[WorkTrackingSystemType, boolean]>([
		["Jira", true],
		["AzureDevOps", true],
		["Csv", false],
		["ServiceNow", false],
		["Linear", false],
	])("on %s with nothing stored: %s", (tracker, shown) => {
		expect(showsWriteBack(tracker, [], WriteBackAppliesTo.Team)).toBe(shown);
	});

	it("stays on a tracker that takes none while the level holds a mapping to remove", () => {
		expect(showsWriteBack("Csv", [leaf], WriteBackAppliesTo.Team)).toBe(true);
		expect(showsWriteBack("Csv", [leaf], WriteBackAppliesTo.Portfolio)).toBe(
			false,
		);
	});
});
