import type {
	IReportOwner,
	ReportOwnerRole,
} from "../../../../models/Reports/Report";
import { roleOfOwner } from "../reportOwner";

// One-click shortcuts for a window's length, not limits: a length the server's bounds refuse is refused
// whether it was clicked or typed.
const REPORT_WINDOW_PRESETS: Record<ReportOwnerRole, readonly number[]> = {
	leaf: [30, 90],
	upper: [90, 180],
};

export const reportWindowPresetsFor = (
	owner: IReportOwner,
): readonly number[] => REPORT_WINDOW_PRESETS[roleOfOwner(owner)];
