import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { useConnectionSave } from "./useConnectionSave";

const LOADED = "https://loaded.example.com";
const ANOTHER = "https://another.example.com";
const CHANGED_BY_SOMEONE_ELSE =
	"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.";

const aField = (key: string) => ({
	key,
	displayName: key,
	isSecret: false,
	isOptional: false,
});

const signInWith = (methodKey: string) => ({
	key: methodKey,
	displayName: methodKey,
	options: [
		{ ...aField("Url"), isAddress: true },
		{ ...aField("Secret"), isSecret: true },
	],
});

const refusedBecause = (code: string, message: string) =>
	new ApiError(400, message, "What the server adds.", undefined, code);

/** Saves a form that was loaded at one address and now shows this one, with a check that ends like this. */
const saveAt = async (
	methodKey: string,
	address: string,
	check: () => Promise<{ isValid: boolean; code?: string; message?: string }>,
) => {
	const saveConnectionSettings = vi.fn(async () => {});
	const { result } = renderHook(() =>
		useConnectionSave({
			name: "Renamed",
			selectedWorkTrackingSystem: {
				id: 7,
				name: "Payments",
				workTrackingSystem: "Jira",
				options: [],
				authenticationMethodKey: methodKey,
				additionalFieldDefinitions: [],
				workTrackingSystemGetDataRetrievalDisplayName: () => "JQL",
			},
			selectedAuthMethod: signInWith(methodKey),
			allOptions: [
				{ key: "Url", value: address, isSecret: false, isOptional: false },
				{ key: "Secret", value: "", isSecret: true, isOptional: false },
			],
			additionalFields: [],
			loaded: { methodKey, address: LOADED, concurrencyToken: "v1" },
			validateConnectionSettings: check,
			saveConnectionSettings,
		}),
	);

	await act(() => result.current.handleSave());

	expect(saveConnectionSettings).not.toHaveBeenCalled();
	return {
		message: result.current.validationErrorMessage,
		details: result.current.validationTechnicalDetails,
	};
};

describe("a check that is refused over the address of the connection", () => {
	it.each([
		[
			"asks for the secret",
			"jira.cloud",
			() =>
				Promise.reject(
					refusedBecause(
						"secret_required",
						"The address changed. Enter the API Token again.",
					),
				),
		],
		[
			"asks for a new sign-in",
			"jira.oauth",
			() =>
				Promise.reject(
					refusedBecause(
						"sign_in_required",
						"The address changed. Sign in again.",
					),
				),
		],
		[
			"answers that the secret is missing",
			"jira.cloud",
			async () => ({
				isValid: false,
				code: "secret_required",
				message: "The address changed. Enter the API Token again.",
			}),
		],
	])(
		'and %s although the address here is the loaded one shows "This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change."',
		async (_answer, methodKey, check) => {
			expect(await saveAt(methodKey, LOADED, check)).toEqual({
				message: CHANGED_BY_SOMEONE_ELSE,
				details: null,
			});
		},
	);

	it.each([
		[
			"The address changed. Enter the API Token again.",
			"when the address was changed here",
			ANOTHER,
			"secret_required",
		],
		[
			"The API token was refused.",
			"when the address was left alone and the refusal is about something else",
			LOADED,
			"credentials_refused",
		],
	])(
		'shows "%s" as the server says it %s',
		async (message, _when, address, code) => {
			expect(
				await saveAt("jira.cloud", address, () =>
					Promise.reject(refusedBecause(code, message)),
				),
			).toEqual({ message, details: "What the server adds." });
		},
	);
});
