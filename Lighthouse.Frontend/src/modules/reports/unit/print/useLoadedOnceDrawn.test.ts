import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { PrintLoadState } from "./printPageState";
import { useLoadedOnceDrawn } from "./useLoadedOnceDrawn";

const THE_FACES = "the faces of the report";

type Load = (what: string) => Promise<PrintLoadState>;

/** The hook as the page uses it, with what the browser answers settled before it is read. */
const asking = async (load: Load, drawnAtFirst = true) => {
	const view = renderHook(
		(drawn: boolean) => useLoadedOnceDrawn(drawn, load, THE_FACES),
		{ initialProps: drawnAtFirst },
	);
	await act(() => Promise.resolve());
	return view;
};

describe("what the page asks the browser to load", () => {
	it("is asked for once, and only when the report is drawn", async () => {
		const load = vi.fn<Load>(() => Promise.resolve("loaded"));
		const { result, rerender } = await asking(load, false);
		expect(load).not.toHaveBeenCalled();
		expect(result.current.state).toBe("pending");

		await act(() => Promise.resolve(rerender(true)));

		expect(result.current.state).toBe("loaded");
		expect(load.mock.calls).toEqual([[THE_FACES]]);
	});

	it.each<[string, Load]>([
		["the browser does not find it", () => Promise.resolve("failed")],
		["asking fails outright", () => Promise.reject(new Error("no network"))],
	])("could not be loaded when %s", async (_, load) => {
		const { result } = await asking(load);

		expect(result.current.state).toBe("failed");
	});

	it("is asked for again on Retry only when it could not be loaded", async () => {
		const load = vi
			.fn<Load>()
			.mockResolvedValueOnce("failed")
			.mockResolvedValue("loaded");
		const { result } = await asking(load);

		await act(() => Promise.resolve(result.current.askAgainIfFailed()));
		expect(result.current.state).toBe("loaded");

		await act(() => Promise.resolve(result.current.askAgainIfFailed()));
		expect(result.current.state).toBe("loaded");
		expect(load).toHaveBeenCalledTimes(2);
	});
});
