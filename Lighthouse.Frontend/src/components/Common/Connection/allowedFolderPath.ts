/** A full path as the form shows it: the allowed folder that holds it, and the rest of the path inside that folder. */
export interface FolderInAllowedOne {
	allowedFolder: string;
	inside: string;
}

/** Whether a field of a connection is a folder on the server, which is chosen from the allowed ones. */
export const isFolderField = (optionKey: string): boolean =>
	optionKey === "Folder";

/** A drive letter, or the two backslashes of a network folder. */
const isOnWindows = (path: string): boolean => /^(?:[a-z]:|\\)/i.test(path);

/** The folder with the separator that everything inside it starts with. */
const startOfPathsIn = (folder: string): string => {
	// biome-ignore lint/plugin/use-string-raw-for-backslashes: a raw template cannot end in a backslash, and this is nothing but one
	const separator = isOnWindows(folder) ? "\\" : "/";
	return folder.endsWith(separator) ? folder : `${folder}${separator}`;
};

const isTheSame = (one: string, other: string): boolean =>
	isOnWindows(one) ? one.toLowerCase() === other.toLowerCase() : one === other;

const holds = (folder: string, path: string): boolean => {
	const start = startOfPathsIn(folder);
	return (
		isTheSame(folder, path) || isTheSame(start, path.slice(0, start.length))
	);
};

/** Null when no allowed folder holds the path. Of several, the longest one is taken. */
export const takeApart = (
	path: string,
	allowedFolders: readonly string[],
): FolderInAllowedOne | null => {
	const [allowedFolder] = allowedFolders
		.filter((folder) => holds(folder, path))
		.sort((one, other) => other.length - one.length);
	return allowedFolder === undefined
		? null
		: {
				allowedFolder,
				inside: path.slice(startOfPathsIn(allowedFolder).length),
			};
};

export const putTogether = ({
	allowedFolder,
	inside,
}: FolderInAllowedOne): string =>
	inside === "" ? allowedFolder : `${startOfPathsIn(allowedFolder)}${inside}`;
