import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { IConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import OAuthAuthForm from "./OAuthAuthForm";

const openOAuthPopupMock = vi.fn();

vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({ openOAuthPopup: openOAuthPopupMock }),
}));

const renderForm = (props: {
	connectionId: number;
	providerKey: string;
	baseUrl: string | null;
	connectionsApi: IConnectionsApi;
	onConnect?: () => void;
}) => {
	const mockApiServiceContext = createMockApiServiceContext({
		connectionsApi: props.connectionsApi,
	});

	return render(
		<ApiServiceContext.Provider value={mockApiServiceContext}>
			<OAuthAuthForm
				connectionId={props.connectionId}
				providerKey={props.providerKey}
				baseUrl={props.baseUrl}
				onConnect={props.onConnect}
			/>
		</ApiServiceContext.Provider>,
	);
};

describe("OAuthAuthForm", () => {
	beforeEach(() => {
		openOAuthPopupMock.mockReset();
		Object.defineProperty(window, "location", {
			value: {
				origin: "https://fallback.example.com",
				assign: vi.fn(),
			},
			writable: true,
		});
	});

	afterEach(() => {
		vi.clearAllMocks();
	});

	it("renders a read-only callback URL and a Connect button when baseUrl is set", () => {
		renderForm({
			connectionId: 7,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: createMockConnectionsApi(),
		});

		const callback = screen.getByLabelText<HTMLInputElement>("Callback URL");
		expect(callback).toHaveAttribute("readonly");
		expect(callback.value).toBe(
			"https://lighthouse.example.com/api/oauth/callback",
		);

		expect(
			screen.getByRole("button", { name: /Connect/i }),
		).toBeInTheDocument();

		expect(screen.queryByLabelText("Client ID")).not.toBeInTheDocument();
		expect(screen.queryByLabelText("Client Secret")).not.toBeInTheDocument();
		expect(
			screen.queryByText(/Your callback URL may be incorrect/i),
		).not.toBeInTheDocument();
	});

	it("renders the BaseUrl warning Alert and falls back to window.location.origin when baseUrl is empty", () => {
		renderForm({
			connectionId: 7,
			providerKey: "jira.oauth",
			baseUrl: null,
			connectionsApi: createMockConnectionsApi(),
		});

		expect(
			screen.getByText(/Your callback URL may be incorrect/i),
		).toBeInTheDocument();
		expect(screen.getByText(/Lighthouse:BaseUrl/i)).toBeInTheDocument();

		const callback = screen.getByLabelText<HTMLInputElement>("Callback URL");
		expect(callback.value).toBe(
			"https://fallback.example.com/api/oauth/callback",
		);
	});

	it("asks to sign in at the saved connection and opens the OAuth popup with the authorization URL on Connect click", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		vi.mocked(signInPort.startSignIn).mockResolvedValue(
			"https://auth.atlassian.com/authorize?state=xyz",
		);
		openOAuthPopupMock.mockResolvedValue({
			status: "success",
			connectionId: 42,
		});

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
		});

		await user.click(screen.getByRole("button", { name: /Connect/i }));

		await waitFor(() => {
			expect(signInPort.startSignIn).toHaveBeenCalledWith(42);
		});

		await waitFor(() => {
			expect(openOAuthPopupMock).toHaveBeenCalledWith(
				"https://auth.atlassian.com/authorize?state=xyz",
			);
		});
	});

	it("invokes onConnect exactly once after the OAuth popup resolves with success", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		vi.mocked(signInPort.startSignIn).mockResolvedValue(
			"https://auth.atlassian.com/authorize?state=xyz",
		);
		openOAuthPopupMock.mockResolvedValue({
			status: "success",
			connectionId: 42,
		});
		const onConnect = vi.fn();

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
			onConnect,
		});

		await user.click(screen.getByRole("button", { name: /Connect/i }));

		await waitFor(() => {
			expect(onConnect).toHaveBeenCalledTimes(1);
		});
	});

	it("surfaces the popup-blocked alert and re-enables Connect when the browser blocks the OAuth popup", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		vi.mocked(signInPort.startSignIn).mockResolvedValue(
			"https://auth.atlassian.com/authorize?state=xyz",
		);
		openOAuthPopupMock.mockResolvedValue({ status: "popup_blocked" });
		const onConnect = vi.fn();

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
			onConnect,
		});

		await user.click(screen.getByRole("button", { name: /Connect/i }));

		await waitFor(() => {
			expect(screen.getByText(/blocked the OAuth popup/i)).toBeInTheDocument();
		});

		expect(onConnect).not.toHaveBeenCalled();
		expect(screen.getByRole("button", { name: /Connect/i })).toBeEnabled();
	});

	it("surfaces a cancellation notice inline and re-enables Connect when the user closes the OAuth popup", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		vi.mocked(signInPort.startSignIn).mockResolvedValue(
			"https://auth.atlassian.com/authorize?state=xyz",
		);
		openOAuthPopupMock.mockResolvedValue({ status: "cancelled" });
		const onConnect = vi.fn();

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
			onConnect,
		});

		await user.click(screen.getByRole("button", { name: /Connect/i }));

		await waitFor(() => {
			expect(screen.getByText(/cancelled/i)).toBeInTheDocument();
		});

		expect(onConnect).not.toHaveBeenCalled();
	});

	it("surfaces the IdP error reason inline when the OAuth popup resolves with error", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		vi.mocked(signInPort.startSignIn).mockResolvedValue(
			"https://auth.atlassian.com/authorize?state=xyz",
		);
		openOAuthPopupMock.mockResolvedValue({
			status: "error",
			reason: "invalid_grant",
		});
		const onConnect = vi.fn();

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
			onConnect,
		});

		await user.click(screen.getByRole("button", { name: /Connect/i }));

		await waitFor(() => {
			expect(screen.getByText(/invalid_grant/i)).toBeInTheDocument();
		});

		expect(onConnect).not.toHaveBeenCalled();
	});

	it("renders the ADO HTTPS warning when providerKey is ado.oauth and baseUrl is http", () => {
		renderForm({
			connectionId: 7,
			providerKey: "ado.oauth",
			baseUrl: "http://lighthouse.example.com",
			connectionsApi: createMockConnectionsApi(),
		});

		expect(
			screen.getByText(
				/Azure DevOps requires HTTPS callback URLs in production/i,
			),
		).toBeInTheDocument();

		expect(
			screen.queryByText(/Your callback URL may be incorrect/i),
		).not.toBeInTheDocument();
	});

	it("renders the BaseUrl warning regardless of OAuth provider when baseUrl is empty (regression)", () => {
		renderForm({
			connectionId: 7,
			providerKey: "ado.oauth",
			baseUrl: null,
			connectionsApi: createMockConnectionsApi(),
		});

		expect(
			screen.getByText(/Your callback URL may be incorrect/i),
		).toBeInTheDocument();
	});

	it("does NOT render the ADO HTTPS warning when providerKey is ado.oauth and baseUrl is https", () => {
		renderForm({
			connectionId: 7,
			providerKey: "ado.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: createMockConnectionsApi(),
		});

		expect(
			screen.queryByText(
				/Azure DevOps requires HTTPS callback URLs in production/i,
			),
		).not.toBeInTheDocument();
	});

	it("does NOT render the ADO HTTPS warning when providerKey is jira.oauth even with an http baseUrl", () => {
		renderForm({
			connectionId: 7,
			providerKey: "jira.oauth",
			baseUrl: "http://lighthouse.example.com",
			connectionsApi: createMockConnectionsApi(),
		});

		expect(
			screen.queryByText(
				/Azure DevOps requires HTTPS callback URLs in production/i,
			),
		).not.toBeInTheDocument();
	});

	it("disables Connect button while startSignIn is in flight", async () => {
		const user = userEvent.setup();
		const signInPort = createMockConnectionsApi();
		const pending = new Promise<string>(() => {
			// never resolves — keeps the request in flight for the duration of the test
		});
		vi.mocked(signInPort.startSignIn).mockReturnValue(pending);

		renderForm({
			connectionId: 42,
			providerKey: "jira.oauth",
			baseUrl: "https://lighthouse.example.com",
			connectionsApi: signInPort,
		});

		const button = screen.getByRole("button", { name: /Connect/i });
		expect(button).not.toBeDisabled();

		await user.click(button);

		await waitFor(() => {
			expect(button).toBeDisabled();
		});
	});
});
