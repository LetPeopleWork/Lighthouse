import {
	Alert,
	Box,
	Chip,
	Container,
	Fade,
	Link as MuiLink,
	Typography,
	useMediaQuery,
	useTheme,
} from "@mui/material";
import type { GridValidRowModel } from "@mui/x-data-grid";
import type React from "react";
import { useCallback, useMemo } from "react";
import { Link, useNavigate } from "react-router";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	levelOfCollection,
	newUnitAddress,
	unitAddress,
} from "../../../models/Units/unitAddress";
import { useTerminology } from "../../../services/TerminologyContext";
import { reportFailedNavigation } from "../../../utils/navigation";
import { NAME_MIN_WIDTH } from "../DataGrid/columnFit";
import DataGridBase from "../DataGrid/DataGridBase";
import type { DataGridColumn } from "../DataGrid/types";
import LoadingAnimation from "../LoadingAnimation/LoadingAnimation";
import LocalDateTimeDisplay from "../LocalDateTimeDisplay/LocalDateTimeDisplay";
import { DeliveriesChips } from "./DeliveriesChips";
import { ReportsChips } from "./ReportsChips";
import RowActionsCell from "./RowActionsCell";

interface DataOverviewTableProps<IFeatureOwner> {
	data: IFeatureOwner[];
	api: "teams" | "portfolios";
	/** The words of the units' items; without them, the items right above the Teams in the instance's words. */
	itemSingular?: string;
	itemPlural?: string;
	/** The level the units sit on; without it, the level of the list the api names. */
	level?: number;
	title: string;
	/** The Add button of the level, shown in the title row. */
	addButton?: React.ReactNode;
	/** While the units are on their way, or when they could not be loaded, the table shows that instead of the rows. */
	isLoading?: boolean;
	hasError?: boolean;
	onDelete: (item: IFeatureOwner) => void;
	filterText: string;
	canEditRow?: (row: IFeatureOwner) => boolean;
	canCloneRow?: (row: IFeatureOwner) => boolean;
	canDeleteRow?: (row: IFeatureOwner) => boolean;
}

const PHONE_ACTIONS_WIDTH = 48;
const DESKTOP_ACTIONS_WIDTH = 200;

const DataOverviewTable: React.FC<DataOverviewTableProps<IFeatureOwner>> = ({
	data,
	api,
	level: unitLevel,
	itemSingular,
	itemPlural,
	title,
	addButton,
	isLoading = false,
	hasError = false,
	onDelete,
	filterText,
	canEditRow = () => true,
	canCloneRow = () => true,
	canDeleteRow = () => true,
}) => {
	const theme = useTheme();
	const navigate = useNavigate();
	const isMobile = useMediaQuery(theme.breakpoints.down("sm"));
	const isTablet = useMediaQuery(theme.breakpoints.down("md"));
	const { getTerm } = useTerminology();
	const featureTerm = itemSingular ?? getTerm(TERMINOLOGY_KEYS.FEATURE);
	const featuresTerm = itemPlural ?? getTerm(TERMINOLOGY_KEYS.FEATURES);
	const level = unitLevel ?? levelOfCollection(api);

	const filteredData = data
		.filter((item) => isMatchingFilterText(item))
		.sort((a, b) => a.name.localeCompare(b.name));

	function isMatchingFilterText(item: IFeatureOwner) {
		const searchTerm = filterText.toLowerCase();

		if (item.name.toLowerCase().includes(searchTerm)) {
			return true;
		}

		if (item.tags?.some((tag) => tag.toLowerCase().includes(searchTerm))) {
			return true;
		}

		return false;
	}

	const isUpperUnit = useCallback((item: IFeatureOwner): item is IUpperUnit => {
		return "involvedTeams" in item;
	}, []);

	const hasAnyUpperUnits = data.some(isUpperUnit);

	const handleClone = useCallback(
		(item: IFeatureOwner) => {
			reportFailedNavigation(navigate(newUnitAddress(level, item.id)));
		},
		[navigate, level],
	);

	const canCloneHere = useCallback(
		(row: IFeatureOwner) =>
			(api === "teams" || api === "portfolios") && canCloneRow(row),
		[api, canCloneRow],
	);

	const columns: DataGridColumn<IFeatureOwner & GridValidRowModel>[] =
		useMemo(() => {
			const baseColumns: DataGridColumn<IFeatureOwner & GridValidRowModel>[] = [
				{
					field: "name",
					headerName: "Name",
					flex: 1,
					hideable: false,
					fit: { kind: "text", minWidth: NAME_MIN_WIDTH },
					renderCell: ({ row }) => (
						<Link
							to={unitAddress(level, row.id)}
							style={{
								textDecoration: "none",
								color: theme.palette.primary.main,
								fontWeight: "bold",
							}}
						>
							{row.name}
						</Link>
					),
				},
				{
					field: "remainingFeatures",
					headerName: featuresTerm,
					width: 120,
					hideable: !isMobile,
					fit: { kind: "content" },
					renderCell: ({ value }) => {
						const count = value as number;
						return (
							<Typography variant="body2">
								{count} {count === 1 ? featureTerm : featuresTerm}
							</Typography>
						);
					},
				},
				{
					field: "tags",
					headerName: "Tags",
					width: 200,
					flex: 1,
					hideable: !isMobile,
					sortable: false,
					fit: { kind: "text" },
					renderCell: ({ value }) => {
						const tags = value as string[];
						return (
							<Box sx={{ display: "flex", flexWrap: "wrap", gap: 0.5 }}>
								{tags
									.filter((t) => t.trim() !== "")
									.map((tag) => (
										<Chip
											key={tag}
											label={tag}
											size="small"
											color="primary"
											variant="outlined"
											sx={{ fontWeight: "bold" }}
										/>
									))}
							</Box>
						);
					},
				},
			];

			if (hasAnyUpperUnits) {
				baseColumns.push({
					field: "deliveries",
					headerName: getTerm(TERMINOLOGY_KEYS.DELIVERIES),
					width: 300,
					hideable: !isMobile,
					fit: { kind: "content" },
					sortable: false,
					filterable: false,
					renderCell: ({ row }) => {
						if (!isUpperUnit(row)) return null;
						return <DeliveriesChips portfolioId={row.id} level={level} />;
					},
				});
			}

			baseColumns.push(
				{
					field: "reports",
					headerName: "Reports",
					width: 250,
					hideable: !isMobile,
					fit: { kind: "content" },
					sortable: false,
					filterable: false,
					renderCell: ({ row }) => (
						<ReportsChips
							owner={{
								kind: api === "teams" ? "team" : "portfolio",
								id: row.id,
							}}
						/>
					),
				},
				{
					field: "lastUpdated",
					headerName: "Last Updated",
					width: 180,
					fit: { kind: "content" },
					renderCell: ({ value }) => (
						<LocalDateTimeDisplay utcDate={value as Date} showTime={true} />
					),
				},
				{
					field: "actions",
					headerName: "Actions",
					width: isMobile ? PHONE_ACTIONS_WIDTH : DESKTOP_ACTIONS_WIDTH,
					sortable: false,
					hideable: false,
					fit: { kind: "actions" },
					renderCell: ({ row }) => (
						<RowActionsCell
							row={row}
							api={api}
							level={level}
							isMobile={isMobile}
							isTablet={isTablet}
							canEdit={canEditRow(row)}
							canClone={canCloneHere(row)}
							canDelete={canDeleteRow(row)}
							onClone={handleClone}
							onDelete={onDelete}
						/>
					),
				},
			);

			return baseColumns;
		}, [
			api,
			level,
			theme,
			isMobile,
			isTablet,
			hasAnyUpperUnits,
			getTerm,
			featureTerm,
			featuresTerm,
			isUpperUnit,
			onDelete,
			handleClone,
			canEditRow,
			canCloneHere,
			canDeleteRow,
		]);

	return (
		<Container maxWidth={false} sx={{ pb: 4 }}>
			<Box
				sx={{
					display: "flex",
					justifyContent: "space-between",
					alignItems: "center",
					flexDirection: isMobile ? "column" : "row",
					gap: 2,
					mb: 2,
				}}
			>
				<Typography
					variant="h5"
					sx={{
						fontWeight: 600,
						color: theme.palette.primary.main,
						textTransform: "capitalize",
					}}
				>
					{title}
				</Typography>
				{addButton}
			</Box>

			{(isLoading || hasError) && (
				<LoadingAnimation isLoading={isLoading} hasError={hasError}>
					{null}
				</LoadingAnimation>
			)}

			{!isLoading && !hasError && data.length === 0 && (
				<Fade in={true} timeout={800}>
					<Alert
						severity="info"
						variant="outlined"
						sx={{
							mb: 3,
							borderRadius: 2,
							boxShadow: theme.shadows[1],
						}}
						data-testid="empty-items-message"
					>
						<Typography variant="body1">
							No {title} found.{" "}
							<MuiLink
								component={Link}
								to={settingsTabPath("system", "demo-data")}
								style={{
									color: theme.palette.primary.main,
									textDecoration: "none",
									fontWeight: 500,
								}}
								sx={{
									"&:hover": {
										textDecoration: "underline",
									},
								}}
							>
								Load Demo Data
							</MuiLink>{" "}
							or{" "}
							<MuiLink
								href="https://docs.lighthouse.letpeople.work"
								target="_blank"
								rel="noopener noreferrer"
								style={{
									color: theme.palette.primary.main,
									textDecoration: "none",
									fontWeight: 500,
								}}
								sx={{
									"&:hover": {
										textDecoration: "underline",
									},
								}}
							>
								Check the documentation
							</MuiLink>{" "}
							for more information.
						</Typography>
					</Alert>
				</Fade>
			)}

			{!isLoading &&
				!hasError &&
				data.length > 0 &&
				filteredData.length === 0 && (
					<Fade in={true} timeout={500}>
						<Alert
							severity="warning"
							variant="outlined"
							sx={{
								mb: 3,
								borderRadius: 2,
								boxShadow: theme.shadows[1],
							}}
							data-testid="no-items-message"
						>
							No {title} found matching the filter <strong>{filterText}</strong>
						</Alert>
					</Fade>
				)}

			{!isLoading &&
				!hasError &&
				data.length > 0 &&
				filteredData.length > 0 && (
					<Box data-testid="datagrid-container">
						<DataGridBase
							rows={filteredData as (IFeatureOwner & GridValidRowModel)[]}
							columns={columns}
							storageKey={`data-overview-${api}`}
						/>
					</Box>
				)}
		</Container>
	);
};

export default DataOverviewTable;
