import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";

export interface LastRun {
	executedAt: string;
	skipped: boolean;
}

const mostInOneRefresh = (
	refreshes: readonly RefreshLog[],
	countOf: (refresh: RefreshLog) => number | null | undefined,
) => Math.max(0, ...refreshes.map((refresh) => countOf(refresh) ?? 0));

// A skipped forecast only confirmed that nothing had changed, so its duration says nothing about how long
// computing one takes and is left out of every duration figure.
const computedOnly = (refreshes: readonly RefreshLog[]) =>
	refreshes.filter((refresh) => !refresh.skipped);

const totalItemsOf = (refreshes: readonly RefreshLog[]) =>
	refreshes.reduce((sum, refresh) => sum + refresh.itemCount, 0);

const averageItemsOf = (refreshes: readonly RefreshLog[]) =>
	refreshes.length > 0
		? Math.round(totalItemsOf(refreshes) / refreshes.length)
		: 0;

const averageSecondsOf = (refreshes: readonly RefreshLog[]) =>
	refreshes.length > 0
		? Math.round(
				(refreshes.reduce((sum, refresh) => sum + refresh.durationMs, 0) /
					refreshes.length /
					1000) *
					100,
			) / 100
		: null;

const longestSecondsOf = (refreshes: readonly RefreshLog[]) =>
	refreshes.length > 0
		? Math.max(...refreshes.map((refresh) => refresh.durationMs)) / 1000
		: null;

const shortestSecondsOf = (refreshes: readonly RefreshLog[]) =>
	refreshes.length > 0
		? Math.min(...refreshes.map((refresh) => refresh.durationMs)) / 1000
		: null;

const lastRunOf = (refreshes: readonly RefreshLog[]): LastRun | null => {
	if (refreshes.length === 0) {
		return null;
	}
	const [latest] = [...refreshes].sort(
		(a, b) =>
			new Date(b.executedAt).getTime() - new Date(a.executedAt).getTime(),
	);
	return { executedAt: latest.executedAt, skipped: latest.skipped === true };
};

// A refresh somebody stopped says nothing about whether refreshing works, so it is not counted
// against the rate. Reported as a failure it sends whoever stopped it looking for a broken
// connection - and it is shown on its own line so the runs are still all accounted for.
const successRateOf = (refreshes: readonly RefreshLog[]) => {
	const leftToFinish = refreshes.filter((refresh) => !refresh.cancelled).length;
	const succeeded = refreshes.filter((refresh) => refresh.success).length;
	return leftToFinish > 0 ? Math.round((succeeded / leftToFinish) * 100) : 0;
};

export const unitFiguresFor = (refreshes: readonly RefreshLog[]) => {
	const computed = computedOnly(refreshes);
	return {
		runs: refreshes.length,
		cancelled: refreshes.filter((refresh) => refresh.cancelled).length,
		successRate: successRateOf(refreshes),
		averageItems: averageItemsOf(refreshes),
		averageSeconds: averageSecondsOf(computed),
		shortestSeconds: shortestSecondsOf(computed),
		longestSeconds: longestSecondsOf(computed),
		skipped: refreshes.length - computed.length,
		lastRun: lastRunOf(refreshes),
		// The worst single refresh in the window, not a total across it. Every refresh re-reads the same
		// untidy records, so adding the counts up renders one messy ticket as fifty. Averaging is worse
		// still: a cheap refresh only counts what it downloaded, so one refresh finding five among forty
		// that downloaded nothing averages to nearly zero and the panel hides a real problem.
		mostPlacedFromSeveralParents: mostInOneRefresh(
			refreshes,
			(refresh) => refresh.recordsPlacedFromLinksNamingMoreThanOneParent,
		),
		mostNotPlacedForSeveralParents: mostInOneRefresh(
			refreshes,
			(refresh) => refresh.recordsWhoseLinksNamedMoreThanOneParent,
		),
	};
};

export const overviewFiguresFor = (refreshes: readonly RefreshLog[]) => {
	const computed = computedOnly(refreshes);
	return {
		totalItems: totalItemsOf(refreshes),
		averageSeconds: averageSecondsOf(computed),
		longestSeconds: longestSecondsOf(computed),
	};
};

export const unitAveragesFor = (refreshes: readonly RefreshLog[]) => ({
	averageItems: averageItemsOf(refreshes),
	averageSeconds: averageSecondsOf(computedOnly(refreshes)),
});

export const asSeconds = (seconds: number | null) =>
	seconds === null ? "—" : `${seconds.toFixed(2)} s`;

export const lastRunText = ({ executedAt, skipped }: LastRun) => {
	const marker = skipped ? " · skipped (nothing changed)" : "";
	return new Date(executedAt).toLocaleString() + marker;
};
