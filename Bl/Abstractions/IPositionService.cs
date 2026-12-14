using Bl.Dtos.Position;

namespace Bl.Abstractions
{
    public interface IPositionService : ICrudService<PositionDto, CreatePositionDto, UpdatePositionDto>, IActivatableService
    {
        Task<List<PositionDto>> GetAllAsync(bool activeOnly, CancellationToken ct);
    }
}
