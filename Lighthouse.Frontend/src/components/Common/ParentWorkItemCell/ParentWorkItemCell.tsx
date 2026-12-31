import { Box, Link } from "@mui/material";
import type React from "react";
import type { ParentWorkItem } from "../../../hooks/useParentWorkItems";
import type { IWorkItem } from "../../../models/WorkItem";
import { getWorkItemName } from "../../../utils/featureName";
import { parentAddress } from "./parentAddress";

interface ParentWorkItemCellProps {
	parentReference: string | null | undefined;
	parentMap: Map<string, ParentWorkItem>;
	/** The item whose parent is shown: its own link leads to a parent of which only the reference is known. */
	item: Pick<IWorkItem, "referenceId" | "url">;
}

export const NO_PARENT_TEXT = "No Parent";

/** The text a person reads for a parent: its title when known, else its reference, else "No Parent". */
export const parentWorkItemText = (
	parentReference: string | null | undefined,
	parentMap: Map<string, ParentWorkItem>,
): string => {
	if (!parentReference) return NO_PARENT_TEXT;
	const parentInfo = parentMap.get(parentReference);
	return parentInfo
		? getWorkItemName(parentInfo.name, parentInfo.referenceId)
		: parentReference;
};

const ParentWorkItemCell: React.FC<ParentWorkItemCellProps> = ({
	parentReference,
	parentMap,
	item,
}) => {
	if (!parentReference) {
		return <Box sx={{ color: "text.secondary" }}>{NO_PARENT_TEXT}</Box>;
	}

	const parentInfo = parentMap.get(parentReference);
	const address = parentInfo
		? parentInfo.url
		: parentAddress(item.url, item.referenceId, parentReference);
	const text = parentWorkItemText(parentReference, parentMap);

	if (!address) {
		return <Box>{text}</Box>;
	}

	return (
		<Box>
			<Link
				href={address}
				target="_blank"
				rel="noopener noreferrer"
				sx={{ textDecoration: "none" }}
			>
				{text}
			</Link>
		</Box>
	);
};

export default ParentWorkItemCell;
