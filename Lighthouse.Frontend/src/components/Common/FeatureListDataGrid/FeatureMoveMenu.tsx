import MoreVertIcon from "@mui/icons-material/MoreVert";
import { IconButton, Menu, MenuItem, Typography } from "@mui/material";
import type React from "react";
import { useState } from "react";
import { useWords } from "../../../hooks/useWords";
import type { IFeature } from "../../../models/Feature";
import type {
	FeatureMoveGate,
	FeatureMoveTarget,
} from "../../../models/FeatureOrdering";
import { LEVEL_ABOVE_THE_LEAF_UNITS } from "../../../models/Mapping/UnitLevel";

/**
 * The row action menu behind the four move gestures. It renders enabled or disabled from a verdict it
 * is **given**, never one it derives: the natural client-side expression
 * `projects.every(p => isPortfolioAdmin(p.id))` fails open twice — `projects` is already read-filtered,
 * and `every` is vacuously true on the empty array an orphan Feature produces.
 */
export interface FeatureMoveMenuProps {
	feature: IFeature;
	/** Resolved once, by `useFeatureOrdering`. This component asks no further questions. */
	gate: FeatureMoveGate;
	onMove: (target: FeatureMoveTarget) => Promise<void>;
	/**
	 * The rows either side of this one as the user sees them. Hidden Done Features and rows the grid
	 * filtered out are jumped, not landed on, so the neighbours are the *visible* ones.
	 */
	visibleNeighbours: {
		firstId?: number;
		previousId?: number;
		nextId?: number;
	};
}

// Announced, not shown: the outcome is already visible to anyone who can see the list re-sort.
const visuallyHidden: React.CSSProperties = {
	position: "absolute",
	width: 1,
	height: 1,
	overflow: "hidden",
	clip: "rect(0 0 0 0)",
	whiteSpace: "nowrap",
};

interface Gesture {
	label: string;
	target?: FeatureMoveTarget;
}

const FeatureMoveMenu: React.FC<FeatureMoveMenuProps> = ({
	feature,
	gate,
	onMove,
	visibleNeighbours,
}) => {
	const { unit, everyUpperUnit, itemNoun } = useWords();

	const [anchor, setAnchor] = useState<HTMLElement | null>(null);
	const [announcement, setAnnouncement] = useState("");

	// An instance that does not order its own Features has no move actions at all, rather than four
	// greyed-out ones explaining a capability it does not have.
	if (
		!gate.enabled &&
		(gate.reason === "not-premium" || gate.reason === "policy-off")
	) {
		return null;
	}

	const level = feature.level ?? LEVEL_ABOVE_THE_LEAF_UNITS;
	const refusal = gate.enabled
		? null
		: refusalText(gate, feature.name, {
				item: itemNoun(level).itemSingular,
				unit: unit(level)?.unitSingular,
				// Only the unit that holds an item says which level it is on, so without one it can be on any of them.
				missingUnit:
					feature.level === undefined
						? everyUpperUnit?.singularOr
						: unit(level)?.unitSingular,
			});

	const gestures: Gesture[] = [
		{
			label: "Move to Top",
			target:
				visibleNeighbours.firstId === undefined
					? undefined
					: { beforeFeatureId: visibleNeighbours.firstId },
		},
		{
			label: "Move Up",
			target:
				visibleNeighbours.previousId === undefined
					? undefined
					: { beforeFeatureId: visibleNeighbours.previousId },
		},
		{
			label: "Move Down",
			target:
				visibleNeighbours.nextId === undefined
					? undefined
					: { afterFeatureId: visibleNeighbours.nextId },
		},
		{ label: "Move to Bottom", target: { beforeFeatureId: null } },
	];

	const choose = async (gesture: Gesture) => {
		if (refusal !== null || gesture.target === undefined) {
			return;
		}

		setAnchor(null);
		await onMove(gesture.target);
		setAnnouncement(`${feature.name} — ${gesture.label.toLowerCase()}`);
	};

	return (
		<>
			<IconButton
				size="small"
				aria-label={`Move ${feature.name}`}
				onClick={(event) => setAnchor(event.currentTarget)}
			>
				<MoreVertIcon fontSize="small" />
			</IconButton>

			<Menu
				anchorEl={anchor}
				open={anchor !== null}
				onClose={() => setAnchor(null)}
			>
				{refusal !== null && (
					<Typography
						variant="caption"
						sx={{ display: "block", px: 2, py: 1, maxWidth: 320 }}
						color="text.secondary"
					>
						{refusal}
					</Typography>
				)}

				{gestures.map((gesture) => (
					<MenuItem
						key={gesture.label}
						// Deliberately aria-disabled rather than `disabled`: a disabled element fires no
						// events, so it carries no tooltip and a screen reader skips the very sentence that
						// explains the refusal.
						aria-disabled={refusal !== null || gesture.target === undefined}
						title={refusal ?? undefined}
						sx={refusal === null ? undefined : { opacity: 0.5 }}
						onClick={() => choose(gesture)}
					>
						{gesture.label}
					</MenuItem>
				))}
			</Menu>

			{/* The grid re-sorts itself silently, which tells a screen-reader user nothing at all. */}
			<output aria-live="polite" style={visuallyHidden}>
				{announcement}
			</output>
		</>
	);
};

const refusalText = (
	gate: Exclude<FeatureMoveGate, { enabled: true }>,
	name: string,
	words: Readonly<{
		item: string;
		unit: string | undefined;
		missingUnit: string | undefined;
	}>,
): string => {
	if (gate.reason === "sorted") {
		return `Sorting by a column decides this list's order, so up and down have no meaning here. Sort by position to move ${name}.`;
	}

	if (gate.reason === "orphan") {
		const place = words.missingUnit ? `to no ${words.missingUnit}` : "nowhere";
		return `${name} belongs ${place}, so nobody can decide where it sits.`;
	}

	if (gate.blockingPortfolios.length > 0) {
		return `${name} is also worked on in ${gate.blockingPortfolios.join(", ")}, which you do not run. Moving it would re-sequence their delivery too.`;
	}

	const place = words.unit ? `in a ${words.unit}` : "somewhere";
	return `This ${words.item} is also worked on ${place} you do not run, so moving it would re-sequence somebody else's delivery.`;
};

export default FeatureMoveMenu;
