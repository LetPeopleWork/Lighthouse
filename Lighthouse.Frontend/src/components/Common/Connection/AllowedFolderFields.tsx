import {
	Box,
	CircularProgress,
	FormControl,
	FormHelperText,
	InputLabel,
	Link,
	MenuItem,
	Select,
	Stack,
	TextField,
} from "@mui/material";
import type React from "react";
import { useId, useState } from "react";
import { Link as RouterLink } from "react-router";
import {
	type AllowedCardFoldersState,
	useAllowedCardFolders,
} from "../../../hooks/useAllowedCardFolders";
import { connectionsTabPath } from "../../../models/Settings/settingsAreas";
import CouldNotLoad from "../CouldNotLoad/CouldNotLoad";
import {
	type FolderInAllowedOne,
	putTogether,
	takeApart,
} from "./allowedFolderPath";

interface AllowedFolderFieldsProps {
	/** The full path of the connected folder; empty until one is chosen. */
	path: string;
	onPathChange: (path: string) => void;
}

const foldersIn = (list: AllowedCardFoldersState): string[] =>
	list.status === "ready" ? list.folders : [];

/** What is wrong with the choice, which nobody can know before the list is there. */
const noteOn = (
	list: AllowedCardFoldersState,
	path: string,
	shown: FolderInAllowedOne | null,
): string | undefined => {
	if (list.status !== "ready" || shown !== null) return undefined;
	if (path !== "") return "This folder is no longer allowed.";
	return list.folders.length === 0 ? "No folder is allowed yet." : undefined;
};

/** The allowed folder a connection reads from, and the path inside it. */
const AllowedFolderFields: React.FC<AllowedFolderFieldsProps> = ({
	path,
	onPathChange,
}) => {
	const labelId = useId();
	const { list } = useAllowedCardFolders();
	const [entered, setEntered] = useState<FolderInAllowedOne | null>(null);

	const folders = foldersIn(list);
	// What the person chose stays, also when the typed path passes another allowed folder. It counts only as long as it makes
	// the path of the form, so a form that is filled anew shows its own folder.
	const isStillMeant =
		entered !== null &&
		folders.includes(entered.allowedFolder) &&
		putTogether(entered) === path;
	const shown = isStillMeant ? entered : takeApart(path, folders);
	const note = noteOn(list, path, shown);

	const enter = (changed: FolderInAllowedOne) => {
		setEntered(changed);
		onPathChange(putTogether(changed));
	};

	return (
		<Stack spacing={2}>
			<Box sx={{ display: "flex", alignItems: "center", gap: 2 }}>
				<FormControl
					fullWidth
					disabled={folders.length === 0}
					error={shown === null && note !== undefined && path !== ""}
				>
					<InputLabel id={labelId}>Allowed folder</InputLabel>
					<Select
						labelId={labelId}
						label="Allowed folder"
						value={shown?.allowedFolder ?? path}
						onChange={({ target }) =>
							enter({
								allowedFolder: target.value,
								inside: shown?.inside ?? "",
							})
						}
						endAdornment={
							list.status === "loading" ? (
								<CircularProgress
									size={20}
									sx={{ mr: 3 }}
									aria-label="Loading the allowed folders"
								/>
							) : undefined
						}
					>
						{shown === null && path !== "" && (
							<MenuItem value={path} disabled>
								{path}
							</MenuItem>
						)}
						{folders.map((folder) => (
							<MenuItem key={folder} value={folder}>
								{folder}
							</MenuItem>
						))}
					</Select>
					{note !== undefined && <FormHelperText>{note}</FormHelperText>}
				</FormControl>
				<Link
					component={RouterLink}
					to={connectionsTabPath()}
					sx={{ whiteSpace: "nowrap" }}
				>
					Manage allowed folders
				</Link>
			</Box>
			{list.status === "failed" && (
				<CouldNotLoad
					message="Could not load the allowed folders."
					buttonText="Retry"
					onTryAgain={list.askAgain}
				/>
			)}
			<TextField
				label="Folder inside it (optional)"
				fullWidth
				disabled={shown === null}
				value={shown?.inside ?? ""}
				onChange={({ target }) =>
					shown !== null && enter({ ...shown, inside: target.value })
				}
			/>
		</Stack>
	);
};

export default AllowedFolderFields;
