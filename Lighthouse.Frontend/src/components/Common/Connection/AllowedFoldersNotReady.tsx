import { CircularProgress } from "@mui/material";
import type React from "react";
import type { AllowedCardFoldersState } from "../../../hooks/useAllowedCardFolders";
import CouldNotLoad from "../CouldNotLoad/CouldNotLoad";

interface AllowedFoldersNotReadyProps {
	list: AllowedCardFoldersState;
	spinnerSize?: number;
}

/** Stands in for the allowed folders while they are on their way or could not be loaded; nothing once they are there. */
const AllowedFoldersNotReady: React.FC<AllowedFoldersNotReadyProps> = ({
	list,
	spinnerSize,
}) => {
	switch (list.status) {
		case "loading":
			return (
				<CircularProgress
					size={spinnerSize}
					aria-label="Loading the allowed folders"
				/>
			);
		case "failed":
			return (
				<CouldNotLoad
					message="Could not load the allowed folders."
					buttonText="Retry"
					onTryAgain={list.askAgain}
				/>
			);
		case "ready":
			return null;
	}
};

export default AllowedFoldersNotReady;
