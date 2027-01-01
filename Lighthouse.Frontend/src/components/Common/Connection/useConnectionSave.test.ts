import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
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
	usedBy: {
		levels: [
			{ level: 1, unitCount: 4 },
			{ level: 2, unitCount: 2 },
		],
	},
	defaults: {
		parentSourcesForPortfolios: [
			{ kind: "AdditionalField" as const, additionalFieldDefinitionId: 12 },
		],
	},
};

describe("a save on the connection page, where the defaults are no longer edited", () => {
	it("sends a renamed connection without its defaults and Additional Fields so those saved on Connection mapping meanwhile are kept", async () => {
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
				validateConnectionSettings: async () => ({ isValid: true }),
				saveConnectionSettings,
			}),
		);

		await act(() => result.current.handleSave());

		expect(saveConnectionSettings).toHaveBeenCalledTimes(1);
		const sent = saveConnectionSettings.mock.calls[0][0];
		expect(sent).toMatchObject({ name: "Jira DC – Treasury" });
		expect(sent).not.toHaveProperty("defaults");
		expect(sent).not.toHaveProperty("additionalFieldDefinitions");
	});

	const saving = (
		validate: () => Promise<{
			isValid: boolean;
			message?: string;
			technicalDetails?: string;
		}>,
		authMethod: { key: string; displayName: string; options: [] } | null = {
			key: "jira.datacenter",
			displayName: "Jira Data Center",
			options: [],
		},
		save: () => Promise<void> = async () => {},
	) =>
		renderHook(() =>
			useConnectionSave({
				name: "Jira",
				selectedWorkTrackingSystem: loadedWithDefaults,
				selectedAuthMethod: authMethod,
				allOptions: [],
				validateConnectionSettings: validate,
				saveConnectionSettings: save,
			}),
		).result;

	it("takes an old check message and its details away once the check passes", async () => {
		const validate = vi
			.fn()
			.mockResolvedValueOnce({
				isValid: false,
				message: "Unknown field",
				technicalDetails: "HTTP 400",
			})
			.mockResolvedValue({ isValid: true });
		const result = saving(validate);
		await act(() => result.current.handleSave());
		expect(result.current.validationErrorMessage).toBe("Unknown field");

		await act(() => result.current.handleSave());

		expect(result.current.validationErrorMessage).toBeNull();
		expect(result.current.validationTechnicalDetails).toBeNull();
	});

	it("shows the details of a 403, and blames the plan for no other status", async () => {
		const validate = vi
			.fn()
			.mockRejectedValueOnce(new ApiError(403, "Not allowed", "HTTP 403"))
			.mockRejectedValue(new ApiError(500, ""));
		const result = saving(validate);
		await act(() => result.current.handleSave());
		expect(result.current.validationTechnicalDetails).toBe("HTTP 403");

		await act(() => result.current.handleSave());

		expect(result.current.validationErrorMessage).toBe("");
	});

	it("checks nothing while no sign-in method is chosen", async () => {
		const validate = vi.fn().mockResolvedValue({ isValid: true });
		const result = saving(validate, null);

		await act(() => result.current.handleSave());

		expect(validate).not.toHaveBeenCalled();
	});

	const saveRefusedWith = (refusal: ApiError) =>
		saving(
			async () => ({ isValid: true }),
			undefined,
			() => Promise.reject(refusal),
		);

	it.each([
		[
			400,
			"Enter the secret again to save this connection.",
			"Nothing was saved.",
			new ApiError(
				400,
				"Enter the secret again to save this connection.",
				"Nothing was saved.",
			),
		],
		[
			409,
			"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
			null,
			new ApiError(409, "This record was modified by someone else."),
		],
	])(
		'a save refused with %i shows "%s"',
		async (_status, shown, details, refusal) => {
			const result = saveRefusedWith(refusal);

			await act(() => result.current.handleSave().catch(() => undefined));

			expect(result.current.validationErrorMessage).toBe(shown);
			expect(result.current.validationTechnicalDetails).toBe(details);
		},
	);

	it("a save that fails for another reason is passed on and blames nobody", async () => {
		const result = saveRefusedWith(new ApiError(500, "The server fell over."));

		await act(() =>
			expect(result.current.handleSave()).rejects.toThrow(
				"The server fell over.",
			),
		);

		expect(result.current.validationErrorMessage).toBeNull();
	});
});
