import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { ConnectionsApi } from "../ConnectionsApi";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

beforeEach(() => {
	server.mockReset();
});

const theServerAnswers = (data: unknown) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify({ data }),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		}),
	);

const whatWasSent = (): { query: string; variables: unknown } =>
	JSON.parse(server.mock.lastCall?.[0].data);

it("reads the allowed folders in the order of the server", async () => {
	theServerAnswers({ allowedCardFolders: ["/storage/repos", "/mnt/cards"] });

	await expect(new ConnectionsApi().getAllowedCardFolders()).resolves.toEqual([
		"/storage/repos",
		"/mnt/cards",
	]);
});

it.each(["addAllowedCardFolder", "removeAllowedCardFolder"] as const)(
	"sends one folder with %s and hands on the list afterwards",
	async (change) => {
		theServerAnswers({ [change]: { folders: ["/mnt/cards"], refusal: null } });

		await expect(
			new ConnectionsApi()[change]("/storage/repos"),
		).resolves.toEqual(["/mnt/cards"]);

		expect(whatWasSent().query).toMatch(/^\s*mutation/);
		expect(whatWasSent().query).toContain(`${change}(`);
		expect(whatWasSent().variables).toEqual({ folder: "/storage/repos" });
	},
);

it("fails with the server's sentence when a folder is refused, so that a refusal cannot be taken for a success", async () => {
	const message =
		"Lighthouse has no right to read the folder '/storage/private'.";
	theServerAnswers({
		addAllowedCardFolder: {
			folders: ["/storage/repos"],
			refusal: { message },
		},
	});

	const failure = await new ConnectionsApi()
		.addAllowedCardFolder("/storage/private")
		.catch((error: unknown) => error);

	expect(failure).toBeInstanceOf(ApiError);
	expect(failure).toMatchObject({ message });
});
