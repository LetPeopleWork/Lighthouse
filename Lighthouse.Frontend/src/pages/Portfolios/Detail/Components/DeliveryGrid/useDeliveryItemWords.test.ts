import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { useDeliveryItemWords } from "./useDeliveryItemWords";

const levelsRead = vi.hoisted(() => ({
	current: { answer: undefined, isFailed: false } as {
		answer: unknown;
		isFailed: boolean;
	},
}));

vi.mock("../../../../../hooks/useLevels", () => ({
	useLevels: () => levelsRead.current,
}));

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => `term:${key}` }),
}));

const aLevel = (level: number, item: string) => ({
	level,
	ordinal: level,
	unitSingular: `Unit ${level}`,
	unitPlural: `Units ${level}`,
	itemSingular: item,
	itemPlural: `${item}s`,
});

describe("the item words of a Delivery's level", () => {
	beforeEach(() => {
		levelsRead.current = { answer: undefined, isFailed: false };
	});

	it("is loading while the levels are on their way", () => {
		const { result } = renderHook(() => useDeliveryItemWords(3));

		expect(result.current).toEqual({ status: "loading" });
	});

	it("is failed when the levels could not be read", () => {
		levelsRead.current = { answer: undefined, isFailed: true };

		const { result } = renderHook(() => useDeliveryItemWords(3));

		expect(result.current).toEqual({ status: "failed" });
	});

	it.each([
		["on their way", false],
		["not to be read", true],
	])(
		"is the Terminology words at once right above the leaf units while the levels are %s",
		(_state, isFailed) => {
			levelsRead.current = { answer: undefined, isFailed };

			const { result } = renderHook(() => useDeliveryItemWords(2));

			expect(result.current).toEqual({
				status: "ready",
				itemSingular: "term:feature",
				itemPlural: "term:features",
				childItemsPlural: "term:workItems",
			});
		},
	);

	it("is the level's own words, with its child items one level below, once the levels are read", () => {
		levelsRead.current = {
			answer: [aLevel(3, "Initiative"), aLevel(2, "Epic")],
			isFailed: false,
		};

		const { result } = renderHook(() => useDeliveryItemWords(3));

		expect(result.current).toEqual({
			status: "ready",
			itemSingular: "Initiative",
			itemPlural: "Initiatives",
			childItemsPlural: "Epics",
		});
	});

	it("is failed for a higher level that the read levels do not hold", () => {
		levelsRead.current = { answer: [aLevel(2, "Epic")], isFailed: false };

		const { result } = renderHook(() => useDeliveryItemWords(3));

		expect(result.current).toEqual({ status: "failed" });
	});

	it("is the Terminology words for a caller that names no level, without waiting for the levels", () => {
		const { result } = renderHook(() => useDeliveryItemWords(undefined));

		expect(result.current.status).toBe("ready");
	});
});
