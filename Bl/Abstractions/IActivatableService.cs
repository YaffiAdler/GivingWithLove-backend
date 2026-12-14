namespace Bl.Abstractions
{
    // Brings back an item that a delete only deactivated.
    public interface IActivatableService
    {
        // Throws NotFoundException when the item does not exist.
        Task ActivateAsync(int id, CancellationToken ct);
    }
}
