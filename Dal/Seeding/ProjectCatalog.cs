using Dal.Models;

namespace Dal.Seeding;

// The seeded projects (not departments) and their sub-projects, with uneven popularity so the statistics are not flat.
internal sealed class ProjectCatalog
{
    private const int NoSubProjectsWeight = 1;
    private const int MinWeight = 3;
    private const int MaxWeight = 10;

    private readonly Random random;
    private readonly List<Project> weightedProjects = [];
    private readonly Dictionary<int, List<SubProject>> subProjectsByProject;

    public ProjectCatalog(List<Project> projects, List<SubProject> subProjects, Random random)
    {
        this.random = random;
        SubProjects = subProjects;
        subProjectsByProject = subProjects
            .GroupBy(subProject => subProject.ProjectCode)
            .ToDictionary(group => group.Key, group => group.ToList());

        // Projects without sub-projects are rare, which keeps volunteerings without a sub-project near 10%.
        foreach (Project project in projects)
        {
            int weight = subProjectsByProject.ContainsKey(project.ProjectCode)
                ? random.Next(MinWeight, MaxWeight + 1)
                : NoSubProjectsWeight;
            weightedProjects.AddRange(Enumerable.Repeat(project, weight));
        }
    }

    public IReadOnlyList<SubProject> SubProjects { get; }

    public Project PickWeightedProject()
    {
        return weightedProjects[random.Next(weightedProjects.Count)];
    }

    public SubProject? PickSubProject(Project project)
    {
        return subProjectsByProject.TryGetValue(project.ProjectCode, out List<SubProject>? subProjects)
            ? subProjects[random.Next(subProjects.Count)]
            : null;
    }
}
