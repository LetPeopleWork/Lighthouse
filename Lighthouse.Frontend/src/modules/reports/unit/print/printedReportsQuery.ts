import type { PrintedReport } from "./bundleState";

const ONE_REPORT = /^(\d+)-(\d+)-(\d+)$/;

const printedReportIn = (part: string): PrintedReport | undefined => {
	const match = ONE_REPORT.exec(part.trim());
	if (match === null) return undefined;
	const [, ownerLevel, ownerId, reportId] = match;
	return {
		owner: { level: Number(ownerLevel), id: Number(ownerId) },
		reportId: Number(reportId),
	};
};

/**
 * The reports named by `1-3-12,3-5-7` (owner level, owner id, report id), in that order; anything else is
 * left out, and a report named again is drawn only where it was first named.
 */
export const printedReportsOf = (query: string | null): PrintedReport[] => {
	const named = new Map<string, PrintedReport>();
	for (const part of (query ?? "").split(",")) {
		const report = printedReportIn(part);
		if (report === undefined) continue;
		const key = `${report.owner.level}-${report.owner.id}-${report.reportId}`;
		if (!named.has(key)) named.set(key, report);
	}
	return [...named.values()];
};
