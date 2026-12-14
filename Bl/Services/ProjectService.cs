using Bl.Abstractions;
using Bl.Dtos.Project;
using Bl.Dtos.Common;
using Bl.Exceptions;
using Bl.Mapping;
using Dal.Abstractions;
using Dal.Models;
using Dal.Queries;

namespace Bl.Services
{
    public class ProjectService : IProjectService
    {
        private const string EntityName = nameof(Project);

        private readonly IProjectRepository repository;

        public ProjectService(IProjectRepository repository)
        {
            this.repository = repository;
        }

        public async Task<List<ProjectDto>> GetAllAsync(bool activeOnly, CancellationToken ct)
        {
            List<Project> projects = await repository.GetAllAsync(activeOnly, ct);
            return projects.Select(ProjectMapper.ToDto).ToList();
        }

        public async Task<List<DepartmentNodeDto>> GetTreeAsync(CancellationToken ct)
        {
            List<DepartmentTreeRow> departments = await repository.GetTreeAsync(ct);
            return departments.Select(ProjectMapper.ToNode).ToList();
        }

        public async Task<ProjectDto?> GetByIdAsync(int id, CancellationToken ct)
        {
            Project? project = await repository.GetByIdAsync(id, ct);
            return project == null ? null : ProjectMapper.ToDto(project);
        }

        public async Task<ProjectDto> CreateAsync(CreateProjectDto item, CancellationToken ct)
        {
            Project created = await repository.CreateAsync(ProjectMapper.ToEntity(item), ct);
            return ProjectMapper.ToDto(created);
        }

        public async Task UpdateAsync(UpdateProjectDto item, CancellationToken ct)
        {
            if (!await repository.UpdateAsync(ProjectMapper.ToEntity(item), ct))
                throw new NotFoundException(EntityName, item.ProjectCode);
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
