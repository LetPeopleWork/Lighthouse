import { act, renderHook } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import { useConnectionSave } from "./useConnectionSave";

/** Presses Save on a form whose check and save are answered when the test says so. */
const pressSave = () => {
	let answerTheCheck: (verdict: IConnectionValidationResult) => void = () => {};
	let answerTheSave: () => void = () => {};
	const save = vi.fn(
		() =>
			new Promise<void>((resolve) => {
				answerTheSave = resolve;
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
	["takes the person on once the save is stored", false, 1],
	["leaves a person alone who has gone elsewhere meanwhile", true, 0],
])("%s", async (_what, isLeft, takenOn) => {
	const form = pressSave();
	await form.theCheckAnswers({ isValid: true });
	if (isLeft) form.theFormIsLeft();

	await form.theSaveIsStored();

	expect(form.onSaved).toHaveBeenCalledTimes(takenOn);
});
