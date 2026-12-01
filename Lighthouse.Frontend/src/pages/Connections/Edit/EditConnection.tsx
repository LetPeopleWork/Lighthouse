import { Alert, Box, Button, Container, Link, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useCallback, useContext } from "react";
import { Link as RouterLink, useNavigate, useParams } from "react-router";
import CreateConnectionWizard from "../../../components/Common/Connection/CreateConnectionWizard";
import ModifyConnectionSettings from "../../../components/Common/Connection/ModifyConnectionSettings";
import { nowListsSeveralSources } from "../../../components/Common/ConnectionDefault/parentSources";
import LoadingAnimation from "../../../components/Common/LoadingAnimation/LoadingAnimation";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useForgetConfiguredConnections } from "../../../hooks/useConfiguredConnections";
import { useRbacGate } from "../../../hooks/useRbacGate";
import { connectionsTabPath } from "../../../models/Settings/settingsAreas";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { UsageDataUpdates } from "../../../models/UsageData/UsageData";
import {
	type IConnectionDefaults,
	type IWorkTrackingSystemConnection,
	ParentSourcesListOfDefault,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import type { ISaveConnectionChoice } from "../../../services/Api/WorkTrackingSystemService";
import { useTerminology } from "../../../services/TerminologyContext";
import {
	usageDataWorkTrackingSystemFor,
	useUsageDataReporter,
} from "../../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../../utils/navigation";

// Counts a default of several parent sources that this save has just changed, however many defaults it is.
const savedADefaultWithSeveralParentSources = (
	loaded: IConnectionDefaults | undefined,
	saved: IConnectionDefaults | undefined,
): boolean =>
	Object.values(ParentSourcesListOfDefault).some((name) =>
		nowListsSeveralSources(saved?.[name] ?? [], loaded?.[name] ?? []),
	);

// One block for the whole page: the app's main area is a flex row and would put the link beside the page.
const UnderBackToConnections: React.FC<{
	connectionsTerm: string;
	children: React.ReactNode;
}> = ({ connectionsTerm, children }) => (
	<Box sx={{ width: "100%" }}>
		<Container maxWidth={false} sx={{ mb: 1 }}>
			<Link component={RouterLink} to={connectionsTabPath()}>
				{`Back to ${connectionsTerm}`}
			</Link>
		</Container>
		{children}
	</Box>
);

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

	const { workTrackingSystemService } = useContext(ApiServiceContext);
	const reportUsage = useUsageDataReporter();
	const forgetConfiguredConnections = useForgetConfiguredConnections();

	const getSupportedSystems = useCallback(
		() => workTrackingSystemService.getWorkTrackingSystems(),
		[workTrackingSystemService],
	);

	const connectionId = isNewConnection ? undefined : Number.parseInt(id, 10);

	// Keyed by the connection, so an answer for a connection somebody has already left never lands
	// on the one they opened since.
	const connectionQuery = useQuery({
		queryKey: ["workTrackingSystemConnection", connectionId],
		queryFn: async (): Promise<IWorkTrackingSystemConnection | null> => {
			const allConnections =
				await workTrackingSystemService.getConfiguredWorkTrackingSystems();
			return allConnections.find((c) => c.id === connectionId) ?? null;
		},
		enabled: !isNewConnection,
		refetchOnWindowFocus: false,
	});
	const { refetch } = connectionQuery;

	const getConnectionSettings = useCallback(async () => {
		const { data, error } = await refetch();
		if (error) {
			throw error;
		}
		return data ?? null;
	}, [refetch]);

	const saveConnectionSettings = async (
		connection: IWorkTrackingSystemConnection,
		choice?: ISaveConnectionChoice,
	) => {
		const isBeingSetUp = isNewConnection && connection.id === 0;

		const saved = isBeingSetUp
			? await workTrackingSystemService.addNewWorkTrackingSystemConnection(
					connection,
				)
			: await workTrackingSystemService.updateWorkTrackingSystemConnection(
					connection,
					choice,
				);

		// Only a connection being set up, never one being edited. Somebody changing a password on a
		// connection they have had for a year has not adopted anything.
		if (isBeingSetUp) {
			reportUsage({
				name: UsageDataEventName.WorkTrackingSystemConnected,
				workTrackingSystem: usageDataWorkTrackingSystemFor(
					saved.workTrackingSystem,
				),
			});
		}

		return saved;
	};

	const saveAndNavigate = async (
		connection: IWorkTrackingSystemConnection,
		choice?: ISaveConnectionChoice,
	) => {
		await saveConnectionSettings(connection, choice);
		forgetConfiguredConnections();
		// A save that asked nothing reports nothing, and neither does one that changed only defaults:
		// a default is not an Additional Field.
		if (choice?.additionalFieldsChanged) {
			reportUsage({
				name: UsageDataEventName.WorkTrackingSystemFieldsChanged,
				updates: choice.startUpdates
					? UsageDataUpdates.Now
					: UsageDataUpdates.Later,
			});
		}
		if (
			savedADefaultWithSeveralParentSources(
				connectionQuery.data?.defaults,
				connection.defaults,
			)
		) {
			reportUsage({
				name: UsageDataEventName.ParentSourcesSavedWithSeveralEntries,
			});
		}
		reportFailedNavigation(navigate(connectionsTabPath()));
	};

	// Cancelling also drops the list: the wizard deletes a draft it had already saved.
	const returnToConnections = () => {
		forgetConfiguredConnections();
		reportFailedNavigation(navigate(connectionsTabPath()));
	};

	const validateConnectionSettings = async (
		connection: IWorkTrackingSystemConnection,
	) => {
		return await workTrackingSystemService.validateWorkTrackingSystemConnection(
			connection,
		);
	};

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
						<CreateConnectionWizard
							getSupportedSystems={getSupportedSystems}
							validateConnection={validateConnectionSettings}
							saveConnection={saveConnectionSettings}
							onCancel={returnToConnections}
							onComplete={returnToConnections}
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

	return (
		<SnackbarErrorHandler>
			<UnderBackToConnections connectionsTerm={connectionsTerm}>
				<ModifyConnectionSettings
					key={connectionId}
					title={pageTitle}
					getSupportedSystems={getSupportedSystems}
					getConnectionSettings={getConnectionSettings}
					saveConnectionSettings={saveAndNavigate}
					validateConnectionSettings={validateConnectionSettings}
				/>
			</UnderBackToConnections>
		</SnackbarErrorHandler>
	);
};

export default EditConnectionPage;
