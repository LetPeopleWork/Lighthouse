import { useCallback, useContext, useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { ListedConnection } from "../../../modules/connections";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";

/** The connection the open dialog asks about, with why its last delete failed. */
interface OpenQuestion {
	readonly connection: ListedConnection;
	readonly failure?: string;
}

const failedWith = (error: unknown, code: number): error is ApiError =>
	error instanceof ApiError && error.code === code;

/**
 * Asks before a connection is deleted. The dialog can be cancelled while the server works, so an answer counts only
 * for the connection it is about, never for whichever dialog is open when it arrives.
 */
export const useConnectionDeletion = (onListOutdated: () => void) => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const { getTerm } = useTerminology();
	const connectionTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);
	const [question, setQuestion] = useState<OpenQuestion | null>(null);
	const [idsOnTheirWay, setIdsOnTheirWay] = useState<readonly number[]>([]);

	const ask = useCallback(
		(connection: ListedConnection) => setQuestion({ connection }),
		[],
	);
	const cancel = useCallback(() => setQuestion(null), []);

	const answerQuestionAbout = (id: number, answered: OpenQuestion | null) =>
		setQuestion((open) => (open?.connection.id === id ? answered : open));

	const deleteOnServer = async (connection: ListedConnection) => {
		try {
			await connectionsApi.deleteConnection(connection.id);
		} catch (error) {
			// Somebody else deleted it already, so nothing is left to do but to show the list as it is now.
			if (!failedWith(error, 404)) throw error;
		}
	};

	const confirm = async () => {
		if (!question) return;

		const { connection } = question;
		setIdsOnTheirWay((ids) => [...ids, connection.id]);
		try {
			await deleteOnServer(connection);
			answerQuestionAbout(connection.id, null);
			onListOutdated();
		} catch (error) {
			const failure = failedWith(error, 409)
				? error.message
				: `Failed to delete ${connectionTerm}. Please try again.`;
			answerQuestionAbout(connection.id, { connection, failure });
		} finally {
			setIdsOnTheirWay((ids) => ids.filter((id) => id !== connection.id));
		}
	};

	return {
		question,
		isDeleting:
			question !== null && idsOnTheirWay.includes(question.connection.id),
		ask,
		cancel,
		confirm,
	};
};
