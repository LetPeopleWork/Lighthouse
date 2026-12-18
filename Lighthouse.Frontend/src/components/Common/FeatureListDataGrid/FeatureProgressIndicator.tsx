import { Box } from "@mui/material";
import type React from "react";
import type { IEntityReference } from "../../../models/EntityReference";
import {
	type IFeature,
	overallProgressOf,
	progressHoldersOf,
} from "../../../models/Feature";
import { unitAddress } from "../../../models/Units/unitAddress";
import ProgressIndicator from "../ProgressIndicator/ProgressIndicator";
import ProgressTitle from "../ProgressIndicator/ProgressTitle";
import StyledLink from "../StyledLink/StyledLink";

interface FeatureProgressIndicatorProps {
	feature: IFeature;
	leafUnits: IEntityReference[];
	/** Label for the aggregate bar. Defaults to "Overall Progress". */
	overallTitle?: string | React.ReactNode;
	/** Called when the overall progress title is clicked. When provided a clickable ProgressTitle is rendered. */
	onShowDetails?: () => Promise<void>;
	/** Whether the feature is using the default feature size (shows warning icon). */
	isUsingDefaultFeatureSize?: boolean;
}

/**
 * Renders progress bars for an item across the units that hold its work: the Teams, or the units below.
 *
 * When there is exactly one holder and its work equals the item total,
 * only the holder bar is shown (avoiding duplicate information).
 * If onShowDetails is provided in this case, it is attached to the holder bar title.
 * Otherwise an aggregate bar is shown followed by per-holder bars.
 */
const FeatureProgressIndicator: React.FC<FeatureProgressIndicatorProps> = ({
	feature,
	leafUnits,
	overallTitle = "Overall Progress",
	onShowDetails,
	isUsingDefaultFeatureSize = false,
}) => {
	const holders = progressHoldersOf(feature, leafUnits);
	const overall = overallProgressOf(feature);

	const isSingleHolderEquivalent =
		holders.length === 1 && holders[0].totalWork === overall.totalWork;

	if (isSingleHolderEquivalent) {
		const holder = holders[0];
		const address = unitAddress(holder.level, holder.id);
		const title = onShowDetails ? (
			<ProgressTitle
				title={holder.name}
				link={address}
				isUsingDefaultFeatureSize={isUsingDefaultFeatureSize}
				onShowDetails={onShowDetails}
			/>
		) : (
			<StyledLink to={address}>{holder.name}</StyledLink>
		);
		return (
			<Box sx={{ width: "100%" }}>
				<ProgressIndicator
					title={title}
					progressableItem={{
						remainingWork: holder.remainingWork,
						totalWork: holder.totalWork,
					}}
				/>
			</Box>
		);
	}

	return (
		<Box sx={{ width: "100%" }}>
			<ProgressIndicator
				title={
					onShowDetails ? (
						<ProgressTitle
							title={
								typeof overallTitle === "string"
									? overallTitle
									: "Overall Progress"
							}
							isUsingDefaultFeatureSize={isUsingDefaultFeatureSize}
							onShowDetails={onShowDetails}
						/>
					) : (
						overallTitle
					)
				}
				progressableItem={overall}
				isKnownToBeEmpty={feature.hasNoChildWorkItemsYet === true}
			/>
			{holders.map((holder) => (
				<Box key={`${holder.level}-${holder.id}`}>
					<ProgressIndicator
						title={
							<StyledLink to={unitAddress(holder.level, holder.id)}>
								{holder.name}
							</StyledLink>
						}
						progressableItem={{
							remainingWork: holder.remainingWork,
							totalWork: holder.totalWork,
						}}
					/>
				</Box>
			))}
		</Box>
	);
};

export default FeatureProgressIndicator;
