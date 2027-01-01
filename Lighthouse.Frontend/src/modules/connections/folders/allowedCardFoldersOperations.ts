export const readAllowedCardFolders = (): Promise<string[]> => {
	return Promise.reject(new Error("The allowed folders are not read yet."));
};

/** Answers the list afterwards. Fails with the server's sentence when the folder is refused. */
export const addAllowedCardFolder = (folder: string): Promise<string[]> => {
	return Promise.reject(new Error(`${folder} is not added yet.`));
};

/** Answers the list afterwards. */
export const removeAllowedCardFolder = (folder: string): Promise<string[]> => {
	return Promise.reject(new Error(`${folder} is not removed yet.`));
};
