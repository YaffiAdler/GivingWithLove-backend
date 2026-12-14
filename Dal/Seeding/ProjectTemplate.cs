namespace Dal.Seeding;

// A project of the fake catalog. An empty SubProjects list gives a project without sub-projects.
internal sealed record ProjectTemplate(string Name, IReadOnlyList<string> SubProjects);
