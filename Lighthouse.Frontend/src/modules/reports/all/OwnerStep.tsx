import {
	Box,
	Button,
	Checkbox,
	CircularProgress,
	FormControlLabel,
	FormGroup,
	Link,
	Stack,
	Typography,
} from "@mui/material";
import type React from "react";
import { Link as RouterLink } from "react-router";
import { useWords } from "../../../hooks/useWords";
import type { UnitWordsOfEveryLevel } from "../../../models/Levels/wordsOfLevel";
import { isTauriEnv } from "../../../utils/tauri";
import {
	type IReportCreationOwner,
	MOST_PER_BULK_RUN,
	type OwnerLimitOf,
} from "../models/ReportsAcrossOwners";
import { ownerOfReport, ownerPathOf } from "../unit/reportOwner";

export const ownerKeyOf = (
	owner: Pick<IReportCreationOwner, "ownerLevel" | "ownerId">,
): string => `${owner.ownerLevel}:${owner.ownerId}`;

/** Id of the message the disabled Create button points at while too many owners are picked. */
export const OVER_THE_CEILING_ID = "owners-over-the-ceiling";

export const isOverTheCeiling = (pickedCount: number): boolean =>
	pickedCount > MOST_PER_BULK_RUN;

const settingsPathOf = (owner: IReportCreationOwner): string =>
	`${ownerPathOf(ownerOfReport(owner))}/settings`;

/** Said wherever the reader has no unit to create a report on. */
export const notAdminOfAnyOwner = (
	everyUnit: UnitWordsOfEveryLevel | undefined,
): string => `You are not Admin of any ${everyUnit?.singularOr ?? "Unit"}.`;

/**
 * In a browser the owner's settings open in a new tab, so the wizard keeps what the reader has entered. The desktop
 * app opens no second window, so there the link moves within the app instead.
 */
const SettingsLink: React.FC<Readonly<{ owner: IReportCreationOwner }>> = ({
	owner,
}) => {
	const name = `Open ${owner.ownerName} settings`;
	return isTauriEnv() ? (
		<Link component={RouterLink} to={settingsPathOf(owner)}>
			{name}
		</Link>
	) : (
		<Link
			href={settingsPathOf(owner)}
			target="_blank"
			rel="noopener noreferrer"
		>
			{name}
		</Link>
	);
};

/** Whether the owners to pick from are known: still on their way, could not be loaded, or here. */
export type OwnersStatus = "loading" | "failed" | "ready";

/** The owners on one level that may be picked, in the order they are listed and sent. */
export interface OwnersOnLevel {
	level: number;
	owners: readonly IReportCreationOwner[];
}

interface OwnerStepProps {
	ownersStatus: OwnersStatus;
	onRetry: () => void;
	/** One per level that holds an owner to pick, the top level first. */
	groups: readonly OwnersOnLevel[];
	picked: ReadonlySet<string>;
	limitOf: OwnerLimitOf;
	onToggle: (owner: IReportCreationOwner) => void;
	onSelectAll: (owners: readonly IReportCreationOwner[]) => void;
	stepNumber: number;
	stepCount: number;
	disabled: boolean;
}

interface OwnerGroupProps {
	heading: string;
	owners: readonly IReportCreationOwner[];
	picked: ReadonlySet<string>;
	limitOf: OwnerLimitOf;
	onToggle: (owner: IReportCreationOwner) => void;
	onSelectAll: (owners: readonly IReportCreationOwner[]) => void;
	disabled: boolean;
}

const OwnerGroup: React.FC<Readonly<OwnerGroupProps>> = ({
	heading,
	owners,
	picked,
	limitOf,
	onToggle,
	onSelectAll,
	disabled,
}) => (
	<FormGroup role="group" aria-label={heading}>
		<Box
			sx={{
				display: "flex",
				justifyContent: "space-between",
				alignItems: "center",
			}}
		>
			<Typography variant="subtitle1">{heading}</Typography>
			<Button
				size="small"
				disabled={disabled}
				aria-label={`Select all ${heading}`}
				onClick={() => onSelectAll(owners)}
			>
				Select all
			</Button>
		</Box>
		{owners.map((owner) => {
			const limit = limitOf(owner);
			const limitId = `owner-limit-${ownerKeyOf(owner)}`;
			return (
				<Box key={ownerKeyOf(owner)}>
					<FormControlLabel
						label={owner.ownerName}
						control={
							<Checkbox
								checked={picked.has(ownerKeyOf(owner))}
								disabled={disabled || limit !== null}
								onChange={() => onToggle(owner)}
								slotProps={{
									input: {
										"aria-label": owner.ownerName,
										"aria-describedby": limit === null ? undefined : limitId,
									},
								}}
							/>
						}
					/>
					{limit !== null && (
						<Typography variant="body2" color="text.secondary" sx={{ pl: 4 }}>
							<span id={limitId}>
								{`Kept history starts ${limit.keptSince}; ${limit.window} starts ${limit.windowStarts}.`}
							</span>{" "}
							<SettingsLink owner={owner} />
						</Typography>
					)}
				</Box>
			);
		})}
	</FormGroup>
);

type OwnerListProps = Omit<
	OwnerStepProps,
	"ownersStatus" | "onRetry" | "stepNumber" | "stepCount"
>;

const OwnerList: React.FC<Readonly<OwnerListProps>> = ({
	groups,
	...group
}) => {
	const { unitNoun } = useWords();
	const pickedCount = groups
		.flatMap(({ owners }) => owners)
		.filter((owner) => group.picked.has(ownerKeyOf(owner))).length;

	return (
		<>
			{groups.map(({ level, owners }) => (
				<OwnerGroup
					key={level}
					heading={unitNoun(level).unitPlural}
					owners={owners}
					{...group}
				/>
			))}
			<Typography variant="body2" color="text.secondary">
				Only the units you are Admin of are listed.
			</Typography>
			{isOverTheCeiling(pickedCount) && (
				<Typography
					id={OVER_THE_CEILING_ID}
					role="alert"
					color="error"
					align="right"
				>
					{`Pick at most ${MOST_PER_BULK_RUN}.`}
				</Typography>
			)}
		</>
	);
};

const OwnerStep: React.FC<Readonly<OwnerStepProps>> = ({
	ownersStatus,
	onRetry,
	stepNumber,
	stepCount,
	...list
}) => {
	const { everyUnit } = useWords();
	const noOwners = list.groups.length === 0;
	const ownersName = everyUnit?.plural ?? "Units";

	return (
		<Stack spacing={2}>
			<Typography variant="h6" component="h3">
				{`Step ${stepNumber} of ${stepCount} — Who gets this report?`}
			</Typography>
			{ownersStatus === "loading" && (
				<CircularProgress aria-label={`Loading your ${ownersName}`} />
			)}
			{ownersStatus === "failed" && (
				<Box sx={{ display: "flex", alignItems: "center", gap: 2 }}>
					<Typography role="alert">{`Your ${ownersName} couldn't be loaded.`}</Typography>
					<Button onClick={onRetry}>Retry</Button>
				</Box>
			)}
			{ownersStatus === "ready" && noOwners && (
				<Typography>{notAdminOfAnyOwner(everyUnit)}</Typography>
			)}
			{ownersStatus === "ready" && !noOwners && <OwnerList {...list} />}
		</Stack>
	);
};

export default OwnerStep;
