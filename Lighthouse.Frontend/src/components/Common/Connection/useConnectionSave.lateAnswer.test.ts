import { act, renderHook } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import { ApiError } from "../../../services/Api/ApiError";
import { useConnectionSave } from "./useConnectionSave";

/** Presses Save on a form whose check and save are answered when the test says so. */
const pressSave = () => {
	let answerTheCheck: (verdict: IConnectionValidationResult) => void = () => {};
	let answerTheSave: (answer?: Promise<void>) => void = () => {};
	const save = vi.fn(
		() =>
			new Promise<void>((resolve) => {
				answerTheSave = (answer) => resolve(answer);
			}),
	);
	const onSaved = vi.fn();
	const { result, unmount } = renderHook(() =>
		useConnectionSave({
			name: "Payments",
			selectedWorkTrackingSystem: { id: 7, workTrackingSystem: "Jira" },
			selectedAuthMethod: { key: "jira.cloud", displayName: "", options: [] },
			allOptions: [],
			validateConnectionSettings: () =>
				new Promise((resolve) => {
					answerTheCheck = resolve;
				}),
			saveConnectionSettings: save,
			onSaved,
		}),
	);
	act(() => {
		result.current.handleSave().catch(() => undefined);
	});
	return {
		save,
		onSaved,
		theFormIsChanged: () => act(() => result.current.clearValidationFeedback()),
		theFormIsLeft: unmount,
		theCheckAnswers: (verdict: IConnectionValidationResult) =>
			act(async () => answerTheCheck(verdict)),
		theSaveIsStored: () => act(async () => answerTheSave()),
		theSaveIsRefused: (refusal: ApiError) =>
			act(async () => answerTheSave(Promise.reject(refusal))),
		theMessage: () => result.current.validationErrorMessage,
	};
};

it.each([
	["changed", "theFormIsChanged"],
	["left", "theFormIsLeft"],
] as const)(
	"saves nothing when the check passes only after the form was %s",
	async (_what, happens) => {
		const form = pressSave();
		form[happens]();

		await form.theCheckAnswers({ isValid: true });

		expect(form.save).not.toHaveBeenCalled();
	},
);

it("shows no refusal of what was entered before", async () => {
	const form = pressSave();
	form.theFormIsChanged();

	await form.theCheckAnswers({ isValid: false, message: "Wrong password." });

	expect(form.theMessage()).toBeNull();
});

it.each([
	["takes the person on once the save is stored", undefined, 1],
	[
		"takes the person on although something was typed while it was being stored",
		"theFormIsChanged",
		1,
	],
	[
		"leaves a person alone who has gone elsewhere meanwhile",
		"theFormIsLeft",
		0,
	],
] as const)("%s", async (_what, happens, takenOn) => {
	const form = pressSave();
	await form.theCheckAnswers({ isValid: true });
	if (happens) form[happens]();

	await form.theSaveIsStored();

	expect(form.onSaved).toHaveBeenCalledTimes(takenOn);
});

it("shows why a save was refused, also when something was typed meanwhile", async () => {
	const form = pressSave();
	await form.theCheckAnswers({ isValid: true });
	form.theFormIsChanged();

	await form.theSaveIsRefused(new ApiError(400, "Name taken."));

	expect(form.theMessage()).toBe("Name taken.");
});
