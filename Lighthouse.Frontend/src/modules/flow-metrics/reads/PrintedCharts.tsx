import { type ReactNode, useState } from "react";
import { PrintedSinceContext } from "./printedSince";

/**
 * Says that the charts inside are for paper: each asks the server anew, and only what is answered from now on is drawn, so a
 * page never shows older numbers under the time it was printed.
 */
export const PrintedCharts = ({
	children,
}: {
	readonly children: ReactNode;
}) => {
	const [since] = useState(() => Date.now());
	return (
		<PrintedSinceContext.Provider value={since}>
			{children}
		</PrintedSinceContext.Provider>
	);
};
