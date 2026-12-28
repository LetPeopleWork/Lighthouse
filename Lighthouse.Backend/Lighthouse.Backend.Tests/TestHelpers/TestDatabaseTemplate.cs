using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Security.Cryptography;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A database the migrations have built, the way a new installation gets its own, made once and meant to be
    /// copied for each test instead of migrating again every time. The file name carries a hash of the file that
    /// holds the migrations, so a changed migration never picks up a template from an earlier build, also when
    /// the model stays the same.
    /// </summary>
    internal static class TestDatabaseTemplate
    {
        private static readonly Lazy<string> ForThisProcess =
            new(() => EnsureBuilt(AppContext.BaseDirectory), LazyThreadSafetyMode.ExecutionAndPublication);

        public static string Path => ForThisProcess.Value;

        private const int CopyAttempts = 5;

        private const int BuildAttempts = 5;

        private const string NamePrefix = "template_";

        private const string NameExtension = ".db";

        // Another run may still be copying the template of a recent build, so only one older than this is removed.
        private static readonly TimeSpan KeptAfterItsBuild = TimeSpan.FromDays(1);

        // The template is in write-ahead mode, where the newest rows can sit in a log file next to the main one.
        // The build moves them all into the main file before the template gets its name, so the main file alone
        // is complete and only it is copied.
        // Another process scanning the directory can hold the file for a moment, so a failed copy is tried
        // again a few times before giving up. A copy that never succeeds leaves nothing behind, so a later
        // scope cannot open a truncated file.
        internal static void CopyTo(string destination, Action<string, string>? copyFile = null)
        {
            copyFile ??= (source, target) => File.Copy(source, target);
            for (var attempt = 1; attempt < CopyAttempts; attempt++)
            {
                try
                {
                    copyFile(Path, destination);
                    return;
                }
                catch (IOException)
                {
                    File.Delete(destination);
                    Thread.Sleep(20 * attempt);
                }
            }

            try
            {
                copyFile(Path, destination);
            }
            catch (IOException exception)
            {
                File.Delete(destination);
                throw new IOException($"Could not copy the schema template to '{destination}' after {CopyAttempts} attempts.", exception);
            }
        }

        // Built under a temporary name and moved into place only when complete, so the final name never
        // exists half written. When another process has already moved its copy in, ours is thrown away.
        // A build that fails on the disk is tried again a few times, because the result is kept for the
        // whole process and a failure here would otherwise fail every test that follows.
        internal static string EnsureBuilt(string directory, Action<string, string>? moveIntoPlace = null)
        {
            moveIntoPlace ??= (source, target) => File.Move(source, target, overwrite: false);
            Directory.CreateDirectory(directory);
            var finalPath = System.IO.Path.Combine(directory, FileName());
            var attempt = 0;
            while (true)
            {
                attempt++;
                if (File.Exists(finalPath))
                {
                    return finalPath;
                }

                try
                {
                    BuildAndMoveInto(finalPath, directory, moveIntoPlace);
                    DeleteTemplatesOfOldBuilds(directory);
                    return finalPath;
                }
                catch (IOException) when (attempt < BuildAttempts)
                {
                    Thread.Sleep(20 * attempt);
                }
            }
        }

        internal static string FileName()
        {
            var migrations = File.ReadAllBytes(System.IO.Path.Combine(AppContext.BaseDirectory, "Lighthouse.Migrations.Sqlite.dll"));
            var hash = Convert.ToHexString(SHA256.HashData(migrations))[..16].ToLowerInvariant();
            return $"{NamePrefix}{hash}{NameExtension}";
        }

        private static void BuildAndMoveInto(string finalPath, string directory, Action<string, string> moveIntoPlace)
        {
            var temporaryPath = System.IO.Path.Combine(directory, $"{NamePrefix}{Guid.NewGuid():N}.tmp");
            try
            {
                using (var context = NewContext(temporaryPath))
                {
                    context.Database.Migrate();
                    context.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE)");
                }

                moveIntoPlace(temporaryPath, finalPath);
            }
            catch (IOException) when (File.Exists(finalPath))
            {
            }
            finally
            {
                DeleteWithLogFiles(temporaryPath);
            }
        }

        private static void DeleteTemplatesOfOldBuilds(string directory)
        {
            var oldestKept = DateTime.UtcNow - KeptAfterItsBuild;
            foreach (var template in Directory.GetFiles(directory, $"{NamePrefix}*{NameExtension}")
                         .Where(file => File.GetLastWriteTimeUtc(file) < oldestKept))
            {
                DeleteUnlessItIsHeld(template);
            }
        }

        // An old template only takes up space, so one that another process holds waits for the next build.
        private static void DeleteUnlessItIsHeld(string template)
        {
            try
            {
                File.Delete(template);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        private static LighthouseAppContext NewContext(string path)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite($"DataSource={path};Pooling=False", DatabaseConfigurator.ConfigureSqlite)
                .AddInterceptors(NoWaitingForTheDisk.Instance)
                .Options;
            return new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
        }

        internal static void DeleteWithLogFiles(string path)
        {
            foreach (var file in new[] { path, $"{path}-wal", $"{path}-shm", $"{path}-journal" })
            {
                File.Delete(file);
            }
        }
    }
}
