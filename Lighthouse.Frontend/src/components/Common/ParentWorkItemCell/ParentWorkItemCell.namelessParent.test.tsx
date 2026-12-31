import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";
import ParentWorkItemCell from "./ParentWorkItemCell";

it("links a known parent without a name to the parent's own address", () => {
	const parent = {
		referenceId: "MOSS-3",
		name: "",
		url: "https://elsewhere.example.com/moss-garden",
	};

	render(
		<ParentWorkItemCell
			parentReference="MOSS-3"
			parentMap={new Map([["MOSS-3", parent]])}
			item={{
				referenceId: "NEON-12",
				url: "https://tracker.example.com/browse/NEON-12",
			}}
		/>,
	);

	expect(screen.getByText("MOSS-3").closest("a")).toHaveAttribute(
		"href",
		"https://elsewhere.example.com/moss-garden",
	);
});
