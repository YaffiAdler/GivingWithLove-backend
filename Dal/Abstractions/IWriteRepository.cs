namespace Dal.Abstractions
{
    // Writes are the same for every table; reads differ per entity, so each repository declares its own.
    public interface IWriteRepository<T>
    {
        Task<T> CreateAsync(T item, CancellationToken ct);

        // Returns false when no row with the item's key exists; the caller decides what that means.
        Task<bool> UpdateAsync(T item, CancellationToken ct);

        // NotFound when no row with this key exists; the caller decides what that means.
        // Entities that keep history may answer Deactivated: the row is kept and switched off instead of removed.
        Task<DeleteOutcome> DeleteAsync(int id, CancellationToken ct);
    }
}
