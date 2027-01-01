import AllInclusiveIcon from "@mui/icons-material/AllInclusive";
import IconButton from "@mui/material/IconButton";
import { useTheme } from "@mui/material/styles";
import type React from "react";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useUpdateAll } from "../../../hooks/useUpdateAll";
import { useWords } from "../../../hooks/useWords";
import { fireAndForget } from "../../../utils/fireAndForget";
import { LicenseTooltip } from "../License/LicenseToolTip";

interface UpdateAllButtonProps {
	className?: string;
}

const UpdateAllButton: React.FC<UpdateAllButtonProps> = ({ className }) => {
	const theme = useTheme();
	const { handleUpdateAll, globalUpdateStatus } = useUpdateAll();
	const { licenseStatus } = useLicenseRestrictions();
	const { everyUnit } = useWords();
	const name = everyUnit ? `Update All ${everyUnit.plural}` : "Update All";
	const premiumHint = everyUnit
		? `Please obtain a premium license to update all ${everyUnit.lowerCase.and}.`
		: "Please obtain a premium license to use Update All.";

	const isDisabled =
		!licenseStatus?.canUsePremiumFeatures ||
		globalUpdateStatus.hasActiveUpdates;

	return (
		<LicenseTooltip
			canUseFeature={licenseStatus?.canUsePremiumFeatures ?? false}
			defaultTooltip={name}
			premiumExtraInfo={premiumHint}
		>
			<span>
				<IconButton
					size="large"
					color="inherit"
					onClick={() => fireAndForget(handleUpdateAll())}
					disabled={isDisabled}
					aria-label={name}
					data-testid="update-all-button"
					className={className}
				>
					<AllInclusiveIcon style={{ color: theme.palette.primary.main }} />
				</IconButton>
			</span>
		</LicenseTooltip>
	);
};

export default UpdateAllButton;
