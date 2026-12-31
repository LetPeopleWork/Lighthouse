namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>Text from a file, made fit for a message and a log line: on one line and not endless.</summary>
    internal static class Quoted
    {
        private const int LongestShown = 100;

        public static string Text(string text)
        {
            var shown = text.Length > LongestShown ? $"{text[..LongestShown]}..." : text;
            return $"'{string.Concat(shown.Select(character => char.IsControl(character) ? ' ' : character))}'";
        }
    }
}
