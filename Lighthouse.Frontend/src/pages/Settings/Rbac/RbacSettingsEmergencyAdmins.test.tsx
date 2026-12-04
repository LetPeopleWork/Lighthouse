import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { RbacStatus } from "../../../models/Authorization/RbacModels";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IAuthService } from "../../../services/Api/AuthService";
import type { IRbacService } from "../../../services/Api/RbacService";
import {
	createMockApiServiceContext,
	createMockLicensingService,
} from "../../../tests/MockApiServiceProvider";
import RbacSettings from "./RbacSettings";

const noAdminYetText = /^No System Admin is assigned yet\.$/;
const adminsFromConfigurationText =
	/^System Admins come from the server configuration \(Emergency Admins\)\. Grant System Admin to others below\.$/;
const becomeFirstAdminButton = /^Become First System Admin$/;

const rbacService = {
	getStatus: vi.fn(),
	getUsers: vi.fn(),
	getGroupMappings: vi.fn(),
	getEveryoneSignedIn: vi.fn(),
};

const authService = {
	getCurrentUserProfile: vi.fn(),
} as unknown as IAuthService;

type AccessSetup = {
	systemAdminStored: boolean;
	emergencyAdminConfigured: boolean;
};

const givenTheAccessStatus = ({
	systemAdminStored,
	emergencyAdminConfigured,
}: AccessSetup) => {
	const status: RbacStatus = {
		enabled: true,
		premiumGateSatisfied: true,
		hasSystemAdmin: systemAdminStored,
		hasEmergencyAdminConfigured: emergencyAdminConfigured,
		readyForEnablement: true,
		unassignedUserCount: 0,
		groupClaimName: "groups",
	};
	rbacService.getStatus.mockResolvedValue(status);
};

const whenTheAccessPageOpens = async () => {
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
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					rbacService: rbacService as unknown as IRbacService,
					authService,
					licensingService: createMockLicensingService(),
				})}
			>
				<RbacSettings />
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
	// The status chips read "Disabled" until the status has arrived; every setup here has RBAC enabled.
	await screen.findByText(/^RBAC: Enabled$/);
};

const thenSelfBootstrapIsNotOffered = () => {
	expect(
		screen.queryByRole("button", { name: becomeFirstAdminButton }),
		"WHAT: the Become First System Admin button is shown. WHY: the server refuses self-bootstrap in this state, so the button would offer something that cannot work. HOW: show the button only while no System Admin is stored and no Emergency Admin is configured.",
	).not.toBeInTheDocument();
	expect(
		screen.queryByText(noAdminYetText),
		"WHAT: 'No System Admin is assigned yet.' is shown. WHY: configured Emergency Admins are System Admins from the start. HOW: hide that notice while an Emergency Admin is configured.",
	).not.toBeInTheDocument();
};

const thenSelfBootstrapIsOffered = () => {
	expect(
		screen.getByText(noAdminYetText),
		"WHAT: 'No System Admin is assigned yet.' is missing. WHY: with no System Admin stored and none configured, the first user must still be able to bootstrap. HOW: keep the notice for this state.",
	).toBeInTheDocument();
	expect(
		screen.getByRole("button", { name: becomeFirstAdminButton }),
		"WHAT: the Become First System Admin button is missing. WHY: without it nobody can become the first System Admin. HOW: keep the button while no System Admin is stored and no Emergency Admin is configured.",
	).toBeInTheDocument();
};

const thenItSaysAdminsComeFromConfiguration = () => {
	const notice = screen.getByText(adminsFromConfigurationText);
	expect(
		notice.closest(".MuiAlert-root"),
		"WHAT: the 'System Admins come from the server configuration' line is not an info alert. WHY: it informs, it does not warn. HOW: render it as an info Alert in place of the bootstrap block.",
	).toHaveClass("MuiAlert-colorInfo");
};

const thenItDoesNotSayAdminsComeFromConfiguration = () => {
	expect(
		screen.queryByText(adminsFromConfigurationText),
		"WHAT: the 'System Admins come from the server configuration' line is shown. WHY: in this state System Admins do not come from the configuration alone. HOW: show the line only while an Emergency Admin is configured and no System Admin is stored.",
	).not.toBeInTheDocument();
};

describe("Settings > Access, where the first System Admin comes from", () => {
	beforeEach(() => {
		vi.resetAllMocks();
		rbacService.getUsers.mockResolvedValue([]);
		rbacService.getGroupMappings.mockResolvedValue([]);
		rbacService.getEveryoneSignedIn.mockResolvedValue({
			everyoneCanView: false,
			concurrencyToken: "token-1",
		});
		vi.mocked(authService.getCurrentUserProfile).mockResolvedValue({
			subject: "oidc|alex-chen",
			displayName: "Alex Chen",
			email: "alex@example.com",
		});
	});

	it("does not offer to become the first System Admin, and says the System Admins come from the server configuration, when Emergency Admins are configured and none is stored", async () => {
		givenTheAccessStatus({
			systemAdminStored: false,
			emergencyAdminConfigured: true,
		});

		await whenTheAccessPageOpens();

		thenSelfBootstrapIsNotOffered();
		thenItSaysAdminsComeFromConfiguration();
	});

	it("still offers to become the first System Admin when no Emergency Admin is configured and none is stored", async () => {
		givenTheAccessStatus({
			systemAdminStored: false,
			emergencyAdminConfigured: false,
		});

		await whenTheAccessPageOpens();

		thenSelfBootstrapIsOffered();
		thenItDoesNotSayAdminsComeFromConfiguration();
	});

	it("shows neither the offer nor the configuration line once a System Admin is stored", async () => {
		givenTheAccessStatus({
			systemAdminStored: true,
			emergencyAdminConfigured: true,
		});

		await whenTheAccessPageOpens();

		thenSelfBootstrapIsNotOffered();
		thenItDoesNotSayAdminsComeFromConfiguration();
	});
});
