import { describe, expect, it } from "vitest";
import { putTogether, takeApart } from "./allowedFolderPath";

const REPOS = "/storage/repos";
const WINDOWS_REPOS = String.raw`C:\Repos`;

describe("the folder of a connection in the two fields of the form", () => {
	it.each([
		{ kind: "the allowed folder itself", path: REPOS, inside: "" },
		{
			kind: "a folder far below it",
			path: "/storage/repos/team/backlog",
			inside: "team/backlog",
		},
		{
			kind: "a path that is still being typed",
			path: "/storage/repos/team/",
			inside: "team/",
		},
		{
			kind: "a folder that two allowed ones hold",
			path: "/storage/repos/backlog/cards",
			allowed: [REPOS, "/storage/repos/backlog", "/storage"],
			allowedFolder: "/storage/repos/backlog",
			inside: "cards",
		},
		{
			kind: "a folder below the root",
			path: "/storage/repos",
			allowed: ["/"],
			allowedFolder: "/",
			inside: "storage/repos",
		},
		{
			kind: "a Windows folder",
			path: String.raw`C:\Repos\team\backlog`,
			allowed: [WINDOWS_REPOS],
			allowedFolder: WINDOWS_REPOS,
			inside: String.raw`team\backlog`,
		},
		{
			kind: "a folder on a whole Windows drive",
			path: String.raw`D:\backlog`,
			allowed: ["D:\\"],
			allowedFolder: "D:\\",
			inside: "backlog",
		},
		{
			kind: "a Windows network folder",
			path: String.raw`\\server\share\backlog`,
			allowed: [String.raw`\\server\share`],
			allowedFolder: String.raw`\\server\share`,
			inside: "backlog",
		},
	])(
		"takes $kind apart and puts the same path together again",
		({ path, allowed = [REPOS], allowedFolder = REPOS, inside }) => {
			const fields = { allowedFolder, inside };

			expect(takeApart(path, allowed)).toEqual(fields);
			expect(putTogether(fields)).toBe(path);
		},
	);

	it("finds the allowed Windows folder whatever the case of its letters", () => {
		expect(takeApart(String.raw`c:\repos\Backlog`, [WINDOWS_REPOS])).toEqual({
			allowedFolder: WINDOWS_REPOS,
			inside: "Backlog",
		});
	});

	it.each([
		["beside the allowed one with the same beginning", "/storage/repos-old"],
		["above the allowed one", "/storage"],
		["in other letters than the allowed one", "/storage/Repos/backlog"],
	])("finds no allowed folder for one %s", (_, path) => {
		expect(takeApart(path, [REPOS])).toBeNull();
	});
});
