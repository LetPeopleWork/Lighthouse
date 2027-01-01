/** A full path as the form shows it: the allowed folder that holds it, and the rest of the path inside that folder. */
export interface FolderInAllowedOne {
	allowedFolder: string;
	inside: string;
}

/** Null when no allowed folder holds the path. */
export const takeApart = (
	path: string,
	allowedFolders: readonly string[],
): FolderInAllowedOne | null => {
	throw new Error(
		`${path} is not compared with ${allowedFolders.length} allowed folders yet.`,
	);
};

export const putTogether = ({
	allowedFolder,
	inside,
}: FolderInAllowedOne): string => {
	throw new Error(`${inside} is not added to ${allowedFolder} yet.`);
};
