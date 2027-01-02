import { useTheme } from "@mui/material";
import { useDrawingArea, useXScale } from "@mui/x-charts/hooks";
import type React from "react";
import { appColors } from "../../../utils/theme/colors";

type TimeBlackoutOverlayProps = {
	/** The blackout days as yyyy-MM-dd. */
	readonly blackoutDays: readonly string[];
	readonly axisId?: string;
};

const TimeBlackoutOverlay: React.FC<TimeBlackoutOverlayProps> = ({
	blackoutDays,
	axisId,
}) => {
	const { top, height } = useDrawingArea();
	const xScale = useXScale(axisId) as unknown as {
		(value: number): number | undefined;
		domain: () => [number, number];
		range: () => [number, number];
	};
	const theme = useTheme();

	if (blackoutDays.length === 0) {
		return null;
	}

	const hatchColor =
		theme.palette.mode === "dark"
			? appColors.dark.text.secondary
			: appColors.light.text.secondary;

	const [domainMin, domainMax] = xScale.domain();

	const dayBands: Array<{ x: number; width: number }> = [];

	for (const day of blackoutDays) {
		const dayStart = new Date(`${day}T00:00:00Z`).getTime();
		const dayEnd = dayStart + 24 * 60 * 60 * 1000;

		// Skip if this day is entirely outside the visible domain
		if (dayEnd < domainMin || dayStart > domainMax) continue;

		const x1 = xScale(Math.max(dayStart, domainMin));
		const x2 = xScale(Math.min(dayEnd, domainMax));

		if (x1 == null || x2 == null) continue;

		dayBands.push({ x: x1, width: x2 - x1 });
	}

	if (dayBands.length === 0) {
		return null;
	}

	return (
		<g data-testid="blackout-overlay">
			<defs>
				<pattern
					id="time-blackout-hatch"
					patternUnits="userSpaceOnUse"
					width={6}
					height={6}
					patternTransform="rotate(45)"
				>
					<line
						x1={0}
						y1={0}
						x2={0}
						y2={6}
						stroke={hatchColor}
						strokeWidth={1.5}
						strokeOpacity={0.5}
					/>
				</pattern>
			</defs>
			{dayBands.map((band) => (
				<g key={`time-blackout-${band.x}-${band.width}`}>
					<rect
						x={band.x}
						y={top}
						width={band.width}
						height={height}
						fill={hatchColor}
						fillOpacity={0.08}
					/>
					<rect
						x={band.x}
						y={top}
						width={band.width}
						height={height}
						fill="url(#time-blackout-hatch)"
					/>
				</g>
			))}
		</g>
	);
};

export default TimeBlackoutOverlay;
