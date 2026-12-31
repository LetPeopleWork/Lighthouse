import { expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { readBoard, readBoards } from "./boardsQuery";

vi.mock("../../../services/Api/askGraphQl");

const failureOf = (read: Promise<unknown>) =>
	read.then(
		() => "it was answered",
		(error: unknown) => error,
	);

it("fails without a sentence of its own when the connection was deleted meanwhile", async () => {
	vi.mocked(askGraphQl).mockResolvedValue({ connection: null });

	const failures = [
		await failureOf(readBoards(7)),
		await failureOf(readBoard(7, "b-1")),
	];

	expect(failures).toEqual([new ApiError(400, ""), new ApiError(400, "")]);
});

it("hands on the field and the technical details the tracker's refusal names", async () => {
	const refusal = {
		code: "board_table_refused",
		message: "The table was refused.",
		technicalDetails: "403 from vtb_board",
		field: "username",
	};
	vi.mocked(askGraphQl).mockResolvedValue({
		connection: { boards: { boards: null, refusal } },
	});

	expect(await failureOf(readBoards(7))).toMatchObject({
		problemCode: "board_table_refused",
		technicalDetails: "403 from vtb_board",
		fieldName: "username",
	});
});
