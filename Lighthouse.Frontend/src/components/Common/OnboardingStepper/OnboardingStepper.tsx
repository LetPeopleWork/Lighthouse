import AddIcon from "@mui/icons-material/Add";
import CheckCircleIcon from "@mui/icons-material/CheckCircle";
import CloseIcon from "@mui/icons-material/Close";
import {
	Box,
	Button,
	IconButton,
	Link,
	Step,
	StepLabel,
	Stepper,
	Typography,
	useTheme,
} from "@mui/material";
import type React from "react";
import { useMemo, useState } from "react";
import { Link as RouterLink, useNavigate } from "react-router";
import type { LicenseCheckStatus } from "../../../hooks/useLicenseRestrictions";
import type { ILevel } from "../../../models/Levels/Level";
import {
	newConnectionPath,
	settingsTabPath,
} from "../../../models/Settings/settingsAreas";
import { fireAndForget } from "../../../utils/fireAndForget";
import { LicenseTooltip } from "../../App/License/LicenseToolTip";
import { levelsSentence } from "./levelsSentence";

const DISMISSED_KEY = "lighthouse-hide-onboarding-stepper";

// Storage is unavailable in private browsing and can be disabled by policy. Guidance is not worth
// taking the Overview down for, so both directions degrade to "not dismissed".
const readDismissed = (): boolean => {
	try {
		return localStorage.getItem(DISMISSED_KEY) === "true";
	} catch {
		return false;
	}
};

const rememberDismissed = (): void => {
	try {
		localStorage.setItem(DISMISSED_KEY, "true");
	} catch {
		// Nothing to recover: the panel is already gone for this session.
	}
};

interface OnboardingStepperProps {
	hasConnections: boolean;
	hasTeams: boolean;
	hasPortfolios: boolean;
	canCreateTeam: boolean;
	canCreatePortfolio: boolean;
	licenseCheckStatus: LicenseCheckStatus;
	teamTerm: string;
	portfolioTerm: string;
	connectionTerm: string;
	/** False while the organisation works with Teams only, so no step asks for a Portfolio. */
	hasPortfolioLevel?: boolean;
	/** The levels as they are known; undefined while they load or when they cannot be read, so no sentence shows. */
	levels?: readonly ILevel[];
	isSystemAdmin?: boolean;
	isPremium?: boolean;
	/** Removes the level above; the choice to work with Teams only shows only when this is given. */
	onTeamsOnly?: () => Promise<void>;
}

const OnboardingStepper: React.FC<OnboardingStepperProps> = ({
	hasConnections,
	hasTeams,
	hasPortfolios,
	canCreateTeam,
	canCreatePortfolio,
	licenseCheckStatus,
	teamTerm,
	portfolioTerm,
	connectionTerm,
	hasPortfolioLevel = true,
	levels,
	isSystemAdmin = false,
	isPremium = false,
	onTeamsOnly,
}) => {
	const navigate = useNavigate();
	const theme = useTheme();

	// Read before the first paint, so a dismissed panel never flashes.
	const [isDismissed, setIsDismissed] = useState(readDismissed);
	const [keepsBothLevels, setKeepsBothLevels] = useState(false);
	const [isRemoving, setIsRemoving] = useState(false);
	const [removalFailed, setRemovalFailed] = useState(false);

	const activeStep = useMemo(() => {
		if (!hasConnections) return 0;
		if (!hasTeams) return 1;
		if (!hasPortfolios && hasPortfolioLevel) return 2;
		return 3;
	}, [hasConnections, hasTeams, hasPortfolios, hasPortfolioLevel]);

	// Don't render when fully onboarded, or once the user has closed it for good
	if (activeStep === 3 || isDismissed) {
		return null;
	}

	const hasBothLevels = levels?.length === 2;
	const asksTeamsOnly =
		isSystemAdmin &&
		hasBothLevels &&
		!hasPortfolios &&
		!keepsBothLevels &&
		onTeamsOnly !== undefined;

	const chooseTeamsOnly = async () => {
		if (onTeamsOnly === undefined) return;
		setIsRemoving(true);
		setRemovalFailed(false);
		try {
			await onTeamsOnly();
		} catch {
			setRemovalFailed(true);
		} finally {
			setIsRemoving(false);
		}
	};

	const handleDismiss = () => {
		rememberDismissed();
		setIsDismissed(true);
	};

	const steps = [
		{
			label: "Connect",
			description: `Set up a ${connectionTerm} to connect with your data.`,
			action: () => navigate(newConnectionPath()),
			actionLabel: `Connect ${connectionTerm}`,
			enabled: true,
			licenseGated: false,
		},
		{
			label: `Add ${teamTerm}`,
			description: `Configure a ${teamTerm} to start tracking flow metrics and run manual forecasts.`,
			action: () => navigate("/teams/new"),
			actionLabel: `Add ${teamTerm}`,
			enabled: hasConnections && canCreateTeam,
			licenseGated: true,
		},
		{
			label: `Add ${portfolioTerm}`,
			description: `Group ${teamTerm}s into a ${portfolioTerm} for Flight Level II metrics and continuous forecasting.`,
			action: () => navigate("/portfolios/new"),
			actionLabel: `Add ${portfolioTerm}`,
			enabled: hasTeams && canCreatePortfolio,
			licenseGated: true,
		},
	].slice(0, hasPortfolioLevel ? 3 : 2);

	const cta = (
		<span>
			<Button
				variant="contained"
				startIcon={<AddIcon />}
				onClick={steps[activeStep].action}
				disabled={!steps[activeStep].enabled}
				data-testid="onboarding-cta"
			>
				{steps[activeStep].actionLabel}
			</Button>
		</span>
	);

	return (
		<Box
			sx={{
				mb: 4,
				p: 3,
				borderRadius: 2,
				border: `1px solid ${theme.palette.divider}`,
				backgroundColor: theme.palette.background.paper,
			}}
			data-testid="onboarding-stepper"
		>
			<Box
				sx={{
					mb: 2,
					display: "flex",
					alignItems: "flex-start",
					justifyContent: "space-between",
					gap: 1,
				}}
			>
				<Typography variant="h6" sx={{ fontWeight: 600 }}>
					Get Started
				</Typography>
				<IconButton
					size="small"
					onClick={handleDismiss}
					aria-label="Hide Get Started and don't show it again"
					data-testid="onboarding-dismiss"
				>
					<CloseIcon fontSize="small" />
				</IconButton>
			</Box>

			{levels !== undefined && levels.length > 0 && (
				<Box sx={{ mb: 2 }}>
					<Typography variant="body2">{levelsSentence(levels)}</Typography>
					{isSystemAdmin && isPremium && (
						<Link
							component={RouterLink}
							to={settingsTabPath("organization", "terminology")}
							variant="body2"
						>
							Rename in Organization
						</Link>
					)}
				</Box>
			)}

			<Stepper activeStep={activeStep} alternativeLabel>
				{steps.map((step, index) => (
					<Step key={step.label} completed={index < activeStep}>
						<StepLabel
							icon={
								index < activeStep ? (
									<CheckCircleIcon color="success" />
								) : undefined
							}
						>
							{step.label}
						</StepLabel>
					</Step>
				))}
			</Stepper>

			<Box
				sx={{
					mt: 3,
					display: "flex",
					flexDirection: "column",
					alignItems: "center",
					gap: 1,
				}}
			>
				<Typography
					variant="body2"
					color="text.secondary"
					sx={{ textAlign: "center" }}
				>
					{steps[activeStep].description}
				</Typography>
				{steps[activeStep].licenseGated ? (
					<LicenseTooltip
						canUseFeature
						defaultTooltip=""
						checkStatus={licenseCheckStatus}
					>
						{cta}
					</LicenseTooltip>
				) : (
					cta
				)}
				{asksTeamsOnly && levels !== undefined && (
					<Box
						sx={{
							mt: 2,
							display: "flex",
							flexDirection: "column",
							alignItems: "center",
							gap: 1,
						}}
					>
						<Typography variant="body2">
							{`Do you also group ${levels[0].unitPlural} into ${levels[1].unitPlural}?`}
						</Typography>
						<Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
							<Button
								variant="outlined"
								size="small"
								disabled={isRemoving}
								onClick={() => setKeepsBothLevels(true)}
							>
								{`Yes, ${levels[0].unitPlural} and ${levels[1].unitPlural}`}
							</Button>
							<Button
								variant="outlined"
								size="small"
								disabled={isRemoving}
								onClick={() => fireAndForget(chooseTeamsOnly())}
							>
								{`${levels[0].unitPlural} only — you can add the level above later in Organization.`}
							</Button>
						</Box>
						{removalFailed && (
							<Typography variant="body2" color="error">
								Could not save. Try again.
							</Typography>
						)}
					</Box>
				)}
			</Box>
		</Box>
	);
};

export default OnboardingStepper;
