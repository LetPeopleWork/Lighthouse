import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { IBoardInformation } from "../../models/Boards/BoardInformation";
import BoardInformationDisplay from "./BoardInformationDisplay";

const theBoard: IBoardInformation = {
	dataRetrievalValue: "project = PROJ AND sprint = 123",
	workItemTypes: ["Story", "Bug"],
	toDoStates: ["Backlog"],
	doingStates: ["In Progress", "In Review"],
	doneStates: ["Closed"],
};

const nothing: IBoardInformation = {
	dataRetrievalValue: "",
	workItemTypes: [],
	toDoStates: [],
	doingStates: [],
	doneStates: [],
};

const show = (boardInformation: IBoardInformation | null, loading = false) =>
	render(
		<BoardInformationDisplay
			noun="Swimlane"
			boardInformation={boardInformation}
			loading={loading}
		/>,
	);

describe("BoardInformationDisplay", () => {
	it("says while it loads what it is loading, in the word it is given", () => {
		show(null, true);

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(
			screen.getByText("Loading Swimlane Information"),
		).toBeInTheDocument();
	});

	it("shows nothing before something is picked", () => {
		const { container } = show(null);

		expect(container).toBeEmptyDOMElement();
	});

	it("shows the query as code, each list under its name, and that it can be changed later", () => {
		show(theBoard);

		expect(screen.getByText("Swimlane Information")).toBeInTheDocument();
		expect(screen.getByText("Query")).toBeInTheDocument();
		expect(screen.getByText("project = PROJ AND sprint = 123").tagName).toBe(
			"CODE",
		);
		expect(screen.getByText("project = PROJ AND sprint = 123")).toBeVisible();
		for (const [name, items] of [
			["Work Item Types", "StoryBug"],
			["To Do States", "Backlog"],
			["Doing States", "In ProgressIn Review"],
			["Done States", "Closed"],
		]) {
			expect(screen.getByText(name).parentElement).toHaveTextContent(
				`${name}${items}`,
			);
		}
		expect(
			screen.getByText(
				/You can adjust this configuration after closing the wizard/,
			),
		).toBeInTheDocument();
	});

	it("shows what was picked under its own word, and no item types, for a tracker without item types", () => {
		render(
			<BoardInformationDisplay
				noun="Swimlane"
				usesItemTypes={false}
				boardInformation={{ ...theBoard, workItemTypes: [] }}
			/>,
		);

		expect(screen.getByText("Swimlane").parentElement).toHaveTextContent(
			"Swimlaneproject = PROJ AND sprint = 123",
		);
		expect(screen.queryByText("Query")).not.toBeInTheDocument();
		expect(screen.queryByText("Work Item Types")).not.toBeInTheDocument();
		expect(screen.getByText("To Do States")).toBeInTheDocument();
	});

	it("says for the query and for every list that nothing is configured", () => {
		show(nothing);

		expect(screen.getAllByText("None Configured")).toHaveLength(5);
	});
});
