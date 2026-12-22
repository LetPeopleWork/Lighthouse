import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useConnectionSave } from "./useConnectionSave";

const loadedWithDefaults = {
	id: 7,
	name: "Jira DC – Payments",
	workTrackingSystem: "Jira" as const,
	options: [],
	authenticationMethodKey: "jira.datacenter",
	additionalFieldDefinitions: [
		{ id: 12, displayName: "Parent Link", reference: "customfield_10014" },
	],
	workTrackingSystemGetDataRetrievalDisplayName: () => "JQL",
	writeBackMappingDefinitions: [],
	usedBy: { teams: 4, portfolios: 2 },
	defaults: {
		parentSourcesForPortfolios: [
			{ kind: "AdditionalField" as const, additionalFieldDefinitionId: 12 },
		],
	},
};

describe("a save on the connection page, where the defaults are no longer edited", () => {
	it("sends a renamed connection without its defaults and asks nothing, so defaults saved on Connection mapping meanwhile are kept", async () => {
		const saveConnectionSettings = vi.fn(async (_connection: unknown) => {});
		const { result } = renderHook(() =>
			useConnectionSave({
				name: "Jira DC – Treasury",
				selectedWorkTrackingSystem: loadedWithDefaults,
				selectedAuthMethod: {
					key: "jira.datacenter",
					displayName: "Jira Data Center",
					options: [],
				},
				allOptions: [],
				additionalFields: loadedWithDefaults.additionalFieldDefinitions,
				writeBackMappings: [],
				loadedFields: loadedWithDefaults.additionalFieldDefinitions,
				usage: loadedWithDefaults.usedBy,
				isEditMode: true,
				validateConnectionSettings: async () => ({ isValid: true }),
				saveConnectionSettings,
			}),
		);

		await act(() => result.current.handleSave());

		expect(saveConnectionSettings).toHaveBeenCalledTimes(1);
		const sent = saveConnectionSettings.mock.calls[0][0];
		expect(sent).toMatchObject({ name: "Jira DC – Treasury" });
		expect(sent).not.toHaveProperty("defaults");
		expect(result.current.isAskingWhetherToUpdate).toBe(false);
	});
});
