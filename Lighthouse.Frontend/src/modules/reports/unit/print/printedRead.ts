import { isAFreshAnswer } from "./printPageState";

/** One read the PDF is made from: the answer in hand, when it arrived, whether the last ask failed, and a way to ask again. */
interface PrintedRead<T> {
	readonly data: T | undefined;
	readonly dataUpdatedAt: number;
	readonly isError: boolean;
	readonly refetch: () => Promise<unknown>;
}

/** When the answer in hand arrived, or null when there is none. */
export const fetchedAtOf = ({
	data,
	dataUpdatedAt,
}: Pick<PrintedRead<unknown>, "data" | "dataUpdatedAt">): number | null =>
	data === undefined ? null : dataUpdatedAt;

/** The answer in hand, unless it is from before the page opened; an older one is never handed on, so it is never drawn. */
export const freshAnswerOf = <T>(
	read: Pick<PrintedRead<T>, "data" | "dataUpdatedAt">,
	mountedAt: number,
): T | undefined =>
	isAFreshAnswer(fetchedAtOf(read), mountedAt) ? read.data : undefined;

/** Reads again; a read that fails once more shows on the page through the read itself, not the returned promise. */
export const askAgain = ({
	refetch,
}: Pick<PrintedRead<unknown>, "refetch">): void => {
	refetch().catch(() => undefined);
};

/** What Retry does for a read: asks again when it failed or gave no fresh answer, and leaves an answer that is in alone. */
export const askAgainIfMissing = (
	read: PrintedRead<unknown>,
	mountedAt: number,
): void => {
	if (read.isError || freshAnswerOf(read, mountedAt) === undefined)
		askAgain(read);
};
