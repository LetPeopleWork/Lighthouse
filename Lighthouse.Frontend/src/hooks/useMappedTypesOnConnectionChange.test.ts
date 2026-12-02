import { act, renderHook, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useMappedTypesOnConnectionChange } from "./useMappedTypesOnConnectionChange";

const deferred = <T>() => {
	let resolve!: (value: T) => void;
	let reject!: (reason: unknown) => void;
	const promise = new Promise<T>((res, rej) => {
		resolve = res;
		reject = rej;
	});
	return { promise, resolve, reject };
};

const renderChange = (
	mappedTypesOn: ((connectionId: number) => Promise<string[]>) | undefined,
	ticked: readonly string[] = ["Story", "Bug"],
) => {
	const keepOnly = vi.fn();
	const hook = renderHook(() =>
		useMappedTypesOnConnectionChange({
			mappedTypesOn,
			tickedTypes: () => ticked,
			keepOnly,
		}),
	);
	return { ...hook, keepOnly };
};

describe("useMappedTypesOnConnectionChange", () => {
	it("keeps only the ticked types the new connection maps and names the dropped ones", async () => {
		const mappedTypesOn = vi.fn().mockResolvedValue(["Story", "Task"]);
		const { result, keepOnly } = renderChange(mappedTypesOn);

		let asked = false;
		act(() => {
			asked = result.current.changeConnection(7, true);
		});

		expect(asked).toBe(true);
		expect(mappedTypesOn).toHaveBeenCalledWith(7);
		expect(result.current.awaitingMapping).toBe(true);
		await waitFor(() => expect(result.current.awaitingMapping).toBe(false));
		expect(keepOnly).toHaveBeenCalledWith(["Story"]);
		expect(result.current.droppedTypes).toEqual(["Bug"]);
	});

	it.each([
		["no loader", undefined, 7, true],
		["no connection", vi.fn(), null, true],
		["an undefined connection", vi.fn(), undefined, true],
		["a form that does not read item types", vi.fn(), 7, false],
	] as const)(
		"asks nothing with %s",
		(_, mappedTypesOn, connectionId, readsItemTypes) => {
			const { result, keepOnly } = renderChange(mappedTypesOn);

			let asked = true;
			act(() => {
				asked = result.current.changeConnection(connectionId, readsItemTypes);
			});

			expect(asked).toBe(false);
			expect(result.current.awaitingMapping).toBe(false);
			expect(keepOnly).not.toHaveBeenCalled();
			if (mappedTypesOn) expect(mappedTypesOn).not.toHaveBeenCalled();
		},
	);

	it("a change clears the types an earlier change dropped and stops waiting", async () => {
		const mappedTypesOn = vi.fn().mockResolvedValue(["Story"]);
		const { result } = renderChange(mappedTypesOn);
		act(() => {
			result.current.changeConnection(7, true);
		});
		await waitFor(() => expect(result.current.droppedTypes).toEqual(["Bug"]));

		const pending = deferred<string[]>();
		mappedTypesOn.mockReturnValueOnce(pending.promise);
		act(() => {
			result.current.changeConnection(8, true);
		});
		expect(result.current.droppedTypes).toEqual([]);

		act(() => {
			result.current.changeConnection(null, true);
		});
		expect(result.current.awaitingMapping).toBe(false);
	});

	it("a late answer for an earlier connection changes nothing", async () => {
		const first = deferred<string[]>();
		const second = deferred<string[]>();
		const mappedTypesOn = vi
			.fn()
			.mockReturnValueOnce(first.promise)
			.mockReturnValueOnce(second.promise);
		const { result, keepOnly } = renderChange(mappedTypesOn);

		act(() => {
			result.current.changeConnection(7, true);
			result.current.changeConnection(8, true);
		});
		await act(async () => {
			first.resolve([]);
			await Promise.resolve();
		});

		expect(keepOnly).not.toHaveBeenCalled();
		expect(result.current.awaitingMapping).toBe(true);

		await act(async () => {
			second.resolve(["Bug"]);
			await Promise.resolve();
		});
		expect(keepOnly).toHaveBeenCalledExactlyOnceWith(["Bug"]);
	});

	it("an answer for a connection the form only followed changes nothing", async () => {
		const pending = deferred<string[]>();
		const { result, keepOnly } = renderChange(
			vi.fn().mockReturnValue(pending.promise),
		);

		act(() => {
			result.current.changeConnection(7, true);
			result.current.followConnection(9);
		});
		await act(async () => {
			pending.resolve([]);
			await Promise.resolve();
		});

		expect(keepOnly).not.toHaveBeenCalled();
	});

	it("a failed read leaves the ticks and stops waiting", async () => {
		const error = vi.spyOn(console, "error").mockImplementation(() => {});
		const pending = deferred<string[]>();
		const { result, keepOnly } = renderChange(
			vi.fn().mockReturnValue(pending.promise),
		);

		act(() => {
			result.current.changeConnection(7, true);
		});
		await act(async () => {
			pending.reject(new Error("down"));
			await Promise.resolve();
		});

		expect(result.current.awaitingMapping).toBe(false);
		expect(keepOnly).not.toHaveBeenCalled();
		expect(error).toHaveBeenCalledWith(
			"Error reading the connection's mapping",
			expect.any(Error),
		);
		error.mockRestore();
	});

	it("a failed read for an earlier connection keeps waiting for the chosen one", async () => {
		const error = vi.spyOn(console, "error").mockImplementation(() => {});
		const first = deferred<string[]>();
		const second = deferred<string[]>();
		const mappedTypesOn = vi
			.fn()
			.mockReturnValueOnce(first.promise)
			.mockReturnValueOnce(second.promise);
		const { result } = renderChange(mappedTypesOn);

		act(() => {
			result.current.changeConnection(7, true);
			result.current.changeConnection(8, true);
		});
		await act(async () => {
			first.reject(new Error("down"));
			await Promise.resolve();
		});

		expect(result.current.awaitingMapping).toBe(true);
		error.mockRestore();
	});
});
