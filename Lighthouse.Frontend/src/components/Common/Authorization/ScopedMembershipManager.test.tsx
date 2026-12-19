import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { UNIT_ROLES } from "../../../models/Authorization/RbacModels";
import ScopedMembershipManager from "./ScopedMembershipManager";

describe("ScopedMembershipManager", () => {
	it("renders member roles and assignment actions", () => {
		render(
			<ScopedMembershipManager
				title="Team Access"
				members={[
					{
						userProfileId: 4,
						subject: "auth0|viewer",
						displayName: "Viewer User",
						email: "viewer@example.com",
						role: "Viewer",
					},
				]}
				allowedRoles={["TeamAdmin", "Viewer"]}
				loading={false}
				onAssignRole={vi.fn().mockResolvedValue(undefined)}
				onRemoveRole={vi.fn().mockResolvedValue(undefined)}
			/>,
		);

		expect(screen.getByTestId("scoped-members-title")).toHaveTextContent(
			"Team Access",
		);
		expect(screen.getByTestId("scoped-member-row-4")).toBeInTheDocument();
		expect(screen.getByTestId("assign-Viewer-4")).toBeInTheDocument();
		expect(screen.getByTestId("assign-TeamAdmin-4")).toBeInTheDocument();
	});

	it("invokes callbacks when assigning or removing roles", async () => {
		const user = userEvent.setup();
		const onAssignRole = vi.fn().mockResolvedValue(undefined);
		const onRemoveRole = vi.fn().mockResolvedValue(undefined);

		render(
			<ScopedMembershipManager
				title="Portfolio Access"
				members={[
					{
						userProfileId: 9,
						subject: "auth0|portfolio-admin",
						displayName: "Portfolio Admin",
						email: "portfolio-admin@example.com",
						role: "PortfolioAdmin",
					},
				]}
				allowedRoles={["PortfolioAdmin", "Viewer"]}
				loading={false}
				onAssignRole={onAssignRole}
				onRemoveRole={onRemoveRole}
			/>,
		);

		await user.click(screen.getByTestId("assign-Viewer-9"));
		await user.click(screen.getByTestId("remove-member-9"));

		expect(onAssignRole).toHaveBeenCalledWith(9, "Viewer");
		expect(onRemoveRole).toHaveBeenCalledWith(9);
	});

	it("marks the role each member holds, reads a Portfolio Admin from an older server as the unit's admin, and shows No access for a member without a role", () => {
		render(
			<ScopedMembershipManager
				title="Squad Access"
				members={[
					{
						userProfileId: 9,
						subject: "auth0|older-admin",
						displayName: "Older Admin",
						email: "older-admin@example.com",
						role: "PortfolioAdmin",
					},
					{
						userProfileId: 5,
						subject: "auth0|no-role",
						displayName: "No Role",
						email: "no-role@example.com",
						role: null,
					},
				]}
				allowedRoles={[...UNIT_ROLES]}
				loading={false}
				onAssignRole={vi.fn().mockResolvedValue(undefined)}
				onRemoveRole={vi.fn().mockResolvedValue(undefined)}
			/>,
		);

		const admin = screen.getByTestId(
			"scoped-member-row-9",
		) as HTMLTableRowElement;
		expect(admin.cells[2].textContent).toBe("Admin");
		expect(
			within(admin)
				.getAllByRole("button")
				.map((button) => button.textContent),
		).toEqual(["Admin", "Viewer", "Remove"]);
		expect(screen.getByTestId("assign-UnitAdmin-9")).toHaveClass(
			"MuiButton-contained",
		);
		expect(screen.getByTestId("assign-Viewer-9")).toHaveClass(
			"MuiButton-outlined",
		);

		const withoutRole = screen.getByTestId(
			"scoped-member-row-5",
		) as HTMLTableRowElement;
		expect(withoutRole.cells[2].textContent).toBe("No access");
		expect(screen.getByTestId("assign-UnitAdmin-5")).toHaveClass(
			"MuiButton-outlined",
		);
		expect(screen.getByTestId("assign-Viewer-5")).toHaveClass(
			"MuiButton-outlined",
		);
	});
});
