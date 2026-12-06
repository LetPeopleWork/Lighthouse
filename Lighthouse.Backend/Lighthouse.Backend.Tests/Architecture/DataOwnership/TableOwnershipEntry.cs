namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// One table and the context that owns it. The entity is the key of the table: the full name of the mapped entity type, or the name of a join table
    /// that has no type of its own. The aggregate names the consistency boundary the table belongs to.
    /// </summary>
    public sealed record TableOwnershipEntry(string Entity, OwningContext Owner, string Aggregate)
    {
        public static TableOwnershipEntry Of<TEntity>(OwningContext owner, string aggregate) => new(typeof(TEntity).FullName!, owner, aggregate);

        public static TableOwnershipEntry OfJoin(string tableName, OwningContext owner, string aggregate) => new(tableName, owner, aggregate);
    }
}
