import { Alert, Button, Container, Link, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useCallback, useContext } from "react";
import { Link as RouterLink, useNavigate, useParams } from "react-router";
import CreateConnectionWizard from "../../../components/Common/Connection/CreateConnectionWizard";
import { withItsSignIns } from "../../../components/Common/Connection/connectionFormRules";
import ModifyConnectionSettings from "../../../components/Common/Connection/ModifyConnectionSettings";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import LoadingAnimation from "../../../components/Common/LoadingAnimation/LoadingAnimation";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useForgetConfiguredConnections } from "../../../hooks/useConfiguredConnections";
import { useRbacGate } from "../../../hooks/useRbacGate";
import { connectionsTabPath } from "../../../models/Settings/settingsAreas";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import { useTrackers } from "../../../modules/connections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import {
	usageDataWorkTrackingSystemFor,
	useUsageDataReporter,
} from "../../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../../utils/navigation";
import UnderBackToConnections from "./UnderBackToConnections";

/** Asks for the trackers only once the form for a new connection is shown. */
const NewConnection: React.FC<
	Omit<React.ComponentProps<typeof CreateConnectionWizard>, "trackers">
> = (props) => <CreateConnectionWizard {...props} trackers={useTrackers()} />;

const EditConnectionPage: React.FC = () => {
	const { id } = useParams<{ id?: string }>();
	const isNewConnection = id === undefined;
	const navigate = useNavigate();
	const gate = useRbacGate({ kind: "systemAdmin" });

	const { getTerm } = useTerminology();
	const connectionTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);
	const connectionsTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEMS);

	const pageTitle = isNewConnection
		? `Create ${connectionTerm} Connection`
		: `Update ${connectionTerm} Connection`;

	const { connectionsApi } = useContext(ApiServiceContext);
	const reportUsage = useUsageDataReporter();
	const forgetConfiguredConnections = useForgetConfiguredConnections();

	const connectionId = isNewConnection ? undefined : Number.parseInt(id, 10);

	// Keyed by the connection, so an answer for a connection somebody has already left never lands
	// on the one they opened since.
	const connectionQuery = useQuery({
		queryKey: ["connection", connectionId],
		queryFn: () => connectionsApi.getConnection(connectionId ?? 0),
		enabled: !isNewConnection,
		refetchOnWindowFocus: false,
	});
	const { refetch } = connectionQuery;

	const getTrackers = useCallback(
		() => connectionsApi.getTrackers(),
		[connectionsApi],
	);

	const getConnectionSettings = useCallback(async () => {
		const [{ data, error }, trackers] = await Promise.all([
			refetch(),
			getTrackers(),
		]);
		if (error) {
			throw error;
		}
		return data ? withItsSignIns(data, trackers) : null;
	}, [refetch, getTrackers]);

	const saveConnection = async (connection: EnteredConnection) => {
		const saved = await connectionsApi.saveConnection(connection);
		forgetConfiguredConnections();

		// Only a connection being set up, never one being edited. Somebody changing a password on a
		// connection they have had for a year has not adopted anything.
		if (connection.id === null) {
			reportUsage({
				name: UsageDataEventName.WorkTrackingSystemConnected,
				workTrackingSystem: usageDataWorkTrackingSystemFor(
					connection.workTrackingSystem,
				),
			});
		}

		return saved;
	};

	const goToConnections = () =>
		reportFailedNavigation(navigate(connectionsTabPath()));

	const checkConnection = (connection: EnteredConnection) =>
		connectionsApi.checkConnection(connection);

	if (gate.isLoading) {
		return null;
	}

	if (!gate.allowed) {
		return (
			<Container maxWidth={false}>
				<Alert
					severity="info"
					sx={{ mb: 2 }}
					data-testid="connection-edit-no-access-alert"
				>
					You don't have permission to access this page.{" "}
					<Link component={RouterLink} to="/">
						Back to Overview
					</Link>
				</Alert>
			</Container>
		);
	}

	if (isNewConnection) {
		return (
			<SnackbarErrorHandler>
				<UnderBackToConnections connectionsTerm={connectionsTerm}>
					<Container maxWidth={false}>
						<Typography variant="h4" sx={{ mb: 2 }}>
							{pageTitle}
						</Typography>
						<NewConnection
							validateConnection={checkConnection}
							saveConnection={saveConnection}
							onCancel={goToConnections}
							onComplete={goToConnections}
						/>
					</Container>
				</UnderBackToConnections>
			</SnackbarErrorHandler>
		);
	}

	if (connectionQuery.data === undefined && connectionQuery.isFetching) {
		return (
			<LoadingAnimation isLoading hasError={false}>
				{null}
			</LoadingAnimation>
		);
	}

	if (connectionQuery.isLoadingError) {
		return (
			<UnderBackToConnections connectionsTerm={connectionsTerm}>
				<Container maxWidth={false}>
					<Alert
						severity="error"
						action={
							<Button
								color="inherit"
								size="small"
								onClick={() => {
									refetch().catch(() => undefined);
								}}
							>
								Try again
							</Button>
						}
					>
						Could not load this connection.
					</Alert>
				</Container>
			</UnderBackToConnections>
		);
	}

	if (connectionQuery.data === null) {
		return (
			<UnderBackToConnections connectionsTerm={connectionsTerm}>
				<Container maxWidth={false}>
					<CouldNotLoad message="This connection no longer exists." />
				</Container>
			</UnderBackToConnections>
		);
	}

	return (
		<SnackbarErrorHandler>
			<UnderBackToConnections connectionsTerm={connectionsTerm}>
				<ModifyConnectionSettings
					key={connectionId}
					title={pageTitle}
					getSupportedSystems={getTrackers}
					getConnectionSettings={getConnectionSettings}
					saveConnectionSettings={saveConnection}
					onSaved={goToConnections}
					validateConnectionSettings={checkConnection}
				/>
			</UnderBackToConnections>
		</SnackbarErrorHandler>
	);
};

export default EditConnectionPage;
