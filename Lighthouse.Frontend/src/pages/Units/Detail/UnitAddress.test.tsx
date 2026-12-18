import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import {
	afterEach,
	beforeAll,
	beforeEach,
	describe,
	expect,
	it,
	vi,
} from "vitest";
import App from "../../../App";
import { Feature } from "../../../models/Feature";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { Team } from "../../../models/Team/Team";
import { UsageDataRouteKey } from "../../../models/UsageData/UsageData";
import { ApiError } from "../../../services/Api/ApiError";
import type { IApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { usageDataRouteKeyFor } from "../../../services/UsageData/usageDataRouteKeys";
import {
	createMockApiServiceContext,
	createMockPortfolioService,
	createMockTeamService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";

const unitServices = vi.hoisted(() => ({
	current: undefined as IApiServiceContext | undefined,
}));

vi.mock("../../../hooks/useAuthGuard", () => ({
	useAuthGuard: () => ({
		shell: "authenticated",
		loginUrl: "",
		logout: () => {},
		currentUser: undefined,
	}),
}));

vi.mock("../../../services/Api/ApiServiceContext", async (importOriginal) => {
	const actual =
		await importOriginal<
			typeof import("../../../services/Api/ApiServiceContext")
		>();
	return {
		...actual,
		getApiServices: () => unitServices.current,
	};
});

vi.mock("../../../services/UsageData/usageDataEvents", () => ({
	useUsageDataEventDetector: () => {},
}));

vi.mock("../../../components/App/Header/Header", () => ({
	default: () => null,
}));
vi.mock("../../../components/App/Footer/Footer", () => ({
	default: () => null,
}));
vi.mock("../../../components/SurveyNudge/SurveyNudge", () => ({
	default: () => null,
}));
vi.mock("../../../components/UsageData/UsageDataAsk", () => ({
	UsageDataAsk: () => null,
}));
vi.mock("../../../components/App/PageMoveRefresh/PageMoveRefresh", () => ({
	default: ({ children }: { children: React.ReactNode }) => <>{children}</>,
}));

vi.mock("../../Teams/Edit/EditTeam", () => ({
	default: () => <div>leaf unit create page</div>,
}));
vi.mock("../../Portfolios/Edit/EditUpperUnit", () => ({
	default: () => <div>upper unit create page</div>,
}));
vi.mock("../../Teams/Detail/LeafUnitFeaturesView", () => ({
	default: () => <div>leaf unit features tab</div>,
}));
vi.mock("../../Teams/Detail/TeamForecastView", () => ({
	default: () => <div>leaf unit forecasts tab</div>,
}));
vi.mock("../../Teams/Detail/TeamMetricsView", () => ({
	default: () => <div>leaf unit metrics tab</div>,
}));
vi.mock("../../../components/Common/Team/ModifyTeamSettings", () => ({
	default: () => <div>leaf unit settings form</div>,
}));
vi.mock("../../Portfolios/Detail/UpperUnitForecastView", () => ({
	default: () => <div>upper unit features tab</div>,
}));
vi.mock("../../Portfolios/Detail/PortfolioDeliveryView", () => ({
	default: () => <div>upper unit deliveries tab</div>,
}));
vi.mock("../../Portfolios/Detail/PortfolioMetricsView", () => ({
	default: () => <div>upper unit metrics tab</div>,
}));
vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({
		default: () => <div>upper unit settings form</div>,
	}),
);
vi.mock("../../Common/Reports/ReportView", () => ({
	default: ({
		owner,
		reportId,
	}: {
		owner: { kind: string; id: number };
		reportId: number;
	}) => (
		<div>
			report {reportId} of {owner.kind === "team" ? "leaf" : "upper"} unit{" "}
			{owner.id}
		</div>
	),
}));
vi.mock("../../Common/Reports/ReportsTab", () => ({
	default: ({ owner }: { owner: { kind: string; id: number } }) => (
		<div>
			reports list of {owner.kind === "team" ? "leaf" : "upper"} unit {owner.id}
		</div>
	),
}));

const LEAF_UNIT_NAME = "Payments Squad";
const UPPER_UNIT_NAME = "Release Train";

const leafUnit = (): Team =>
	({
		id: 7,
		name: LEAF_UNIT_NAME,
		involvedProjectIds: [],
		features: [{ id: 1, name: "Checkout", key: "F-1" }],
		workItemTypes: [],
		lastUpdated: new Date("2026-01-31T00:00:00Z"),
		throughputStartDate: new Date("2026-01-01T00:00:00Z"),
		throughputEndDate: new Date("2026-01-31T00:00:00Z"),
		serviceLevelExpectationProbability: 85,
		serviceLevelExpectationRange: 10,
		systemWIPLimit: 0,
		featureWip: 1,
		useFixedDatesForThroughput: false,
		refinementConfigured: false,
	}) as unknown as Team;

const upperUnit = (): Portfolio => {
	const unit = new Portfolio();
	unit.id = 7;
	unit.name = UPPER_UNIT_NAME;
	const feature = new Feature();
	feature.id = 1;
	feature.name = "Checkout";
	unit.features = [feature];
	return unit;
};

const stayLoading = () => new Promise<never>(() => {});

/** What the unit page expects of the unit service: it maps the wire answer to the same models the team and portfolio reads return. */
interface UnitServiceExpectation {
	getUnit(level: number, unit: number): Promise<Team | Portfolio>;
	getUnitSettings(
		level: number,
		unit: number,
	): Promise<{ id: number; name: string }>;
}

const OLD_ROUTE_USED = "the page read the unit through a deprecated route";

/**
 * The unit page reads through the unit service over /api/latest/levels/{level}/units/{unit}: its
 * `getUnit(level, unit)` and `getUnitSettings(level, unit)`. The team and portfolio reads refuse, so a
 * page that still uses them shows no unit at all.
 */
const readUnits = (outcome: {
	leaf: () => Promise<Team>;
	upper: () => Promise<Portfolio>;
}) => {
	const teamService = createMockTeamService();
	teamService.getTeam = vi.fn().mockRejectedValue(new Error(OLD_ROUTE_USED));
	teamService.getTeamSettings = vi
		.fn()
		.mockRejectedValue(new Error(OLD_ROUTE_USED));
	const portfolioService = createMockPortfolioService();
	portfolioService.getPortfolio = vi
		.fn()
		.mockRejectedValue(new Error(OLD_ROUTE_USED));
	portfolioService.getPortfolioSettings = vi
		.fn()
		.mockRejectedValue(new Error(OLD_ROUTE_USED));
	const unitService: UnitServiceExpectation = {
		getUnit: vi.fn((level: number, _unit: number) =>
			level === 1 ? outcome.leaf() : outcome.upper(),
		),
		getUnitSettings: vi.fn((level: number, _unit: number) =>
			Promise.resolve({
				id: 7,
				name: level === 1 ? LEAF_UNIT_NAME : UPPER_UNIT_NAME,
			}),
		),
	};
	const updateSubscriptionService = createMockUpdateSubscriptionService();
	updateSubscriptionService.subscribeToTeamUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromTeamUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.subscribeToFeatureUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromFeatureUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.subscribeToForecastUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromForecastUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.getUpdateStatus = vi.fn().mockResolvedValue(null);
	unitServices.current = {
		...createMockApiServiceContext({
			teamService,
			portfolioService,
			updateSubscriptionService,
		}),
		unitService,
	} as unknown as IApiServiceContext;
};

const theAddress = () => globalThis.location.pathname;

const openAppAt = (address: string) => {
	globalThis.history.pushState({}, "", address);
	render(<App />);
};

describe("UnitAddress", () => {
	// The pages load on first use; reading their modules once keeps that one-time cost out of every test.
	beforeAll(async () => {
		await Promise.all([
			import("../../Teams/Detail/LeafUnitDetail"),
			import("../../Portfolios/Detail/UpperUnitDetail"),
		]);
	}, 30000);

	beforeEach(() => {
		readUnits({
			leaf: () => Promise.resolve(leafUnit()),
			upper: () => Promise.resolve(upperUnit()),
		});
	});

	afterEach(() => {
		cleanup();
		globalThis.history.pushState({}, "", "/");
	});

	it("opens a leaf unit page at its level and number, and keeps that address", async () => {
		openAppAt("/levels/1/units/7/settings");

		expect(await screen.findByText("leaf unit settings form")).toBeVisible();
		expect(screen.getByText(LEAF_UNIT_NAME)).toBeVisible();
		expect(screen.queryByText(UPPER_UNIT_NAME)).not.toBeInTheDocument();
		expect(theAddress()).toBe("/levels/1/units/7/settings");
	});

	it("opens an upper unit page at its level and number, not the leaf unit page", async () => {
		openAppAt("/levels/2/units/7/deliveries");

		expect(await screen.findByText("upper unit deliveries tab")).toBeVisible();
		expect(screen.getByText(UPPER_UNIT_NAME)).toBeVisible();
		expect(screen.queryByText(LEAF_UNIT_NAME)).not.toBeInTheDocument();
		expect(theAddress()).toBe("/levels/2/units/7/deliveries");
	});

	it("opens the unit's first tab when its address names no tab", async () => {
		openAppAt("/levels/2/units/7");

		expect(await screen.findByText("upper unit features tab")).toBeVisible();
		expect(theAddress()).toBe("/levels/2/units/7");
	});

	it("opens report 3 of a unit at its level and number", async () => {
		openAppAt("/levels/1/units/7/reports/3");

		expect(await screen.findByText("report 3 of leaf unit 7")).toBeVisible();
		expect(theAddress()).toBe("/levels/1/units/7/reports/3");
	});

	it("moves between tabs of a unit without leaving its level and number", async () => {
		openAppAt("/levels/2/units/7/features");
		await screen.findByText("upper unit features tab");

		await userEvent.click(screen.getByRole("tab", { name: "Metrics" }));

		expect(await screen.findByText("upper unit metrics tab")).toBeVisible();
		expect(theAddress()).toBe("/levels/2/units/7/metrics");
	});

	it("opens the create page of a level at its own address, not as unit number new", async () => {
		openAppAt("/levels/2/units/new");

		expect(await screen.findByText("upper unit create page")).toBeVisible();
		expect(screen.queryByText("leaf unit create page")).not.toBeInTheDocument();
		expect(theAddress()).toBe("/levels/2/units/new");
	});

	it.each([
		["/teams/new?cloneFrom=3", "/levels/1/units/new", "?cloneFrom=3"],
		["/portfolios/new", "/levels/2/units/new", ""],
	])(
		"sends the old create link %s to %s, keeping what was asked for",
		async (oldLink, newAddress, search) => {
			openAppAt(oldLink);

			await waitFor(() => expect(theAddress()).toBe(newAddress));
			expect(globalThis.location.search).toBe(search);
		},
	);

	it.each([
		["/teams/7", "/levels/1/units/7"],
		["/teams/7/settings", "/levels/1/units/7/settings"],
		["/teams/edit/7", "/levels/1/units/7/settings"],
		["/portfolios/7", "/levels/2/units/7"],
		["/portfolios/7/deliveries", "/levels/2/units/7/deliveries"],
		["/teams/7/reports/3", "/levels/1/units/7/reports/3"],
		["/portfolios/edit/7", "/levels/2/units/7/settings"],
	])(
		"sends the old link %s to %s, keeping tab and report",
		async (oldLink, newAddress) => {
			openAppAt(oldLink);

			await waitFor(() => expect(theAddress()).toBe(newAddress));
		},
	);

	it("lands on the same upper unit and report after an old link", async () => {
		openAppAt("/portfolios/7/reports/3");

		await waitFor(() =>
			expect(theAddress()).toBe("/levels/2/units/7/reports/3"),
		);
		expect(await screen.findByText("report 3 of upper unit 7")).toBeVisible();
		expect(screen.getByText(UPPER_UNIT_NAME)).toBeVisible();
		expect(screen.queryByText(LEAF_UNIT_NAME)).not.toBeInTheDocument();
	});

	it.each([
		[1, "loading-animation-progress-indicator"],
		[2, "loading-animation-progress-indicator"],
	])(
		"shows the loading look, never an empty page, while level %i unit 7 is on its way",
		async (level, loadingLook) => {
			readUnits({ leaf: stayLoading, upper: stayLoading });

			openAppAt(`/levels/${level}/units/7/settings`);

			expect(await screen.findByTestId(loadingLook)).toBeInTheDocument();
			expect(
				screen.queryByText("leaf unit settings form"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText("upper unit settings form"),
			).not.toBeInTheDocument();
		},
	);

	it.each([
		[1, "team-no-access-alert"],
		[2, "portfolio-no-access-alert"],
	])(
		"says level %i unit 7 is unavailable when it cannot be read, never an empty page",
		async (level, alert) => {
			readUnits({
				leaf: () => Promise.reject(new ApiError(404, "not found")),
				upper: () => Promise.reject(new ApiError(404, "not found")),
			});

			openAppAt(`/levels/${level}/units/7/settings`);

			expect(await screen.findByTestId(alert)).toBeVisible();
			expect(
				screen.queryByTestId("loading-animation-error-message"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText("leaf unit settings form"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText("upper unit settings form"),
			).not.toBeInTheDocument();
		},
	);
});

describe("Usage data keys of unit addresses", () => {
	it.each([
		["/levels/1/units/7", UsageDataRouteKey.TeamDetail_Features],
		["/levels/1/units/7/settings", UsageDataRouteKey.TeamDetail_Settings],
		["/levels/2/units/7", UsageDataRouteKey.PortfolioDetail_Features],
		[
			"/levels/2/units/7/deliveries",
			UsageDataRouteKey.PortfolioDetail_Deliveries,
		],
	])(
		"counts %s as the page it was counted as before the address changed",
		(address, key) => {
			expect(usageDataRouteKeyFor(address)).toBe(key);
		},
	);
});
