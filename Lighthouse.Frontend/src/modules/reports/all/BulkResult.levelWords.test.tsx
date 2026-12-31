import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import BulkResult from "./BulkResult";

describe("the result of a bulk creation on an unread higher level", () => {
	it("calls a unit nobody names a unit in its refusal sentence", () => {
		renderWithQueryClient(
			<ApiServiceContext.Provider value={createMockApiServiceContext({})}>
				<BulkResult
					count={1}
					minimumLengthDays={14}
					run={{
						status: "success",
						outcomes: [
							{
								ownerLevel: 3,
								ownerId: 7,
								status: "notCreated",
								code: "owner-not-found",
							},
						],
					}}
					pickedNames={new Map()}
					onDone={vi.fn()}
				/>
			</ApiServiceContext.Provider>,
		);

		expect(
			screen.getByText("Not created: this Unit no longer exists."),
		).toBeInTheDocument();
	});
});
