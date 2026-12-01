namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>
    /// Item types are told apart regardless of case, so Epic and EPIC are one type wherever a mapping, a note or a
    /// dismissal names it.
    /// </summary>
    public static class ItemTypeSpelling
    {
        public static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

        public static bool AreSame(string one, string other) => Comparer.Equals(one, other);

        /// <summary>The one key every spelling of a type shares, for a store that can only compare exactly.</summary>
        public static string KeyOf(string type) => type.ToUpperInvariant();
    }
}
