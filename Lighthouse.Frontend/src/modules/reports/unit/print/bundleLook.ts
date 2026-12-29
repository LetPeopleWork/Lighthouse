import {
	type BundlePartState,
	bundleStateOf,
	type PrintedReport,
} from "./bundleState";
import { sectionsCouldNotBeLoaded } from "./printFailureLook";
import type { PrintPageLook } from "./printPageLook";
import type { PrintPageState } from "./printPageState";

export type LooksByReport = Readonly<Record<string, PrintPageLook>>;

const PREPARING_LOOK: PrintPageLook = {
	state: "preparing",
	failure: { retry: false },
	sectionCount: 0,
};

const partStateOf = (state: PrintPageState): BundlePartState => {
	if (state === "failedRetryable" || state === "failedFinal") return "failed";
	return state;
};

export const keyOf = ({ owner, reportId }: PrintedReport): string =>
	`${owner.level}-${owner.id}-${reportId}`;

/**
 * The whole PDF's look: a failed PDF takes the failing report's look and names every report that could not be read or, when
 * all were read, every section that could not be loaded, whichever report it is of.
 */
export const bundleLookOf = (
	reports: readonly PrintedReport[],
	looks: LooksByReport,
): PrintPageLook => {
	const parts = reports.map((report) => {
		const look = looks[keyOf(report)] ?? PREPARING_LOOK;
		return { ...report, state: partStateOf(look.state), look };
	});
	const sectionCount = parts.reduce(
		(sum, { look }) => sum + look.sectionCount,
		0,
	);
	const bundle = bundleStateOf(parts);
	if (bundle.look !== "failed")
		return { state: bundle.look, failure: { retry: false }, sectionCount };
	const { state, failure } = bundle.failingAs.look;
	if (bundle.failedReports.length > 0) {
		return {
			state,
			failure: { ...failure, failedReports: bundle.failedReports },
			sectionCount,
		};
	}
	const failedSections = parts.flatMap(
		({ look }) => look.failure.failedSections ?? [],
	);
	if (failedSections.length === 0) return { state, failure, sectionCount };
	return {
		state,
		failure: {
			...failure,
			message: sectionsCouldNotBeLoaded(failedSections),
			failedSections,
		},
		sectionCount,
	};
};
