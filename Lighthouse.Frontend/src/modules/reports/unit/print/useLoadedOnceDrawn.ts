import { useEffect, useState } from "react";
import type { PrintLoadState } from "./printLoadState";

interface AskedOfTheBrowser {
	readonly state: PrintLoadState;
	readonly askAgainIfFailed: () => void;
}

/** Asks the browser for something the page shows once the report is drawn, so it loads what the page actually shows. */
export const useLoadedOnceDrawn = <T>(
	drawn: boolean,
	load: (what: T) => Promise<PrintLoadState>,
	what: T,
): AskedOfTheBrowser => {
	const [state, setState] = useState<PrintLoadState>("pending");

	useEffect(() => {
		if (!drawn || state !== "pending") {
			return;
		}
		let gone = false;
		load(what).then(
			(outcome) => {
				if (!gone) setState(outcome);
			},
			() => {
				if (!gone) setState("failed");
			},
		);
		return () => {
			gone = true;
		};
	}, [drawn, state, load, what]);

	return {
		state,
		askAgainIfFailed: () => {
			if (state === "failed") setState("pending");
		},
	};
};
