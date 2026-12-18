import FormatListBulletedIcon from "@mui/icons-material/FormatListBulleted";
import { Button, IconButton } from "@mui/material";
import type React from "react";
import StyledLink from "../StyledLink/StyledLink";

interface ProgressTitleProps {
	title: string;
	/** When given, the title is a link to this address and the details icon stands beside it, named by the title. */
	link?: string;
	isUsingDefaultFeatureSize: boolean;
	onShowDetails: () => Promise<void>;
}

const ProgressTitle: React.FC<ProgressTitleProps> = ({
	title,
	link,
	isUsingDefaultFeatureSize,
	onShowDetails,
}) => {
	if (isUsingDefaultFeatureSize) {
		return link === undefined ? (
			title
		) : (
			<StyledLink to={link}>{title}</StyledLink>
		);
	}

	if (link !== undefined) {
		return (
			<>
				<StyledLink to={link}>{title}</StyledLink>
				<IconButton
					aria-label={title}
					size="small"
					sx={{ p: 0, ml: 0.5 }}
					onClick={async (event) => {
						event.stopPropagation();
						await onShowDetails();
					}}
				>
					<FormatListBulletedIcon fontSize="inherit" />
				</IconButton>
			</>
		);
	}

	return (
		<Button
			variant="text"
			size="small"
			sx={{
				p: 0,
				minWidth: 0,
				textTransform: "none",
				textDecoration: "none",
				"&:hover": { textDecoration: "underline" },
			}}
			onClick={async (event) => {
				event.stopPropagation();
				await onShowDetails();
			}}
		>
			{title}
			<FormatListBulletedIcon fontSize="inherit" sx={{ ml: 0.5 }} />
		</Button>
	);
};

export default ProgressTitle;
