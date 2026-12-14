using Bl.Abstractions;
using Bl.Dtos.SubProject;
using Bl.Dtos.Common;
using Bl.Exceptions;
using Bl.Mapping;
using Dal.Abstractions;
using Dal.Models;

namespace Bl.Services
{
    public class SubProjectService : ISubProjectService
    {
        private const string EntityName = nameof(SubProject);

        private readonly ISubProjectRepository repository;

        public SubProjectService(ISubProjectRepository repository)
        {
            this.repository = repository;
        }

        public async Task<List<SubProjectDto>> GetAllAsync(bool activeOnly, CancellationToken ct)
        {
            List<SubProject> subProjects = await repository.GetAllAsync(activeOnly, ct);
            return subProjects.Select(SubProjectMapper.ToDto).ToList();
        }

        public async Task<SubProjectDto?> GetByIdAsync(int id, CancellationToken ct)
        {
            SubProject? subProject = await repository.GetByIdAsync(id, ct);
            return subProject == null ? null : SubProjectMapper.ToDto(subProject);
        }

        public async Task<SubProjectDto> CreateAsync(CreateSubProjectDto item, CancellationToken ct)
        {
            SubProject created = await repository.CreateAsync(SubProjectMapper.ToEntity(item), ct);
            return SubProjectMapper.ToDto(created);
        }

        public async Task UpdateAsync(UpdateSubProjectDto item, CancellationToken ct)
        {
            if (!await repository.UpdateAsync(SubProjectMapper.ToEntity(item), ct))
                throw new NotFoundException(EntityName, item.SubProjectCode);
        }

                public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
        {
            return DeleteResultMapper.ToResult(await repository.DeleteAsync(id, ct), EntityName, id);
        }

        public async Task ActivateAsync(int id, CancellationToken ct)
        {
            if (!await repository.SetActiveAsync(id, true, ct))
                throw new NotFoundException(EntityName, id);
        }
    }
}
