import { lazy } from "react";

export type {
	IReportList,
	IReportListItem,
	IReportOwner,
	ReportMetricKey,
	ReportTemplateKey,
} from "./models/Report";
export { reportPrintRoutes } from "./unit/print/reportPrintRoutes";
export { default as ReportsTab } from "./unit/ReportsTab";
export { default as ReportView } from "./unit/ReportView";
export {
	ownerReportQueryKeysOf,
	reportPathOf,
	reportsPathOf,
	reportsQueryKeyOf,
} from "./unit/reportOwner";
export { useOwnerReports } from "./unit/useOwnerReports";

/** Lazy here, so the page stays in a chunk of its own. */
export const ReportsPage = lazy(() => import("./all/ReportsPage"));
