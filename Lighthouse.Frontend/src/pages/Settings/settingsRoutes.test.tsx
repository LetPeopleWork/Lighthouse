import { act, fireEvent, render, screen } from "@testing-library/react";
import { Suspense } from "react";
import {
	Link,
	MemoryRouter,
	Route,
	Routes,
	useLocation,
	useNavigationType,
} from "react-router";
import { describe, expect, it, vi } from "vitest";
import { settingsRoutes } from "./settingsRoutes";

const thePage = vi.hoisted(() => {
	let arrives = () => {};
	const arrival = new Promise<void>((resolve) => {
		arrives = resolve;
	});
	return { arrival, arrives: () => arrives() };
});

vi.mock("./SettingsAreaPage", async () => {
	await thePage.arrival;
	return { default: () => <div data-testid="settings-area-page" /> };
});

vi.mock("../../hooks/useRbac", () => ({
	useRbac: () => ({
		isLoading: false,
		isSystemAdmin: true,
		isRbacEnabled: false,
	}),
}));

vi.mock("../Connections/Edit/EditConnection", () => ({
	default: () => <div data-testid="edit-connection-page" />,
}));

const WhereWeAre = () => (
	<>
		<div data-testid="where">{useLocation().pathname}</div>
		<div data-testid="how">{useNavigationType()}</div>
	</>
);

const whenTheyOpen = (address: string) =>
	render(
		<MemoryRouter initialEntries={[address]}>
			<WhereWeAre />
			<Routes>{settingsRoutes()}</Routes>
		</MemoryRouter>,
	);

describe("old connection addresses", () => {
	it("keep the id as it was written, even when it is not a number", async () => {
		whenTheyOpen("/connections/abc/edit");

		expect(await screen.findByTestId("edit-connection-page")).toBeVisible();
		expect(screen.getByTestId("where")).toHaveTextContent(
			"/settings/system/connections/abc/edit",
		);
		expect(screen.getByTestId("how")).toHaveTextContent("REPLACE");
	});

	it("keep the id of a connection nobody has", async () => {
		whenTheyOpen("/connections/9999/edit");

		await screen.findByTestId("edit-connection-page");
		expect(screen.getByTestId("where")).toHaveTextContent(
			"/settings/system/connections/9999/edit",
		);
	});
});

describe("an area clicked again while its page is still loading", () => {
	it("still opens the page", async () => {
		render(
			<MemoryRouter initialEntries={["/"]}>
				<WhereWeAre />
				<Link to="/settings/system">System</Link>
				<Suspense fallback={null}>
					<Routes>
						<Route path="/" element={<div />} />
						{settingsRoutes()}
					</Routes>
				</Suspense>
			</MemoryRouter>,
		);

		fireEvent.click(screen.getByRole("link", { name: "System" }));
		fireEvent.click(screen.getByRole("link", { name: "System" }));
		await act(async () => thePage.arrives());

		expect(await screen.findByTestId("settings-area-page")).toBeVisible();
		expect(screen.getByTestId("where")).toHaveTextContent(
			"/settings/system/connections",
		);
	});
});
