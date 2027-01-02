import { expect, it } from "vitest";
import { choiceFromAnswer, trackerNamed } from "./connectionFromAnswer";

it("names the first field as the parent default when the tracker's own parent comes before it", () => {
	const choice = choiceFromAnswer({
		id: 1,
		name: "Payments",
		tracker: "JIRA",
		highestPlace: null,
		additionalFields: [],
		supportedDefaults: [],
		defaults: {
			parentSourcesForLeafUnits: [
				{ kind: "TRACKER_PARENT", additionalFieldId: null },
				{ kind: "ADDITIONAL_FIELD", additionalFieldId: 603 },
			],
			parentSourcesForNonLeafUnits: null,
			dependencyFieldForNonLeafUnits: null,
			sizeEstimateFieldForNonLeafUnits: null,
			featureOwnerFieldForNonLeafUnits: null,
			estimationForLeafUnits: null,
			estimationForNonLeafUnits: null,
		},
	});

	expect(choice.defaults?.parentOverrideForTeams).toBe(603);
});

it("sends a connection to a card repository under the name the server knows", () => {
	expect(trackerNamed("KanbanAsCode")).toBe("KANBAN_AS_CODE");
});
