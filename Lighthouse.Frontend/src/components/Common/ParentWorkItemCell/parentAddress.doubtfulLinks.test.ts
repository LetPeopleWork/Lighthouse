import { describe, expect, it } from "vitest";
import { parentAddress } from "./parentAddress";

describe("The address of a parent, made from the item's own link", () => {
	it.each([
		{
			link: "may name a longer key, joined by a hyphen",
			itemUrl: "https://tracker.example.com/browse/NEON-12",
		},
		{
			link: "may name a longer key, joined by an underscore",
			itemUrl: "https://tracker.example.com/browse/NEON_12",
		},
		{
			link: "has the reference as the name of the server",
			itemUrl: "https://12",
		},
		{
			link: "has the reference at the end of the name of the server",
			itemUrl: "https://garden12",
		},
		{
			link: "runs a script that names a web address",
			itemUrl: 'javascript:open("https://tracker.example.com/")//12',
		},
	])("is left out when the link $link", ({ itemUrl }) => {
		expect(parentAddress(itemUrl, "12", "7")).toBeNull();
	});

	it.each([
		{
			mark: "the name of the server",
			itemUrl: "https://tracker.example.com/12",
			address: "https://tracker.example.com/7",
		},
		{
			mark: "a question mark",
			itemUrl: "https://tracker.example.com/show?12",
			address: "https://tracker.example.com/show?7",
		},
		{
			mark: "a hash",
			itemUrl: "https://tracker.example.com/board#12",
			address: "https://tracker.example.com/board#7",
		},
	])("is made when the reference follows $mark", ({ itemUrl, address }) => {
		expect(parentAddress(itemUrl, "12", "7")).toBe(address);
	});

	it("carries a parent's reference that an address cannot hold as it is", () => {
		expect(
			parentAddress("https://tracker.example.com/items/12", "12", "Moss 3/#4"),
		).toBe("https://tracker.example.com/items/Moss%203%2F%234");
	});
});
