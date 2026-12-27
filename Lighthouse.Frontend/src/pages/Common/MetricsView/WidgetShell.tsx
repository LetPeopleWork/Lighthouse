import EastIcon from "@mui/icons-material/East";
import NorthEastIcon from "@mui/icons-material/NorthEast";
import RemoveIcon from "@mui/icons-material/Remove";
import SouthEastIcon from "@mui/icons-material/SouthEast";
import TableChartOutlinedIcon from "@mui/icons-material/TableChartOutlined";
import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import {
	Box,
	Button,
	Chip,
	CircularProgress,
	IconButton,
	type SxProps,
	type Theme,
	Tooltip,
	Typography,
	useTheme,
} from "@mui/material";
import type React from "react";
import { useMemo, useState } from "react";
import { WidgetHeaderSlotContext } from "../../../components/Common/Charts/widgetHeaderSlot";
import InfoPopoverButton from "../../../components/Common/InfoPopoverButton/InfoPopoverButton";
import WorkItemsDialog, {
	type TimeInStateColumnDefinition,
	type WorkItemsDialogProps,
} from "../../../components/Common/WorkItemsDialog/WorkItemsDialog";
import type { IWorkItem } from "../../../models/WorkItem";
import type { AgeBandColumnDescriptor } from "../../../utils/charts/paceBands";
import type { SleRiskColumnDescriptor } from "../../../utils/charts/sleRisk";
import type { TrendPayload } from "./trendTypes";
import type { WidgetStatusGuidance } from "./widgetInfoMetadata";
import {
	type ChartReport,
	combineWidgetStatuses,
	type WidgetStatus,
	WidgetStatusReporterContext,
} from "./widgetStatus";

/** What a frame says when its chart's data could not be loaded. */
export const COULD_NOT_LOAD_MESSAGE =
	"This chart couldn't be loaded. Change the dates or reload to try again.";

type RagStatus = "red" | "amber" | "green" | "none";

export type WidgetFooter = {
	readonly ragStatus: RagStatus;
	readonly tipText: string;
};

type WidgetInfo = {
	readonly description: string;
	readonly learnMoreUrl: string;
	readonly statusGuidance?: WidgetStatusGuidance;
};

export type ViewDataPayload = {
	readonly title: string;
	readonly items: IWorkItem[];
	/** How many more there are that the reader may not open. */
	readonly hiddenCount?: number;
	readonly hiddenWord?: NonNullable<WorkItemsDialogProps["hiddenWord"]>;
	readonly timeInStateColumn?: TimeInStateColumnDefinition;
	readonly sle?: number;
	/** Called each time the reader opens this list. */
	readonly onOpened?: () => void;
	/** Forwarded to the dialog untouched; the shell never looks inside it. */
	readonly ageBandColumn?: AgeBandColumnDescriptor;
	/** Forwarded the same way, and absent whenever the owner published no target. */
	readonly sleRiskColumn?: SleRiskColumnDescriptor;
	readonly warningsColumn?: NonNullable<WorkItemsDialogProps["warningsColumn"]>;
	readonly context: WorkItemsDialogProps["context"];
	readonly ownerKind: WorkItemsDialogProps["ownerKind"];
	readonly status?: NonNullable<WorkItemsDialogProps["status"]>;
	readonly ageOn?: NonNullable<WorkItemsDialogProps["ageOn"]>;
	readonly cycleTimeScope?: NonNullable<WorkItemsDialogProps["cycleTimeScope"]>;
	readonly namedCycleTimeDefinitions?: NonNullable<
		WorkItemsDialogProps["namedCycleTimeDefinitions"]
	>;
	readonly daysContributedColumn?: NonNullable<
		WorkItemsDialogProps["daysContributedColumn"]
	>;
};

export interface WidgetShellProps {
	readonly title?: string;
	readonly widgetKey: string;
	readonly showTips?: boolean;
	readonly header?: WidgetFooter;
	readonly info?: WidgetInfo;
	readonly viewData?: ViewDataPayload;
	readonly trend?: TrendPayload;
	readonly status?: WidgetStatus;
	/** Whether an older chart is on screen to dim while the selected window loads. */
	readonly hasContentToDim?: boolean;
	readonly children: React.ReactNode;
}

const LOADING_OPACITY = 0.4;
const SPINNER_SIZE = 24;

/** The parts of the header the frame draws; a part left out is not drawn. */
type HeaderParts = {
	readonly viewData?: ViewDataPayload;
	readonly trend?: TrendPayload;
	readonly rag?: WidgetFooter;
	/** What the chart put in the header for itself, drawn after the rating. */
	readonly slot?: React.ReactNode;
};

function viewDataWithItems(
	viewData: ViewDataPayload | undefined,
): ViewDataPayload | undefined {
	if (viewData === undefined) return undefined;
	// With only hidden items the list still explains the number the widget shows.
	return viewData.items.length + (viewData.hiddenCount ?? 0) > 0
		? viewData
		: undefined;
}

function trendToDraw(
	trend: TrendPayload | undefined,
): TrendPayload | undefined {
	if (trend === undefined) return undefined;
	if (trend.direction === "none" && trend.noBaseline !== true) return undefined;
	return trend;
}

// With no chart on screen, a rating, trend or data list would describe something the reader cannot see.
function headerPartsFor(
	chartOnScreen: boolean,
	viewData: ViewDataPayload | undefined,
	trend: TrendPayload | undefined,
	rag: WidgetFooter | undefined,
	slot: React.ReactNode,
): HeaderParts {
	if (!chartOnScreen) return {};
	return {
		viewData: viewDataWithItems(viewData),
		trend: trendToDraw(trend),
		rag,
		slot,
	};
}

const centredSpinner = (
	<CircularProgress
		size={SPINNER_SIZE}
		sx={{
			position: "absolute",
			top: "50%",
			left: "50%",
			marginTop: `${-SPINNER_SIZE / 2}px`,
			marginLeft: `${-SPINNER_SIZE / 2}px`,
		}}
	/>
);

function frameStatusOf(
	pageStatus: WidgetStatus,
	chartStatus: WidgetStatus | undefined,
): WidgetStatus {
	if (!chartStatus) return pageStatus;
	return combineWidgetStatuses([pageStatus, chartStatus]);
}

// While a chart waits for its own answer, only the chart knows whether it still shows something.
function frameHasContentToDim(
	pageHasContentToDim: boolean,
	chartReport: ChartReport | undefined,
): boolean {
	if (chartReport?.status !== "loading") return pageHasContentToDim;
	return chartReport.hasContentToDim;
}

type BodyLook = "ready" | "dimmed" | "waiting" | "error";

function bodyLookFor(status: WidgetStatus, hasContentToDim: boolean): BodyLook {
	if (status !== "loading") return status;
	return hasContentToDim ? "dimmed" : "waiting";
}

function chartIsOnScreen(look: BodyLook): boolean {
	return look === "ready" || look === "dimmed";
}

const fullHeight: SxProps<Theme> = { height: "100%" };

const loadingMessageSx: SxProps<Theme> = {
	position: "absolute",
	top: `calc(50% + ${SPINNER_SIZE / 2 + 8}px)`,
	left: 0,
	right: 0,
	textAlign: "center",
};

const bodySx: Record<BodyLook, SxProps<Theme>> = {
	ready: fullHeight,
	dimmed: { height: "100%", opacity: LOADING_OPACITY, pointerEvents: "none" },
	waiting: { height: "100%", pointerEvents: "none" },
	error: {
		height: "100%",
		boxSizing: "border-box",
		display: "flex",
		alignItems: "center",
		justifyContent: "center",
		gap: 1,
		p: 2,
	},
};

// The chart sits at the same place in the tree whatever the status, so React keeps it mounted
// and a setting the reader made inside it survives a reload. A chart that fetches for itself
// also keeps fetching while it is out of sight, so a later answer can still replace the note.
// The pointer is refused by the body box alone: `inert` would also hide the dimmed chart
// from assistive technology, where aria-busy on the frame already says it is loading.
export interface WidgetBodyProps {
	readonly widgetKey: string;
	readonly status: WidgetStatus;
	readonly hasContentToDim: boolean;
	/** What the could-not-load look says instead of the chart's own sentence. */
	readonly failureMessage?: string;
	/** Offers Retry on the could-not-load look; without it, reloading is the only way to ask again. */
	readonly onRetry?: () => void;
	/** Said beneath the lone spinner while there is nothing yet to dim; without it the spinner stands alone. */
	readonly loadingMessage?: string;
	readonly children: React.ReactNode;
}

export const WidgetBody: React.FC<WidgetBodyProps> = ({
	widgetKey,
	status,
	hasContentToDim,
	failureMessage = COULD_NOT_LOAD_MESSAGE,
	onRetry,
	loadingMessage,
	children,
}) => {
	const look = bodyLookFor(status, hasContentToDim);
	const chartOutOfSight = !chartIsOnScreen(look);

	return (
		<Box sx={{ flex: 1, minHeight: 0, position: "relative" }}>
			<Box data-testid={`widget-shell-body-${widgetKey}`} sx={bodySx[look]}>
				<Box sx={chartOutOfSight ? { display: "none" } : fullHeight}>
					{children}
				</Box>
				{look === "error" && (
					<>
						<WarningAmberIcon color="warning" fontSize="small" />
						<Typography variant="body2" color="text.secondary">
							{failureMessage}
						</Typography>
						{onRetry && (
							<Button size="small" onClick={onRetry}>
								Retry
							</Button>
						)}
					</>
				)}
			</Box>
			{status === "loading" && centredSpinner}
			{look === "waiting" && loadingMessage && (
				<Typography
					variant="body2"
					color="text.secondary"
					sx={loadingMessageSx}
				>
					{loadingMessage}
				</Typography>
			)}
		</Box>
	);
};

const ragColorMap: Record<Exclude<RagStatus, "none">, string> = {
	red: "#d32f2f",
	amber: "#ed6c02",
	green: "#2e7d32",
};

const ragLabelMap: Record<Exclude<RagStatus, "none">, string> = {
	red: "Act",
	amber: "Observe",
	green: "Sustain",
};

const infoGuidanceOrder: ReadonlyArray<{
	readonly guidanceKey: keyof WidgetStatusGuidance;
	readonly ragStatus: Exclude<RagStatus, "none">;
}> = [
	{ guidanceKey: "sustain", ragStatus: "green" },
	{ guidanceKey: "observe", ragStatus: "amber" },
	{ guidanceKey: "act", ragStatus: "red" },
];

const trendArrowMap: Record<
	Exclude<TrendPayload["direction"], "none">,
	React.ReactNode
> = {
	up: <NorthEastIcon fontSize="small" />,
	down: <SouthEastIcon fontSize="small" />,
	flat: <EastIcon fontSize="small" />,
};

function buildTrendTooltipContent(trend: TrendPayload): React.ReactNode {
	return (
		<Box sx={{ p: 0.5, minWidth: 160 }}>
			<Typography variant="subtitle2" sx={{ fontWeight: 600, mb: 0.5 }}>
				{trend.metricLabel}
			</Typography>
			{trend.hintText && (
				<Typography
					variant="caption"
					color="text.secondary"
					sx={{ display: "block", mb: 0.25 }}
				>
					{trend.hintText}
				</Typography>
			)}
			{trend.currentLabel && (
				<Box sx={{ display: "flex", justifyContent: "space-between", gap: 2 }}>
					<Typography
						variant="caption"
						color="text.secondary"
						sx={{ fontWeight: 600 }}
					>
						{trend.currentLabel}
					</Typography>
					<Typography variant="caption" sx={{ fontWeight: 600 }}>
						{trend.currentValue}
					</Typography>
				</Box>
			)}
			{trend.previousLabel && (
				<Box sx={{ display: "flex", justifyContent: "space-between", gap: 2 }}>
					<Typography variant="caption" color="text.secondary">
						{trend.previousLabel}
					</Typography>
					<Typography variant="caption" color="text.secondary">
						{trend.previousValue}
					</Typography>
				</Box>
			)}
			{trend.percentageDelta && (
				<Typography
					variant="caption"
					color="text.secondary"
					sx={{ display: "block", mt: 0.25 }}
				>
					{trend.percentageDelta}
				</Typography>
			)}
			{trend.detailRows && trend.detailRows.length > 0 && (
				<Box sx={{ mt: 0.5 }}>
					{trend.detailRows.map((row) => (
						<Box
							key={row.label}
							sx={{
								display: "flex",
								justifyContent: "space-between",
								gap: 2,
							}}
						>
							<Typography variant="caption" color="text.secondary">
								{row.label}
							</Typography>
							<Typography variant="caption">
								{row.previousValue} → <strong>{row.currentValue}</strong>
							</Typography>
						</Box>
					))}
				</Box>
			)}
		</Box>
	);
}

const TrendChrome: React.FC<{
	widgetKey: string;
	trend: TrendPayload;
}> = ({ widgetKey, trend }) => {
	return (
		<Tooltip title={buildTrendTooltipContent(trend)} arrow>
			<Box
				data-testid={`widget-trend-${widgetKey}`}
				sx={{
					display: "inline-flex",
					alignItems: "center",
					cursor: "default",
				}}
			>
				<Box
					data-testid={`widget-trend-arrow-${widgetKey}`}
					data-nobaseline={trend.noBaseline ? "true" : undefined}
					sx={{
						display: "inline-flex",
						alignItems: "center",
						color: "text.secondary",
					}}
				>
					{trend.noBaseline ? (
						<RemoveIcon fontSize="small" />
					) : (
						trendArrowMap[
							trend.direction as Exclude<TrendPayload["direction"], "none">
						]
					)}
				</Box>
			</Box>
		</Tooltip>
	);
};

const StatusGuidanceList: React.FC<{
	readonly statusGuidance: WidgetStatusGuidance;
}> = ({ statusGuidance }) => (
	<Box
		sx={{
			display: "flex",
			flexDirection: "column",
			gap: 0.75,
			mb: 1,
		}}
	>
		{infoGuidanceOrder.map(({ guidanceKey, ragStatus }) => (
			<Box
				key={guidanceKey}
				sx={{
					display: "flex",
					alignItems: "flex-start",
					gap: 0.75,
				}}
			>
				<Chip
					label={ragLabelMap[ragStatus]}
					size="small"
					sx={{
						backgroundColor: ragColorMap[ragStatus],
						color: "#fff",
						fontWeight: 600,
						fontSize: "0.65rem",
						height: 20,
						minWidth: 68,
					}}
				/>
				<Typography
					variant="caption"
					color="text.secondary"
					sx={{ lineHeight: 1.45 }}
				>
					{statusGuidance[guidanceKey]}
				</Typography>
			</Box>
		))}
	</Box>
);

const WidgetHeader: React.FC<{
	readonly widgetKey: string;
	readonly title?: string;
	readonly info?: WidgetInfo;
	readonly showTips: boolean;
	readonly parts: HeaderParts;
	readonly isLoading: boolean;
	readonly onViewData: () => void;
}> = ({ widgetKey, title, info, showTips, parts, isLoading, onViewData }) => {
	const theme = useTheme();

	return (
		<Box
			data-testid={`widget-shell-header-${widgetKey}`}
			sx={{
				display: "flex",
				alignItems: "center",
				gap: 1,
				pb: 0.5,
			}}
		>
			{info && (
				<InfoPopoverButton
					label={`About ${title ?? "this widget"}`}
					text={info.description}
					learnMoreUrl={info.learnMoreUrl}
					testId={`widget-info-${widgetKey}`}
				>
					{showTips && info.statusGuidance && (
						<StatusGuidanceList statusGuidance={info.statusGuidance} />
					)}
				</InfoPopoverButton>
			)}
			{parts.viewData && (
				<Tooltip title="View Data" arrow>
					<span>
						<IconButton
							size="small"
							data-testid={`widget-view-data-${widgetKey}`}
							disabled={isLoading}
							onClick={onViewData}
							sx={{ color: theme.palette.text.secondary }}
						>
							<TableChartOutlinedIcon fontSize="small" />
						</IconButton>
					</span>
				</Tooltip>
			)}
			{parts.trend && <TrendChrome widgetKey={widgetKey} trend={parts.trend} />}
			{parts.rag && parts.rag.ragStatus !== "none" && (
				<Tooltip title={parts.rag.tipText} arrow>
					<Chip
						component="span"
						label={
							<span data-testid="rag-status" data-rag={parts.rag.ragStatus}>
								{ragLabelMap[parts.rag.ragStatus]}
							</span>
						}
						size="small"
						data-testid={`widget-rag-${widgetKey}`}
						sx={{
							backgroundColor: ragColorMap[parts.rag.ragStatus],
							color: "#fff",
							fontWeight: 600,
							fontSize: "0.65rem",
							height: 20,
						}}
					/>
				</Tooltip>
			)}
			{parts.slot}

			{!title && <Box sx={{ flex: 1 }} />}
			{title && (
				<Typography variant="subtitle2" color="text.primary" sx={{ flex: 1 }}>
					{title}
				</Typography>
			)}
		</Box>
	);
};

const WidgetShell: React.FC<WidgetShellProps> = ({
	title,
	widgetKey,
	showTips = true,
	header,
	info,
	viewData,
	trend,
	status: pageStatus = "ready",
	hasContentToDim: pageHasContentToDim = false,
	children,
}) => {
	const [chartReport, setChartReport] = useState<ChartReport>();
	const status = frameStatusOf(pageStatus, chartReport?.status);
	const hasContentToDim = frameHasContentToDim(
		pageHasContentToDim,
		chartReport,
	);
	const [viewDataOpen, setViewDataOpen] = useState(false);
	const [headerSlot, setHeaderSlot] = useState<React.ReactNode>(null);

	const isLoading = status === "loading";
	const frameIsReady = status === "ready";
	const headerSlotOffer = useMemo(
		() => ({ offer: setHeaderSlot, frameIsReady }),
		[frameIsReady],
	);
	const headerParts = headerPartsFor(
		chartIsOnScreen(bodyLookFor(status, hasContentToDim)),
		viewData,
		trend,
		showTips ? header : undefined,
		headerSlot,
	);
	const hasHeader =
		!!title ||
		!!headerParts.rag ||
		!!info ||
		!!headerParts.viewData ||
		!!headerParts.trend ||
		!!headerParts.slot;

	return (
		<>
			<Box
				data-testid={`widget-shell-${widgetKey}`}
				data-widget-status={status}
				aria-busy={isLoading ? "true" : undefined}
				sx={{
					width: "100%",
					height: "100%",
					display: "flex",
					flexDirection: "column",
				}}
			>
				{hasHeader && (
					<WidgetHeader
						widgetKey={widgetKey}
						title={title}
						info={info}
						showTips={showTips}
						parts={headerParts}
						isLoading={isLoading}
						onViewData={() => {
							setViewDataOpen(true);
							headerParts.viewData?.onOpened?.();
						}}
					/>
				)}

				<WidgetBody
					widgetKey={widgetKey}
					status={status}
					hasContentToDim={hasContentToDim}
				>
					<WidgetStatusReporterContext value={setChartReport}>
						<WidgetHeaderSlotContext value={headerSlotOffer}>
							{children}
						</WidgetHeaderSlotContext>
					</WidgetStatusReporterContext>
				</WidgetBody>
			</Box>

			{headerParts.viewData && (
				<WorkItemsDialog
					title={headerParts.viewData.title}
					items={headerParts.viewData.items}
					hiddenCount={headerParts.viewData.hiddenCount}
					hiddenWord={headerParts.viewData.hiddenWord}
					open={viewDataOpen}
					onClose={() => setViewDataOpen(false)}
					timeInStateColumn={headerParts.viewData.timeInStateColumn}
					ageBandColumn={headerParts.viewData.ageBandColumn}
					sleRiskColumn={headerParts.viewData.sleRiskColumn}
					sle={headerParts.viewData.sle}
					warningsColumn={headerParts.viewData.warningsColumn}
					context={headerParts.viewData.context}
					ownerKind={headerParts.viewData.ownerKind}
					status={headerParts.viewData.status}
					ageOn={headerParts.viewData.ageOn}
					cycleTimeScope={headerParts.viewData.cycleTimeScope}
					namedCycleTimeDefinitions={
						headerParts.viewData.namedCycleTimeDefinitions
					}
					daysContributedColumn={headerParts.viewData.daysContributedColumn}
				/>
			)}
		</>
	);
};

export default WidgetShell;
