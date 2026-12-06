namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// One table and the context that owns it. The entity is the mapped entity type, or the table's name as text for a join table
    /// that has no type of its own. The aggregate names the consistency boundary the table belongs to.
    /// </summary>
    public sealed record TableOwnershipEntry(object Entity, OwningContext Owner, string Aggregate)
    {
        public static TableOwnershipEntry Of<TEntity>(OwningContext owner, string aggregate) => new(typeof(TEntity), owner, aggregate);

        public static TableOwnershipEntry OfJoin(string tableName, OwningContext owner, string aggregate) => new(tableName, owner, aggregate);
    }
}
