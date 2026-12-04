import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type {
	RbacStatus,
	RbacUser,
} from "../../../models/Authorization/RbacModels";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IAuthService } from "../../../services/Api/AuthService";
import type { IRbacService } from "../../../services/Api/RbacService";
import {
	createMockApiServiceContext,
	createMockLicensingService,
} from "../../../tests/MockApiServiceProvider";
import RbacSettings from "./RbacSettings";

const samRivera: RbacUser = {
	id: 7,
	subject: "oidc|sam-rivera",
	displayName: "Sam Rivera",
	email: "sam@example.com",
	isSystemAdmin: false,
};

const rbacService = {
	getStatus: vi.fn(),
	getUsers: vi.fn(),
	getGroupMappings: vi.fn(),
	getEveryoneSignedIn: vi.fn(),
};

const authService = {
	getCurrentUserProfile: vi.fn(),
} as unknown as IAuthService;

const givenNoSystemAdminIsStored = ({
	emergencyAdminConfigured,
}: {
	emergencyAdminConfigured: boolean;
}) => {
	const status: RbacStatus = {
		enabled: true,
		premiumGateSatisfied: true,
		hasSystemAdmin: false,
		hasEmergencyAdminConfigured: emergencyAdminConfigured,
		readyForEnablement: emergencyAdminConfigured,
		unassignedUserCount: 1,
		groupClaimName: "groups",
	};
	rbacService.getStatus.mockResolvedValue(status);
};

const givenSamRiveraHasSignedIn = () => {
	rbacService.getUsers.mockResolvedValue([samRivera]);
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

const usersTable = () => screen.getByTestId("rbac-users-table");

const thenSamRiveraIsListedWithAGrantAction = async () => {
	const row = await within(usersTable()).findByRole("row", {
		name: /Sam Rivera/,
	});
	expect(
		within(row).getByRole("button", { name: /^Grant$/ }),
		"WHAT: Sam Rivera's row has no Grant action. WHY: the configured Emergency Admin must be able to make someone a stored System Admin. HOW: load and list the users while an Emergency Admin is configured.",
	).toBeInTheDocument();
};

const thenNoUserIsListed = () => {
	expect(
		within(usersTable()).queryByRole("row", { name: /Sam Rivera/ }),
		"WHAT: Sam Rivera is listed. WHY: with no System Admin stored and none configured, nobody administers access yet, so the users stay unloaded as before. HOW: load users only while a System Admin is stored or an Emergency Admin is configured.",
	).not.toBeInTheDocument();
	expect(
		rbacService.getUsers,
		"WHAT: the users were requested. WHY: with no admin in place the page does not load users, as before. HOW: request users only while a System Admin is stored or an Emergency Admin is configured.",
	).not.toHaveBeenCalled();
};

const thenTheSsoGroupsSectionIsShown = () => {
	expect(
		screen.getByRole("heading", { name: /^SSO Groups$/ }),
		"WHAT: the SSO Groups section is missing. WHY: the Emergency Admin must be able to map SSO groups without a stored System Admin. HOW: show the section while a System Admin is stored or an Emergency Admin is configured.",
	).toBeInTheDocument();
	expect(
		screen.getByRole("textbox", { name: /^Group value$/ }),
	).toBeInTheDocument();
};

const thenTheEveryoneSignedInSectionIsShown = () => {
	expect(
		screen.getByRole("heading", { name: /^Everyone signed in$/ }),
		"WHAT: the Everyone signed in section is missing. WHY: the Emergency Admin must be able to set system-wide rules without a stored System Admin. HOW: show the section while a System Admin is stored or an Emergency Admin is configured.",
	).toBeInTheDocument();
};

const thenTheAdminSectionsAreHidden = () => {
	expect(
		screen.queryByRole("heading", { name: /^SSO Groups$/ }),
		"WHAT: the SSO Groups section is shown. WHY: with no System Admin stored and none configured the page offers only the bootstrap, as before. HOW: hide the section until an admin is in place.",
	).not.toBeInTheDocument();
	expect(
		screen.queryByRole("heading", { name: /^Everyone signed in$/ }),
		"WHAT: the Everyone signed in section is shown. WHY: with no System Admin stored and none configured the page offers only the bootstrap, as before. HOW: hide the section until an admin is in place.",
	).not.toBeInTheDocument();
};

describe("Settings > Access, a configured Emergency Admin manages access before any System Admin is stored", () => {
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

	it("lists the signed-in users with their Grant action and shows the SSO Groups and Everyone signed in sections when an Emergency Admin is configured and none is stored", async () => {
		givenNoSystemAdminIsStored({ emergencyAdminConfigured: true });
		givenSamRiveraHasSignedIn();

		await whenTheAccessPageOpens();

		await thenSamRiveraIsListedWithAGrantAction();
		thenTheSsoGroupsSectionIsShown();
		thenTheEveryoneSignedInSectionIsShown();
	});

	it("keeps the users unloaded and the SSO Groups and Everyone signed in sections hidden when no Emergency Admin is configured and none is stored", async () => {
		givenNoSystemAdminIsStored({ emergencyAdminConfigured: false });
		givenSamRiveraHasSignedIn();

		await whenTheAccessPageOpens();
		await screen.findByRole("button", { name: /^Become First System Admin$/ });

		thenNoUserIsListed();
		thenTheAdminSectionsAreHidden();
	});
});
