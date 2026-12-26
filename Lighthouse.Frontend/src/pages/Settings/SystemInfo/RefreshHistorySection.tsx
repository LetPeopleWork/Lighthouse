import { useTheme } from "@mui/material";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import CircularProgress from "@mui/material/CircularProgress";
import FormControl from "@mui/material/FormControl";
import InputLabel from "@mui/material/InputLabel";
import MenuItem from "@mui/material/MenuItem";
import type { SelectChangeEvent } from "@mui/material/Select";
import Select from "@mui/material/Select";
import Typography from "@mui/material/Typography";
import { BarChart } from "@mui/x-charts";
import type React from "react";
import { useContext, useEffect, useState } from "react";
import RefreshHistoryChart from "../../../components/Common/Charts/RefreshHistoryChart";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";
import { appColors } from "../../../utils/theme/colors";
import { findingsShownFor } from "./refreshFindingSentences";
import {
	asSeconds,
	lastRunText,
	overviewFiguresFor,
	unitAveragesFor,
	unitFiguresFor,
} from "./refreshHistoryFigures";

interface EntityOption {
	key: string;
	entityId: number;
	entityName: string;
	type: RefreshLog["type"];
}

const ALL_KEY = "__all__";

const RefreshHistorySection: React.FC = () => {
	const theme = useTheme();
	const [logs, setLogs] = useState<RefreshLog[]>([]);
	const [loading, setLoading] = useState(true);
	const [loadFailed, setLoadFailed] = useState(false);
	const [selectedKey, setSelectedKey] = useState<string>(ALL_KEY);
	const { systemInfoService } = useContext(ApiServiceContext);
	const { getTerm } = useTerminology();

	useEffect(() => {
		const fetchLogs = async () => {
			const data = await systemInfoService.getRefreshLogs();
			setLogs(data);
		};
		fetchLogs()
			.catch((error_) => {
				console.error("Error fetching refresh history:", error_);
				setLoadFailed(true);
			})
			.finally(() => {
				setLoading(false);
			});
	}, [systemInfoService]);

	const entityOptions: EntityOption[] = [];
	const seen = new Set<string>();
	for (const log of logs) {
		const key = `${log.type}:${log.entityId}`;
		if (!seen.has(key)) {
			seen.add(key);
			entityOptions.push({
				key,
				entityId: log.entityId,
				entityName: log.entityName,
				type: log.type,
			});
		}
	}
	entityOptions.sort((a, b) =>
		`${a.type}${a.entityName}`.localeCompare(`${b.type}${b.entityName}`),
	);

	const handleChange = (event: SelectChangeEvent) => {
		setSelectedKey(event.target.value);
	};

	const renderContent = () => {
		if (logs.length === 0) {
			return (
				<Typography variant="body2" color="text.secondary">
					No refresh history available yet.
				</Typography>
			);
		}

		if (selectedKey === ALL_KEY) {
			const overview = overviewFiguresFor(logs);
			const entityStats = entityOptions.map((opt) => {
				const unitAverages = unitAveragesFor(
					logs.filter(
						(l) => l.type === opt.type && l.entityId === opt.entityId,
					),
				);
				return {
					label: `${opt.type}: ${opt.entityName}`,
					avgItems: unitAverages.averageItems,
					avgDuration: unitAverages.averageSeconds,
				};
			});

			return (
				<>
					<Box sx={{ display: "flex", gap: 4, flexWrap: "wrap", mt: 1, mb: 2 }}>
						<Box>
							<Typography variant="caption" color="text.secondary">
								Total Items Fetched
							</Typography>
							<Typography variant="h6">{overview.totalItems}</Typography>
						</Box>
						<Box>
							<Typography variant="caption" color="text.secondary">
								Avg Duration
							</Typography>
							<Typography variant="h6">
								{asSeconds(overview.averageSeconds)}
							</Typography>
						</Box>
						<Box>
							<Typography variant="caption" color="text.secondary">
								Max Duration
							</Typography>
							<Typography variant="h6">
								{asSeconds(overview.longestSeconds)}
							</Typography>
						</Box>
					</Box>
					{entityStats.length > 0 && (
						<BarChart
							dataset={entityStats}
							xAxis={[{ scaleType: "band", dataKey: "label" }]}
							yAxis={[
								{ id: "items", position: "left", label: "Avg Items" },
								{
									id: "duration",
									position: "right",
									label: "Avg Duration (s)",
								},
							]}
							series={[
								{
									dataKey: "avgItems",
									label: "Avg Items",
									yAxisId: "items",
									color: theme.palette.primary.main,
								},
								{
									dataKey: "avgDuration",
									label: "Avg Duration (s)",
									yAxisId: "duration",
									color: appColors.status.warning,
								},
							]}
							height={280}
							margin={{ left: 70, right: 90, top: 20, bottom: 80 }}
						/>
					)}
				</>
			);
		}

		const [type, idStr] = selectedKey.split(":");
		const entityId = Number(idStr);
		const filtered = logs.filter(
			(l) => l.type === type && l.entityId === entityId,
		);

		const figures = unitFiguresFor(filtered);

		const recordsTerm = getTerm(
			type === "Portfolio"
				? TERMINOLOGY_KEYS.FEATURES
				: TERMINOLOGY_KEYS.WORK_ITEMS,
		);
		// Shown only when it happened: a line reading zero on every healthy entity teaches the reader to
		// skip the panel.
		const parentFigures = [
			{
				label: `Max ${recordsTerm} Placed From Links Naming More Than One Parent`,
				value: figures.mostPlacedFromSeveralParents,
			},
			{
				label: `Max ${recordsTerm} Not Placed: Links Name More Than One Parent`,
				value: figures.mostNotPlacedForSeveralParents,
			},
		].filter((figure) => figure.value > 0);

		const stats: { label: string; value: string | number }[] = [
			{ label: "Total Runs", value: figures.runs },
			{ label: "Success Rate", value: `${figures.successRate}%` },
			...(figures.cancelled > 0
				? [{ label: "Cancelled", value: figures.cancelled }]
				: []),
			...parentFigures,
			{ label: "Avg Items", value: figures.averageItems },
			{ label: "Avg Duration", value: asSeconds(figures.averageSeconds) },
			{ label: "Min Duration", value: asSeconds(figures.shortestSeconds) },
			{ label: "Max Duration", value: asSeconds(figures.longestSeconds) },
			...(figures.lastRun
				? [{ label: "Last Run", value: lastRunText(figures.lastRun) }]
				: []),
		];

		const { sentences: findingSentences, asOfLabel } = findingsShownFor(
			filtered,
			getTerm(TERMINOLOGY_KEYS.FEATURE),
		);

		return (
			<>
				<RefreshHistoryChart data={filtered} />
				<Box sx={{ display: "flex", gap: 3, flexWrap: "wrap", mt: 2 }}>
					{stats.map(({ label, value }) => (
						<Box key={label}>
							<Typography variant="caption" color="text.secondary">
								{label}
							</Typography>
							<Typography variant="h6">{value}</Typography>
						</Box>
					))}
				</Box>
				{figures.skipped > 0 && (
					<Typography variant="body2" sx={{ mt: 2 }}>
						{`Skipped (nothing changed): ${figures.skipped} of the last ${figures.runs} runs`}
					</Typography>
				)}
				{findingSentences.map((sentence) => (
					<Typography key={sentence} variant="body2" sx={{ mt: 2 }}>
						{sentence}
					</Typography>
				))}
				{asOfLabel && (
					<Typography variant="caption" color="text.secondary">
						{asOfLabel}
					</Typography>
				)}
			</>
		);
	};

	if (loading) {
		return (
			<Box sx={{ display: "flex", justifyContent: "center", p: 3 }}>
				<CircularProgress />
			</Box>
		);
	}

	if (loadFailed) {
		return <Alert severity="error">Could not load refresh history.</Alert>;
	}

	return (
		<Box>
			<FormControl size="small" sx={{ minWidth: 240, mb: 2 }}>
				<InputLabel id="refresh-history-entity-label">Entity</InputLabel>
				<Select
					labelId="refresh-history-entity-label"
					value={selectedKey}
					label="Entity"
					onChange={handleChange}
				>
					<MenuItem value={ALL_KEY}>All (Aggregate)</MenuItem>
					{entityOptions.map((opt) => (
						<MenuItem key={opt.key} value={opt.key}>
							{opt.type}: {opt.entityName}
						</MenuItem>
					))}
				</Select>
			</FormControl>
			{renderContent()}
		</Box>
	);
};

export default RefreshHistorySection;
