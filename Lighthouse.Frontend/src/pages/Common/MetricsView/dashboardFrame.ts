import type { WidgetStatus } from "./widgetStatus";

// The aging chart lays its columns out from the Doing states. Drawn before they arrive, it would
// be an empty chart that reads as "nothing in progress".
export function frameStateOf(
	widgetKey: string,
	doingStatesStatus: WidgetStatus,
) {
	const status: WidgetStatus =
		widgetKey === "aging" ? doingStatesStatus : "ready";
	return { status, hasContentToDim: status === "ready" };
}
