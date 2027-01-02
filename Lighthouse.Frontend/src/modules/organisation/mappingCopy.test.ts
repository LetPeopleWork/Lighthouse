import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { WorkTrackingSystemConnection } from "../../models/WorkTracking/WorkTrackingSystemConnection";
import CopyMappingDialog from "../../pages/Settings/Organization/CopyMappingDialog";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../services/TerminologyContext";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

interface Sent {
	query: string;
	variables: Record<string, unknown>;
}

const TARGET = 4;
const SOURCE = 7;
const COULD_NOT_COPY = "Could not copy. Try again.";

const aLevel = (level: number, unitSingular: string, itemSingular: string) => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural: `${unitSingular}s`,
	itemSingular,
	itemPlural: `${itemSingular}s`,
	unitCount: 1,
});

const thePreview = {
	targetConnectionId: TARGET,
	sourceConnectionId: SOURCE,
	targetVersion: "target-v3",
	sourceVersion: "source-v8",
	levels: [
		{
			level: 1,
			unitCount: 2,
			types: [
				{ name: "Story", onBothLevels: false },
				{ name: "Bug", onBothLevels: true },
			],
		},
		{
			level: 2,
			unitCount: 0,
			types: [
				{ name: "Epic", onBothLevels: false },
				{ name: "Bug", onBothLevels: true },
			],
		},
	],
	removed: [{ level: 1, type: "Spike" }],
	stopReading: [
		{ level: 1, number: 11, name: "Platform Team", types: ["Spike"] },
		{ level: 1, number: 12, name: "Ops Team", types: ["Spike"] },
	],
	leftWithNone: [{ level: 1, number: 12, name: "Ops Team" }],
	alreadyTheSame: false,
};

const asked: Sent[] = [];
const restAsked: string[] = [];
let preview: unknown;
let previewRefusal: { reason: string; message: string } | null;
let copyRefusal: { reason: string; message: string } | null;

const answerTo = ({ query }: Sent) => {
	if (/\bcopyMapping\b/.test(query)) {
		return { data: { copyMapping: { refusal: copyRefusal } } };
	}
	if (/\bmappingCopyPreview\b/.test(query)) {
		return {
			data: {
				mappingCopyPreview: {
					preview: previewRefusal ? null : preview,
					refusal: previewRefusal,
				},
			},
		};
	}
	if (/\{\s*levels\b/.test(query)) {
		return {
			data: {
				levels: [aLevel(1, "Squad", "Task"), aLevel(2, "Tribe", "Epic")],
			},
		};
	}
	if (/\{\s*terminology\b/.test(query)) {
		return { data: { terminology: [] } };
	}
	return { errors: [{ message: "Unexpected Execution Error" }] };
};

beforeEach(() => {
	asked.length = 0;
	restAsked.length = 0;
	preview = thePreview;
	previewRefusal = null;
	copyRefusal = null;
	vi.spyOn(console, "error").mockImplementation(() => {});
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		const answer = {
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		};
		if (url === "/graphql") {
			const sent: Sent = JSON.parse(config.data);
			asked.push(sent);
			return Promise.resolve({
				...answer,
				data: JSON.stringify(answerTo(sent)),
			});
		}
		restAsked.push(url);
		return Promise.reject(
			new AxiosError("Not found", "ERR_BAD_REQUEST", config, null, {
				...answer,
				status: 404,
				data: "",
			}),
		);
	});
});

const sentFor = (field: string) =>
	asked
		.filter(({ query }) => new RegExp(`\\b${field}\\b`).test(query))
		.map(({ variables }) => variables);

const askedOverRest = () =>
	restAsked.filter((url) => url.startsWith("/connection-mappings"));

const aConnection = (id: number, name: string) =>
	Object.assign(
		new WorkTrackingSystemConnection({
			id,
			name,
			workTrackingSystem: "Jira",
			options: [],
		}),
		{ usedBy: { levels: [] }, writeBackMappingDefinitions: [] },
	);

const openTheDialog = () => {
	const onCopied = vi.fn();
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const wrapper = ({ children }: { children?: ReactNode }) =>
		createElement(
			QueryClientProvider,
			{ client: queryClient },
			createElement(
				ApiServiceContext.Provider,
				{ value: getApiServices() },
				createElement(TerminologyProvider, null, children),
			),
		);
	render(
		createElement(CopyMappingDialog, {
			open: true,
			target: aConnection(TARGET, "Jira writeback"),
			sources: [aConnection(SOURCE, "Jira production")],
			onClose: vi.fn(),
			onCopied,
		}),
		{ wrapper },
	);
	return { onCopied };
};

const theCopyButton = () =>
	screen.getByRole("button", { name: "Copy mapping" });

describe("copying the mapping of a connection", () => {
	it("shows what would change and copies with both versions and the named units", async () => {
		const { onCopied } = openTheDialog();

		await screen.findByText("Squad level: Story, Bug");
		for (const line of [
			"Squad level: Story, Bug",
			"Tribe level: Epic, Bug",
			"Removed: Spike (Squad level)",
			"Platform Team stops reading Spike.",
			"Ops Team stops reading Spike.",
			"Ops Team reads no Work Item types and is not refreshed until one is ticked.",
			"Bug is on two levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each Squad's and Tribe's query decides which Bug items it reads.",
		]) {
			expect(screen.getByText(line)).toBeInTheDocument();
		}
		expect(screen.queryByText(/Platform Team reads no/)).toBeNull();
		fireEvent.click(theCopyButton());

		await waitFor(() => expect(onCopied).toHaveBeenCalledTimes(1));
		expect(sentFor("mappingCopyPreview")).toEqual([
			{ connectionId: TARGET, from: SOURCE },
		]);
		expect(sentFor("copyMapping")).toEqual([
			{
				connectionId: TARGET,
				from: SOURCE,
				targetVersion: "target-v3",
				sourceVersion: "source-v8",
				confirmedUnits: [
					{ level: 1, number: 11 },
					{ level: 1, number: 12 },
				],
			},
		]);
		expect(askedOverRest()).toEqual([]);
	});

	it("offers no copy when the mapping is already the same", async () => {
		preview = {
			...thePreview,
			removed: [],
			stopReading: [],
			leftWithNone: [],
			alreadyTheSame: true,
		};
		openTheDialog();

		expect(
			await screen.findByText("The mapping is already the same."),
		).toBeInTheDocument();
		expect(theCopyButton()).toBeDisabled();
	});

	it("says it could not copy when the preview is refused", async () => {
		previewRefusal = {
			reason: "NOT_ACCEPTED",
			message:
				"Copy a mapping only from a connection to the same kind of tracker.",
		};
		openTheDialog();

		expect(await screen.findByText(COULD_NOT_COPY)).toBeInTheDocument();
		expect(theCopyButton()).toBeDisabled();
		expect(askedOverRest()).toEqual([]);
	});

	it("says it could not copy when the copy is refused, and reads the preview again", async () => {
		copyRefusal = {
			reason: "CHANGED_MEANWHILE",
			message: "The mapping or the units reading it changed since you looked.",
		};
		const { onCopied } = openTheDialog();
		await screen.findByText("Platform Team stops reading Spike.");

		fireEvent.click(theCopyButton());

		expect(await screen.findByText(COULD_NOT_COPY)).toBeInTheDocument();
		await waitFor(() => expect(sentFor("mappingCopyPreview")).toHaveLength(2));
		expect(onCopied).not.toHaveBeenCalled();
		expect(askedOverRest()).toEqual([]);
	});
});
