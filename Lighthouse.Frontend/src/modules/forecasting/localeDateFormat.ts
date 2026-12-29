/** The order and the separators of the reader's own dates, the way the calendar field wants them written. */
export function localeDateFormat(): string {
	return new Intl.DateTimeFormat(undefined)
		.formatToParts(new Date(2000, 0, 2))
		.map(({ type, value }) => {
			switch (type) {
				case "day":
					return "DD";
				case "month":
					return "MM";
				case "year":
					return "YYYY";
				default:
					return value;
			}
		})
		.join("");
}
