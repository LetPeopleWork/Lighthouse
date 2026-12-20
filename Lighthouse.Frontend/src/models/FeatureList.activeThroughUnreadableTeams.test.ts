import { describe, expect, it } from "vitest";
import { FeatureListSchema } from "./FeatureList";

describe("FeatureListSchema", () => {
	it("reads a list from a server that does not send the hidden-Team marks as having none", () => {
		const read = FeatureListSchema.parse({
			features: [],
			parents: [],
			activeWork: [],
		});

		expect(read.activeThroughUnreadableTeams).toEqual([]);
	});

	it("keeps the items marked as active through Teams the reader may not read", () => {
		const read = FeatureListSchema.parse({
			features: [],
			parents: [],
			activeWork: [],
			activeThroughUnreadableTeams: ["INIT-13"],
		});

		expect(read.activeThroughUnreadableTeams).toEqual(["INIT-13"]);
	});
});
