using System.Globalization;
using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// The time of a move: an ISO 8601 date and time with a time zone. A time without a zone is refused, because it would
    /// mean another instant on every server.
    /// </summary>
    internal static partial class MoveTime
    {
        private const int DigitsOfAMicrosecond = 6;

        private static readonly string[] PartsOfTheLocalTime = ["year", "month", "day", "hour", "minute", "second"];

        public static DateTime? InUtc(string text)
        {
            var match = DateAndTimeWithZone().Match(text);
            if (!match.Success
                || !DateTime.TryParseExact(DigitsOf(match), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)
                || !TimeSpan.TryParseExact($"{Part(match, "zoneHour")}:{Part(match, "zoneMinute")}:{Part(match, "zoneSecond")}", @"hh\:mm\:ss", CultureInfo.InvariantCulture, out var ahead))
            {
                return null;
            }

            var ticks = local.Ticks + FractionOf(match).Ticks - (match.Groups["behind"].Success ? -ahead.Ticks : ahead.Ticks);
            return ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : null;
        }

        private static string DigitsOf(Match match) => string.Concat(PartsOfTheLocalTime.Select(part => Part(match, part)));

        // What the text leaves out, such as the seconds, is zero.
        private static string Part(Match match, string name) => match.Groups[name] is { Success: true } part ? part.Value : "00";

        private static TimeSpan FractionOf(Match match)
        {
            var digits = match.Groups["fraction"].Value;
            var microseconds = digits.Length > DigitsOfAMicrosecond ? digits[..DigitsOfAMicrosecond] : digits.PadRight(DigitsOfAMicrosecond, '0');
            return TimeSpan.FromMicroseconds(int.Parse(microseconds, CultureInfo.InvariantCulture));
        }

        [GeneratedRegex(
            @"\A(?<year>[0-9]{4})(?<dash>-?)(?<month>[0-9]{2})\k<dash>(?<day>[0-9]{2})." +
            @"(?<hour>[0-9]{2})(?::?(?<minute>[0-9]{2})(?::?(?<second>[0-9]{2})(?:[.,](?<fraction>[0-9]+))?)?)?" +
            @"(?:Z|(?:\+|(?<behind>-))(?<zoneHour>[0-9]{2})(?::?(?<zoneMinute>[0-9]{2})(?::?(?<zoneSecond>[0-9]{2}))?)?)\z",
            RegexOptions.CultureInvariant)]
        private static partial Regex DateAndTimeWithZone();
    }
}
