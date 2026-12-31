import { graphql } from "../../../generated";
import type { IBoard } from "../../../models/Boards/Board";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";

const boardsQuery = graphql(`
	query Boards($id: Int!) {
		connection(id: $id) {
			boards {
				boards {
					id
					name
				}
				refusal {
					code
					message
					technicalDetails
					field
				}
			}
		}
	}
`);

const boardQuery = graphql(`
	query Board($id: Int!, $board: String!) {
		connection(id: $id) {
			board(id: $board) {
				board {
					dataRetrievalValue
					workItemTypes
					toDoStates
					doingStates
					doneStates
				}
				refusal {
					code
					message
					technicalDetails
					field
				}
			}
		}
	}
`);

const REFUSED = 400;

interface BoardRefusal {
	code: string;
	message: string;
	technicalDetails: string | null;
	field: string | null;
}

const refused = (refusal: BoardRefusal | null | undefined): ApiError =>
	new ApiError(
		REFUSED,
		refusal?.message ?? "",
		refusal?.technicalDetails ?? undefined,
		refusal?.field ?? undefined,
		refusal?.code,
	);

export const readBoards = async (connectionId: number): Promise<IBoard[]> => {
	const { connection } = await askGraphQl(boardsQuery, { id: connectionId });
	const answer = connection?.boards;
	if (!answer?.boards) {
		throw refused(answer?.refusal);
	}
	return answer.boards;
};

export const readBoard = async (
	connectionId: number,
	boardId: string,
): Promise<IBoardInformation> => {
	const { connection } = await askGraphQl(boardQuery, {
		id: connectionId,
		board: boardId,
	});
	const answer = connection?.board;
	if (!answer?.board) {
		throw refused(answer?.refusal);
	}
	return answer.board;
};
