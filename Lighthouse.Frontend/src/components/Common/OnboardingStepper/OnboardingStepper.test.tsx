import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import OnboardingStepper from "./OnboardingStepper";

const mockNavigate = vi.fn();
vi.mock("react-router", async () => {
	const actual = await vi.importActual("react-router");
	return {
		...actual,
		useNavigate: () => mockNavigate,
	};
});

const defaultProps = {
	hasConnections: false,
	hasTeams: false,
	hasPortfolios: false,
	canCreateTeam: true,
	canCreatePortfolio: true,
	licenseCheckStatus: "ready" as const,
	leafUnit: { unitSingular: "Team", unitPlural: "Teams" },
	levelAbove: { unitSingular: "Portfolio", unitPlural: "Portfolios" },
	connectionTerm: "Connection",
};

describe("OnboardingStepper", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		vi.restoreAllMocks();
		localStorage.clear();
	});

	describe("Visibility", () => {
		it("does not render when fully onboarded", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
						hasPortfolios={true}
					/>
				</MemoryRouter>,
			);
			expect(
				screen.queryByTestId("onboarding-stepper"),
			).not.toBeInTheDocument();
		});

		it("renders when no connections exist", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		});

		it("renders when connections exist but no teams", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} hasConnections={true} />
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		});

		it("renders when connections and teams exist but no portfolios", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		});

		it("shows Get Started header when onboarding is incomplete", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);
			expect(screen.getByText("Get Started")).toBeInTheDocument();
		});
	});

	describe("CTA label", () => {
		it("shows Connect Connection when no connections exist", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
				"Connect Connection",
			);
		});

		it("shows Add Team CTA when connections exist but no teams", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} hasConnections={true} />
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
				"Add Team",
			);
		});

		it("shows Add Portfolio CTA when connections and teams exist but no portfolios", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
				"Add Portfolio",
			);
		});

		it("uses custom teamTerm in CTA label", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						leafUnit={{ unitSingular: "Squad", unitPlural: "Squads" }}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
				"Add Squad",
			);
		});

		it("uses custom portfolioTerm in CTA label", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
						levelAbove={{ unitSingular: "Program", unitPlural: "Programs" }}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
				"Add Program",
			);
		});
	});

	describe("CTA disabled state", () => {
		it("Add Connection CTA is always enabled", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).not.toBeDisabled();
		});

		it("Add Team CTA is disabled when canCreateTeam is false", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						canCreateTeam={false}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toBeDisabled();
		});

		it("Add Portfolio CTA is disabled when canCreatePortfolio is false", () => {
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
						canCreatePortfolio={false}
					/>
				</MemoryRouter>,
			);
			expect(screen.getByTestId("onboarding-cta")).toBeDisabled();
		});
	});

	describe("Navigation", () => {
		it("navigates to the new connection page under System when the Connect CTA is clicked", async () => {
			const user = userEvent.setup();
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);
			await user.click(screen.getByTestId("onboarding-cta"));
			expect(mockNavigate).toHaveBeenCalledWith(
				"/settings/system/connections/new",
			);
		});

		it("navigates to /teams/new when Add Team CTA is clicked", async () => {
			const user = userEvent.setup();
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} hasConnections={true} />
				</MemoryRouter>,
			);
			await user.click(screen.getByTestId("onboarding-cta"));
			expect(mockNavigate).toHaveBeenCalledWith("/levels/1/units/new");
		});

		it("navigates to /portfolios/new when Add Portfolio CTA is clicked", async () => {
			const user = userEvent.setup();
			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
					/>
				</MemoryRouter>,
			);
			await user.click(screen.getByTestId("onboarding-cta"));
			expect(mockNavigate).toHaveBeenCalledWith("/levels/2/units/new");
		});
	});

	describe("Dismissal", () => {
		const renderStepper = () =>
			render(
				<MemoryRouter>
					<OnboardingStepper {...defaultProps} />
				</MemoryRouter>,
			);

		it("offers a named control to hide it", () => {
			renderStepper();

			expect(screen.getByTestId("onboarding-dismiss")).toHaveAccessibleName(
				/don't show it again/i,
			);
		});

		it("removes itself as soon as the control is clicked", async () => {
			const user = userEvent.setup();
			renderStepper();

			await user.click(screen.getByTestId("onboarding-dismiss"));

			expect(
				screen.queryByTestId("onboarding-stepper"),
			).not.toBeInTheDocument();
		});

		it("remembers the dismissal for the next visit", async () => {
			const user = userEvent.setup();
			renderStepper();

			await user.click(screen.getByTestId("onboarding-dismiss"));

			expect(localStorage.getItem("lighthouse-hide-onboarding-stepper")).toBe(
				"true",
			);
		});

		it("never mounts when it was already dismissed", () => {
			localStorage.setItem("lighthouse-hide-onboarding-stepper", "true");

			renderStepper();

			expect(
				screen.queryByTestId("onboarding-stepper"),
			).not.toBeInTheDocument();
		});

		it("renders when the stored value is anything other than true", () => {
			localStorage.setItem("lighthouse-hide-onboarding-stepper", "yes");

			renderStepper();

			expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		});

		// The stored flag says "dismissed" and the read throws anyway: without the catch the panel
		// would stay hidden, so the two outcomes differ and the test cannot pass vacuously.
		it("renders when storage cannot be read at all", () => {
			localStorage.setItem("lighthouse-hide-onboarding-stepper", "true");
			const read = vi
				.spyOn(window.localStorage, "getItem")
				.mockImplementation(() => {
					throw new Error("storage disabled");
				});

			renderStepper();
			read.mockRestore();

			expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		});

		it("still hides itself when the dismissal cannot be stored", async () => {
			const write = vi
				.spyOn(window.localStorage, "setItem")
				.mockImplementation(() => {
					throw new Error("quota exceeded");
				});
			const user = userEvent.setup();
			renderStepper();

			await user.click(screen.getByTestId("onboarding-dismiss"));
			write.mockRestore();

			expect(
				screen.queryByTestId("onboarding-stepper"),
			).not.toBeInTheDocument();
			expect(
				localStorage.getItem("lighthouse-hide-onboarding-stepper"),
			).toBeNull();
		});

		it("stays hidden when fully onboarded regardless of the stored value", () => {
			localStorage.setItem("lighthouse-hide-onboarding-stepper", "false");

			render(
				<MemoryRouter>
					<OnboardingStepper
						{...defaultProps}
						hasConnections={true}
						hasTeams={true}
						hasPortfolios={true}
					/>
				</MemoryRouter>,
			);

			expect(
				screen.queryByTestId("onboarding-stepper"),
			).not.toBeInTheDocument();
		});
	});
});

/**
 * With the Teams only there is no Portfolio to add, so the stepper names no such step and is done once a Team
 * exists. Until the levels are known to be one, as while they load or could not be read, the step stays.
 */
describe("OnboardingStepper with the Teams only", () => {
	beforeEach(() => {
		localStorage.clear();
	});

	it("names no Add Portfolio step when the organisation has one level", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					hasPortfolioLevel={false}
				/>
			</MemoryRouter>,
		);

		expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		expect(screen.queryAllByText("Add Portfolio")).toHaveLength(0);
	});

	it("is done once a Team exists when the organisation has one level", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					hasTeams={true}
					hasPortfolioLevel={false}
				/>
			</MemoryRouter>,
		);

		expect(screen.queryByTestId("onboarding-stepper")).not.toBeInTheDocument();
	});

	it("keeps asking for a Portfolio while the levels are not known to be one", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					hasTeams={true}
					hasPortfolioLevel={true}
				/>
			</MemoryRouter>,
		);

		expect(screen.getByTestId("onboarding-cta")).toHaveTextContent(
			"Add Portfolio",
		);
	});

	it("is done once the levels, on their way at first, turn out to be one", () => {
		const props = { ...defaultProps, hasConnections: true, hasTeams: true };
		const { rerender } = render(
			<MemoryRouter>
				<OnboardingStepper {...props} hasPortfolioLevel={true} />
			</MemoryRouter>,
		);

		rerender(
			<MemoryRouter>
				<OnboardingStepper {...props} hasPortfolioLevel={false} />
			</MemoryRouter>,
		);

		expect(screen.queryByTestId("onboarding-stepper")).not.toBeInTheDocument();
	});
});

describe("OnboardingStepper when removing the level above fails", () => {
	beforeEach(() => {
		localStorage.clear();
	});

	const level = (ordinal: 1 | 2, name: string) => ({
		level: ordinal,
		ordinal,
		unitSingular: name,
		unitPlural: `${name}s`,
		itemSingular: "Item",
		itemPlural: "Items",
		unitCount: 0,
	});

	it("says the choice could not be saved, and offers it again", async () => {
		const user = userEvent.setup();
		const onTeamsOnly = vi.fn().mockRejectedValue(new Error("offline"));
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					levels={[level(1, "Team"), level(2, "Portfolio")]}
					isSystemAdmin={true}
					onTeamsOnly={onTeamsOnly}
				/>
			</MemoryRouter>,
		);

		await user.click(screen.getByRole("button", { name: /^Teams only/ }));

		expect(await screen.findByText("Could not save. Try again.")).toBeVisible();
		expect(screen.getByRole("button", { name: /^Teams only/ })).toBeEnabled();
	});
});

describe("OnboardingStepper first-run choices without a System Admin or a level list", () => {
	beforeEach(() => {
		localStorage.clear();
	});

	const level = (ordinal: 1 | 2, name: string) => ({
		level: ordinal,
		ordinal,
		unitSingular: name,
		unitPlural: `${name}s`,
		itemSingular: "Item",
		itemPlural: "Items",
		unitCount: 0,
	});
	const twoLevels = [level(1, "Team"), level(2, "Portfolio")];

	it("offers neither the Teams only question nor the rename link when the caller says nothing about the role", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					levels={twoLevels}
					onTeamsOnly={vi.fn()}
				/>
			</MemoryRouter>,
		);

		expect(screen.queryByRole("button", { name: /^Teams only/ })).toBeNull();
		expect(screen.queryByText("Rename in Organization")).toBeNull();
	});

	it("offers the rename link to a System Admin only with Premium, which is off unless said", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					levels={twoLevels}
					isSystemAdmin={true}
				/>
			</MemoryRouter>,
		);

		expect(screen.queryByText("Rename in Organization")).toBeNull();
	});

	it("writes no sentence when the organization has no levels yet", () => {
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					levels={[]}
				/>
			</MemoryRouter>,
		);

		expect(screen.getByTestId("onboarding-stepper")).toBeInTheDocument();
		expect(screen.queryByText(/work on/)).toBeNull();
	});

	it("drops the question and keeps both levels when the System Admin keeps them", async () => {
		const user = userEvent.setup();
		const onTeamsOnly = vi.fn();
		render(
			<MemoryRouter>
				<OnboardingStepper
					{...defaultProps}
					hasConnections={true}
					levels={twoLevels}
					isSystemAdmin={true}
					onTeamsOnly={onTeamsOnly}
				/>
			</MemoryRouter>,
		);

		await user.click(
			screen.getByRole("button", { name: "Yes, Teams and Portfolios" }),
		);

		expect(screen.queryByRole("button", { name: /^Teams only/ })).toBeNull();
		expect(onTeamsOnly).not.toHaveBeenCalled();
	});
});
