namespace Dal.Abstractions
{
    // For entities that are deactivated instead of deleted when other data refers to them.
    public interface IActivatableRepository
    {
        // Returns false when no row with this key exists.
        Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct);
    }
}
