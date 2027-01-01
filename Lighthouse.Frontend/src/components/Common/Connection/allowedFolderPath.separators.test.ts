import { expect, it } from "vitest";
import { putTogether, takeApart } from "./allowedFolderPath";

it("takes a colon in the name of a Linux folder for no Windows drive", () => {
	expect(putTogether({ allowedFolder: "/srv/b:c", inside: "cards" })).toBe(
		"/srv/b:c/cards",
	);
});

it("finds no allowed folder for a Windows folder on another drive", () => {
	expect(
		takeApart(String.raw`D:\Repos\backlog`, [String.raw`C:\Repos`]),
	).toBeNull();
});
