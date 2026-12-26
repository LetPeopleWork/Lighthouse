import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";

const barsWereLabelled = vi.hoisted(() => ({ labels: [] as unknown[] }));

vi.mock("@mui/x-charts", async () => {
	const actual = await vi.importActual("@mui/x-charts");
	return {
		...actual,
		BarChart: (props: { dataset?: Record<string, unknown>[] }) => {
			barsWereLabelled.labels = (props.dataset ?? []).map((bar) => bar.label);
			return <div data-testid="mock-bar-chart" />;
		},
	};
});

const termsThisInstanceUses: Record<string, string> = {
	team: "Crew",
	portfolio: "Programme",
};

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => termsThisInstanceUses[key] ?? key,
	}),
}));

import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ISystemInfoService } from "../../../services/Api/SystemInfoService";
import {
	createMockApiServiceContext,
	createMockSystemInfoService,
} from "../../../tests/MockApiServiceProvider";
import RefreshHistorySection from "./RefreshHistorySection";

const aLevel = (
	level: number,
	ordinal: number,
	unitSingular: string,
	itemSingular: string,
): ILevel => ({
	level,
	ordinal,
	unitSingular,
	unitPlural: `${unitSingular}s`,
	itemSingular,
	itemPlural: `${itemSingular}s`,
});

// The numbers do not follow the places, and the words are not in alphabetical order by place, so only
// the place of a level can give the expected order.
const theOrganisationsLevels: ILevel[] = [
	aLevel(1, 1, "Squad", "Ticket"),
	aLevel(3, 3, "Area", "Bet"),
	aLevel(5, 2, "Tribe", "Epic"),
];

let nextId = 1;

const aRefresh = (
	level: number,
	type: RefreshLog["type"],
	entityId: number,
	entityName: string,
	more: Partial<RefreshLog> = {},
) => {
	const row: Omit<RefreshLog, "level"> = {
		id: nextId++,
		type,
		entityId,
		entityName,
		itemCount: 4,
		durationMs: 500,
		executedAt: "2026-10-16T09:00:00Z",
		success: true,
		cancelled: false,
		...more,
	};
	return { ...row, level };
};

const theHistory = () => [
	aRefresh(1, "Team", 1, "Otter"),
	aRefresh(3, "Portfolio", 1, "Banking", {
		recordsPlacedFromLinksNamingMoreThanOneParent: 6,
		latestFullRunFindings: [
			{
				kind: "NamedLinkMatchedNothing",
				setting: "DependencyField",
				named: "depends on",
				seen: [],
			},
		],
		latestFullRunAt: "2026-10-16T09:00:00Z",
	}),
	aRefresh(3, "Forecast", 1, "Banking"),
	aRefresh(5, "Portfolio", 2, "Checkout"),
	aRefresh(1, "Team", 2, "Falcon"),
];

const theNamedEntries = [
	"Squad: Falcon",
	"Squad: Otter",
	"Tribe: Checkout",
	"Area: Banking",
	"Forecast: Banking",
];

const renderRefreshHistory = (getLevels: () => Promise<ILevel[]>) => {
	const systemInfoService: ISystemInfoService = createMockSystemInfoService();
	const getRefreshLogs = vi.fn().mockResolvedValue(theHistory());
	systemInfoService.getRefreshLogs = getRefreshLogs;
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});

	render(
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					systemInfoService,
					levelService: { getLevels },
				})}
			>
				<RefreshHistorySection />
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);

	return { getRefreshLogs };
};

const openTheEntityList = async () => {
	await userEvent.click(await screen.findByRole("combobox"));
	return (await screen.findAllByRole("option")).map(
		(option) => option.textContent,
	);
};

beforeEach(() => {
	nextId = 1;
	barsWereLabelled.labels = [];
});

describe("Refresh History names every unit by the word for its level", () => {
	it("lists the units from the lowest level up, by name within a level, with the forecasts last, and labels the bars alike", async () => {
		renderRefreshHistory(() => Promise.resolve(theOrganisationsLevels));

		await screen.findByTestId("mock-bar-chart");
		expect(barsWereLabelled.labels).toEqual(theNamedEntries);
		expect(await openTheEntityList()).toEqual([
			"All (Aggregate)",
			...theNamedEntries,
		]);
	});

	it("words the figures and sentences of a unit with its level's word for an item", async () => {
		renderRefreshHistory(() => Promise.resolve(theOrganisationsLevels));

		expect(await openTheEntityList()).toContain("Area: Banking");
		await userEvent.click(
			screen.getByRole("option", { name: "Area: Banking" }),
		);

		const caption = await screen.findByText(
			"Max Bets Placed From Links Naming More Than One Parent",
		);
		expect(
			within(caption.parentElement as HTMLElement).getByText("6"),
		).toBeInTheDocument();
		expect(
			screen.getByText(
				'The Dependency Field names "depends on", and no Bet carries that link.',
			),
		).toBeInTheDocument();
	});

	it("keeps the spinner while the level names are on their way, although the history is there", async () => {
		let answerTheLevels: (levels: ILevel[]) => void = () => {};
		const { getRefreshLogs } = renderRefreshHistory(
			() =>
				new Promise<ILevel[]>((resolve) => {
					answerTheLevels = resolve;
				}),
		);

		await waitFor(() => expect(getRefreshLogs).toHaveBeenCalled());
		await act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

		expect(screen.queryByRole("combobox")).not.toBeInTheDocument();
		expect(screen.getByRole("progressbar")).toBeInTheDocument();

		await act(async () => answerTheLevels(theOrganisationsLevels));

		expect(await screen.findByRole("combobox")).toBeInTheDocument();
		expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
	});

	it("uses the Terminology words when only the level names cannot be read", async () => {
		renderRefreshHistory(() => Promise.reject(new Error("away")));

		const entries = await openTheEntityList();

		expect(entries).toHaveLength(theNamedEntries.length + 1);
		expect(entries).toEqual(
			expect.arrayContaining([
				"Crew: Falcon",
				"Crew: Otter",
				"Programme: Checkout",
				"Programme: Banking",
				"Forecast: Banking",
			]),
		);
		expect(screen.queryByRole("alert")).not.toBeInTheDocument();
	});
});
