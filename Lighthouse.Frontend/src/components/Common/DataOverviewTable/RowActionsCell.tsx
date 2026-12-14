import ContentCopyIcon from "@mui/icons-material/ContentCopy";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import InfoIcon from "@mui/icons-material/Info";
import { Box, IconButton, Tooltip, useTheme } from "@mui/material";
import type React from "react";
import { Link, useNavigate } from "react-router";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { UnitLevel } from "../../../models/Mapping/UnitLevel";
import {
	levelOfCollection,
	unitAddress,
} from "../../../models/Units/unitAddress";
import { reportFailedNavigation } from "../../../utils/navigation";
import RowActionsMenu from "./RowActionsMenu";

interface RowActionsCellProps {
	row: IFeatureOwner;
	api: "teams" | "portfolios";
	/** The level the row's unit sits on; without it, the level of the list the api names. */
	level?: UnitLevel;
	isMobile: boolean;
	isTablet: boolean;
	canEdit: boolean;
	canClone: boolean;
	canDelete: boolean;
	onClone: (item: IFeatureOwner) => void;
	onDelete: (item: IFeatureOwner) => void;
}

interface ActionIconButtonProps {
	label: string;
	isTablet: boolean;
	icon: React.ReactElement;
	to?: string;
	onClick?: () => void;
}

const ActionIconButton: React.FC<ActionIconButtonProps> = ({
	label,
	isTablet,
	icon,
	to,
	onClick,
}) => {
	const theme = useTheme();
	const linkProps = to ? { component: Link, to } : {};

	return (
		<Tooltip title={label}>
			<IconButton
				{...linkProps}
				onClick={onClick}
				size={isTablet ? "small" : "medium"}
				aria-label={label}
				sx={{
					color: theme.palette.primary.main,
					transition: "transform 0.2s",
					"&:hover": { transform: "scale(1.1)" },
				}}
			>
				{icon}
			</IconButton>
		</Tooltip>
	);
};

const RowActionsCell: React.FC<RowActionsCellProps> = ({
	row,
	api,
	level: unitLevel,
	isMobile,
	isTablet,
	canEdit,
	canClone,
	canDelete,
	onClone,
	onDelete,
}) => {
	const navigate = useNavigate();
	const iconSize = isTablet ? "small" : "medium";
	const level = unitLevel ?? levelOfCollection(api);

	if (isMobile) {
		return (
			<RowActionsMenu
				rowName={row.name}
				onDetails={() =>
					reportFailedNavigation(navigate(unitAddress(level, row.id)))
				}
				onEdit={
					canEdit
						? () =>
								reportFailedNavigation(
									navigate(unitAddress(level, row.id, "settings")),
								)
						: undefined
				}
				onClone={canClone ? () => onClone(row) : undefined}
				onDelete={canDelete ? () => onDelete(row) : undefined}
			/>
		);
	}

	return (
		<Box
			sx={{
				display: "flex",
				justifyContent: "flex-end",
				gap: isTablet ? 0 : 1,
				width: "100%",
			}}
		>
			<ActionIconButton
				label="Details"
				isTablet={isTablet}
				to={unitAddress(level, row.id)}
				icon={<InfoIcon fontSize={iconSize} />}
			/>
			{canEdit && (
				<ActionIconButton
					label="Edit"
					isTablet={isTablet}
					to={unitAddress(level, row.id, "settings")}
					icon={<EditIcon fontSize={iconSize} />}
				/>
			)}
			{canClone && (
				<ActionIconButton
					label="Clone"
					isTablet={isTablet}
					onClick={() => onClone(row)}
					icon={<ContentCopyIcon fontSize={iconSize} />}
				/>
			)}
			{canDelete && (
				<ActionIconButton
					label="Delete"
					isTablet={isTablet}
					onClick={() => onDelete(row)}
					icon={
						<DeleteIcon fontSize={iconSize} data-testid="delete-item-button" />
					}
				/>
			)}
		</Box>
	);
};

export default RowActionsCell;
