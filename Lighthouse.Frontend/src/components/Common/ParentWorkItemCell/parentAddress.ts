// A web page with something after the server name, up to a character that starts a new part of the address.
// After any other character, "NEON-" before "12" for instance, the reference may be the tail of a longer one.
const LEADS_UP_TO_A_WHOLE_REFERENCE = /^https?:\/\/[^/?#]+[/?#](?:.*[/?#=])?$/i;

/**
 * Where the tracker shows a parent of which only the reference is known: the item's own link, with the
 * parent's reference in place of the item's. Null when the item's link does not end with its reference.
 */
export const parentAddress = (
	itemUrl: string | null | undefined,
	itemReference: string,
	parentReference: string,
): string | null => {
	if (!itemReference || !itemUrl?.endsWith(itemReference)) {
		return null;
	}

	const beforeTheReference = itemUrl.slice(
		0,
		itemUrl.length - itemReference.length,
	);
	return LEADS_UP_TO_A_WHOLE_REFERENCE.test(beforeTheReference)
		? `${beforeTheReference}${encodeURIComponent(parentReference)}`
		: null;
};
