import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";

const ALLOWED_CARD_FOLDERS_KEY = ["allowedCardFolders"] as const;

/** The folders Lighthouse may read, as far as they can truthfully be told. */
export type AllowedCardFoldersState =
	| { status: "loading" }
	| { status: "failed"; askAgain: () => void }
	| { status: "ready"; folders: string[] };

interface AllowedCardFolders {
	list: AllowedCardFoldersState;
	/** Fails with the server's sentence when the folder is refused. */
	add: (folder: string) => Promise<void>;
	remove: (folder: string) => Promise<void>;
}

const useTheList = (): AllowedCardFoldersState => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const { data, isError, isFetching, refetch } = useQuery({
		queryKey: ALLOWED_CARD_FOLDERS_KEY,
		queryFn: () => connectionsApi.getAllowedCardFolders(),
		// Someone else may have changed the list since the last visit, so every visit asks again.
		staleTime: 0,
		refetchOnWindowFocus: false,
	});
	// An answer from an earlier visit may be out of date, so it is not shown while the list is asked again.
	if (isFetching) {
		return { status: "loading" };
	}
	if (isError) {
		return {
			status: "failed",
			askAgain: () => {
				refetch().catch(() => undefined);
			},
		};
	}
	return data === undefined
		? { status: "loading" }
		: { status: "ready", folders: data };
};

export const useAllowedCardFolders = (): AllowedCardFolders => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();

	const show = useCallback(
		async (folders: string[]) => {
			// A question still on its way would bring back the list from before the change.
			await queryClient.cancelQueries({ queryKey: ALLOWED_CARD_FOLDERS_KEY });
			queryClient.setQueryData(ALLOWED_CARD_FOLDERS_KEY, folders);
		},
		[queryClient],
	);

	return {
		list: useTheList(),
		add: async (folder) =>
			show(await connectionsApi.addAllowedCardFolder(folder)),
		remove: async (folder) =>
			show(await connectionsApi.removeAllowedCardFolder(folder)),
	};
};
