import { renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { PrintTerms } from "./printTerms";
import { useTermsAskedForAgain } from "./useTermsAskedForAgain";

const termsWith = (error: string | null) => {
	const refetch = vi.fn();
	return { error, refetch } as unknown as PrintTerms & {
		refetch: typeof refetch;
	};
};

const exportingWith = (terms: PrintTerms) =>
	renderHook(
		(now: { terms: PrintTerms; timedOut: boolean }) =>
			useTermsAskedForAgain(now.terms, now.timedOut),
		{ initialProps: { terms, timedOut: false } },
	);

describe("the instance's terms when an export starts", () => {
	it("are used as the app holds them, without asking for them again", () => {
		const held = termsWith(null);

		const { result } = exportingWith(held);

		expect(held.refetch).not.toHaveBeenCalled();
		expect(result.current).toBe(false);
	});

	it("are asked for once more when they had failed, and waited for until an answer to that has begun", () => {
		const failed = termsWith("the network dropped");
		const { result, rerender } = exportingWith(failed);
		expect(result.current).toBe(true);

		rerender({ terms: failed, timedOut: false });
		expect(failed.refetch).toHaveBeenCalledTimes(1);
		expect(result.current).toBe(true);

		const answered = termsWith(null);
		rerender({ terms: answered, timedOut: false });
		expect(result.current).toBe(false);
		expect(answered.refetch).not.toHaveBeenCalled();
	});

	it("are waited for no longer once time has run out", () => {
		const failed = termsWith("the network dropped");
		const { result, rerender } = exportingWith(failed);

		rerender({ terms: failed, timedOut: true });

		expect(result.current).toBe(false);
	});
});
