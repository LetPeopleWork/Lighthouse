import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { useNearViewport } from "./useNearViewport";

const Section = () => {
	const { ref, isNear } = useNearViewport<HTMLParagraphElement>();
	return <p ref={ref}>{isNear ? "near" : "far"}</p>;
};

afterEach(() => vi.unstubAllGlobals());

describe("Whether a section is near what is in view", () => {
	it("stays true once it was, and is not watched any longer", () => {
		let tell: (...isIntersecting: boolean[]) => void = () => undefined;
		const stopped = vi.fn();
		vi.stubGlobal(
			"IntersectionObserver",
			class {
				disconnect = stopped;
				observe = vi.fn();
				constructor(notify: (entries: object[]) => void) {
					tell = (...told) =>
						act(() =>
							notify(told.map((isIntersecting) => ({ isIntersecting }))),
						);
				}
			},
		);
		render(<Section />);

		tell(false);
		expect(screen.getByText("far")).toBeVisible();
		expect(stopped).not.toHaveBeenCalled();
		// A browser tells of a quick scroll past the section in one go.
		tell(true, false);
		expect(screen.getByText("near")).toBeVisible();
		expect(stopped).toHaveBeenCalledOnce();
		tell(false);
		expect(screen.getByText("near")).toBeVisible();
	});
});
