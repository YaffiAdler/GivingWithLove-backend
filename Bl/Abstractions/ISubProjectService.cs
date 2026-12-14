using Bl.Dtos.SubProject;

namespace Bl.Abstractions
{
    public interface ISubProjectService : ICrudService<SubProjectDto, CreateSubProjectDto, UpdateSubProjectDto>, IActivatableService
    {
        Task<List<SubProjectDto>> GetAllAsync(bool activeOnly, CancellationToken ct);
    }
}
