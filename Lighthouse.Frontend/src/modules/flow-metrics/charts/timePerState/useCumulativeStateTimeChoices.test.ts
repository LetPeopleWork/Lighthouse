import { act, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { useScopeChoice } from "./useCumulativeStateTimeChoices";

const LAST_30_DAYS = "2026-07-01|2026-07-30";
const LAST_90_DAYS = "2026-05-02|2026-07-30";

describe("the stretch the reader narrows Cumulative Time per State to", () => {
	it("is chosen for the window the reader is on now, even after the window has moved", () => {
		const { result, rerender } = renderHook(
			({ question }: { question: string }) => useScopeChoice(question),
			{ initialProps: { question: LAST_30_DAYS } },
		);

		rerender({ question: LAST_90_DAYS });
		act(() => result.current.chooseScope(7));

		expect(result.current.scopeDefinitionId).toBe(7);
	});
});
