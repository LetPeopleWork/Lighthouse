import DeleteIcon from "@mui/icons-material/Delete";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import IconButton from "@mui/material/IconButton";
import MenuItem from "@mui/material/MenuItem";
import Stack from "@mui/material/Stack";
import TextField from "@mui/material/TextField";
import Tooltip from "@mui/material/Tooltip";
import type React from "react";
import type { UnitChoice } from "../../../hooks/useUnitLists";
import type {
	ApiKeyScopeRole,
	ApiKeyScopeType,
} from "../../../models/ApiKey/ApiKey";
import type { ILevel } from "../../../models/Levels/Level";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";

export interface IScopeRow {
	role?: ApiKeyScopeRole;
	scopeType?: ApiKeyScopeType;
	/** The level of the unit the row names; absent for System. */
	level?: number;
	scopeId?: number;
}

export interface IScopeRowListProps {
	rows: IScopeRow[];
	onChange: (rows: IScopeRow[]) => void;
	/** The levels to offer, from the level where the work is done upward. */
	levels: ILevel[];
	unitsOfLevel: Map<number, UnitChoice[]>;
}

type AccessLabel = "Read access" | "Write access" | "System administrator";

const SYSTEM: ApiKeyScopeType = "System";

// Older servers and clients still read a unit scope by its kind, so the wire keeps naming it beside the level.
const unitKindOfLevel = (level: number): ApiKeyScopeType =>
	level === TEAM_LEVEL ? "Team" : "Portfolio";

const isUnitRow = (row: IScopeRow): boolean => row.level !== undefined;

export const scopeTypeValueOf = (row: IScopeRow): string => {
	if (isUnitRow(row)) return String(row.level);
	return row.scopeType === SYSTEM ? SYSTEM : "";
};

export const accessLabelsFor = (row: IScopeRow): AccessLabel[] => {
	if (isUnitRow(row)) return ["Read access", "Write access"];
	if (row.scopeType === SYSTEM) return ["System administrator"];
	return [];
};

export const accessLabelToWireRole = (
	label: AccessLabel,
	row: IScopeRow,
): ApiKeyScopeRole | undefined => {
	if (label === "System administrator" && row.scopeType === SYSTEM) {
		return "SystemAdmin";
	}
	if (!isUnitRow(row)) return undefined;
	if (label === "Read access") return "Viewer";
	if (label === "Write access") return "UnitAdmin";
	return undefined;
};

export const wireRoleToAccessLabel = (
	role: ApiKeyScopeRole | undefined,
): AccessLabel | "" => {
	if (role === "SystemAdmin") return "System administrator";
	if (role === "Viewer") return "Read access";
	if (role === "UnitAdmin" || role === "TeamAdmin" || role === "PortfolioAdmin")
		return "Write access";
	return "";
};

export const scopeTypeChoice = (value: string): Partial<IScopeRow> => {
	if (value === SYSTEM) return { scopeType: SYSTEM, level: undefined };
	const level = Number(value);
	return { scopeType: unitKindOfLevel(level), level };
};

const updateRow = (
	rows: IScopeRow[],
	index: number,
	patch: Partial<IScopeRow>,
): IScopeRow[] =>
	rows.map((row, rowIndex) =>
		rowIndex === index ? { ...row, ...patch } : row,
	);

const removeRowAt = (rows: IScopeRow[], index: number): IScopeRow[] =>
	rows.filter((_, rowIndex) => rowIndex !== index);

const appendEmptyRow = (rows: IScopeRow[]): IScopeRow[] => [...rows, {}];

const ScopeRowList: React.FC<IScopeRowListProps> = ({
	rows,
	onChange,
	levels,
	unitsOfLevel,
}) => {
	const handleRoleChange = (index: number, value: string) => {
		const row = rows[index];
		const role = accessLabelToWireRole(value as AccessLabel, row);
		onChange(updateRow(rows, index, { role }));
	};

	const handleScopeTypeChange = (index: number, value: string) => {
		onChange(
			updateRow(rows, index, {
				...scopeTypeChoice(value),
				role: undefined,
				scopeId: undefined,
			}),
		);
	};

	const handleScopeIdChange = (index: number, value: string) => {
		const parsed = value === "" ? undefined : Number(value);
		onChange(updateRow(rows, index, { scopeId: parsed }));
	};

	const handleRemove = (index: number) => {
		onChange(removeRowAt(rows, index));
	};

	const handleAdd = () => {
		onChange(appendEmptyRow(rows));
	};

	return (
		<Box data-testid="scope-row-list">
			<Stack spacing={2}>
				{rows.map((row, index) => {
					const rowKey = `scope-row-${index}`;
					const targets =
						row.level === undefined ? [] : (unitsOfLevel.get(row.level) ?? []);
					const targetDisabled = !isUnitRow(row);
					const roleOptions = accessLabelsFor(row);
					const roleDisabled = roleOptions.length === 0;
					const roleValue = wireRoleToAccessLabel(row.role);

					return (
						<Stack
							key={rowKey}
							direction="row"
							spacing={1}
							sx={{ alignItems: "center" }}
							data-testid={`scope-row-${index}`}
						>
							<TextField
								select
								label="Scope type"
								value={scopeTypeValueOf(row)}
								onChange={(event) =>
									handleScopeTypeChange(index, event.target.value)
								}
								size="small"
								sx={{ minWidth: 140 }}
								slotProps={{
									htmlInput: { "data-testid": `scope-row-${index}-scope-type` },
								}}
							>
								<MenuItem value={SYSTEM}>{SYSTEM}</MenuItem>
								{levels.map((level) => (
									<MenuItem key={level.level} value={String(level.level)}>
										{level.unitSingular}
									</MenuItem>
								))}
							</TextField>
							<TextField
								select
								label="Access"
								value={roleValue}
								onChange={(event) =>
									handleRoleChange(index, event.target.value)
								}
								size="small"
								sx={{ minWidth: 200 }}
								disabled={roleDisabled}
								slotProps={{
									htmlInput: { "data-testid": `scope-row-${index}-role` },
								}}
							>
								{roleOptions.map((label) => (
									<MenuItem key={label} value={label}>
										{label}
									</MenuItem>
								))}
							</TextField>
							<TextField
								select
								label="Target"
								value={
									row.scopeId !== undefined && row.scopeId !== null
										? String(row.scopeId)
										: ""
								}
								onChange={(event) =>
									handleScopeIdChange(index, event.target.value)
								}
								size="small"
								sx={{ minWidth: 200 }}
								disabled={targetDisabled || targets.length === 0}
								slotProps={{
									htmlInput: { "data-testid": `scope-row-${index}-scope-id` },
								}}
							>
								{targets.map((target) => (
									<MenuItem key={target.id} value={String(target.id)}>
										{target.name}
									</MenuItem>
								))}
							</TextField>
							<Tooltip title="Remove scope">
								<IconButton
									onClick={() => handleRemove(index)}
									size="small"
									aria-label={`Remove scope row ${index + 1}`}
									data-testid={`scope-row-${index}-remove`}
								>
									<DeleteIcon fontSize="small" />
								</IconButton>
							</Tooltip>
						</Stack>
					);
				})}
				<Box>
					<Button
						onClick={handleAdd}
						size="small"
						data-testid="scope-row-list-add-button"
					>
						Add scope
					</Button>
				</Box>
			</Stack>
		</Box>
	);
};

export default ScopeRowList;
