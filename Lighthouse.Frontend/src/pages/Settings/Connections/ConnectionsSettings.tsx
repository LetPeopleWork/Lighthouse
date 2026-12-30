import AddIcon from "@mui/icons-material/Add";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import {
	Alert,
	Box,
	CircularProgress,
	Fade,
	IconButton,
	Link as MuiLink,
	Tooltip,
	Typography,
	useTheme,
} from "@mui/material";
import type { GridValidRowModel } from "@mui/x-data-grid";
import type React from "react";
import { useMemo } from "react";
import { Link, useNavigate } from "react-router";
import ActionButton from "../../../components/Common/ActionButton/ActionButton";
import ReconnectBanner from "../../../components/Common/Connections/ReconnectBanner";
import WriteConsentAlert from "../../../components/Common/Connections/WriteConsentAlert";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import DataGridBase from "../../../components/Common/DataGrid/DataGridBase";
import type { DataGridColumn } from "../../../components/Common/DataGrid/types";
import DeleteConfirmationDialog from "../../../components/Common/DeleteConfirmationDialog/DeleteConfirmationDialog";
import {
	CONNECTIONS_REFUSED_MESSAGE,
	useForgetConfiguredConnections,
} from "../../../hooks/useConfiguredConnections";
import {
	editConnectionPath,
	newConnectionPath,
	settingsTabPath,
} from "../../../models/Settings/settingsAreas";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	type ListedConnection,
	useConnections,
} from "../../../modules/connections";
import { useTerminology } from "../../../services/TerminologyContext";
import { reportFailedNavigation } from "../../../utils/navigation";
import { useConnectionDeletion } from "./useConnectionDeletion";

type ConnectionRow = ListedConnection & GridValidRowModel;

const linkStyle = (color: string) => ({
	color,
	textDecoration: "none",
	fontWeight: 500,
});

const underlineOnHover = { "&:hover": { textDecoration: "underline" } };

/** The configured connections, once the list is known: their reconnect banners and the list with Edit and Delete. */
const ConnectionsList: React.FC<{
	readonly connections: ListedConnection[];
	readonly onChanged: () => void;
	readonly onDelete: (connection: ListedConnection) => void;
}> = ({ connections, onChanged, onDelete }) => {
	const theme = useTheme();
	const { getTerm } = useTerminology();
	const connectionTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);

	const iconButtonStyle = useMemo(
		() => ({
			color: theme.palette.primary.main,
			transition: "transform 0.2s",
			"&:hover": { transform: "scale(1.1)" },
		}),
		[theme],
	);

	const columns: DataGridColumn<ConnectionRow>[] = useMemo(
		() => [
			{
				field: "name",
				headerName: "Name",
				flex: 1,
				hideable: false,
				sortable: true,
				renderCell: ({ row }) => (
					<Link
						to={editConnectionPath(row.id)}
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
				field: "workTrackingSystem",
				headerName: "Type",
				width: 180,
				sortable: true,
			},
			{
				field: "actions",
				headerName: "Actions",
				width: 150,
				fit: { kind: "actions" },
				sortable: false,
				hideable: false,
				renderCell: ({ row }) => (
					<Box
						sx={{
							display: "flex",
							justifyContent: "flex-end",
							gap: 1,
							width: "100%",
						}}
					>
						<Tooltip title="Edit">
							<IconButton
								component={Link}
								to={editConnectionPath(row.id)}
								size="medium"
								sx={iconButtonStyle}
								data-testid="edit-connection-button"
							>
								<EditIcon fontSize="medium" />
							</IconButton>
						</Tooltip>
						<Tooltip title="Delete">
							<IconButton
								onClick={() => onDelete(row)}
								size="medium"
								sx={iconButtonStyle}
								data-testid="delete-connection-button"
							>
								<DeleteIcon fontSize="medium" />
							</IconButton>
						</Tooltip>
					</Box>
				),
			},
		],
		[theme, iconButtonStyle, onDelete],
	);

	return (
		<>
			{connections.length === 0 && (
				<Fade in={true} timeout={800}>
					<Alert
						severity="info"
						variant="outlined"
						sx={{ mb: 3, borderRadius: 2, boxShadow: theme.shadows[1] }}
						data-testid="no-connections-alert"
					>
						<Typography variant="body1">
							No {connectionTerm} found.{" "}
							<MuiLink
								component={Link}
								to={settingsTabPath("system", "demo-data")}
								style={linkStyle(theme.palette.primary.main)}
								sx={underlineOnHover}
							>
								Load Demo Data
							</MuiLink>{" "}
							or{" "}
							<MuiLink
								href="https://docs.lighthouse.letpeople.work"
								target="_blank"
								rel="noopener noreferrer"
								style={linkStyle(theme.palette.primary.main)}
								sx={underlineOnHover}
							>
								Check the documentation
							</MuiLink>{" "}
							for more information.
						</Typography>
					</Alert>
				</Fade>
			)}

			{connections
				.filter(
					(connection) =>
						connection.requiresReconnect === true ||
						connection.needsWriteConsent === true,
				)
				.map((connection) => (
					<Box key={`reconnect-${connection.id}`} sx={{ mb: 2 }}>
						<ReconnectBanner
							connection={connection}
							onReconnected={onChanged}
						/>
						<WriteConsentAlert connection={connection} onSignedIn={onChanged} />
					</Box>
				))}

			{connections.length > 0 && (
				<Box data-testid="connections-datagrid-container">
					<DataGridBase
						rows={connections as ConnectionRow[]}
						columns={columns}
						storageKey="overview-connection-table"
					/>
				</Box>
			)}
		</>
	);
};

/** The list, or what is known instead of it: that it is on its way, refused or could not be loaded. */
const ConnectionsSection: React.FC<{
	readonly onChanged: () => void;
	readonly onDelete: (connection: ListedConnection) => void;
}> = ({ onChanged, onDelete }) => {
	const theme = useTheme();
	const navigate = useNavigate();
	const { getTerm } = useTerminology();
	const connectionTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);
	const connectionsTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEMS);
	const list = useConnections();

	if (list.status === "loading") {
		return (
			<Box sx={{ display: "flex", justifyContent: "center", py: 4 }}>
				<CircularProgress aria-label={`Loading the ${connectionsTerm}`} />
			</Box>
		);
	}
	if (list.status === "refused") {
		return (
			<Alert severity="warning" data-testid="connections-refused-alert">
				{CONNECTIONS_REFUSED_MESSAGE}
			</Alert>
		);
	}
	if (list.status === "failed") {
		return (
			<CouldNotLoad
				message={`Could not load the ${connectionsTerm}.`}
				buttonText="Retry"
				onTryAgain={onChanged}
			/>
		);
	}

	const connectNewOne = () => {
		reportFailedNavigation(navigate(newConnectionPath()));
		return Promise.resolve();
	};

	return (
		<Box sx={{ pb: 4 }}>
			<Box
				sx={{
					display: "flex",
					justifyContent: "space-between",
					alignItems: "center",
					gap: 2,
					mb: 2,
				}}
			>
				<Typography
					variant="h5"
					component="h2"
					sx={{
						fontWeight: 600,
						color: theme.palette.primary.main,
						textTransform: "capitalize",
					}}
				>
					{connectionsTerm}
				</Typography>
				<ActionButton
					buttonText={`Connect ${connectionTerm}`}
					startIcon={<AddIcon />}
					onClickHandler={connectNewOne}
					buttonVariant="contained"
				/>
			</Box>
			<ConnectionsList
				connections={list.connections}
				onChanged={onChanged}
				onDelete={onDelete}
			/>
		</Box>
	);
};

/** System, Connections: the one place a System Admin sets up, edits and removes connections. */
const ConnectionsSettings: React.FC = () => {
	const forgetConnections = useForgetConfiguredConnections();
	const { question, isDeleting, ask, cancel, confirm } =
		useConnectionDeletion(forgetConnections);

	return (
		<>
			<ConnectionsSection onChanged={forgetConnections} onDelete={ask} />

			{/* Beside the list, so that it stays open while the list loads again. */}
			{question && (
				<DeleteConfirmationDialog
					open={true}
					itemName={question.connection.name}
					onConfirm={confirm}
					onCancel={cancel}
					errorMessage={question.failure}
					isDeleting={isDeleting}
				/>
			)}
		</>
	);
};

export default ConnectionsSettings;
