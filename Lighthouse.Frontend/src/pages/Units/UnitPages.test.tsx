import { render, screen } from "@testing-library/react";
import { Suspense } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import UnitDetail from "./Detail/UnitDetail";
import UnitCreate from "./Edit/UnitCreate";

vi.mock("../Teams/Detail/LeafUnitDetail", () => ({
	default: () => <div>leaf unit page</div>,
}));
vi.mock("../Portfolios/Detail/UpperUnitDetail", () => ({
	default: () => <div>upper unit page</div>,
}));
vi.mock("../Teams/Edit/EditTeam", () => ({
	default: () => <div>create leaf unit</div>,
}));
vi.mock("../Portfolios/Edit/EditUpperUnit", () => ({
	default: () => <div>create upper unit</div>,
}));

const at = (path: string) =>
	render(
		<MemoryRouter initialEntries={[path]}>
			<Suspense fallback={null}>
				<Routes>
					<Route path="/" element={<div>overview</div>} />
					<Route path="/levels/:level/units/new" element={<UnitCreate />} />
					<Route path="/levels/:level/units/:id" element={<UnitDetail />} />
				</Routes>
			</Suspense>
		</MemoryRouter>,
	);

describe("the unit pages", () => {
	it.each([
		["/levels/1/units/5", "leaf unit page"],
		["/levels/2/units/5", "upper unit page"],
		["/levels/1/units/new", "create leaf unit"],
		["/levels/2/units/new", "create upper unit"],
		["/levels/3/units/5", "upper unit page"],
		["/levels/3/units/new", "create upper unit"],
	])("shows the page for the level in %s", async (path, text) => {
		at(path);
		expect(await screen.findByText(text)).toBeInTheDocument();
	});

	it.each(["/levels/zero/units/5", "/levels/zero/units/new"])(
		"sends %s, an address that names no level, to the overview",
		async (path) => {
			at(path);
			expect(await screen.findByText("overview")).toBeInTheDocument();
		},
	);
});
