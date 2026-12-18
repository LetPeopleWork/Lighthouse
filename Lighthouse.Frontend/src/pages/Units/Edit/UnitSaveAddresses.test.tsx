import { waitFor } from "@testing-library/react";
import { BrowserRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import EditUpperUnit from "../../Portfolios/Edit/EditUpperUnit";
import EditTeam from "../../Teams/Edit/EditTeam";

const navigate = vi.fn();
let params: { id?: string; level?: string } = {};
vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => navigate,
	useParams: () => params,
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));
vi.mock("../../../hooks/useRbac", async (importOriginal) => ({
	...(await importOriginal<typeof import("../../../hooks/useRbac")>()),
	useRefreshPermissions: () => () => Promise.resolve(),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: true,
		canCreatePortfolio: true,
		canUpdateTeamSettings: true,
		createTeamTooltip: "",
		updateTeamSettingsTooltip: "",
	}),
}));
vi.mock("../../../hooks/useUnitLists", () => ({
	useUnitListsChanged: () => () => Promise.resolve(),
	useTeamsLoader: () => () => Promise.resolve([]),
}));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original<
		typeof import("../../../services/UsageData/usageDataReporter")
	>()),
	useUsageDataReporter: () => vi.fn(),
}));

type Save = (settings: { id: number; name: string }) => Promise<unknown>;
const rendered = vi.hoisted(() => ({
	leafWizard: undefined as undefined | Save,
	leafForm: undefined as undefined | Save,
	upperWizard: undefined as undefined | Save,
	upperForm: undefined as undefined | Save,
}));

vi.mock(
	"../../../components/Common/CreateWizards/CreateLeafUnitWizard",
	() => ({
		default: (props: { saveUnitSettings: Save }) => {
			rendered.leafWizard = props.saveUnitSettings;
			return null;
		},
	}),
);
vi.mock(
	"../../../components/Common/CreateWizards/CreateUpperUnitWizard",
	() => ({
		default: (props: { savePortfolioSettings: Save }) => {
			rendered.upperWizard = props.savePortfolioSettings;
			return null;
		},
	}),
);
vi.mock("../../../components/Common/Team/ModifyTeamSettings", () => ({
	default: (props: { saveTeamSettings: Save }) => {
		rendered.leafForm = props.saveTeamSettings;
		return null;
	},
}));
vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({
		default: (props: { saveProjectSettings: Save }) => {
			rendered.upperForm = props.saveProjectSettings;
			return null;
		},
	}),
);

const saved = { id: 8, name: "Saved" };
const services = {
	teamService: {},
	portfolioService: {},
	unitService: {
		createUnit: vi.fn(async () => saved),
		getUnitSettings: vi.fn(async () => ({ id: 3, name: "Source" })),
		saveUnit: vi.fn(async () => saved),
		refreshUnit: vi.fn(async () => undefined),
	},
	settingsService: { getDefaultTeamSettings: vi.fn() },
	workTrackingSystemService: {
		getConfiguredWorkTrackingSystems: vi.fn(async () => []),
	},
	suggestionService: {},
} as unknown as IApiServiceContext;

const show = (page: React.ReactElement) =>
	renderWithQueryClient(
		<BrowserRouter>
			<ApiServiceContext.Provider value={services}>
				{page}
			</ApiServiceContext.Provider>
		</BrowserRouter>,
	);

const saveThrough = async (get: () => Save | undefined) => {
	await waitFor(() => expect(get()).toBeDefined());
	await get()?.({ id: 0, name: "New" });
};

describe("where a leaf unit and an upper unit go after they are saved", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		params = { level: "2" };
		rendered.leafWizard = undefined;
		rendered.leafForm = undefined;
		rendered.upperWizard = undefined;
		rendered.upperForm = undefined;
	});

	afterEach(() => {
		globalThis.history.pushState({}, "", "/");
	});

	it("sends a leaf unit made in the wizard to its metrics", async () => {
		show(<EditTeam />);
		await saveThrough(() => rendered.leafWizard);
		expect(navigate).toHaveBeenCalledWith("/levels/1/units/8/metrics");
	});

	it("sends a leaf unit made as a copy to its settings, and one edited to its page", async () => {
		globalThis.history.pushState({}, "", "/?cloneFrom=3");
		const copy = show(<EditTeam />);
		await saveThrough(() => rendered.leafForm);
		expect(navigate).toHaveBeenCalledWith("/levels/1/units/8/settings");
		copy.unmount();

		navigate.mockClear();
		params = { id: "8" };
		globalThis.history.pushState({}, "", "/");
		show(<EditTeam />);
		await saveThrough(() => rendered.leafForm);
		expect(navigate).toHaveBeenCalledWith("/levels/1/units/8");
	});

	it("sends an upper unit made in the wizard to its metrics", async () => {
		show(<EditUpperUnit />);
		await saveThrough(() => rendered.upperWizard);
		expect(navigate).toHaveBeenCalledWith("/levels/2/units/8/metrics");
	});

	it("sends an upper unit made as a copy to its settings", async () => {
		globalThis.history.pushState({}, "", "/?cloneFrom=3");
		show(<EditUpperUnit />);
		await saveThrough(() => rendered.upperForm);
		expect(navigate).toHaveBeenCalledWith("/levels/2/units/8/settings");
	});

	it("sends an upper unit that was edited to its page", async () => {
		params = { id: "8", level: "2" };
		show(<EditUpperUnit />);
		await saveThrough(() => rendered.upperForm);
		expect(navigate).toHaveBeenCalledWith("/levels/2/units/8");
	});

	it("still opens a new leaf unit when asking for its first read failed, and says so in the console", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		(
			services.unitService.refreshUnit as ReturnType<typeof vi.fn>
		).mockRejectedValueOnce(new Error("offline"));

		show(<EditTeam />);
		await saveThrough(() => rendered.leafWizard);

		expect(logged).toHaveBeenCalledWith(
			"Error requesting a team data update:",
			expect.any(Error),
		);
		expect(navigate).toHaveBeenCalledWith("/levels/1/units/8/metrics");
		logged.mockRestore();
	});
});
