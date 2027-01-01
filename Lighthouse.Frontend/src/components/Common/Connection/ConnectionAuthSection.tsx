import { TextField, Typography } from "@mui/material";
import Grid from "@mui/material/Grid";
import type React from "react";
import type {
	IAuthenticationMethod,
	WorkItemRights,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import AllowedFolderFields from "./AllowedFolderFields";
import { isFolderField } from "./allowedFolderPath";
import {
	describeGrantedRights,
	fieldOfAddressNote,
	isAddressField,
	nameOfField,
	placeholderOf,
	resolveAuthOptionHelperText,
	secretCannotBeRead,
} from "./connectionFormRules";

interface ConnectionAuthSectionProps {
	title: string;
	authOptions: IWorkTrackingSystemOption[];
	selectedAuthMethod: IAuthenticationMethod | null;
	/** Whether a secret left empty keeps the stored one. */
	keepsStoredSecrets: boolean;
	/** Locks what was fixed when somebody signed in with OAuth, which is everything but the address. */
	lockOAuthField: boolean;
	/** What an address other than the loaded one asks for or does. */
	addressNote?: string;
	/** What the saved sign-in may do; absent while unknown or for a connection that does not record it. */
	grantedRights?: WorkItemRights;
	onOptionChange: (option: IWorkTrackingSystemOption, newValue: string) => void;
}

const ConnectionAuthSection: React.FC<ConnectionAuthSectionProps> = ({
	title,
	authOptions,
	selectedAuthMethod,
	keepsStoredSecrets,
	lockOAuthField,
	addressNote,
	grantedRights,
	onOptionChange,
}) => {
	const notedField = fieldOfAddressNote(selectedAuthMethod, authOptions);

	return (
		<Grid size={{ xs: 12 }}>
			<Typography variant="subtitle2" color="text.secondary" sx={{ mb: 1 }}>
				{title}
			</Typography>
			<Grid container spacing={2}>
				{authOptions.map((option) => {
					if (isFolderField(option.key)) {
						return (
							<Grid size={{ xs: 12 }} key={option.key}>
								<AllowedFolderFields
									path={option.value}
									onPathChange={(path) => onOptionChange(option, path)}
								/>
							</Grid>
						);
					}
					const locked =
						lockOAuthField && !isAddressField(selectedAuthMethod, option.key);
					return (
						<Grid size={{ xs: 12, md: 6 }} key={option.key}>
							<TextField
								label={nameOfField(selectedAuthMethod, option.key)}
								type={option.isSecret ? "password" : "text"}
								fullWidth
								value={option.value}
								placeholder={
									keepsStoredSecrets && option.isSecret && option.value === ""
										? "Leave empty to keep existing value"
										: placeholderOf(option.key)
								}
								slotProps={locked ? { input: { readOnly: true } } : undefined}
								error={secretCannotBeRead(option)}
								helperText={resolveAuthOptionHelperText(
									option,
									locked,
									option === notedField ? addressNote : undefined,
								)}
								onChange={(e) => onOptionChange(option, e.target.value)}
							/>
						</Grid>
					);
				})}
			</Grid>
			{grantedRights !== undefined && (
				<Typography variant="body2" sx={{ mt: 1 }}>
					{describeGrantedRights(grantedRights)}
				</Typography>
			)}
		</Grid>
	);
};

export default ConnectionAuthSection;
