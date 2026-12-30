import { renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useChartChoice } from "./chartSettings";

describe("useChartChoice without a provider", () => {
	it("answers the chart's own state and its setter", () => {
		const setOwn = vi.fn();

		const { result } = renderHook(() =>
			useChartChoice("sleLine", [true, setOwn]),
		);

		expect(result.current).toEqual([true, setOwn]);
	});
});
