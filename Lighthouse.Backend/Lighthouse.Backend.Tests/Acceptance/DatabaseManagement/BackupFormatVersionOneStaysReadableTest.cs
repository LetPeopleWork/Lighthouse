using System.Text;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Acceptance.DatabaseManagement
{
    /// <summary>
    /// Backups outlive the version that made them. This one was made once by the product when the format was new, and every
    /// later version has to open it. Never make it again: a change that needs that would lock administrators out of their backups.
    /// </summary>
    [TestFixture]
    public class BackupFormatVersionOneStaysReadableTest
    {
        private const string Password = "kept since format version 1";

        private const string DatabaseInTheBackup = "the database as it was when this backup was made";

        private const string KeptBackup =
            "TGlnaHRob3VzZUJhY2t1cAEBAAknwF730Lam3oulGZjvRM2i6HnWfwU8c7AygCTFA1NBT3Bv8jIPb7aTdYDtbeUQAKLHK1kwongBpY45bWHKm79ykrUonMdg" +
            "c5L0/wzUyZQO+Z9h1VC7iB1nagFH9spaoBl7OA/9Kv2pCRrR7P5TIKlMttbwBzvGBA07BWaU4Fv9LxhntZrw2aRZm3X2svMvOXF/OpoDJJz7w6jI1DjvpmGb" +
            "pv/Z+tvIQfGntlrDvCufdwDM8S0ZXoIYv1hucnWipkvEjCHngf1qIQts0zUQUiWzcEsGKad0k6AvoND7sdYVK3dETlwpAAfwi79370Ijvxmw3VTowRRdFnxu" +
            "6yWzw7DVxhXd+ZbApIJDKEf8Q88gN39quI6i7uxeVtPnff4Gs5EjCTJ4WauyxuqnNucMJ23bZxyG+sk7Vg14QK4Z/l5qO9WaX39z8mQsGB3kj4jJ/kPgAdXw" +
            "HU9TXQ3IPieZN8VI+gxbyP49AFxt80VXa5WFct92rgmygvvt7aZxycWGRqAfByuIpEQlu/ARkwIgfwMO2NpI69X8FjiusCyYqcW3rwXT1NiVV6Cwu9wXe2N4" +
            "ORtirAOfcEwD9rWj6Afsk7JiiE1sOhWYk1lhdzhWVVuacvw=";

        [Test]
        public async Task A_backup_kept_since_the_format_was_new_restores_with_its_password()
        {
            using var installation = new InstallationThatShowsWhatARestoreHandsOver();

            var outcome = await installation.Restore(Convert.FromBase64String(KeptBackup), Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed),
                    $"A backup of format version 1 no longer restores ({outcome.FailureReason}). Keep reading that format, whatever new backups look like.");
                Assert.That(installation.HandedOver?["lighthouse.db"], Is.EqualTo(Encoding.UTF8.GetBytes(DatabaseInTheBackup)));
            }
        }
    }
}
