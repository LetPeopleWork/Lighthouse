using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>A markdown file as a card repository holds it: its text, or the reason why there is none.</summary>
    public abstract record RepositoryFile
    {
        public const int LargestInBytes = 1024 * 1024;

        private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        private RepositoryFile(string path)
        {
            Path = path;
        }

        public string Path { get; }

        /// <summary>Opens the file only when its size is within the limit, so a huge file costs nothing.</summary>
        public static RepositoryFile From(string path, long size, Func<Stream> open)
        {
            if (size > LargestInBytes)
            {
                return new WithoutText(path, "larger than 1 MB");
            }

            using var content = open();
            var bytes = new byte[size];
            content.ReadExactly(bytes);
            try
            {
                return new WithText(path, StrictUtf8.GetString(bytes));
            }
            catch (DecoderFallbackException)
            {
                return new WithoutText(path, "not a text in UTF-8");
            }
        }

        public sealed record WithText : RepositoryFile
        {
            internal WithText(string path, string text)
                : base(path)
            {
                Text = text;
            }

            public string Text { get; }
        }

        public sealed record WithoutText : RepositoryFile
        {
            internal WithoutText(string path, string reason)
                : base(path)
            {
                Reason = reason;
            }

            public string Reason { get; }
        }
    }
}
