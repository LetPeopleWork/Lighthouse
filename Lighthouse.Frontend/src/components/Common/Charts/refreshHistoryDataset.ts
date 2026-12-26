import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";

export const refreshHistoryDataset = (data: readonly RefreshLog[]) =>
	[...data]
		.sort(
			(a, b) =>
				new Date(a.executedAt).getTime() - new Date(b.executedAt).getTime(),
		)
		.map((entry) => ({
			label: new Date(entry.executedAt).toLocaleString(),
			itemCount: entry.itemCount,
			// A skipped forecast took no time to compute, so its point would drag the line to zero; a gap says nothing ran.
			durationS: entry.skipped ? null : entry.durationMs / 1000,
		}));
