import { describe, expect, it } from "vitest";

type ParentAddress = (
	itemUrl: string | null | undefined,
	itemReference: string,
	parentReference: string,
) => string | null | undefined;

// Looked up rather than imported, so that a rule that is not there yet fails a check instead of the whole file.
const modules = import.meta.glob<{ parentAddress?: ParentAddress }>(
	"./parentAddress.ts",
	{ eager: true },
);

const addressOfTheParent = (
	itemUrl: string | null | undefined,
	itemReference: string,
	parentReference: string,
): string | null =>
	modules["./parentAddress.ts"]?.parentAddress?.(
		itemUrl,
		itemReference,
		parentReference,
	) ?? null;

describe("The address of a parent known only by its reference", () => {
	it.each([
		{
			link: "that ends with a key",
			itemUrl: "https://tracker.example.com/browse/NEON-12",
			item: "NEON-12",
			parent: "MOSS-3",
			address: "https://tracker.example.com/browse/MOSS-3",
		},
		{
			link: "that ends with a number",
			itemUrl: "https://tracker.example.com/garden/_workitems/edit/4711",
			item: "4711",
			parent: "98",
			address: "https://tracker.example.com/garden/_workitems/edit/98",
		},
		{
			link: "without encryption that carries the reference as a parameter",
			itemUrl: "http://tracker.example.com/show?id=4711",
			item: "4711",
			parent: "98",
			address: "http://tracker.example.com/show?id=98",
		},
		{
			link: "that has the reference in more than one place",
			itemUrl: "https://tracker.example.com/boards/12/items/12",
			item: "12",
			parent: "7",
			address: "https://tracker.example.com/boards/12/items/7",
		},
	])(
		"takes the place of the item's own reference in a link $link",
		({ itemUrl, item, parent, address }) => {
			expect(
				addressOfTheParent(itemUrl, item, parent),
				`WHAT: the parent ${parent} has another address than ${address}, or none. WHY: its reference is all a reader has to open it in the tracker. HOW: put the parent's reference in place of the item's own at the end of the item's link.`,
			).toBe(address);
		},
	);

	it.each([
		{
			link: "ends with a longer number",
			itemUrl: "https://tracker.example.com/edit/4711",
			item: "11",
		},
		{
			link: "ends with a longer key",
			itemUrl: "https://tracker.example.com/browse/XNEON-12",
			item: "NEON-12",
		},
		{
			link: "goes on after the reference",
			itemUrl: "https://tracker.example.com/issue/NEON-12/details",
			item: "NEON-12",
		},
		{
			link: "is missing",
			itemUrl: null,
			item: "NEON-12",
		},
		{
			link: "belongs to an item without a reference",
			itemUrl: "https://tracker.example.com/browse/",
			item: "",
		},
		{
			link: "is the bare reference",
			itemUrl: "NEON-12",
			item: "NEON-12",
		},
		{
			link: "runs a script, in whatever letter case",
			itemUrl: "JavaScript:open(1)//NEON-12",
			item: "NEON-12",
		},
		{
			link: "carries a page of its own",
			itemUrl: "data:text/html,garden/NEON-12",
			item: "NEON-12",
		},
	])("is not made up when the item's link $link", ({ itemUrl, item }) => {
		expect(
			addressOfTheParent(itemUrl, item, "MOSS-3"),
			"WHAT: an address was made from a link that says nothing about the parent's. WHY: a reader would be sent to a wrong page. HOW: answer no address, so that the reference stays plain text.",
		).toBeNull();
	});
});
