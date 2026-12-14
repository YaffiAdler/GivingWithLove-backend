using Bl.Dtos.Project;

namespace Bl.Abstractions
{
    public interface IProjectService : ICrudService<ProjectDto, CreateProjectDto, UpdateProjectDto>, IActivatableService
    {
        Task<List<ProjectDto>> GetAllAsync(bool activeOnly, CancellationToken ct);

        // Departments, their projects and the sub-projects of each project.
        Task<List<DepartmentNodeDto>> GetTreeAsync(CancellationToken ct);
    }
}
