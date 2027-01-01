import { graphql } from "../../../generated";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";

const allowedCardFoldersQuery = graphql(`
	query AllowedCardFolders {
		allowedCardFolders
	}
`);

const addAllowedCardFolderMutation = graphql(`
	mutation AddAllowedCardFolder($folder: String!) {
		addAllowedCardFolder(folder: $folder) {
			folders
			refusal {
				message
			}
		}
	}
`);

const removeAllowedCardFolderMutation = graphql(`
	mutation RemoveAllowedCardFolder($folder: String!) {
		removeAllowedCardFolder(folder: $folder) {
			folders
			refusal {
				message
			}
		}
	}
`);

const CONFLICT = 409;

interface ChangedList {
	folders: string[];
	refusal?: { message: string } | null;
}

const foldersAfter = ({ folders, refusal }: ChangedList): string[] => {
	if (refusal) {
		throw new ApiError(CONFLICT, refusal.message);
	}
	return folders;
};

export const readAllowedCardFolders = async (): Promise<string[]> =>
	(await askGraphQl(allowedCardFoldersQuery, {})).allowedCardFolders;

/** Answers the list afterwards. Fails with the server's sentence when the folder is refused. */
export const addAllowedCardFolder = async (folder: string): Promise<string[]> =>
	foldersAfter(
		(await askGraphQl(addAllowedCardFolderMutation, { folder }))
			.addAllowedCardFolder,
	);

/** Answers the list afterwards. */
export const removeAllowedCardFolder = async (
	folder: string,
): Promise<string[]> =>
	foldersAfter(
		(await askGraphQl(removeAllowedCardFolderMutation, { folder }))
			.removeAllowedCardFolder,
	);
