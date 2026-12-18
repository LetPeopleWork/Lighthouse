import FeedbackIcon from "@mui/icons-material/Feedback";
import HandshakeIcon from "@mui/icons-material/Handshake";
import HelpIcon from "@mui/icons-material/Help";
import LogoutIcon from "@mui/icons-material/Logout";
import MenuIcon from "@mui/icons-material/Menu";
import AppBar from "@mui/material/AppBar";
import Box from "@mui/material/Box";
import Drawer from "@mui/material/Drawer";
import IconButton from "@mui/material/IconButton";
import List from "@mui/material/List";
import ListItem from "@mui/material/ListItem";
import { useTheme } from "@mui/material/styles";
import Toolbar from "@mui/material/Toolbar";
import Tooltip from "@mui/material/Tooltip";
import Typography from "@mui/material/Typography";
import useMediaQuery from "@mui/material/useMediaQuery";
import type React from "react";
import { useState } from "react";
import { useLevels } from "../../../hooks/useLevels";
import { useRbac } from "../../../hooks/useRbac";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import LicenseStatusIcon from "../../Common/LicenseStatus/LicenseStatusIcon";
import ThemeToggler from "../../Common/ThemeToggler/ThemeToggler";
import LighthouseLogo from "../LetPeopleWork/LighthouseLogo";
import ExternalLinkButton from "./ExternalLinkButton";
import FeedbackDialog from "./FeedbackDialog";
import NavigationItem from "./NavigationItem";
import { SettingsDrawerGroup, SettingsMenu } from "./SettingsMenu";
import TaskManagerIcon from "./TaskManagerIcon";
import UpdateAllButton from "./UpdateAllButton";

interface HeaderProps {
	isAuthenticated?: boolean;
	currentUserDisplayName?: string;
	onLogout?: () => void;
}

const Header: React.FC<HeaderProps> = ({
	isAuthenticated,
	currentUserDisplayName,
	onLogout,
}) => {
	const theme = useTheme();
	const rbac = useRbac();
	const { getTerm } = useTerminology();
	const { hasLevelAbove } = useLevels();
	const isMobile = useMediaQuery(theme.breakpoints.down("md"));
	const [mobileOpen, setMobileOpen] = useState(false);
	const [feedbackDialogOpen, setFeedbackDialogOpen] = useState(false);

	const handleDrawerToggle = () => {
		setMobileOpen(!mobileOpen);
	};

	const handleFeedbackClick = () => {
		setFeedbackDialogOpen(true);
	};

	const handleFeedbackClose = () => {
		setFeedbackDialogOpen(false);
	};

	// The instance's own word for its Features, never a hard-coded "Features"; with the Teams only there are none.
	const navigationLinks = [
		{ path: "/", text: "Overview" },
		...(hasLevelAbove
			? [
					{
						path: "/features",
						text: `${getTerm(TERMINOLOGY_KEYS.FEATURES)} Ranking`,
					},
				]
			: []),
		{ path: "/reports", text: "Reports" },
	];

	const drawer = (
		<List>
			{navigationLinks.map((link) => (
				<ListItem key={link.text} onClick={() => setMobileOpen(false)}>
					<NavigationItem path={link.path} text={link.text} />
				</ListItem>
			))}
			<ListItem>
				<Box>
					<SettingsDrawerGroup onNavigate={() => setMobileOpen(false)} />
				</Box>
			</ListItem>
			<ListItem>
				<ThemeToggler />
			</ListItem>
			<ListItem>
				<LicenseStatusIcon />
			</ListItem>
			{rbac.isSystemAdmin && (
				<ListItem>
					<UpdateAllButton />
				</ListItem>
			)}
			{isAuthenticated && onLogout && (
				<ListItem>
					{currentUserDisplayName && (
						<Typography data-testid="current-user-display" sx={{ mr: 1 }}>
							{currentUserDisplayName}
						</Typography>
					)}
					<Tooltip title="Sign Out" arrow>
						<IconButton
							size="large"
							color="inherit"
							onClick={onLogout}
							aria-label="Sign Out"
							data-testid="logout-button"
						>
							<LogoutIcon style={{ color: theme.palette.text.primary }} />
						</IconButton>
					</Tooltip>
				</ListItem>
			)}
		</List>
	);

	return (
		<AppBar
			position="static"
			className="header"
			style={{ backgroundColor: theme.palette.background.paper }}
			elevation={1}
		>
			<Toolbar className="toolbar">
				<Box className="logo">
					<LighthouseLogo />
				</Box>

				{isMobile ? (
					<>
						<Box sx={{ display: "flex", alignItems: "center" }}>
							<TaskManagerIcon />
							<LicenseStatusIcon />
							<ThemeToggler />
							<IconButton
								color="inherit"
								aria-label="open drawer"
								edge="end"
								onClick={handleDrawerToggle}
								sx={{ color: theme.palette.text.primary }}
							>
								<MenuIcon />
							</IconButton>
						</Box>
						<Drawer
							anchor="right"
							open={mobileOpen}
							onClose={handleDrawerToggle}
							ModalProps={{
								keepMounted: true, // Better open performance on mobile
							}}
						>
							{drawer}
						</Drawer>
					</>
				) : (
					<>
						<Box className="nav-links" data-testid="main-navigation">
							{navigationLinks.map((link) => (
								<NavigationItem
									key={link.text}
									path={link.path}
									text={link.text}
								/>
							))}
							<SettingsMenu />
						</Box>
						<Box sx={{ display: "flex", alignItems: "center" }}>
							{rbac.isSystemAdmin && <UpdateAllButton />}
							<TaskManagerIcon />
							<LicenseStatusIcon />
							<ThemeToggler />
							<ExternalLinkButton
								link="https://docs.lighthouse.letpeople.work/contributions/contributions.html"
								icon={HandshakeIcon}
								tooltip="Contributors"
							/>
							<Tooltip title="Provide Feedback" arrow>
								<IconButton
									size="large"
									color="inherit"
									onClick={handleFeedbackClick}
									aria-label="Provide Feedback"
									data-testid="feedback-button"
								>
									<FeedbackIcon style={{ color: theme.palette.primary.main }} />
								</IconButton>
							</Tooltip>
							<ExternalLinkButton
								link="https://docs.lighthouse.letpeople.work"
								icon={HelpIcon}
								tooltip="Documentation"
							/>
							{isAuthenticated && currentUserDisplayName && (
								<Typography
									data-testid="current-user-display"
									sx={{ mr: 1, color: theme.palette.text.secondary }}
								>
									{currentUserDisplayName}
								</Typography>
							)}
							{isAuthenticated && onLogout && (
								<Tooltip title="Sign Out" arrow>
									<IconButton
										size="large"
										color="inherit"
										onClick={onLogout}
										aria-label="Sign Out"
										data-testid="logout-button"
									>
										<LogoutIcon style={{ color: theme.palette.primary.main }} />
									</IconButton>
								</Tooltip>
							)}
						</Box>
					</>
				)}
			</Toolbar>
			<FeedbackDialog open={feedbackDialogOpen} onClose={handleFeedbackClose} />
		</AppBar>
	);
};

export default Header;
