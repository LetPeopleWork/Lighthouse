import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
} from "../../../tests/MockApiServiceProvider";
import { CannotForecastTooltip } from "./CannotForecastTooltip";

const level = (
	id: number,
	ordinal: number,
	itemSingular: string,
	itemPlural: string,
) => ({
	level: id,
	ordinal,
	unitSingular: "Unit",
	unitPlural: "Units",
	itemSingular,
	itemPlural,
});

const hoverTheTooltipOf = async (
	reasons: {
		kind: "ItemHasNoChildren" | "ItemHasNoWorkItems";
		level?: number;
	}[],
) => {
	const levelService = {
		...createMockLevelService(),
		getLevels: vi
			.fn()
			.mockResolvedValue([
				level(1, 1, "Task", "Tasks"),
				level(5, 3, "Change", "Changes"),
				level(2, 2, "Epic", "Epics"),
			]),
	};
	render(
		<QueryClientProvider client={new QueryClient()}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ levelService })}
			>
				<TerminologyProvider>
					<CannotForecastTooltip
						outlookReasons={reasons.map((reason) => ({
							...reason,
							count: 2,
							names: [],
						}))}
					>
						<span>no date</span>
					</CannotForecastTooltip>
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
	await userEvent.hover(screen.getByText("no date"));
	return await screen.findByRole("tooltip");
};

describe("CannotForecastTooltip names the items of the level the reason is about", () => {
	it("uses the item words of the level and of the level right below it by place, not by number", async () => {
		const tooltip = await hoverTheTooltipOf([
			{ kind: "ItemHasNoChildren", level: 5 },
		]);

		expect(tooltip).toHaveTextContent("2 Changes have no Epics.");
	});

	it("names the Work Items of an Epic from the level below the Epics", async () => {
		const tooltip = await hoverTheTooltipOf([
			{ kind: "ItemHasNoWorkItems", level: 2 },
		]);

		expect(tooltip).toHaveTextContent("2 Epics have no Tasks.");
	});

	it("puts a space between the sentences of several reasons", async () => {
		const tooltip = await hoverTheTooltipOf([
			{ kind: "ItemHasNoChildren", level: 5 },
			{ kind: "ItemHasNoWorkItems", level: 2 },
		]);

		expect(tooltip).toHaveTextContent(
			"2 Changes have no Epics. 2 Epics have no Tasks.",
		);
	});

	it("puts a space between the sentences of several reasons that name no level", async () => {
		const tooltip = await hoverTheTooltipOf([
			{ kind: "ItemHasNoChildren" },
			{ kind: "ItemHasNoWorkItems" },
		]);

		expect(tooltip).toHaveTextContent(
			"2 Features have no items below them. 2 Features have no Work Items.",
		);
	});
});
