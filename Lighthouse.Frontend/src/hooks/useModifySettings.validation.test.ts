import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../services/Api/ApiError";
import { actAndSettle } from "../tests/actAndSettle";
import {
	type AutoSaveOptions,
	type ModifySettingsBase,
	useModifySettings,
} from "./useModifySettings";

type SimpleSettings = ModifySettingsBase;

const DEBOUNCE_MS = 300;

const makeConnection = (
	id: number,
	name: string,
	workTrackingSystem: WorkTrackingSystemType = "AzureDevOps",
): IWorkTrackingSystemConnection => ({
	id,
	name,
	workTrackingSystem,
	options: [],
	availableAuthenticationMethods: [],
	authenticationMethodKey: "ado.pat",
	workTrackingSystemGetDataRetrievalDisplayName: () => "WIQL Query",
	additionalFieldDefinitions: [],
	writeBackMappingDefinitions: [],
});

const atlasSettings = (
	overrides: Partial<SimpleSettings> = {},
): SimpleSettings => ({
	name: "Atlas Delivery Team",
	workTrackingSystemConnectionId: 1,
	dataRetrievalValue: "my-query",
	dataRetrievalSchema: { isRequired: true, isWorkItemTypesRequired: true },
	workItemTypes: ["Story", "Bug"],
	toDoStates: ["New"],
	doingStates: ["Active"],
	doneStates: ["Done"],
	stateMappings: [],
	...overrides,
});

const teamAdminCanSave: AutoSaveOptions = {
	enabled: true,
	canSave: true,
	debounceMs: DEBOUNCE_MS,
};

const makeArgs = (
	overrides: Partial<
		Parameters<typeof useModifySettings<SimpleSettings>>[0]
	> = {},
	autoSave: AutoSaveOptions = teamAdminCanSave,
) => ({
	getWorkTrackingSystems: vi
		.fn()
		.mockResolvedValue([makeConnection(1, "Atlas Tracker")]),
	getSettings: vi.fn().mockResolvedValue(atlasSettings()),
	saveSettings: vi.fn().mockResolvedValue(undefined),
	validateSettings: vi.fn().mockResolvedValue(true),
	modifyDefaultSettings: false,
	validateForm: vi
		.fn()
		.mockImplementation((s: SimpleSettings) =>
			s.name === "" ? ["Enter a Name"] : [],
		),
	getSchemaForSystem: vi
		.fn()
		.mockReturnValue({ isRequired: true, isWorkItemTypesRequired: true }),
	autoSave,
	...overrides,
});

const settleDebounce = async () => {
	await actAndSettle(() => {
		vi.advanceTimersByTime(DEBOUNCE_MS);
	});
};

describe("auto-save validates connector settings", () => {
	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		vi.clearAllMocks();
	});
	afterEach(() => {
		vi.runOnlyPendingTimers();
		vi.useRealTimers();
	});

	it("warns the coach when the settings the auto-save just persisted do not validate", async () => {
		const validateSettings = vi.fn().mockResolvedValue(false);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("dataRetrievalValue", "bad-query"));
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		await waitFor(() =>
			expect(result.current.validationError).toEqual(expect.any(String)),
		);
		expect(result.current.validationError).not.toBe("");
		expect(validateSettings).toHaveBeenCalledTimes(1);
	});

	it("still persists the edit even when the validation that follows it fails", async () => {
		const saveSettings = vi.fn().mockResolvedValue(undefined);
		const validateSettings = vi.fn().mockResolvedValue(false);
		const args = makeArgs({ saveSettings, validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("dataRetrievalValue", "bad-query"));
		await settleDebounce();

		await waitFor(() => expect(result.current.saveState).toBe("saved"));
		expect(saveSettings).toHaveBeenCalledTimes(1);
	});

	it("stays silent when the persisted settings validate", async () => {
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() =>
			result.current.updateSettings("dataRetrievalValue", "good-query"),
		);
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));
		await act(async () => {});

		expect(result.current.validationError).toBeNull();
		expect(result.current.validationTechnicalDetails).toBeNull();
	});

	it("probes the connector once per settled save, not once per keystroke", async () => {
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => {
			result.current.updateSettings("dataRetrievalValue", "m");
			result.current.updateSettings("dataRetrievalValue", "my");
			result.current.updateSettings("dataRetrievalValue", "my-");
			result.current.updateSettings("dataRetrievalValue", "my-q");
		});
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(1));
	});

	it("does not re-probe when a later save leaves the connector-relevant fields untouched", async () => {
		const saveSettings = vi.fn().mockResolvedValue(undefined);
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ saveSettings, validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() =>
			result.current.updateSettings("dataRetrievalValue", "my-query-2"),
		);
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));
		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(1));

		act(() => result.current.updateSettings("toDoStates", ["New", "Refined"]));
		await settleDebounce();
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(2));

		act(() => result.current.updateSettings("name", "Atlas Delivery Squad"));
		await settleDebounce();
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(3));

		await act(async () => {});
		expect(validateSettings).toHaveBeenCalledTimes(1);
	});

	it("never probes on the default-settings pages, which have no connector", async () => {
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ validateSettings, modifyDefaultSettings: true });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("dataRetrievalValue", "bad-query"));
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));
		await act(async () => {});

		expect(validateSettings).not.toHaveBeenCalled();
		expect(result.current.validationError).toBeNull();
	});

	it("carries the connector's own verdict through to the alert", async () => {
		const validateSettings = vi
			.fn()
			.mockRejectedValue(
				new ApiError(
					400,
					"No work items found for Work Item Type 'Storry'.",
					"Probe sysparm_query=... returned 0 records",
				),
			);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("workItemTypes", ["Storry"]));
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		await waitFor(() =>
			expect(result.current.validationError).toBe(
				"No work items found for Work Item Type 'Storry'.",
			),
		);
		expect(result.current.validationTechnicalDetails).toBe(
			"Probe sysparm_query=... returned 0 records",
		);
	});

	it("clears the warning as soon as the coach starts correcting the settings", async () => {
		const validateSettings = vi.fn().mockResolvedValue(false);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("workItemTypes", ["Storry"]));
		await settleDebounce();
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		act(() => result.current.updateSettings("workItemTypes", ["Story"]));

		expect(result.current.validationError).toBeNull();
		expect(result.current.validationTechnicalDetails).toBeNull();
	});

	it("re-probes when a later save changes the query", async () => {
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.updateSettings("dataRetrievalValue", "query-one"));
		await settleDebounce();
		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(1));

		act(() => result.current.updateSettings("dataRetrievalValue", "query-two"));
		await settleDebounce();
		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(2));

		expect(validateSettings).toHaveBeenLastCalledWith(
			expect.objectContaining({ dataRetrievalValue: "query-two" }),
		);
	});

	it("re-probes when a later save changes the work item types", async () => {
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() => result.current.workItemTypeHandlers.onAdd("Task"));
		await settleDebounce();
		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(1));

		act(() => result.current.workItemTypeHandlers.onAdd("Epic"));
		await settleDebounce();
		await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(2));

		expect(validateSettings).toHaveBeenLastCalledWith(
			expect.objectContaining({
				workItemTypes: ["Story", "Bug", "Task", "Epic"],
			}),
		);
	});

	it("probes the payload that supersedes the one queued behind an in-flight save", async () => {
		let releaseFirstSave: () => void = () => undefined;
		const firstSaveInFlight = new Promise<undefined>((resolve) => {
			releaseFirstSave = () => resolve(undefined);
		});
		const saveSettings = vi
			.fn()
			.mockReturnValueOnce(firstSaveInFlight)
			.mockResolvedValue(undefined);
		const validateSettings = vi.fn().mockResolvedValue(true);
		const args = makeArgs({ saveSettings, validateSettings });
		const { result } = renderHook(() => useModifySettings(args));
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		act(() =>
			result.current.updateSettings("dataRetrievalValue", "superseded-query"),
		);
		await settleDebounce();
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(1));

		act(() =>
			result.current.updateSettings("dataRetrievalValue", "final-query"),
		);
		await settleDebounce();

		await act(async () => {
			releaseFirstSave();
			await firstSaveInFlight;
		});
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(2));
		await waitFor(() =>
			expect(validateSettings).toHaveBeenCalledWith(
				expect.objectContaining({ dataRetrievalValue: "final-query" }),
			),
		);
		await act(async () => {});

		expect(validateSettings).toHaveBeenCalledTimes(1);
	});

	it("swallows a probe failure the connector did not report as an ApiError", async () => {
		const consoleError = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		try {
			const validateSettings = vi.fn().mockRejectedValue(new Error("boom"));
			const args = makeArgs({ validateSettings });
			const { result } = renderHook(() => useModifySettings(args));
			await waitFor(() => expect(result.current.settings).not.toBeNull());

			act(() =>
				result.current.updateSettings("dataRetrievalValue", "exploding-query"),
			);
			await settleDebounce();
			await waitFor(() => expect(result.current.saveState).toBe("saved"));
			await waitFor(() => expect(validateSettings).toHaveBeenCalledTimes(1));
			await act(async () => {});

			expect(result.current.validationError).toBeNull();
			expect(result.current.validationTechnicalDetails).toBeNull();
			expect(consoleError).toHaveBeenCalled();
		} finally {
			consoleError.mockRestore();
		}
	});
});

describe("a refused save on a screen that creates", () => {
	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		vi.clearAllMocks();
	});
	afterEach(() => {
		vi.runOnlyPendingTimers();
		vi.useRealTimers();
	});

	const refusal = new ApiError(
		400,
		"The Team needs a Work Item Type.",
		"Refused by the settings check.",
	);

	const saveOnce = async (result: {
		current: ReturnType<typeof useModifySettings<SimpleSettings>>;
	}) => {
		act(() => result.current.updateSettings("dataRetrievalValue", "a-query"));
		await settleDebounce();
	};

	it("shows the words and details of the refusal and clears both when the next save starts", async () => {
		const saveSettings = vi
			.fn()
			.mockRejectedValueOnce(refusal)
			.mockResolvedValue(undefined);
		const args = makeArgs(
			{ saveSettings, modifyDefaultSettings: true },
			teamAdminCanSave,
		);
		const { result } = renderHook(() =>
			useModifySettings({ ...args, showsRefusedSave: true }),
		);
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		await saveOnce(result);
		await waitFor(() => expect(result.current.saveState).toBe("error"));
		expect(result.current.validationError).toBe(refusal.message);
		expect(result.current.validationTechnicalDetails).toBe(
			refusal.technicalDetails,
		);

		await actAndSettle(() => result.current.retry());
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		expect(result.current.validationError).toBeNull();
		expect(result.current.validationTechnicalDetails).toBeNull();
	});

	it("keeps the warning of the settings check when a later save starts", async () => {
		const saveSettings = vi
			.fn()
			.mockRejectedValueOnce(refusal)
			.mockResolvedValue(undefined);
		const validateSettings = vi.fn().mockResolvedValue(false);
		const args = makeArgs({ saveSettings, validateSettings }, teamAdminCanSave);
		const { result } = renderHook(() =>
			useModifySettings({ ...args, showsRefusedSave: true }),
		);
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		await saveOnce(result);
		await waitFor(() => expect(result.current.saveState).toBe("error"));
		await actAndSettle(() => result.current.retry());
		await waitFor(() =>
			expect(result.current.validationError).toMatch(/did not validate/),
		);
		const warning = result.current.validationError;

		await actAndSettle(() => result.current.retry());
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(3));
		await waitFor(() => expect(result.current.saveState).toBe("saved"));

		expect(result.current.validationError).toBe(warning);
	});

	it("shows nothing for a failure that is not a refusal by the server", async () => {
		const saveSettings = vi.fn().mockRejectedValue(new Error("network down"));
		const args = makeArgs({ saveSettings }, teamAdminCanSave);
		const { result } = renderHook(() =>
			useModifySettings({ ...args, showsRefusedSave: true }),
		);
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		await saveOnce(result);
		await waitFor(() => expect(result.current.saveState).toBe("error"));

		expect(result.current.validationError).toBeNull();
	});

	it("ignores a refusal that arrives after the settings were reloaded", async () => {
		let refuse!: (error: ApiError) => void;
		const saveSettings = vi.fn().mockReturnValue(
			new Promise<undefined>((_, reject) => {
				refuse = reject;
			}),
		);
		const args = makeArgs({ saveSettings }, teamAdminCanSave);
		const { result } = renderHook(() =>
			useModifySettings({ ...args, showsRefusedSave: true }),
		);
		await waitFor(() => expect(result.current.settings).not.toBeNull());

		await saveOnce(result);
		await waitFor(() => expect(saveSettings).toHaveBeenCalledTimes(1));
		await actAndSettle(() => result.current.reloadAfterConflict());
		await actAndSettle(() => refuse(refusal));

		expect(result.current.validationError).toBeNull();
	});
});
