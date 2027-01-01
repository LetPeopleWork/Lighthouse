import { Alert, Box, CircularProgress, Typography } from "@mui/material";
import type React from "react";
import { useState } from "react";
import CouldNotLoad from "../../../components/Common/CouldNotLoad/CouldNotLoad";
import ItemListManager from "../../../components/Common/ItemListManager/ItemListManager";
import { useAllowedCardFolders } from "../../../hooks/useAllowedCardFolders";
import { useTrackers } from "../../../modules/connections";
import { ApiError } from "../../../services/Api/ApiError";

const UNEXPLAINED_FAILURE = "Could not change the allowed folders.";

/** The folders of the server that connections may read cards from. Shown only where somebody can use them, or has. */
const AllowedFolders: React.FC = () => {
	const { list, add, remove } = useAllowedCardFolders();
	const trackers = useTrackers();
	const [failure, setFailure] = useState<string | null>(null);
	const [isChanging, setIsChanging] = useState(false);

	const isOffered =
		trackers.status === "ready" &&
		trackers.trackers.some(
			({ workTrackingSystem }) => workTrackingSystem === "KanbanAsCode",
		);
	const hasEntries = list.status === "ready" && list.folders.length > 0;
	if (!isOffered && !hasEntries) {
		return null;
	}

	const change = async (theChange: Promise<void>): Promise<void> => {
		setIsChanging(true);
		try {
			await theChange;
			setFailure(null);
		} catch (error) {
			setFailure(
				error instanceof ApiError ? error.message : UNEXPLAINED_FAILURE,
			);
		} finally {
			setIsChanging(false);
		}
	};

	return (
		<Box component="section" sx={{ pb: 4 }} data-testid="allowed-folders">
			<Typography variant="h6" component="h2">
				Folders Lighthouse may read
			</Typography>
			<Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
				Each entry allows the folder and everything below it.
			</Typography>
			{list.status === "loading" && (
				<CircularProgress aria-label="Loading the allowed folders" />
			)}
			{list.status === "failed" && (
				<CouldNotLoad
					message="Could not load the allowed folders."
					buttonText="Retry"
					onTryAgain={list.askAgain}
				/>
			)}
			{list.status === "ready" && (
				<ItemListManager
					title="Folder"
					inputLabel="Full path of a folder, for example /storage/repos"
					items={list.folders}
					onAddItem={(folder) => change(add(folder))}
					onRemoveItem={(folder) => change(remove(folder))}
					isLoading={isChanging}
					disabled={isChanging}
				/>
			)}
			{failure !== null && (
				<Alert severity="error" sx={{ mt: 2 }}>
					{failure}
				</Alert>
			)}
		</Box>
	);
};

export default AllowedFolders;
