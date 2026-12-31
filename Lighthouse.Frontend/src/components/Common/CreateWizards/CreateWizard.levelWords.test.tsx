import { createTheme, ThemeProvider } from "@mui/material";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { DataRetrievalWizardProps } from "../../../models/DataRetrievalWizard/DataRetrievalWizard";
import type { ILevel } from "../../../models/Levels/Level";
import {
	TEAM_LEVEL,
	type UpperUnitLevel,
} from "../../../models/Mapping/UnitLevel";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { getWizardsForSystem } from "../../DataRetrievalWizards";
import CreateLeafUnitWizard from "./CreateLeafUnitWizard";
import CreateUpperUnitWizard from "./CreateUpperUnitWizard";

/** The license check answers that the free limit is reached, so the last step says why Create is off. */
const freeLimits = vi.hoisted(() => ({ portfolios: 1 }));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: false,
		canCreatePortfolio: false,
		canUpdateTeamData: true,
		canUpdatePortfolioData: true,
		licenseStatus: null,
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: freeLimits.portfolios,
	}),
}));

vi.mock("../../DataRetrievalWizards", () => ({
	getWizardsForSystem: vi.fn(),
}));

const LEVEL_THREE = 3 as UpperUnitLevel;

const PickBoard: React.FC<DataRetrievalWizardProps> = ({ onComplete }) => (
	<button
		type="button"
		onClick={() =>
			onComplete({
				dataRetrievalValue: "project = NW",
				workItemTypes: ["Story"],
				toDoStates: ["New"],
				doingStates: ["Active"],
				doneStates: ["Closed"],
			})
		}
	>
		Finish picking
	</button>
);

const tooltipsOpenAtOnce = createTheme({
	components: {
		MuiTooltip: {
			defaultProps: {
				enterDelay: 0,
				enterNextDelay: 0,
				leaveDelay: 0,
				slotProps: { transition: { timeout: 0 } },
			},
		},
	},
});

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 0,
});

const seededLevels = [
	aLevel(1, "Team", "Teams"),
	aLevel(2, "Portfolio", "Portfolios"),
];

/** The levels as the organization named them, answered only when the test lets them arrive. */
const levelsArrivingLater = () => {
	let arrive: (levels: ILevel[]) => void = () => {};
	const answer = new Promise<ILevel[]>((resolve) => {
		arrive = resolve;
	});
	return { answer, arrive };
};

const aMappingListing = (level: number) => ({
	getMapping: vi.fn((connectionId: number) =>
		Promise.resolve({
			connectionId,
			usesItemTypes: true,
			version: "v1",
			levels: [
				{
					level,
					unitCount: 0,
					types: [{ name: "Story", onBothLevels: false }],
				},
			],
		}),
	),
});

type Kind = "leaf" | "upper";

/** A person opens the create wizard of the Teams level or of level 3, with the levels answering the way the test says. */
const whenThePersonOpensTheWizard = (kind: Kind, levels: Promise<ILevel[]>) => {
	vi.mocked(getWizardsForSystem).mockReturnValue([
		{
			id: "test.board",
			name: "Pick board",
			noun: "Board",
			applicableSystemTypes: ["Jira"],
			applicableSettingsContexts: [kind === "leaf" ? "team" : "portfolio"],
			component: PickBoard,
		},
	]);
	const connection = new WorkTrackingSystemConnection({
		id: 1,
		name: "Northwind Jira",
		workTrackingSystem: "Jira",
		options: [],
	});
	const otherConnection = new WorkTrackingSystemConnection({
		id: 2,
		name: "Contoso Jira",
		workTrackingSystem: "Jira",
		options: [],
	});
	const getConnections = vi
		.fn()
		.mockResolvedValue([connection, otherConnection]);

	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<ThemeProvider theme={tooltipsOpenAtOnce}>
				<MemoryRouter>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							levelService: { getLevels: vi.fn().mockReturnValue(levels) },
							connectionMappingService: aMappingListing(
								kind === "leaf" ? TEAM_LEVEL : LEVEL_THREE,
							),
						})}
					>
						<TerminologyProvider>
							{kind === "leaf" ? (
								<CreateLeafUnitWizard
									getConnections={getConnections}
									validateUnitSettings={vi.fn().mockResolvedValue(true)}
									saveUnitSettings={vi.fn().mockResolvedValue(undefined)}
									onCancel={vi.fn()}
								/>
							) : (
								<CreateUpperUnitWizard
									level={LEVEL_THREE}
									getConnections={getConnections}
									validateUnitSettings={vi.fn().mockResolvedValue(true)}
									saveUnitSettings={vi.fn().mockResolvedValue(undefined)}
									onCancel={vi.fn()}
								/>
							)}
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>,
	);
};

const thenTheConnectionStepNames = async (unit: string) =>
	expect(
		await screen.findByText(`Select the connection to use for this ${unit}:`),
	).toBeInTheDocument();

const thenTheDataStepNames = async (unit: string) =>
	expect(
		await screen.findByText(
			new RegExp(`Use a wizard to quickly load your ${unit} data`),
		),
	).toBeInTheDocument();

const thenTheNameStepOffers = async (label: string, name: string) => {
	expect(await screen.findByLabelText(label)).toHaveValue(name);
};

const andThePersonMovesToTheDataStep = async () => {
	await userEvent
		.setup()
		.click(await screen.findByRole("button", { name: "Northwind Jira" }));
};

const andThePersonLoadsTheBoardAndReachesTheNameStep = async () => {
	const user = userEvent.setup();
	await user.click(await screen.findByRole("button", { name: "Pick board" }));
	await user.click(
		await screen.findByRole("button", { name: "Finish picking" }),
	);
};

const thenTheFreeLimitSentenceSays = async (sentence: string) => {
	const user = userEvent.setup();
	const create = await screen.findByRole("button", { name: "Create" });
	await user.hover(create.parentElement ?? create);
	expect(await screen.findByRole("tooltip")).toHaveTextContent(sentence);
};

describe("The create wizard names a unit with the word of its level", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		freeLimits.portfolios = 1;
	});

	it("shows a level named Strategy as a strategy in every sentence and field", async () => {
		whenThePersonOpensTheWizard(
			"upper",
			Promise.resolve([...seededLevels, aLevel(3, "Strategy", "Strategies")]),
		);

		await thenTheConnectionStepNames("strategy");
		await andThePersonMovesToTheDataStep();
		await thenTheDataStepNames("strategy");
		await andThePersonLoadsTheBoardAndReachesTheNameStep();
		await thenTheNameStepOffers("Strategy Name", "New Strategy");
		await thenTheFreeLimitSentenceSays(
			"Free users can only create up to 1 strategy",
		);
	});

	it("words the free limit of level three in the plural when it allows several", async () => {
		freeLimits.portfolios = 3;
		whenThePersonOpensTheWizard(
			"upper",
			Promise.resolve([...seededLevels, aLevel(3, "Strategy", "Strategies")]),
		);

		await andThePersonMovesToTheDataStep();
		await andThePersonLoadsTheBoardAndReachesTheNameStep();
		await thenTheFreeLimitSentenceSays(
			"Free users can only create up to 3 strategies",
		);
	});

	it("shows the Teams level renamed Squad as a squad in every sentence and field", async () => {
		whenThePersonOpensTheWizard(
			"leaf",
			Promise.resolve([aLevel(1, "Squad", "Squads"), seededLevels[1]]),
		);

		await thenTheConnectionStepNames("squad");
		await andThePersonMovesToTheDataStep();
		await thenTheDataStepNames("squad");
		await andThePersonLoadsTheBoardAndReachesTheNameStep();
		await thenTheNameStepOffers("Squad Name", "New Squad");
		await thenTheFreeLimitSentenceSays(
			"Free users can only create up to 3 squads",
		);
	});

	it("keeps the Team words until the levels arrive and then renames an untouched name", async () => {
		const levels = levelsArrivingLater();
		whenThePersonOpensTheWizard("leaf", levels.answer);
		await andThePersonMovesToTheDataStep();
		await andThePersonLoadsTheBoardAndReachesTheNameStep();
		await thenTheNameStepOffers("Team Name", "New Team");

		levels.arrive([aLevel(1, "Squad", "Squads"), seededLevels[1]]);

		await waitFor(() =>
			expect(screen.getByLabelText("Squad Name")).toHaveValue("New Squad"),
		);
	});

	it("keeps the name the person typed when the levels arrive afterwards", async () => {
		const levels = levelsArrivingLater();
		whenThePersonOpensTheWizard("leaf", levels.answer);
		await andThePersonMovesToTheDataStep();
		await andThePersonLoadsTheBoardAndReachesTheNameStep();
		const nameField = await screen.findByLabelText("Team Name");
		const user = userEvent.setup();
		await user.clear(nameField);
		await user.type(nameField, "Growth bets");

		levels.arrive([aLevel(1, "Squad", "Squads"), seededLevels[1]]);

		await waitFor(() =>
			expect(screen.getByLabelText("Squad Name")).toHaveValue("Growth bets"),
		);
	});
});
