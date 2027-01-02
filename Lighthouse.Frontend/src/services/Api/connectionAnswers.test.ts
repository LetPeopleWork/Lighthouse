import { expect, it } from "vitest";
import { trackerNamed } from "./connectionAnswers";

it("sends a connection to a card repository under the name the server knows", () => {
	expect(trackerNamed("KanbanAsCode")).toBe("KANBAN_AS_CODE");
});
