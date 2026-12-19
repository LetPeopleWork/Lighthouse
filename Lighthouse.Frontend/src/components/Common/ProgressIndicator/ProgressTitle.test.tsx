import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import ProgressTitle from "./ProgressTitle";

describe("ProgressTitle", () => {
	it("renders plain text when using default feature size", () => {
		render(
			<ProgressTitle
				title="Total"
				isUsingDefaultFeatureSize={true}
				onShowDetails={vi.fn().mockResolvedValue(undefined)}
			/>,
		);

		expect(screen.getByText("Total")).toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Total" }),
		).not.toBeInTheDocument();
	});

	it("renders a button and calls onShowDetails when clicked", async () => {
		const { default: userEvent } = await import("@testing-library/user-event");
		const user = userEvent.setup();
		const onShowDetails = vi.fn().mockResolvedValue(undefined);

		render(
			<ProgressTitle
				title="Overall Progress"
				isUsingDefaultFeatureSize={false}
				onShowDetails={onShowDetails}
			/>,
		);

		await user.click(screen.getByRole("button", { name: "Overall Progress" }));

		expect(onShowDetails).toHaveBeenCalledTimes(1);
	});

	it("makes the title a link, with no details button, when the size is the default and a link is given", () => {
		render(
			<MemoryRouter>
				<ProgressTitle
					title="Contoso"
					link="/units/7"
					isUsingDefaultFeatureSize={true}
					onShowDetails={vi.fn().mockResolvedValue(undefined)}
				/>
			</MemoryRouter>,
		);

		expect(screen.getByRole("link", { name: "Contoso" })).toHaveAttribute(
			"href",
			"/units/7",
		);
		expect(screen.queryByRole("button")).not.toBeInTheDocument();
	});

	it("keeps the link and a details icon named by the title, and a click on the icon does not reach the row", async () => {
		const user = userEvent.setup();
		const onShowDetails = vi.fn().mockResolvedValue(undefined);
		const onRowClick = vi.fn();

		// A click that is not stopped bubbles past the rendered tree to the page, where the row would see it.
		document.body.addEventListener("click", onRowClick);
		render(
			<MemoryRouter>
				<ProgressTitle
					title="Contoso"
					link="/units/7"
					isUsingDefaultFeatureSize={false}
					onShowDetails={onShowDetails}
				/>
			</MemoryRouter>,
		);

		expect(screen.getByRole("link", { name: "Contoso" })).toHaveAttribute(
			"href",
			"/units/7",
		);
		const icon = screen.getByRole("button", { name: "Contoso" });
		expect(icon).toHaveStyle({ marginLeft: "4px" });
		await user.click(icon);

		expect(onShowDetails).toHaveBeenCalledTimes(1);
		expect(onRowClick).not.toHaveBeenCalled();
		document.body.removeEventListener("click", onRowClick);
	});
});
