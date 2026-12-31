import { Box, CircularProgress } from "@mui/material";
import type React from "react";
import { lazy, Suspense, useCallback, useContext, useMemo } from "react";
import { Navigate, Route, useParams } from "react-router";
import { useLevels } from "../../../../hooks/useLevels";
import { useWords } from "../../../../hooks/useWords";
import {
	UNNAMED_ITEM_WORDS,
	UNNAMED_UNIT_WORDS,
} from "../../../../models/Levels/wordsOfLevel";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../../../models/Mapping/UnitLevel";
import { levelOfAddress } from "../../../../models/Units/unitAddress";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../../services/TerminologyContext";
import type { IReportOwner } from "../../models/Report";
import { browserPrintEffects } from "./browserPrintEffects";
import type { PrintContentEffects } from "./printContentEffects";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import type { PrintEffectPort } from "./usePrintOnce";

const ReportPrintPage = lazy(() => import("./ReportPrintPage"));
const ReportsPrintPage = lazy(() => import("./ReportsPrintPage"));

/**
 * What a test may stand in for at the print page's edge. The app passes nothing, and the page loads its fonts and
 * pictures through the browser; jsdom has no fonts of its own to load and never loads a picture.
 */
export interface PrintPageStandIns {
	readonly loadFonts?: PrintEffectPort["loadFonts"];
	readonly loadPicture?: PrintEffectPort["loadPicture"];
}

interface PrintRouteProps {
	readonly ownerLevel: IReportOwner["level"];
	readonly standIns: PrintPageStandIns;
}

const WhileThePageLoads: React.FC = () => (
	<Box sx={{ display: "flex", justifyContent: "center", py: 8 }}>
		<CircularProgress />
	</Box>
);

export interface PrintPagePorts {
	readonly reads: PrintReadPort;
	readonly terms: PrintTerms;
}

/**
 * What the printed report may ask of the app, for the print page and the export's hidden frame alike. They are new
 * objects holding only the reads needed, because a type that hides the writes is erased at runtime and would still
 * hand over every service method.
 */
export const usePrintPagePorts = (): PrintPagePorts => {
	const { reportsApi, unitService } = useContext(ApiServiceContext);
	const { getTerm, isLoading, error, refetchTerminology } = useTerminology();
	const { unit, item } = useWords();
	const wordsOf = useCallback(
		(level: number) => unit(level) ?? UNNAMED_UNIT_WORDS,
		[unit],
	);
	const itemWordsOf = useCallback(
		(level: number) => item(level) ?? UNNAMED_ITEM_WORDS,
		[item],
	);
	// A PDF is kept, so the levels are part of the words it waits for and never a stand-in.
	const {
		isLoading: levelsLoading,
		isFailed: levelsFailed,
		askAgain: askForLevelsAgain,
	} = useLevels();
	const refetch = useCallback(() => {
		if (error !== null) refetchTerminology();
		if (levelsFailed) askForLevelsAgain();
	}, [error, refetchTerminology, levelsFailed, askForLevelsAgain]);

	const reads: PrintReadPort = useMemo(
		() => ({
			getReport: (owner, reportId) => reportsApi.getReport(owner, reportId),
			getNotes: (owner, reportId) => reportsApi.getNotes(owner, reportId),
			getUnit: (level, unit) => unitService.getUnit(level, unit),
		}),
		[reportsApi, unitService],
	);
	const terms = useMemo(
		() => ({
			getTerm,
			wordsOf,
			itemWordsOf,
			isLoading: isLoading || levelsLoading,
			error: error ?? (levelsFailed ? "Failed to load the levels" : null),
			refetch,
		}),
		[
			getTerm,
			wordsOf,
			itemWordsOf,
			isLoading,
			levelsLoading,
			error,
			levelsFailed,
			refetch,
		],
	);
	return useMemo(() => ({ reads, terms }), [reads, terms]);
};

/** A page opened by its address never prints, so it is handed nothing that could. */
const usePageEffects = ({
	loadFonts,
	loadPicture,
}: PrintPageStandIns): PrintContentEffects =>
	useMemo(() => {
		const browser = browserPrintEffects(globalThis.window);
		return {
			setTitle: browser.setTitle,
			loadFonts: loadFonts ?? browser.loadFonts,
			loadPicture: loadPicture ?? browser.loadPicture,
		};
	}, [loadFonts, loadPicture]);

const PrintRoute: React.FC<PrintRouteProps> = ({ ownerLevel, standIns }) => {
	const { reads, terms } = usePrintPagePorts();
	const effects = usePageEffects(standIns);

	return (
		<Suspense fallback={<WhileThePageLoads />}>
			<ReportPrintPage
				ownerLevel={ownerLevel}
				reads={reads}
				terms={terms}
				effects={effects}
			/>
		</Suspense>
	);
};

/** The print page of a report at the level in its address; a level that holds no units has none. */
const PrintRouteOfLevel: React.FC<{ readonly standIns: PrintPageStandIns }> = ({
	standIns,
}) => {
	const { level } = useParams<{ level: string }>();

	const levelInAddress = levelOfAddress(level);
	if (levelInAddress !== undefined) {
		return <PrintRoute ownerLevel={levelInAddress} standIns={standIns} />;
	}
	return <Navigate to="/" replace />;
};

const PrintBundleRoute: React.FC<{ readonly standIns: PrintPageStandIns }> = ({
	standIns,
}) => {
	const { reads, terms } = usePrintPagePorts();
	const effects = usePageEffects(standIns);

	return (
		<Suspense fallback={<WhileThePageLoads />}>
			<ReportsPrintPage reads={reads} terms={terms} effects={effects} />
		</Suspense>
	);
};

/**
 * The print page of a unit's report, `/print/levels/:level/units/:id/reports/:reportId`, and the older
 * `/print/teams/:id/reports/:reportId` and its Portfolio twin, which stay for links already pasted, and of several reports as one PDF, `/print/reports?reports=1-3-12,3-5-7`. The app mounts them
 * beside its shell rather than inside it, so a printed report carries none of the navigation, footer or prompts
 * around every other page.
 */
export const reportPrintRoutes = (
	standIns: PrintPageStandIns = {},
): React.ReactElement => (
	<>
		<Route
			path="/print/levels/:level/units/:id/reports/:reportId"
			element={<PrintRouteOfLevel standIns={standIns} />}
		/>
		<Route
			path="/print/teams/:id/reports/:reportId"
			element={<PrintRoute ownerLevel={TEAM_LEVEL} standIns={standIns} />}
		/>
		<Route
			path="/print/portfolios/:id/reports/:reportId"
			element={
				<PrintRoute
					ownerLevel={LEVEL_ABOVE_THE_LEAF_UNITS}
					standIns={standIns}
				/>
			}
		/>
		<Route
			path="/print/reports"
			element={<PrintBundleRoute standIns={standIns} />}
		/>
	</>
);
