using System.Runtime.CompilerServices;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Gives an item that is never stored its holder. In the product only the holder store writes it, with an update in the
    /// database, so a test without a database has no other way in.
    /// </summary>
    internal static class HolderOfAnItem
    {
        public static Feature IsHeldNowBy(this Feature item, Portfolio upperUnit)
        {
            item.IsHeldBy(upperUnit);
            StoredHolder(item) = upperUnit.Id;
            return item;
        }

        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "<HolderUnitId>k__BackingField")]
        private static extern ref int? StoredHolder(Feature item);
    }
}
