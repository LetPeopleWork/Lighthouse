import { type RefObject, useEffect, useRef, useState } from "react";

/** One screen height above and below what is in view. */
const ONE_SCREEN = "100% 0px";

/** Whether an element has come within one screen of what is in view. Once it has it stays near, however far the reader goes on. */
export function useNearViewport<T extends Element>(): {
	readonly ref: RefObject<T | null>;
	readonly isNear: boolean;
} {
	const ref = useRef<T>(null);
	// A browser that cannot tell shows everything at once.
	const [isNear, setIsNear] = useState(
		() => typeof IntersectionObserver === "undefined",
	);

	useEffect(() => {
		if (isNear || ref.current === null) return;
		const observer = new IntersectionObserver(
			(entries) => {
				if (entries.some(({ isIntersecting }) => isIntersecting)) {
					setIsNear(true);
				}
			},
			{ rootMargin: ONE_SCREEN },
		);
		observer.observe(ref.current);
		return () => observer.disconnect();
	}, [isNear]);

	return { ref, isNear };
}
