import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	cleanup,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { ILicenseStatus } from "../../../models/ILicenseStatus";
import {
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import type { IWorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockSystemInfoService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import CreateConnectionWizard from "./CreateConnectionWizard";

vi.mock("../../../pages/Settings/Connections/AdditionalFieldsEditor", () => ({
	default: () => <div data-testid="additional-fields-editor" />,
}));

const STEP_TITLE = "Item types per level";
const COULD_NOT_READ = "Could not read the levels. Try again.";

const aSystem = (name: string, workTrackingSystem: WorkTrackingSystemType) =>
	new WorkTrackingSystemConnection({
		id: 0,
		name,
		workTrackingSystem,
		options: [
			{ key: "Url", value: "", isSecret: false, isOptional: false },
			{ key: "AccessToken", value: "", isSecret: true, isOptional: false },
		],
		availableAuthenticationMethods: [
			{
				key: "token",
				displayName: "Access token",
				options: [
					{
						key: "Url",
						displayName: "Instance URL",
						isSecret: false,
						isOptional: false,
					},
					{
						key: "AccessToken",
						displayName: "Access Token",
						isSecret: true,
						isOptional: false,
					},
				],
			},
		],
		additionalFieldDefinitions: [],
		authenticationMethodKey: "token",
	});

const aLinearSystem = () =>
	new WorkTrackingSystemConnection({
		id: 0,
		name: "Linear",
		workTrackingSystem: "Linear",
		options: [],
		availableAuthenticationMethods: [
			{
				key: "linear.apikey",
				displayName: "API Key",
				options: [
					{
						key: "ApiKey",
						displayName: "API Key",
						isSecret: true,
						isOptional: false,
					},
				],
			},
		],
		additionalFieldDefinitions: [],
		authenticationMethodKey: "linear.apikey",
	});

const SERVICE_NOW = aSystem("ServiceNow", "ServiceNow");
const JIRA = aSystem("Jira", "Jira");

type Proposals = { level: number; types: string[] }[];

const JIRA_PROPOSALS: Proposals = [
	{ level: 1, types: ["Story", "Bug"] },
	{ level: 2, types: ["Epic"] },
];

const renderWizard = (
	system: WorkTrackingSystemConnection,
	mappingService: Partial<Record<string, unknown>>,
	options: {
		levelService?: ReturnType<typeof createMockLevelService>;
		saveConnection?: (
			connection: WorkTrackingSystemConnection,
		) => Promise<WorkTrackingSystemConnection>;
		onComplete?: () => void;
	} = {},
) => {
	const {
		levelService = createMockLevelService(),
		saveConnection = vi
			.fn()
			.mockImplementation(
				async () => ({ id: 7 }) as WorkTrackingSystemConnection,
			),
		onComplete = vi.fn(),
	} = options;
	const licenseStatus: ILicenseStatus = {
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	};
	const terminology = createMockTerminologyService();
	vi.mocked(terminology.getAllTerminology).mockResolvedValue([
		{
			id: 1,
			key: "workTrackingSystem",
			defaultValue: "Work Tracking System",
			description: "",
			value: "Work Tracking System",
		},
	]);
	const systemInfo = createMockSystemInfoService();
	vi.mocked(systemInfo.getSystemInfo).mockResolvedValue({
		os: "test",
		runtime: "test",
		architecture: "test",
		processId: 0,
		databaseProvider: "sqlite",
		databaseConnection: null,
		logPath: null,
		baseUrl: undefined,
	});
	const context = createMockApiServiceContext({
		terminologyService: terminology,
		systemInfoService: systemInfo,
		levelService,
		connectionMappingService:
			mappingService as unknown as Partial<IConnectionMappingService>,
		licensingService: {
			getLicenseStatus: vi.fn().mockResolvedValue(licenseStatus),
			importLicense: vi.fn(),
			clearLicense: vi.fn(),
		},
		workTrackingSystemService: {
			getConfiguredWorkTrackingSystems: vi.fn().mockResolvedValue([]),
			deleteWorkTrackingSystemConnection: vi.fn().mockResolvedValue(undefined),
		} as unknown as IWorkTrackingSystemService,
	});

	render(
		<QueryClientProvider
			client={
				new QueryClient({
					defaultOptions: {
						queries: { retry: false },
						mutations: { retry: false },
					},
				})
			}
		>
			<MemoryRouter initialEntries={["/settings/connections/new"]}>
				<ApiServiceContext.Provider value={context}>
					<TerminologyProvider>
						<CreateConnectionWizard
							getSupportedSystems={vi.fn().mockResolvedValue([system])}
							validateConnection={vi.fn().mockResolvedValue({ isValid: true })}
							saveConnection={saveConnection}
							onCancel={vi.fn()}
							onComplete={onComplete}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
	return { saveConnection, onComplete };
};

const chooseAndConfigure = async (
	user: ReturnType<typeof userEvent.setup>,
	systemName: string,
) => {
	await user.click(
		await screen.findByRole("button", { name: new RegExp(systemName, "i") }),
	);
	await user.type(
		await screen.findByLabelText("Instance URL"),
		"https://x.test",
	);
	await user.type(screen.getByLabelText("Access Token"), "t");
	await user.click(screen.getByRole("button", { name: /^Next$/ }));
};

const nextButton = () => screen.getByRole("button", { name: /^Next$/ });

/** The step shows its heading before it reports its types as ready, and only then can Next be clicked. */
const goOnFromTheTypes = async (user: ReturnType<typeof userEvent.setup>) => {
	await waitFor(() => expect(nextButton()).toBeEnabled());
	await user.click(nextButton());
};

const chipOf = (type: string) => {
	const chip = screen.getByText(type).closest(".MuiChip-root");
	if (!(chip instanceof HTMLElement)) {
		throw new Error(
			`WHAT: no chip for ${type}. WHY: the type is proposed. HOW: show each proposed type as a chip.`,
		);
	}
	return chip;
};

describe("CreateConnectionWizard item types step", () => {
	afterEach(() => cleanup());

	it("proposes ServiceNow's Incident on the level where the work is done and no row above, and asks the proposals for the chosen tracker", async () => {
		const getProposals = vi
			.fn()
			.mockResolvedValue([{ level: 1, types: ["Incident"] }]);
		const user = userEvent.setup();
		renderWizard(SERVICE_NOW, { getProposals });

		await chooseAndConfigure(user, "ServiceNow");

		expect(
			await screen.findByRole("heading", { name: STEP_TITLE }),
		).toBeInTheDocument();
		expect(
			screen.getByText(STEP_TITLE, { selector: ".MuiStepLabel-label" }),
		).toBeInTheDocument();
		expect(
			screen.getByText(
				"(proposed for ServiceNow; change them now or later on Connection mapping)",
			),
		).toBeInTheDocument();
		expect(screen.getByText(/^Team\b/)).toBeInTheDocument();
		expect(screen.getByText("Incident")).toBeInTheDocument();
		expect(screen.queryByText(/^Portfolio\b/)).not.toBeInTheDocument();
		expect(getProposals).toHaveBeenCalledWith("ServiceNow");
		await waitFor(() => expect(nextButton()).toBeEnabled());
	});

	it("shows a lone spinner and no rows while the levels are being read", async () => {
		const getProposals = vi.fn().mockReturnValue(new Promise(() => {}));
		const user = userEvent.setup();
		renderWizard(SERVICE_NOW, { getProposals });

		await chooseAndConfigure(user, "ServiceNow");

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(COULD_NOT_READ)).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: /Add type/ }),
		).not.toBeInTheDocument();
		expect(screen.queryByText("Incident")).not.toBeInTheDocument();
	});

	it.each(["the proposals", "the levels"])(
		"says the levels could not be read when %s cannot be read, keeps Next disabled and shows the rows after Try again",
		async (unreadable) => {
			const getProposals = vi.fn();
			const levelService = createMockLevelService();
			if (unreadable === "the proposals") {
				getProposals
					.mockRejectedValueOnce(new Error("offline"))
					.mockResolvedValue([{ level: 1, types: ["Incident"] }]);
			} else {
				getProposals.mockResolvedValue([{ level: 1, types: ["Incident"] }]);
				vi.mocked(levelService.getLevels).mockRejectedValueOnce(
					new Error("offline"),
				);
			}
			const user = userEvent.setup();
			renderWizard(SERVICE_NOW, { getProposals }, { levelService });

			await chooseAndConfigure(user, "ServiceNow");

			expect(await screen.findByText(COULD_NOT_READ)).toBeInTheDocument();
			expect(nextButton()).toBeDisabled();
			expect(screen.queryByText("Incident")).not.toBeInTheDocument();

			await user.click(screen.getByRole("button", { name: /Try again/i }));

			expect(await screen.findByText("Incident")).toBeInTheDocument();
			expect(screen.queryByText(COULD_NOT_READ)).not.toBeInTheDocument();
			await waitFor(() => expect(nextButton()).toBeEnabled());
		},
	);

	it("stores the types the admin kept or changed for the saved connection, after the connection is saved", async () => {
		const getProposals = vi.fn().mockResolvedValue(JIRA_PROPOSALS);
		const setStartingTypes = vi.fn().mockResolvedValue(undefined);
		const user = userEvent.setup();
		const { saveConnection, onComplete } = renderWizard(JIRA, {
			getProposals,
			setStartingTypes,
		});
		await chooseAndConfigure(user, "Jira");
		await screen.findByRole("heading", { name: STEP_TITLE });

		await user.click(within(chipOf("Bug")).getByTestId("CancelIcon"));
		await goOnFromTheTypes(user);
		await user.type(
			await screen.findByLabelText("Connection Name"),
			"Jira prod",
		);
		await user.click(screen.getByRole("button", { name: /^Create$/ }));

		await waitFor(() => expect(onComplete).toHaveBeenCalled());
		expect(setStartingTypes).toHaveBeenCalledTimes(1);
		const [connectionId, lists] = setStartingTypes.mock.calls[0] as [
			number,
			Proposals,
		];
		expect(connectionId).toBe(7);
		expect([...lists].sort((a, b) => a.level - b.level)).toEqual([
			{ level: 1, types: ["Story"] },
			{ level: 2, types: ["Epic"] },
		]);
		expect(vi.mocked(saveConnection).mock.invocationCallOrder[0]).toBeLessThan(
			setStartingTypes.mock.invocationCallOrder[0],
		);
	});

	it("adds a type the admin names to the level it was asked on, closes the dialog and stores it with the others", async () => {
		const getProposals = vi.fn().mockResolvedValue(JIRA_PROPOSALS);
		const setStartingTypes = vi.fn().mockResolvedValue(undefined);
		const user = userEvent.setup();
		const { onComplete } = renderWizard(JIRA, {
			getProposals,
			setStartingTypes,
		});
		await chooseAndConfigure(user, "Jira");
		await screen.findByRole("heading", { name: STEP_TITLE });

		await user.click(screen.getAllByRole("button", { name: "+ Add type" })[1]);
		await user.type(
			screen.getByRole("textbox", { name: "Type" }),
			"Initiative",
		);
		await user.click(screen.getByRole("button", { name: "Add" }));

		await waitFor(() =>
			expect(screen.queryByRole("textbox", { name: "Type" })).toBeNull(),
		);
		expect(chipOf("Initiative")).toBeInTheDocument();
		await goOnFromTheTypes(user);
		await user.type(
			await screen.findByLabelText("Connection Name"),
			"Jira prod",
		);
		await user.click(screen.getByRole("button", { name: /^Create$/ }));

		await waitFor(() => expect(onComplete).toHaveBeenCalled());
		const [, lists] = setStartingTypes.mock.calls[0] as [number, Proposals];
		expect([...lists].sort((a, b) => a.level - b.level)).toEqual([
			{ level: 1, types: ["Story", "Bug"] },
			{ level: 2, types: ["Epic", "Initiative"] },
		]);
	});

	it("names the refusal in the save error and does not finish when the types are refused after the connection is saved", async () => {
		const getProposals = vi.fn().mockResolvedValue(JIRA_PROPOSALS);
		const setStartingTypes = vi
			.fn()
			.mockRejectedValue(new ApiError(409, "The levels changed meanwhile."));
		const user = userEvent.setup();
		const { onComplete } = renderWizard(JIRA, {
			getProposals,
			setStartingTypes,
		});
		await chooseAndConfigure(user, "Jira");
		await screen.findByRole("heading", { name: STEP_TITLE });

		await goOnFromTheTypes(user);
		await user.type(
			await screen.findByLabelText("Connection Name"),
			"Jira prod",
		);
		await user.click(screen.getByRole("button", { name: /^Create$/ }));

		expect(await screen.findByRole("alert")).toHaveTextContent(
			/The levels changed meanwhile\./,
		);
		expect(onComplete).not.toHaveBeenCalled();
	});

	it.each(["Linear", "CSV"])(
		"skips the step for %s, a tracker without item types, and asks for no proposals",
		async (name) => {
			const getProposals = vi.fn().mockResolvedValue([]);
			const setStartingTypes = vi.fn().mockResolvedValue(undefined);
			const user = userEvent.setup();
			const { onComplete } = renderWizard(
				name === "Linear" ? aLinearSystem() : aSystem("CSV", "Csv"),
				{ getProposals, setStartingTypes },
			);

			if (name === "Linear") {
				await user.click(
					await screen.findByRole("button", { name: /Linear/i }),
				);
				await user.type(await screen.findByLabelText("API Key"), "k");
				await user.click(screen.getByRole("button", { name: /^Next$/ }));
			} else {
				await chooseAndConfigure(user, "CSV");
			}

			expect(
				await screen.findByLabelText("Connection Name"),
			).toBeInTheDocument();
			expect(
				screen.queryByRole("heading", { name: STEP_TITLE }),
			).not.toBeInTheDocument();
			expect(getProposals).not.toHaveBeenCalled();

			await user.type(
				screen.getByLabelText("Connection Name"),
				"My connection",
			);
			await user.click(screen.getByRole("button", { name: /^Create$/ }));

			await waitFor(() => expect(onComplete).toHaveBeenCalled());
			expect(setStartingTypes).not.toHaveBeenCalled();
		},
	);
});
