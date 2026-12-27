namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    internal static class SealedBackupFile
    {
        public static void Write(Stream content, string sealedPath, string password)
        {
            var isComplete = false;

            try
            {
                SealInto(sealedPath, content, password);
                isComplete = true;
            }
            finally
            {
                KeepOnlyIf(isComplete, sealedPath);
            }
        }

        public static bool IsOne(string path)
        {
            using var file = File.OpenRead(path);

            return BackupHeader.StartsWithTheMarker(StartOf(file));
        }

        /// <summary>The archive is there only if the answer is Opened, so nothing that failed its check can be unpacked.</summary>
        public static BackupOpening Open(string sealedPath, string archivePath, string password)
        {
            using var sealedFile = File.OpenRead(sealedPath);

            if (!BackupHeader.TryRead(StartOf(sealedFile), out var header, out var refusal))
            {
                return refusal.Value;
            }

            var keys = BackupKeys.Derive(header, password);

            return keys.Match(header)
                ? OpenSegments(sealedFile, archivePath, keys)
                : BackupOpening.WrongPassword;
        }

        private static BackupOpening OpenSegments(FileStream sealedContent, string archivePath, BackupKeys keys)
        {
            var opening = BackupOpening.Changed;

            try
            {
                opening = OpenInto(archivePath, sealedContent, keys);
            }
            finally
            {
                KeepOnlyIf(opening == BackupOpening.Opened, archivePath);
            }

            return opening;
        }

        // Closing a file writes its last bytes and can still fail, so SealInto and OpenInto return only after it is closed.
        private static void SealInto(string sealedPath, Stream content, string password)
        {
            var header = BackupHeader.WithANewSalt();
            var keys = BackupKeys.Derive(header, password);

            using var sealedFile = File.Create(sealedPath);
            sealedFile.Write(header.ClosedWith(keys.TagFor(header)));

            using var segments = new SealedSegments(keys.ContentKey);
            segments.Seal(content, sealedFile);
        }

        private static BackupOpening OpenInto(string archivePath, FileStream sealedContent, BackupKeys keys)
        {
            using var archive = File.Create(archivePath);
            using var segments = new SealedSegments(keys.ContentKey);

            return segments.Open(sealedContent, archive);
        }

        private static byte[] StartOf(FileStream file)
        {
            var start = new byte[BackupHeader.Length];
            var length = file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);

            return start[..length];
        }

        private static void KeepOnlyIf(bool isUsable, string path)
        {
            if (!isUsable)
            {
                File.Delete(path);
            }
        }
    }
}
